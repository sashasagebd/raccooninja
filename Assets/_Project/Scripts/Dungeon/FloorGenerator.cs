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
        /// <summary>V3 layout: free rooms + corridors (null otherwise).</summary>
        public LayoutV3 LayoutV3 { get; private set; }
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
        /// <summary>The last <see cref="Build"/> put the player at the top of an entry chute (keep them falling).</summary>
        public bool ArrivesFalling { get; private set; }
        private bool includeBath;
        private readonly Dictionary<GenRoom, Room> genToRoom = new();
        private readonly List<(Room room, GameObject blocker, Room other, GameObject otherBlocker)> secretDoors = new();
        private Vector2 cellSize;
        private HashSet<object> seenThisRun; // V3: rooms used on earlier floors (the run owns it); new rooms are added

        /// <summary>Destroys the previous floor and builds a new one. Returns the player spawn position.</summary>
        /// <param name="includeBath">Put a bath (pay shinies to heal) on this floor. The run decides which floors.</param>
        public Vector2 Build(FloorConfig floorConfig, int seed, Transform playerTransform,
                             IReadOnlyList<Upgrade> upgradePool, GameObject pickupPrefab, bool includeBath = false,
                             HashSet<object> roomsSeenThisRun = null)
        {
            Clear();
            seenThisRun = roomsSeenThisRun;
            config = floorConfig;
            this.includeBath = includeBath;
            player = playerTransform;
            var rng = new Random(seed);
            floorRoot = new GameObject($"Floor ({config.name}, seed {seed})").transform;
            floorRoot.SetParent(transform, false);

            // Boss floors still use the V1 linear layout for now.
            bool v2 = config.generation == GenerationVersion.V2_VariedRooms && !config.isBossFloor;
            bool v3 = config.generation == GenerationVersion.V3_Corridors && !config.isBossFloor;
            Room start = config.isBossFloor && config.bossArena ? BuildBossArena(rng, upgradePool)
                       : v3 ? BuildV3(rng) : v2 ? BuildV2(rng) : BuildV1(rng);

            Physics2D.SyncTransforms(); // rooms were just placed; their colliders feed the nav graphs used below
            int floorIndex = RunManager.Instance ? RunManager.Instance.FloorIndex : 0;
            PlayerStats owner = playerTransform ? playerTransform.GetComponent<PlayerStats>() : null;
            foreach (Room room in allRooms)
            {
                switch (room.Type)
                {
                    case RoomType.Treasure:
                        // Isaac-style: one item on the treasure totem, take it or leave it
                        ItemTotem.Spawn(RewardPoint(room), room.transform, upgradePool, rng.Next(), floorIndex, "Treasure", choices: 1);
                        break;
                    case RoomType.Shop: SpawnShop(room, owner, floorIndex, upgradePool, pickupPrefab, rng); break;
                    case RoomType.Bath:
                    {
                        // a room built for the bath has its basin at the reward marker; borrowed rooms put it beside it
                        bool own = room.GetComponent<RoomTemplate2>() is RoomTemplate2 rt && rt.allowedTypes == RoomTypes.Bit(RoomType.Bath);
                        BathSpring.Spawn(RewardPoint(room) + (own ? Vector2.zero : Vector2.right * 3.5f), room.transform);
                        break;
                    }
                    case RoomType.Traversal: room.SpawnTraversalShinies(); break;
                    case RoomType.Challenge:
                    {
                        room.BudgetScale = 1.6f;
                        room.ForceElite = true;
                        room.GivesRewardOnClear = true; // its totem rises before the doors open
                        ChallengeMarker.Attach(room); // banners at its doors + a one-time heads-up: it's a choice
                        int challengeSeed = rng.Next();
                        room.Cleared += r =>
                            ItemTotem.Spawn(RewardPoint(r), r.transform, upgradePool, challengeSeed, floorIndex, "Challenge", rise: true,
                                            choices: 3, rarityBonus: 2); // a real choice, rarer items
                        break;
                    }
                    case RoomType.Secret:
                    {
                        Vector2 at = RewardPoint(room);
                        if (rng.NextDouble() < 0.5)
                            ItemTotem.Spawn(at, room.transform, upgradePool, rng.Next(), floorIndex, "Secret", choices: 2, rarityBonus: 2);
                        for (int i = 0; i < 4; i++)
                            ShinyPickup.Spawn(at + new Vector2(3f + i * 1.2f, -0.4f), room.transform, 2);
                        break;
                    }
                }
            }

            // One random combat room per floor raises an item totem when cleared (on top of the treasure room).
            var combatRooms = allRooms.Where(r => r.Type == RoomType.Combat).ToList();
            Room rewardRoom = null;
            if (combatRooms.Count > 0)
            {
                rewardRoom = combatRooms[rng.Next(combatRooms.Count)];
                if (lastPathFight) rewardRoom = lastPathFight; // fixed path (Dec 2026): the floor ends on a reward
                rewardRoom.GivesRewardOnClear = true;
                int totemSeed = rng.Next();
                rewardRoom.Cleared += r =>
                    ItemTotem.Spawn(RewardPoint(r), r.transform, upgradePool, totemSeed, floorIndex, "Spoils", rise: true, choices: 2);
            }

            // The Tinker Squirrel's cage (hub NPC rescue): on Trunk floors until it's freed. Its own rng, so the rest of
            // the floor rolls the same with or without it. Not in the totem's room (they'd overlap).
            if (config.useTrunkZones && !config.isBossFloor && combatRooms.Count > 0 && !SaveFile.IsUnlocked(TinkerCage.UnlockId))
            {
                var cageRooms = combatRooms.Where(r => r != rewardRoom).ToList();
                if (cageRooms.Count == 0) cageRooms = combatRooms;
                var cageRng = new Random(unchecked(seed * 13 + 0x51A7));
                Room cageRoom = cageRooms[cageRng.Next(cageRooms.Count)];
                TinkerCage.Spawn(RewardPoint(cageRoom), cageRoom);
            }

            CurrentRoom = null;
            portalOpened = false;
            justBuilt = true;
            // V3 (Dec 2026): you arrive falling down the entry chute into the start room's ceiling door
            if (v3 && LayoutV3 != null && LayoutV3.Entry != null) { ArrivesFalling = true; return new Vector2(LayoutV3.EntrySpawn.x, LayoutV3.EntrySpawn.y); }
            ArrivesFalling = false;
            return start.PlayerSpawn ? (Vector2)start.PlayerSpawn.position : start.Bounds.center;
        }

        public void Clear()
        {
            cellToRoom.Clear();
            allRooms.Clear();
            CurrentRoom = null;
            portalOpened = false;
            Layout = null;
            LayoutV2 = null;
            LayoutV3 = null;
            lastPathFight = null;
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

        // ================================================================== boss arena

        /// <summary>
        /// Boss floor (Boss 1, Nov 30): the floor is just the arena. You drop in at its player spawn and the fight starts;
        /// the boss spawns at the reward marker. Beat it: a Legendary totem rises there (choose 1 of 2) and a press-Up exit
        /// opens on the floor beside it. Its cells are (0,0)–(w,h) so the cell lookup finds it.
        /// </summary>
        private Room BuildBossArena(Random rng, IReadOnlyList<Upgrade> upgradePool)
        {
            RoomTemplate2 prefab = config.bossArena;
            cellSize = DoorGeometry.CellSize;
            Vector2Int cells = prefab.IsGridRoom ? prefab.sizeInCells
                : new Vector2Int(Mathf.CeilToInt(prefab.SizeInUnits.x / cellSize.x), Mathf.CeilToInt(prefab.SizeInUnits.y / cellSize.y));
            GridWidth = cells.x;
            GridHeight = cells.y;
            var origin = new Vector2(0f, -prefab.SizeInUnits.y); // rows go down from y = 0
            RoomTemplate2 instance = Instantiate(prefab, origin, Quaternion.identity, floorRoot);
            instance.name = $"Boss ({prefab.name})";
            if (HidesBackdrops) HideRoomBackdrop(instance.transform);

            var doors = new List<(GameObject, bool)>();
            foreach (var d in instance.doors) doors.Add((d.blocker, false)); // sealed: no way out but the exit it opens
            var room = instance.gameObject.AddComponent<Room>();
            room.Init(new RoomSetup
            {
                Type = RoomType.Boss,
                Zone = RoomZone.Inside,
                Cells = new CellRect(0, 0, cells.x, cells.y),
                Bounds = new Rect(origin, instance.SizeInUnits),
                Doors = doors,
                EnemySpawns = instance.enemySpawnPoints,
                RewardSpawn = instance.rewardSpawn,
                PlayerSpawn = instance.playerSpawn,
                OpenDoors = new List<DoorInfo>(),
                OpenExits = new List<(Side, Rect)>(),
            }, config, new Random(rng.Next()));
            Register(room);

            int floorIndex = RunManager.Instance ? RunManager.Instance.FloorIndex : 0;
            int totemSeed = rng.Next();
            room.GivesRewardOnClear = true;
            room.Cleared += r =>
            {
                Vector2 at = RewardPoint(r);
                string hoard = config.bossPrefab && config.bossPrefab.GetComponent<EnemyTermiteQueen>() ? "The Termite Queen's hoard"
                             : config.bossPrefab && config.bossPrefab.GetComponent<EnemyOldBrock>() ? "Old Brock's hoard"
                             : "The Nest Mother's hoard";
                ItemTotem.Spawn(at, r.transform, upgradePool, totemSeed, floorIndex, hoard, rise: true,
                                choices: 2, minRarity: Rarity.Legendary);
                var hit = Physics2D.Raycast(at + Vector2.right * 6f, Vector2.down, 10f, LayerMask.GetMask("Ground"));
                Vector2 feet = hit ? hit.point : at + new Vector2(6f, -1.2f);
                FloorExit.SpawnDescent(r.transform, feet);
            };
            return room;
        }

        // ================================================================== V2

        private Room BuildV2(Random rng)
        {
            cellSize = DoorGeometry.CellSize;
            // V2 only uses rooms that fit its grid (custom-size / free-door rooms are V3-only)
            var inside = config.v2Templates.Where(t => InPool(t) && t.IsGridRoom).Select(t => t.ToInfo()).ToList();
            var outside = config.v2OutsideTemplates.Where(t => InPool(t) && t.IsGridRoom).Select(t => t.ToInfo()).ToList();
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
        /// Shape the fights along the main path: budgets ramp from 0.75× near the start to 1.25× by the exit.
        /// Branch fights stay 1×.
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
                path[k].BudgetScale = Mathf.Lerp(0.75f, 1.25f, t); // (breather every 3rd fight removed Nov 28; idea kept in the design doc)
            }
        }

        // ================================================================== V3: free rooms + corridors

        /// <summary>
        /// In the room pool: not shelved (HandRoom ▸ Shelved, or the Room Pool window). Checked here too, so a shelved room
        /// stays off the floors even if a floor's list wasn't updated (e.g. shelved in prefab mode without a re-bake).
        /// </summary>
        private static bool InPool(RoomTemplate2 t) => t && !(t.TryGetComponent(out HandRoom h) && h.shelved);

        /// <summary>A floor's rooms for V3, plus mirrored copies of the asymmetric ones (if the floor allows mirroring).</summary>
        private List<TemplateV3> TemplatesV3(IEnumerable<RoomTemplate2> rooms)
        {
            var list = rooms.Where(InPool).Select(t => t.ToInfoV3()).Where(t => t.Exits.Count > 0).ToList();
            if (config.mirrorRooms)
                FloorLayoutGeneratorV3.AddMirrors(list, t => ((RoomTemplate2)t.Source).ToInfoV3(mirrored: true));
            return list;
        }

        /// <summary>Fixed path: which rooms are finished, and which can host a fight on this floor (a usable encounter set,
        /// or no markers at all: those use the random fill).</summary>
        private void MarkFixedPathRooms(IEnumerable<TemplateV3> templates)
        {
            var unlocked = new HashSet<GameObject>(config.enemyPrefabs.Concat(config.outsideEnemyPrefabs).Where(e => e));
            bool Allowed(GameObject e) => e == null || unlocked.Count == 0 || unlocked.Contains(e);
            var fights = new Dictionary<RoomTemplate2, bool>();
            foreach (var t in templates)
            {
                var room = (RoomTemplate2)t.Source;
                t.Finished = room.finished;
                if (!fights.TryGetValue(room, out bool ok))
                {
                    var markers = room.GetComponentsInChildren<EnemySpawnMarker>(true);
                    ok = markers.Length == 0 || markers.GroupBy(m => m.SetName).Any(g => g.All(m => Allowed(m.enemy)));
                    fights[room] = ok;
                }
                t.FightsHere = ok;
            }
        }

        /// <summary>Fixed path: say which slots had no finished room that fit (so you know what to build next).</summary>
        private void WarnFallbacks(LayoutV3 layout)
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            var fallbacks = layout.Rooms.Where(r => r.Fallback).ToList();
            if (fallbacks.Count == 0) return;
            string list = string.Join(", ", fallbacks.GroupBy(r => r.Type)
                .Select(g => $"{g.Key} ×{g.Count()} ({string.Join(", ", g.Select(r => ((RoomTemplate2)r.T.Source).name))})"));
            Debug.LogWarning($"{config.name}: {fallbacks.Count} of {layout.Rooms.Count} slots used mock-ups (no finished room " +
                             $"fit there): {list}. More finished rooms of these kinds fix it.");
        }

        /// <summary>Fixed path: the last fight before the exit (it raises the floor's Spoils totem).</summary>
        private Room lastPathFight;

        private Room BuildV3(Random rng)
        {
            var inside = TemplatesV3(config.v2Templates);
            var outside = TemplatesV3(config.v2OutsideTemplates);
            if (inside.Count == 0)
                throw new InvalidOperationException($"FloorConfig '{config.name}' uses V3 but has no room templates. " +
                                                    "Run Raccooninja ▸ Build Generation V2 Content.");
            LayoutSettingsV3 settings = config.ToLayoutSettingsV3();
            settings.IncludeBath = includeBath;
            settings.SeenThisRun = seenThisRun;
            if (settings.PathFights > 0) MarkFixedPathRooms(inside.Concat(outside));
            LayoutV3 = FloorLayoutGeneratorV3.Generate(settings, inside, outside, rng);
            if (LayoutV3 == null)
                throw new InvalidOperationException($"V3 generation failed for '{config.name}'. Add rooms with more exits.");
            if (settings.PathFights > 0) WarnFallbacks(LayoutV3);
            if (LayoutV3.DoorRolesIgnored)
                Debug.LogWarning($"{config.name}: no layout fit the rooms' In/Out doors, so this floor ignored them. More rooms " +
                                 "(or flippable ones) with In/Out doors on other sides fix it.");
            if (seenThisRun != null) foreach (RoomV3 r in LayoutV3.Rooms) seenThisRun.Add(r.T.Key);

            var roomOf = new Dictionary<RoomV3, Room>();
            Room start = null;
            foreach (RoomV3 gen in LayoutV3.Rooms)
            {
                var prefab = (RoomTemplate2)gen.T.Source;
                var origin = new Vector2(gen.X, gen.Y);
                RoomTemplate2 instance = Instantiate(prefab, origin, Quaternion.identity, floorRoot);
                instance.name = $"{gen.Type} #{gen.Id} ({prefab.name}{(gen.T.Mirrored ? ", mirrored" : "")})";
                if (gen.T.Mirrored) RoomMirror.Apply(instance);
                if (HidesBackdrops) HideRoomBackdrop(instance.transform);

                var doors = new List<(GameObject, bool)>();
                var openDoors = new List<DoorInfo>();
                var openExits = new List<(Side, Rect)>();
                DoorInfo exitDoor = null;
                Vector2 exitPoint = default;
                for (int di = 0; di < instance.doors.Count; di++)
                {
                    var d = instance.doors[di];
                    ExitV3 exit = gen.T.Exits.FirstOrDefault(e => e.Door == di);
                    bool used = exit != null && gen.Used.Contains(exit);
                    bool isHole = exit != null && exit == gen.FloorExit;
                    // the secret room's doorway stays walled up until the wall is broken
                    bool secretLink = used && !isHole && LinkTo(gen, exit) is CorridorV3 link &&
                                      (link.A.Type == RoomType.Secret || link.B.Type == RoomType.Secret) && !link.Gated;
                    if (isHole)
                    {
                        exitDoor = RoomTemplate2.ToDoorInfo(d);
                        Rect hole = instance.OpeningOf(d);
                        exitPoint = origin + new Vector2(hole.center.x, hole.yMin);
                    }
                    else if (used && !secretLink)
                    {
                        openDoors.Add(RoomTemplate2.ToDoorInfo(d));
                        openExits.Add((d.side, instance.OpeningOf(d)));
                    }
                    doors.Add((d.blocker, (used && !secretLink) || isHole));
                }
                TrimOverlappingBlockers(instance, origin, doors);

                var room = instance.gameObject.AddComponent<Room>();
                room.Init(new RoomSetup
                {
                    Type = gen.Type,
                    Zone = gen.Zone,
                    Cells = new CellRect(0, 0, prefab.sizeInCells.x, prefab.sizeInCells.y),
                    Bounds = new Rect(origin, instance.SizeInUnits),
                    Doors = doors,
                    EnemySpawns = instance.enemySpawnPoints,
                    RewardSpawn = instance.rewardSpawn,
                    PlayerSpawn = instance.playerSpawn,
                    OpenDoors = openDoors,
                    OpenExits = openExits,
                    ExitDoor = exitDoor,
                }, config, new Random(rng.Next()));
                allRooms.Add(room);
                roomOf[gen] = room;
                if (gen == LayoutV3.Start) start = room;
                if (gen == LayoutV3.Exit) CreateExit(room, exitPoint, DoorGeometry.VerticalDoorWidth + 2f);
            }

            // corridors (small non-combat rooms); secret corridors hide behind a breakable wall on the outer room's side
            foreach (CorridorV3 cor in LayoutV3.Corridors)
            {
                Room a = roomOf[cor.A], b = roomOf[cor.B];
                Room corridorRoom = BuildCorridor(cor, a.Zone, rng);
                bool secret = cor.B.Type == RoomType.Secret || cor.A.Type == RoomType.Secret;
                if (!secret) continue;
                if (cor.Gated)
                {
                    // behind a gated door (an ability or a clever pogo): the gate is the secret, so the doorway is open.
                    // Still off the minimap until you get in (Room.TickPlayerInside clears Hidden).
                    roomOf[cor.B.Type == RoomType.Secret ? cor.B : cor.A].Hidden = true;
                    corridorRoom.Hidden = true;
                    continue;
                }
                RoomV3 outerGen = cor.B.Type == RoomType.Secret ? cor.A : cor.B;
                RoomV3 secretGen = cor.B.Type == RoomType.Secret ? cor.B : cor.A;
                ExitV3 outerExit = outerGen == cor.A ? cor.ExitA : cor.ExitB;
                ExitV3 secretExit = secretGen == cor.A ? cor.ExitA : cor.ExitB;
                Room outer = roomOf[outerGen], secretRoom = roomOf[secretGen];
                GameObject outerBlocker = outer.GetComponent<RoomTemplate2>().doors[outerExit.Door].blocker;
                GameObject secretBlocker = secretRoom.GetComponent<RoomTemplate2>().doors[secretExit.Door].blocker;
                secretRoom.Hidden = true;
                corridorRoom.Hidden = true;
                var outerTemplate = outer.GetComponent<RoomTemplate2>();
                var outerDoor = outerTemplate.doors[outerExit.Door];
                var secretTemplate = secretRoom.GetComponent<RoomTemplate2>();
                var secretDoor = secretTemplate.doors[secretExit.Door];
                if (outerBlocker) BreakableWall.Attach(outerBlocker, () =>
                {
                    outer.RevealDoor(outerBlocker);
                    outer.AddOpenExit(outerDoor.side, outerTemplate.OpeningOf(outerDoor));
                    if (secretBlocker) secretRoom.RevealDoor(secretBlocker);
                    secretRoom.AddOpenExit(secretDoor.side, secretTemplate.OpeningOf(secretDoor));
                });
            }

            // pacing along the main path
            var path = LayoutV3.Path.Select(g => roomOf[g]).Where(r => r.Type == RoomType.Combat).ToList();
            lastPathFight = config.pathFights > 0 && path.Count > 0 ? path[^1] : null;
            for (int k = 0; k < path.Count; k++)
            {
                float t = path.Count > 1 ? k / (float)(path.Count - 1) : 0f;
                path[k].BudgetScale = Mathf.Lerp(0.75f, 1.25f, t); // (breather every 3rd fight removed Nov 28; idea kept in the design doc)
            }
            return start;
        }

        /// <summary>
        /// Safety net for rooms with overlapping door spots on one side (Nov 29: Canopy Hand 03 had a free door and an old
        /// grid door 1 tile apart, so the closed one's blocker covered 3 of the 4 tiles of the exit hole). A closed door's
        /// blocker is cut back to the part outside every open door's opening (or hidden if nothing is left).
        /// </summary>
        private static void TrimOverlappingBlockers(RoomTemplate2 room, Vector2 origin, List<(GameObject blocker, bool open)> doors)
        {
            var openRects = new List<(Side side, Rect rect)>();
            for (int i = 0; i < room.doors.Count && i < doors.Count; i++)
                if (doors[i].open)
                {
                    Rect o = room.OpeningOf(room.doors[i]);
                    openRects.Add((room.doors[i].side, new Rect(origin + o.position, o.size)));
                }
            if (openRects.Count == 0) return;
            for (int i = 0; i < room.doors.Count && i < doors.Count; i++)
            {
                GameObject b = doors[i].blocker;
                if (doors[i].open || !b || !b.TryGetComponent(out BoxCollider2D col)) continue;
                Side side = room.doors[i].side;
                bool horizontal = side is Side.Up or Side.Down; // the opening runs along x
                Physics2D.SyncTransforms();
                Bounds wb = col.bounds;
                float lo = horizontal ? wb.min.x : wb.min.y, hi = horizontal ? wb.max.x : wb.max.y;
                foreach (var (s2, r) in openRects)
                {
                    if (s2 != side) continue;
                    float olo = horizontal ? r.xMin : r.yMin, ohi = horizontal ? r.xMax : r.yMax;
                    if (ohi <= lo + 0.01f || olo >= hi - 0.01f) continue;      // no overlap
                    // keep the larger piece outside the open door
                    float left = olo - lo, right = hi - ohi;
                    if (left >= right) hi = Mathf.Min(hi, olo); else lo = Mathf.Max(lo, ohi);
                }
                float len = hi - lo;
                if (len < 0.2f) { b.SetActive(false); continue; }
                float full = horizontal ? wb.size.x : wb.size.y;
                if (Mathf.Abs(len - full) < 0.01f) continue;                    // untouched
                Vector3 c = b.transform.position;
                if (horizontal) c.x = (lo + hi) * 0.5f; else c.y = (lo + hi) * 0.5f;
                b.transform.position = c;
                Vector2 size = col.size;
                float scale = horizontal ? Mathf.Abs(b.transform.lossyScale.x) : Mathf.Abs(b.transform.lossyScale.y);
                if (horizontal) size.x = len / Mathf.Max(0.0001f, scale); else size.y = len / Mathf.Max(0.0001f, scale);
                col.size = size;
                col.offset = Vector2.zero;
                if (b.TryGetComponent(out SpriteRenderer sr) && sr.drawMode != SpriteDrawMode.Simple) sr.size = size;
            }
        }

        /// <summary>The floor has a parallax background, so rooms' flat fills and corridor backdrops are hidden.</summary>
        private bool HidesBackdrops => config.background && config.background.hideRoomBackdrops;

        /// <summary>Turns off the room's full-size "Background" fill (direct child of the room root).</summary>
        private static void HideRoomBackdrop(Transform room)
        {
            var bg = room.Find("Background");
            if (bg && bg.TryGetComponent(out SpriteRenderer sr)) sr.enabled = false;
        }

        private CorridorV3 LinkTo(RoomV3 room, ExitV3 exit) =>
            LayoutV3.Corridors.FirstOrDefault(c => (c.A == room && c.ExitA == exit) || (c.B == room && c.ExitB == exit));

        /// <summary>Corridor geometry from the layout (walls, ropes, thorns, pogo orbs) wrapped in a non-combat Room.</summary>
        private Room BuildCorridor(CorridorV3 cor, RoomZone zone, Random rng)
        {
            var go = new GameObject($"Corridor {cor.Kind} ({cor.A.Id}→{cor.B.Id})");
            go.transform.SetParent(floorRoot, false);
            int ground = LayerMask.NameToLayer("Ground"), enemyAttack = LayerMask.NameToLayer("EnemyAttack");

            if (!HidesBackdrops)
                foreach (var r in cor.Interior)  // dark backdrop so the corridor isn't a window into the void
                    Piece(go.transform, "Backdrop", ToRect(r), null, config.corridorBackdrop, 0, false, false, -20);
            foreach (var r in cor.Solids)
                Piece(go.transform, "Wall", ToRect(r), config.corridorWall, config.corridorWallTint, ground, true, false, 0);
            foreach (var r in cor.Ropes)
            {
                var rope = Piece(go.transform, "Rope", new Rect(r.x + 0.3f, r.y, 0.4f, r.h), config.corridorRope,
                                 config.corridorRope ? Color.white : new Color(0.7f, 0.55f, 0.32f), 0, true, true, 1);
                rope.AddComponent<Climbable>();
                // draw the whole 1-tile-wide rope tile (the rope is in its middle), like ropes in rooms; only the
                // climb trigger is 0.4 wide. Squeezed to 0.4 it showed just a sliver of the outline: a dotted line.
                if (config.corridorRope && rope.TryGetComponent(out SpriteRenderer ropeArt))
                    ropeArt.size = new Vector2(1f, r.h);
            }
            foreach (var r in cor.Planks) // jump-through: solid only from above (Down drops you through)
            {
                // the whole tile is drawn (the plank art), the collider is its top half (like baked rooms)
                var plank = Piece(go.transform, "Plank", ToRect(r), config.corridorPlank,
                                  new Color(0.75f, 0.55f, 0.35f), ground, true, false, 1);
                var box = plank.GetComponent<BoxCollider2D>();
                box.size = new Vector2(r.w, 0.5f);
                box.offset = new Vector2(0f, 0.25f);
                if (!config.corridorPlank) // scaled placeholder square: the box is in local (scaled) units
                {
                    box.size = new Vector2(1f, 0.5f);
                    box.offset = new Vector2(0f, 0.25f);
                }
                box.usedByEffector = true;
                var eff = plank.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 160f;
            }
            foreach (var r in cor.Thorns)
                Piece(go.transform, "Thorns", new Rect(r.x, r.y, r.w, 0.5f), config.corridorThorns, new Color(0.9f, 0.25f, 0.3f),
                      enemyAttack, true, true, 1).AddComponent<Hazard>();
            foreach (var r in cor.PogoOrbs)
            {
                var orb = Piece(go.transform, "PogoOrb", new Rect(r.x + 0.1f, r.y + 0.1f, 0.8f, 0.8f), config.corridorOrb,
                                new Color(0.45f, 0.75f, 1f), enemyAttack, true, true, 2);
                orb.AddComponent<Pogoable>();
                orb.AddComponent<PogoOrb>(); // landing on it bounces you too
            }

            var b = cor.Bounds;
            var room = go.AddComponent<Room>();
            room.Init(new RoomSetup
            {
                Type = RoomType.Corridor, Zone = zone, Cells = new CellRect(0, 0, 1, 1),
                Bounds = new Rect(b.x, b.y, b.w, b.h), Doors = new List<(GameObject, bool)>(),
                OpenDoors = new List<DoorInfo>(),
            }, config, new Random(rng.Next()));
            allRooms.Add(room);

            // contents: a few shinies, or a lone weak enemy
            var spots = cor.FloorSpots.OrderBy(sp => sp.x).ToList();
            if (cor.HasShinies && spots.Count >= 3)
                for (int i = -1; i <= 1; i++) // three shinies around the middle, 2 tiles apart
                {
                    var sp = spots[Mathf.Clamp(spots.Count / 2 + i * 2, 0, spots.Count - 1)];
                    ShinyPickup.Spawn(new Vector2(sp.x + 0.5f, sp.y + 0.8f), go.transform, 1);
                }
            if (cor.HasEnemy && spots.Count >= 3)
            {
                var pool = config.IsOutsideZone(zone) && config.outsideEnemyPrefabs.Count > 0 ? config.outsideEnemyPrefabs : config.enemyPrefabs;
                GameObject weak = pool.Where(p => p).OrderBy(p => p.GetComponent<EnemyBase>() is EnemyBase e ? e.ThreatCost : 9).FirstOrDefault();
                if (weak)
                {
                    var sp = spots[spots.Count / 2];
                    var col = weak.GetComponent<BoxCollider2D>();
                    float feet = col ? (col.size.y * 0.5f - col.offset.y) * Mathf.Abs(weak.transform.localScale.y) : 0.5f;
                    Instantiate(weak, new Vector2(sp.x + 0.5f, sp.y + feet + 0.05f), Quaternion.identity, go.transform);
                }
            }
            return room;
        }

        private static Rect ToRect(IRect r) => new(r.x, r.y, r.w, r.h);

        /// <summary>One box of corridor geometry: tiled sprite (or flat color) plus an optional collider.</summary>
        private static GameObject Piece(Transform parent, string name, Rect r, Sprite sprite, Color color, int layer,
                                        bool collider, bool trigger, int order)
        {
            var go = new GameObject(name) { layer = Mathf.Max(0, layer) };
            go.transform.SetParent(parent, false);
            go.transform.position = r.center;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.color = color;
            if (sprite)
            {
                sr.sprite = sprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = r.size;
            }
            else
            {
                sr.sprite = ProceduralSprites.Square;
                go.transform.localScale = new Vector3(r.width, r.height, 1f);
            }
            if (collider)
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = trigger;
                if (sprite) box.size = r.size; // (scaled squares already match)
            }
            return go;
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

        private static Vector2 RewardPoint(Room room) =>
            AwayFromDoors(room, room.RewardSpawn ? (Vector2)room.RewardSpawn.position : room.Bounds.center);

        /// <summary>
        /// Rewards (totems, the shopkeep, the bath) never sit over an open door (decided Nov 30): not over a floor hole you'd
        /// drop through, under a ceiling door you'd drop in from, or in front of a side door. If the room's reward spot is,
        /// slide it sideways along the same floor to the nearest clear spot (up to 10 tiles).
        /// </summary>
        private static Vector2 AwayFromDoors(Room room, Vector2 p)
        {
            if (room.OpenExits.Count == 0 || !OverDoor(room, p)) return p;
            int ground = LayerMask.GetMask("Ground");
            RaycastHit2D under = Physics2D.Raycast(p + Vector2.up * 0.3f, Vector2.down, 4f, ground);
            float floorY = under ? under.point.y : p.y - 1f;
            for (int step = 1; step <= 20; step++)
            {
                float dx = (step + 1) / 2 * (step % 2 == 1 ? 1f : -1f); // +1, −1, +2, −2 … ±10 tiles
                var q = new Vector2(p.x + dx, p.y);
                if (!room.Bounds.Contains(q) || OverDoor(room, q) || Physics2D.OverlapPoint(q + Vector2.up * 0.3f, ground)) continue;
                RaycastHit2D hit = Physics2D.Raycast(q + Vector2.up * 0.3f, Vector2.down, 4f, ground);
                if (!hit || Mathf.Abs(hit.point.y - floorY) > 0.6f || hit.normal.y < 0.7f) continue; // same floor, no gap
                return q;
            }
            return p;
        }

        private static bool OverDoor(Room room, Vector2 p)
        {
            foreach (var (side, local) in room.OpenExits)
            {
                var r = new Rect(room.Bounds.position + local.position, local.size);
                bool vertical = side == Side.Up || side == Side.Down;
                if (vertical && p.x > r.xMin - 1.4f && p.x < r.xMax + 1.4f) return true;      // over a floor hole / under a ceiling door
                if (!vertical && p.y > r.yMin - 1.5f && p.y < r.yMax + 1f &&
                    p.x > r.xMin - 2.5f && p.x < r.xMax + 2.5f) return true;                  // in a side doorway
            }
            return false;
        }

        /// <summary>Shop: 3 items from the loot table (rarity odds for this floor), priced by rarity.</summary>
        private void SpawnShop(Room room, PlayerStats owner, int floorIndex, IReadOnlyList<Upgrade> pool,
                               GameObject pickupPrefab, Random rng)
        {
            if (pool == null || pool.Count == 0) return;
            // the firefly shopkeep sells them as cards (Nov 29; was three priced pickups on the floor)
            var choices = LootTable.RollOffer(pool, owner, floorIndex, 3, rng, wildcard: false);
            if (choices.Count > 0) Shopkeep.Spawn(RewardPoint(room), room.transform, choices, u => LootTable.Price(u.rarity));
        }

        private void Update()
        {
            if (player == null || config == null || allRooms.Count == 0) return;
            Vector2 p = player.position;
            Room room = null;
            if (LayoutV3 != null)
            {
                // free placement: find the room/corridor whose bounds hold the player
                if (CurrentRoom && CurrentRoom.Contains(p)) room = CurrentRoom;
                else foreach (var r in allRooms) if (r.Contains(p)) { room = r; break; }
                if (room == null) return;
            }
            else if (!cellToRoom.TryGetValue(WorldToCell(p), out room)) return;

            if (room != CurrentRoom)
            {
                CurrentRoom = room;
                RoomChanged?.Invoke(room, justBuilt);
                justBuilt = false;
            }
            bool wasVisited = room.Visited;
            room.TickPlayerInside(p);
            if (!wasVisited && room.Visited) OnRoomDiscovered(room);
        }

        // ================================================================== exit portal

        private bool portalOpened;

        /// <summary>
        /// Every room found (the exit too; secrets and corridors don't count) → the room just discovered opens a portal
        /// to the exit room, unless it is the exit room (decided Nov 30). A fight room opens it once cleared.
        /// </summary>
        private void OnRoomDiscovered(Room room)
        {
            if (portalOpened || config.isBossFloor) return;
            Room exit = null;
            foreach (var r in allRooms)
            {
                if (r.Type == RoomType.Corridor || r.Type == RoomType.Secret) continue;
                if (!r.Visited) return;
                if (r.Type == RoomType.Exit) exit = r;
            }
            portalOpened = true;
            if (exit == null || room == exit || room.Type == RoomType.Corridor) return;
            if (room.State == Room.RoomState.Locked)
            {
                void OpenWhenCleared(Room cleared) { room.Cleared -= OpenWhenCleared; OpenPortal(room, exit); }
                room.Cleared += OpenWhenCleared;
            }
            else OpenPortal(room, exit);
        }

        private void OpenPortal(Room from, Room exit)
        {
            if (PortalFeet(from, out Vector2 a) && PortalFeet(exit, out Vector2 b)) FloorPortal.OpenPair(from, a, exit, b);
        }

        /// <summary>A spot on the floor for a portal: under the room's player spawn, else its reward spot, else its center.</summary>
        private static bool PortalFeet(Room room, out Vector2 feet)
        {
            int ground = LayerMask.GetMask("Ground");
            foreach (Transform t in new[] { room.PlayerSpawn, room.RewardSpawn })
            {
                if (t == null) continue;
                Vector2 from = (Vector2)t.position + Vector2.up * 0.5f;
                if (Physics2D.OverlapPoint(from, ground)) continue;
                RaycastHit2D hit = Physics2D.Raycast(from, Vector2.down, 8f, ground);
                if (hit && hit.normal.y > 0.7f && room.Bounds.Contains(hit.point)) { feet = hit.point; return true; }
            }
            Vector2 c = room.Bounds.center;
            RaycastHit2D h = Physics2D.Raycast(c, Vector2.down, room.Bounds.height, ground);
            feet = h ? h.point : c;
            return true;
        }
    }
}
