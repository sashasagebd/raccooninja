using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Raccooninja
{
    /// <summary>Everything a Room needs, independent of which generator (v1 or v2) built it.</summary>
    public struct RoomSetup
    {
        public RoomType Type;
        public RoomZone Zone;
        /// <summary>Grid cells covered (v1: a single cell).</summary>
        public CellRect Cells;
        public Rect Bounds;
        /// <summary>Each door's blocker and whether that door is connected (open when the room isn't locked).</summary>
        public List<(GameObject blocker, bool connected)> Doors;
        public Transform[] EnemySpawns;
        public Transform RewardSpawn;
        public Transform PlayerSpawn;
        /// <summary>V2: the doors that are open (connected), in room-local cells. Used by the minimap.</summary>
        public List<DoorInfo> OpenDoors;
        /// <summary>V2 exit room: the floor-hole door you drop through to the next floor.</summary>
        public DoorInfo ExitDoor;
    }

    /// <summary>
    /// Runtime state of a placed room. Combat/boss/shaft rooms seal all openings when the player gets fully
    /// inside, spawn enemies, and reopen once every enemy is dead.
    /// </summary>
    public class Room : MonoBehaviour
    {
        public enum RoomState { Unvisited, Locked, Cleared }

        public RoomType Type { get; private set; }
        public RoomZone Zone { get; private set; }
        public CellRect Cells { get; private set; }
        public Rect Bounds { get; private set; }
        public RoomState State { get; private set; } = RoomState.Unvisited;
        public bool Visited { get; private set; }
        public Transform PlayerSpawn { get; private set; }
        public Transform RewardSpawn { get; private set; }
        /// <summary>This floor's reward combat room: a free upgrade appears when it's cleared.</summary>
        public bool GivesRewardOnClear { get; set; }

        /// <summary>v1 only (null for v2 rooms).</summary>
        public RoomNode Node { get; private set; }
        /// <summary>V2: open doors (room-local cells). Empty for v1 rooms.</summary>
        public IReadOnlyList<DoorInfo> OpenDoors { get; private set; } = Array.Empty<DoorInfo>();
        /// <summary>V2 exit room's floor hole (null otherwise).</summary>
        public DoorInfo ExitDoor { get; private set; }

        public event Action<Room> Cleared;

        private FloorConfig config;
        private Random rng;
        private NavArea navArea;
        private List<(GameObject blocker, bool connected)> doors = new();
        private Transform[] enemySpawns = Array.Empty<Transform>();
        private readonly List<Health> alive = new();
        private const float InnerMargin = 2f; // must be this far inside before the room locks

        /// <summary>v1 (same-size rooms) convenience.</summary>
        public void Init(RoomNode node, RoomTemplate template, Rect bounds, FloorConfig floorConfig, Random random)
        {
            Node = node;
            var setup = new RoomSetup
            {
                Type = node.Type,
                Zone = node.Zone,
                Cells = new CellRect(node.Cell.x, node.Cell.y, 1, 1),
                Bounds = bounds,
                Doors = new List<(GameObject, bool)>(),
                EnemySpawns = template.enemySpawnPoints,
                RewardSpawn = template.rewardSpawn,
                PlayerSpawn = template.playerSpawn,
            };
            foreach (Side s in SideUtil.Each)
            {
                GameObject b = template.Blocker(s);
                if (b != null) setup.Doors.Add((b, (node.Connections & s) != 0));
            }
            Init(setup, floorConfig, random);
        }

        public void Init(RoomSetup setup, FloorConfig floorConfig, Random random)
        {
            Type = setup.Type;
            Zone = setup.Zone;
            Cells = setup.Cells;
            Bounds = setup.Bounds;
            doors = setup.Doors ?? new List<(GameObject, bool)>();
            enemySpawns = setup.EnemySpawns ?? Array.Empty<Transform>();
            RewardSpawn = setup.RewardSpawn;
            PlayerSpawn = setup.PlayerSpawn;
            OpenDoors = setup.OpenDoors ?? new List<DoorInfo>();
            ExitDoor = setup.ExitDoor;
            config = floorConfig;
            rng = random;
            // Enemies path within the room (platform graph built lazily from the room's colliders).
            navArea = GetComponent<NavArea>();
            if (navArea == null) navArea = gameObject.AddComponent<NavArea>(); // (no ?? : Unity fake-null)
            navArea.Bounds = Bounds;
            ApplyBlockers(sealAll: false);

            bool isFight = Type == RoomType.Combat || Type == RoomType.Boss || Type == RoomType.Shaft;
            if (!isFight) State = RoomState.Cleared;
        }

        public bool Contains(Vector2 p) => Bounds.Contains(p);

        private bool FullyInside(Vector2 p)
        {
            Rect r = Bounds;
            return p.x > r.xMin + InnerMargin && p.x < r.xMax - InnerMargin &&
                   p.y > r.yMin + InnerMargin && p.y < r.yMax - InnerMargin;
        }

        /// <summary>Called every frame by FloorGenerator while the player is in this room.</summary>
        public void TickPlayerInside(Vector2 playerPos)
        {
            Visited = true;
            if (State == RoomState.Unvisited && FullyInside(playerPos)) BeginFight();
        }

        private void BeginFight()
        {
            if (Type == RoomType.Boss && config.bossPrefab != null)
            {
                Vector3 pos = RewardSpawn ? RewardSpawn.position : (Vector3)Bounds.center;
                Track(Instantiate(config.bossPrefab, pos, Quaternion.identity, transform));
            }
            else SpawnEnemies();

            if (alive.Count == 0)
            {
                Clear();
                return;
            }
            State = RoomState.Locked;
            ApplyBlockers(sealAll: true);
            Sfx.Play("door_lock", 1f, 0.03f);
        }

        private void SpawnEnemies()
        {
            List<GameObject> enemies = config.IsOutsideZone(Zone) && config.outsideEnemyPrefabs.Count > 0
                ? config.outsideEnemyPrefabs
                : config.enemyPrefabs;
            if (enemies.Count == 0 || enemySpawns.Length == 0) return;

            int min = Mathf.Max(0, config.enemiesPerRoom.x);
            int max = Mathf.Max(min, config.enemiesPerRoom.y);
            // Bigger rooms get a few more enemies (v2): +1 per extra cell, capped by spawn points.
            int extra = Mathf.Max(0, Cells.w * Cells.h - 1);
            int count = Mathf.Min(rng.Next(min, max + 1) + extra, enemySpawns.Length);

            // Shuffle spawn points so enemies don't always appear in the same spots.
            var shuffled = new List<Transform>(enemySpawns);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            for (int i = 0; i < count; i++)
            {
                if (shuffled[i] == null) continue;
                GameObject prefab = enemies[rng.Next(enemies.Count)];
                Track(Instantiate(prefab, shuffled[i].position, Quaternion.identity, transform));
            }
        }

        private void Track(GameObject enemy)
        {
            var health = enemy.GetComponent<Health>();
            if (health == null) return;
            alive.Add(health);
            health.Died += _ => OnEnemyDied(health);
        }

        private void OnEnemyDied(Health h)
        {
            alive.Remove(h);
            if (alive.Count == 0 && State == RoomState.Locked) Clear();
        }

        private void Clear()
        {
            if (State == RoomState.Locked) Sfx.Play("door_unlock", 1f, 0f);
            State = RoomState.Cleared;
            ApplyBlockers(sealAll: false);
            Cleared?.Invoke(this);
        }

        private void ApplyBlockers(bool sealAll)
        {
            foreach (var (blocker, connected) in doors)
                if (blocker) blocker.SetActive(!connected || sealAll);
            if (navArea) navArea.MarkDirty(); // doors changed the walkable floor
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = State switch
            {
                RoomState.Locked => Color.red,
                RoomState.Cleared => Color.green,
                _ => Color.gray,
            };
            Gizmos.DrawWireCube(Bounds.center, Bounds.size);
        }
    }
}
