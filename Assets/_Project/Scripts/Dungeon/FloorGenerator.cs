using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Raccooninja
{
    /// <summary>
    /// Builds a floor from its FloorConfig. Two generators:
    /// - V1: one room per grid cell, all rooms the same size, doors at fixed positions.
    /// - V2: rooms of different sizes on a 24×16 cell grid; doors sit in slots at different heights.
    /// Places room prefabs, opens/blocks doors, spawns the exit and treasure/shop rewards, and tracks
    /// which room the player is in.
    /// </summary>
    public class FloorGenerator : MonoBehaviour
    {
        [Tooltip("Optional: shown in Exit rooms over the floor hole.")]
        [SerializeField] private Sprite markerSprite;

        /// <summary>V1 layout (null on V2 floors).</summary>
        public FloorLayout Layout { get; private set; }
        /// <summary>V2 layout (null on V1 floors).</summary>
        public LayoutV2 LayoutV2 { get; private set; }
        public Room CurrentRoom { get; private set; }
        /// <summary>Cell → room. Multi-cell rooms appear once per cell they cover.</summary>
        public IReadOnlyDictionary<Vector2Int, Room> Rooms => cellToRoom;
        public IReadOnlyList<Room> AllRooms => allRooms;
        public int GridWidth { get; private set; }
        public int GridHeight { get; private set; }

        /// <summary>Fired when the player moves into a different room. bool = new floor (snap camera).</summary>
        public event Action<Room, bool> RoomChanged;

        private readonly Dictionary<Vector2Int, Room> cellToRoom = new();
        private readonly List<Room> allRooms = new();
        private Transform floorRoot;
        private FloorConfig config;
        private Transform player;
        private bool justBuilt;
        private Vector2 cellSize;

        /// <summary>Destroys the previous floor and builds a new one. Returns the player spawn position.</summary>
        public Vector2 Build(FloorConfig floorConfig, int seed, Transform playerTransform,
                             IReadOnlyList<Upgrade> upgradePool, GameObject pickupPrefab)
        {
            Clear();
            config = floorConfig;
            player = playerTransform;
            var rng = new Random(seed);
            floorRoot = new GameObject($"Floor ({config.name}, seed {seed})").transform;
            floorRoot.SetParent(transform, false);

            // Boss floors still use the V1 linear layout for now.
            bool v2 = config.generation == GenerationVersion.V2_VariedRooms && !config.isBossFloor;
            Room start = v2 ? BuildV2(rng) : BuildV1(rng);

            foreach (Room room in allRooms)
            {
                switch (room.Type)
                {
                    case RoomType.Treasure: SpawnPickups(room, 1, 0, upgradePool, pickupPrefab, rng); break;
                    case RoomType.Shop: SpawnPickups(room, 3, 15, upgradePool, pickupPrefab, rng); break;
                }
            }

            // One random combat room per floor drops a free upgrade when cleared (on top of the treasure room).
            var combatRooms = allRooms.Where(r => r.Type == RoomType.Combat).ToList();
            if (combatRooms.Count > 0)
            {
                Room rewardRoom = combatRooms[rng.Next(combatRooms.Count)];
                rewardRoom.GivesRewardOnClear = true;
                var rewardRng = new Random(rng.Next()); // the floor's rng is done by the time the room is cleared
                rewardRoom.Cleared += r => SpawnPickups(r, 1, 0, upgradePool, pickupPrefab, rewardRng);
            }

            CurrentRoom = null;
            justBuilt = true;
            return start.PlayerSpawn ? (Vector2)start.PlayerSpawn.position : start.Bounds.center;
        }

        public void Clear()
        {
            cellToRoom.Clear();
            allRooms.Clear();
            CurrentRoom = null;
            Layout = null;
            LayoutV2 = null;
            if (floorRoot) Destroy(floorRoot.gameObject);
            floorRoot = null;
        }

        /// <summary>World position of a cell's bottom-left corner (rows go down from y = 0).</summary>
        public Vector2 CellToWorld(Vector2Int cell) => new(cell.x * cellSize.x, -(cell.y + 1) * cellSize.y);

        private Vector2Int WorldToCell(Vector2 p) =>
            new(Mathf.FloorToInt(p.x / cellSize.x), Mathf.FloorToInt(-p.y / cellSize.y));

        private void Register(Room room)
        {
            allRooms.Add(room);
            for (int x = room.Cells.x; x <= room.Cells.xMax; x++)
            for (int y = room.Cells.y; y <= room.Cells.yMax; y++)
                cellToRoom[new Vector2Int(x, y)] = room;
        }

        // ================================================================== V1

        private Room BuildV1(Random rng)
        {
            if (config.templates.Count == 0)
                throw new InvalidOperationException($"FloorConfig '{config.name}' has no room templates.");
            cellSize = config.roomSize;
            Layout = config.isBossFloor
                ? FloorLayoutGenerator.GenerateBoss(config.gridWidth, rng)
                : FloorLayoutGenerator.Generate(config.ToLayoutSettings(), rng);
            GridWidth = Layout.Width;
            GridHeight = Layout.Height;

            foreach (RoomNode node in Layout.Rooms.Values)
            {
                RoomTemplate prefab = PickTemplateV1(node, rng);
                Vector2 origin = CellToWorld(node.Cell);
                RoomTemplate instance = Instantiate(prefab, origin, Quaternion.identity, floorRoot);
                instance.name = $"{node.Type} {node.Cell} ({prefab.name})";

                var room = instance.gameObject.AddComponent<Room>();
                room.Init(node, instance, new Rect(origin, config.roomSize), config, new Random(rng.Next()));
                Register(room);

                if (node.Type == RoomType.Exit)
                    CreateExit(room, new Vector2(room.Bounds.center.x, room.Bounds.yMin), 6f);
            }
            return cellToRoom[Layout.Start.Cell];
        }

        private RoomTemplate PickTemplateV1(RoomNode node, Random rng)
        {
            // Outside rooms (leafy outcrops) use their own pool when one is set.
            List<RoomTemplate> pool = config.IsOutside(node) && config.outsideTemplates.Count > 0
                ? config.outsideTemplates
                : config.templates;

            List<RoomTemplate> Matching(RoomType type) =>
                pool.Where(t => t && t.Allows(type) && t.Supports(node.Connections)).ToList();

            var valid = Matching(node.Type);
            // A Shaft is a combat room you fall through; fall back to combat layouts if no shaft template fits.
            if (valid.Count == 0 && node.Type == RoomType.Shaft) valid = Matching(RoomType.Combat);
            if (valid.Count == 0)
            {
                Debug.LogWarning($"No template allows {node.Type} ({node.Zone}) with sides {node.Connections}; using any template.");
                valid = pool.Where(t => t).ToList();
                if (valid.Count == 0) valid = config.templates.Where(t => t).ToList();
            }

            float total = valid.Sum(t => t.weight);
            double roll = rng.NextDouble() * total;
            foreach (var t in valid)
            {
                roll -= t.weight;
                if (roll <= 0) return t;
            }
            return valid[^1];
        }

        // ================================================================== V2

        private Room BuildV2(Random rng)
        {
            cellSize = DoorGeometry.CellSize;
            var inside = config.v2Templates.Where(t => t).Select(t => t.ToInfo()).ToList();
            var outside = config.v2OutsideTemplates.Where(t => t).Select(t => t.ToInfo()).ToList();
            if (inside.Count == 0)
                throw new InvalidOperationException($"FloorConfig '{config.name}' uses V2 but has no V2 templates. " +
                                                    "Run Raccooninja ▸ Build Generation V2 Content.");

            LayoutV2 = FloorLayoutGeneratorV2.Generate(config.ToLayoutSettingsV2(), inside, outside, rng);
            if (LayoutV2 == null)
                throw new InvalidOperationException($"V2 generation failed for '{config.name}': the templates can't " +
                                                    "satisfy this grid. Add templates (more sizes/door slots) or change the grid.");
            GridWidth = LayoutV2.Width;
            GridHeight = LayoutV2.Height;

            Room start = null;
            foreach (GenRoom gen in LayoutV2.Rooms)
            {
                var prefab = (RoomTemplate2)gen.Template.Source;
                CellRect r = gen.Rect;
                Vector2 origin = new(r.x * cellSize.x, -(r.y + r.h) * cellSize.y);
                RoomTemplate2 instance = Instantiate(prefab, origin, Quaternion.identity, floorRoot);
                instance.name = $"{gen.Type} {r} ({prefab.name})";

                // Open exactly the doors the generator chose; everything else stays blocked.
                var doors = new List<(GameObject, bool)>();
                var openDoors = new List<DoorInfo>();
                DoorInfo exitDoor = null;
                Vector2 exitPoint = default;
                foreach (var d in instance.doors)
                {
                    bool connected = gen.Connections.Any(c =>
                        c.LocalCellOf(gen) == d.cell && c.SideOf(gen) == d.side && c.Slot == d.slot);
                    bool isExit = gen == LayoutV2.Exit && d.side == Side.Down && d.slot == gen.ExitSlot &&
                                  d.cell == gen.ExitCell - new Vector2Int(r.x, r.y);
                    if (isExit)
                    {
                        exitDoor = RoomTemplate2.ToDoorInfo(d);
                        Rect hole = DoorGeometry.Opening(exitDoor, prefab.sizeInCells);
                        exitPoint = origin + new Vector2(hole.center.x, hole.yMin);
                    }
                    else if (connected) openDoors.Add(RoomTemplate2.ToDoorInfo(d));
                    doors.Add((d.blocker, connected || isExit));
                }

                var room = instance.gameObject.AddComponent<Room>();
                room.Init(new RoomSetup
                {
                    Type = gen.Type,
                    Zone = gen.Zone,
                    Cells = r,
                    Bounds = new Rect(origin, instance.SizeInUnits),
                    Doors = doors,
                    EnemySpawns = instance.enemySpawnPoints,
                    RewardSpawn = instance.rewardSpawn,
                    PlayerSpawn = instance.playerSpawn,
                    OpenDoors = openDoors,
                    ExitDoor = exitDoor,
                }, config, new Random(rng.Next()));
                Register(room);

                if (gen == LayoutV2.Start) start = room;
                if (gen == LayoutV2.Exit) CreateExit(room, exitPoint, DoorGeometry.VerticalDoorWidth + 2f);
            }
            return start;
        }

        // ================================================================== shared

        private void CreateExit(Room room, Vector2 holeCenter, float width)
        {
            // Trigger sits just below the floor hole.
            var go = new GameObject("FloorExit");
            go.transform.SetParent(room.transform, false);
            go.transform.position = holeCenter + Vector2.down * 1.5f;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 2f);
            go.AddComponent<FloorExit>();

            if (markerSprite)
            {
                var marker = new GameObject("ExitMarker");
                marker.transform.SetParent(room.transform, false);
                marker.transform.position = holeCenter + Vector2.up * 0.5f;
                marker.transform.localScale = new Vector3(4f, 1f, 1f);
                var sr = marker.AddComponent<SpriteRenderer>();
                sr.sprite = markerSprite;
                sr.color = new Color(0.3f, 1f, 0.5f, 0.6f);
                sr.sortingOrder = -1;
            }
        }

        private void SpawnPickups(Room room, int count, int price, IReadOnlyList<Upgrade> pool,
                                  GameObject pickupPrefab, Random rng)
        {
            if (pickupPrefab == null || pool == null || pool.Count == 0) return;
            Vector2 basePos = room.RewardSpawn ? (Vector2)room.RewardSpawn.position : room.Bounds.center;
            var choices = pool.OrderBy(_ => rng.Next()).Take(count).ToList();
            for (int i = 0; i < choices.Count; i++)
            {
                Vector2 pos = basePos + Vector2.right * ((i - (choices.Count - 1) * 0.5f) * 3f);
                var go = Instantiate(pickupPrefab, pos, Quaternion.identity, room.transform);
                var pickup = go.GetComponent<UpgradePickup>();
                if (pickup) pickup.Setup(choices[i], price);
            }
        }

        private void Update()
        {
            if (player == null || config == null || cellToRoom.Count == 0) return;
            Vector2 p = player.position;
            if (!cellToRoom.TryGetValue(WorldToCell(p), out Room room)) return;

            if (room != CurrentRoom)
            {
                CurrentRoom = room;
                RoomChanged?.Invoke(room, justBuilt);
                justBuilt = false;
            }
            room.TickPlayerInside(p);
        }
    }
}
