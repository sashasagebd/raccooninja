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
        private bool includeBath;
        private readonly Dictionary<GenRoom, Room> genToRoom = new();
        private readonly List<(Room room, GameObject blocker, Room other, GameObject otherBlocker)> secretDoors = new();
        private Vector2 cellSize;

        /// <summary>Destroys the previous floor and builds a new one. Returns the player spawn position.</summary>
        /// <param name="includeBath">Put a bath (pay shinies to heal) on this floor. The run decides which floors.</param>
        public Vector2 Build(FloorConfig floorConfig, int seed, Transform playerTransform,
                             IReadOnlyList<Upgrade> upgradePool, GameObject pickupPrefab, bool includeBath = false)
        {
            Clear();
            config = floorConfig;
            this.includeBath = includeBath;
            player = playerTransform;
            var rng = new Random(seed);
            floorRoot = new GameObject($"Floor ({config.name}, seed {seed})").transform;
            floorRoot.SetParent(transform, false);

            // Boss floors still use the V1 linear layout for now.
            bool v2 = config.generation == GenerationVersion.V2_VariedRooms && !config.isBossFloor;
            Room start = v2 ? BuildV2(rng) : BuildV1(rng);

            Physics2D.SyncTransforms(); // rooms were just placed; their colliders feed the nav graphs used below
            int floorIndex = RunManager.Instance ? RunManager.Instance.FloorIndex : 0;
            PlayerStats owner = playerTransform ? playerTransform.GetComponent<PlayerStats>() : null;
            foreach (Room room in allRooms)
            {
                switch (room.Type)
                {
                    case RoomType.Treasure:
                        ItemTotem.Spawn(RewardPoint(room), room.transform, upgradePool, rng.Next(), floorIndex, "Treasure");
                        break;
                    case RoomType.Shop: SpawnShop(room, owner, floorIndex, upgradePool, pickupPrefab, rng); break;
                    case RoomType.Bath: BathSpring.Spawn(RewardPoint(room) + Vector2.right * 3.5f, room.transform); break;
                    case RoomType.Traversal: room.SpawnTraversalShinies(); break;
                    case RoomType.Challenge:
                    {
                        room.BudgetScale = 1.6f;
                        room.ForceElite = true;
                        int challengeSeed = rng.Next();
                        room.Cleared += r =>
                            ItemTotem.Spawn(RewardPoint(r), r.transform, upgradePool, challengeSeed, floorIndex, "Challenge", rise: true);
                        break;
                    }
                    case RoomType.Secret:
                    {
                        Vector2 at = RewardPoint(room);
                        if (rng.NextDouble() < 0.5)
                            ItemTotem.Spawn(at, room.transform, upgradePool, rng.Next(), floorIndex, "Secret");
                        for (int i = 0; i < 4; i++)
                            ShinyPickup.Spawn(at + new Vector2(3f + i * 1.2f, -0.4f), room.transform, 2);
                        break;
                    }
                }
            }

            // One random combat room per floor raises an item totem when cleared (on top of the treasure room).
            var combatRooms = allRooms.Where(r => r.Type == RoomType.Combat).ToList();
            if (combatRooms.Count > 0)
            {
                Room rewardRoom = combatRooms[rng.Next(combatRooms.Count)];
                rewardRoom.GivesRewardOnClear = true;
                int totemSeed = rng.Next();
                rewardRoom.Cleared += r =>
                    ItemTotem.Spawn(RewardPoint(r), r.transform, upgradePool, totemSeed, floorIndex, "Spoils", rise: true);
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

            LayoutSettingsV2 settings = config.ToLayoutSettingsV2();
            settings.IncludeBath = includeBath;
            LayoutV2 = FloorLayoutGeneratorV2.Generate(settings, inside, outside, rng);
            if (LayoutV2 == null)
                throw new InvalidOperationException($"V2 generation failed for '{config.name}': the templates can't " +
                                                    "satisfy this grid. Add templates (more sizes/door slots) or change the grid.");
            GridWidth = LayoutV2.Width;
            GridHeight = LayoutV2.Height;

            Room start = null;
            genToRoom.Clear();
            secretDoors.Clear();
            var pendingSecret = new List<(GenRoom gen, GenConnection link, GameObject blocker)>();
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
                    GenConnection link = gen.Connections.FirstOrDefault(c =>
                        c.LocalCellOf(gen) == d.cell && c.SideOf(gen) == d.side && c.Slot == d.slot);
                    bool connected = link != null;
                    // A secret room's doorway stays walled up until the wall is broken.
                    if (link != null && (gen.Type == RoomType.Secret || link.Other(gen).Type == RoomType.Secret))
                    {
                        pendingSecret.Add((gen, link, d.blocker));
                        connected = false;
                    }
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
                genToRoom[gen] = room;

                if (gen == LayoutV2.Start) start = room;
                if (gen == LayoutV2.Exit) CreateExit(room, exitPoint, DoorGeometry.VerticalDoorWidth + 2f);
            }

            // Secret doorways: the non-secret side gets a breakable, cracked wall; breaking it opens both sides.
            foreach (var (gen, link, blocker) in pendingSecret)
            {
                if (gen.Type == RoomType.Secret) continue; // handled from the other side
                GenRoom secretGen = link.Other(gen);
                var partner = pendingSecret.FirstOrDefault(p => p.gen == secretGen && p.link == link);
                Room outer = genToRoom[gen], secret = genToRoom[secretGen];
                secret.Hidden = true;
                if (blocker) BreakableWall.Attach(blocker, () =>
                {
                    outer.RevealDoor(blocker);
                    if (partner.blocker) secret.RevealDoor(partner.blocker);
                });
            }
            ApplyPacing();
            return start;
        }

        /// <summary>
        /// Shape the fights along the main path: budgets ramp from 0.75× near the start to 1.25× by the exit, with a
        /// lighter "breather" fight every third room (never two big fights back to back for long). Branch fights stay 1×.
        /// </summary>
        private void ApplyPacing()
        {
            var path = new List<Room>();
            for (GenRoom g = LayoutV2.Start; g != null && path.Count < 200; g = g.NextOnPath?.Other(g))
            {
                if (genToRoom.TryGetValue(g, out Room r) && (r.Type == RoomType.Combat || r.Type == RoomType.Shaft)) path.Add(r);
                if (g == LayoutV2.Exit) break;
            }
            for (int k = 0; k < path.Count; k++)
            {
                float t = path.Count > 1 ? k / (float)(path.Count - 1) : 0f;
                path[k].BudgetScale = (k % 3 == 2 && k < path.Count - 1) ? 0.5f : Mathf.Lerp(0.75f, 1.25f, t);
            }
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

        private static Vector2 RewardPoint(Room room) => room.RewardSpawn ? (Vector2)room.RewardSpawn.position : room.Bounds.center;

        /// <summary>Shop: 3 items from the loot table (rarity odds for this floor), priced by rarity.</summary>
        private void SpawnShop(Room room, PlayerStats owner, int floorIndex, IReadOnlyList<Upgrade> pool,
                               GameObject pickupPrefab, Random rng)
        {
            if (pickupPrefab == null || pool == null || pool.Count == 0) return;
            Vector2 basePos = RewardPoint(room);
            var choices = LootTable.RollOffer(pool, owner, floorIndex, 3, rng, wildcard: false);
            for (int i = 0; i < choices.Count; i++)
            {
                Vector2 pos = basePos + Vector2.right * ((i - (choices.Count - 1) * 0.5f) * 3f);
                var go = Instantiate(pickupPrefab, pos, Quaternion.identity, room.transform);
                var pickup = go.GetComponent<UpgradePickup>();
                if (pickup) pickup.Setup(choices[i], LootTable.Price(choices[i].rarity));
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
