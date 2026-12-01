using System;
using System.Collections.Generic;
using System.Linq;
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
        /// <summary>V3: the open exits as room-local rects (works for free doors too). Overrides OpenDoors for spawning.</summary>
        public List<(Side side, Rect rect)> OpenExits;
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
        /// <summary>A reward totem rises here when the fight is won (the floor's reward combat room, challenge rooms):
        /// the doors wait for it.</summary>
        public bool GivesRewardOnClear { get; set; }
        /// <summary>Pacing: multiplies this room's threat budget (breathers &lt; 1, the run-up to the exit &gt; 1).</summary>
        public float BudgetScale { get; set; } = 1f;
        /// <summary>One enemy here is always an elite (challenge rooms).</summary>
        public bool ForceElite { get; set; }
        /// <summary>Testing: always use this encounter set (even if the floor hasn't unlocked its enemies). Empty = pick.</summary>
        public string ForceSet { get; set; }
        /// <summary>Testing: every encounter set counts, whatever the floor has unlocked (Play This Room).</summary>
        public bool AllSetsUsable { get; set; }
        /// <summary>The encounter set this fight uses (null: no markers or no usable set, so the random fill ran).</summary>
        public string CurrentSet { get; private set; }
        /// <summary>Seconds since this room's fight started (0 if it never had one). For the run log.</summary>
        public float FightTime => fightStartedAt > 0f ? Time.time - fightStartedAt : 0f;
        /// <summary>Secret rooms stay off the minimap until found.</summary>
        public bool Hidden { get; set; }

        /// <summary>v1 only (null for v2 rooms).</summary>
        public RoomNode Node { get; private set; }
        /// <summary>V2: open doors (room-local cells). Empty for v1 rooms.</summary>
        public IReadOnlyList<DoorInfo> OpenDoors { get; private set; } = Array.Empty<DoorInfo>();
        /// <summary>V2 exit room's floor hole (null otherwise).</summary>
        public DoorInfo ExitDoor { get; private set; }

        public event Action<Room> Cleared;
        /// <summary>Any room's fight was won (active items recharge on it; Rummage looks for finds).</summary>
        public static event Action<Room> AnyCleared;

        private FloorConfig config;
        private Random rng;
        private NavArea navArea;
        private List<(GameObject blocker, bool connected)> doors = new();
        private Transform[] enemySpawns = Array.Empty<Transform>();
        private List<(Side side, Rect rect)> openExits;

        /// <summary>V3: the room's open exits (room-local rects), for the minimap. Empty on V1/V2 rooms.</summary>
        public IReadOnlyList<(Side side, Rect rect)> OpenExits => openExits ?? (IReadOnlyList<(Side, Rect)>)Array.Empty<(Side, Rect)>();

        /// <summary>A hidden exit became usable (secret wall broken).</summary>
        public void AddOpenExit(Side side, Rect rect)
        {
            openExits ??= new List<(Side, Rect)>();
            openExits.Add((side, rect));
        }
        private readonly List<Health> alive = new();
        /// <summary>Waves spawned so far this fight (wave 2+ spawns already alerted).</summary>
        private int waveNumber;
        private float fightStartedAt, nextWakeAt;
        /// <summary>
        /// Enemies have to see you first (decided Nov 30), but after this long in a locked fight the ones still unaware
        /// wake up one by one (nearest first), so waiting by the door to pull them apart doesn't work.
        /// </summary>
        private const float WakeAfter = 8f, WakeEvery = 1.5f;
        private List<GameObject> pendingWave = new();
        private Queue<List<EnemySpawnMarker>> setWaves;   // the encounter set's waves still to come
        private List<GameObject> setPool;                 // what "any" markers pick from
        private EnemySpawnMarker eliteMarker;             // the set's rolled elite (if any)
        private Vector2 lastPlayerPos;

        /// <summary>Seconds an enemy takes to appear (with a warning effect) before it can act. Dec 2026: 1.2 (was 0.6),
        /// so you have time to read where enemies will be and move.</summary>
        public const float SpawnTelegraph = 1.2f;
        private const float InnerMargin = 2f; // must be this far inside before the room locks (sides, top)
        /// <summary>Bottom margin: just above the floor row. Dec 2026 fix: with 2 here, standing on the floor (body center
        /// 1.75 up) never counted, so the doors only shut once you jumped or climbed.</summary>
        private const float FloorMargin = 1.25f;
        /// <summary>Elites are sidelined (Direction, Dec 2026): only challenge rooms (<see cref="ForceElite"/>) get one.</summary>
        public const bool RandomElites = false;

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
            openExits = setup.OpenExits;
            config = floorConfig;
            rng = random;
            ApplyVariants();
            PogoOrb.AttachAll(transform); // rooms baked before Nov 28: their orbs bounce you when you land on them too
            // Enemies path within the room (platform graph built lazily from the room's colliders).
            navArea = GetComponent<NavArea>();
            if (navArea == null) navArea = gameObject.AddComponent<NavArea>(); // (no ?? : Unity fake-null)
            navArea.Bounds = Bounds;
            ApplyBlockers(sealAll: false);

            bool isFight = Type == RoomType.Combat || Type == RoomType.Boss || Type == RoomType.Shaft || Type == RoomType.Challenge;
            if (!isFight) State = RoomState.Cleared;
        }

        public bool Contains(Vector2 p) => Bounds.Contains(p);

        private bool FullyInside(Vector2 p)
        {
            Rect r = Bounds;
            if (Type == RoomType.Boss) return r.Contains(p); // you start in the arena (the floor is just it)
            return p.x > r.xMin + InnerMargin && p.x < r.xMax - InnerMargin &&
                   p.y > r.yMin + FloorMargin && p.y < r.yMax - InnerMargin;
        }

        /// <summary>Called every frame by FloorGenerator while the player is in this room.</summary>
        public void TickPlayerInside(Vector2 playerPos)
        {
            Visited = true;
            Hidden = false;
            lastPlayerPos = playerPos;
            if (State == RoomState.Unvisited && FullyInside(playerPos)) BeginFight(playerPos);
            else if (State == RoomState.Locked && Time.time - fightStartedAt > WakeAfter && Time.time >= nextWakeAt)
            {
                nextWakeAt = Time.time + WakeEvery;
                WakeNearest(playerPos);
            }
        }

        /// <summary>Alert the nearest enemy that still hasn't noticed you (the fight's wake-up timer).</summary>
        private void WakeNearest(Vector2 playerPos)
        {
            EnemyBase best = null;
            float bestD = float.MaxValue;
            foreach (var h in alive)
            {
                if (!h || !h.isActiveAndEnabled || !h.TryGetComponent(out EnemyBase e) || e.IsAlerted) continue;
                float d = Vector2.Distance(h.transform.position, playerPos);
                if (d < bestD) { bestD = d; best = e; }
            }
            if (best) best.AlertNow();
        }

        private void BeginFight(Vector2 playerPos)
        {
            waveNumber = 0;
            fightStartedAt = Time.time;
            nextWakeAt = 0f;
            if (Type == RoomType.Boss && config.bossPrefab != null)
            {
                Vector3 pos = RewardSpawn ? RewardSpawn.position : (Vector3)Bounds.center;
                Track(Instantiate(config.bossPrefab, pos, Quaternion.identity, transform));
            }
            else SpawnEnemies(playerPos);

            if (alive.Count == 0)
            {
                Clear();
                return;
            }
            State = RoomState.Locked;
            RunLog.FightStarted(this, alive.Count);
            ApplyBlockers(sealAll: true);
            Sfx.Play("door_lock", 1f, 0.03f);
        }

        // ================================================================== encounters

        /// <summary>
        /// <b>Encounter sets first</b> (decided Nov 29, Gungeon-style): the room's <see cref="EnemySpawnMarker"/>s are
        /// grouped into sets (A, B, C…); the fight picks one set whose enemies this floor has unlocked and spawns exactly
        /// that, wave by wave (the next wave once the current one is all dead). Nothing random on top.
        /// <para><b>Fallback</b> (no markers, or no set fits this floor): the old THREAT BUDGET fill: each enemy costs
        /// 1–3, the budget grows with room size and pacing (<see cref="BudgetScale"/>), the group mixes roles, and big
        /// rooms (2×2+) hold back ~40% as a second wave. Every enemy appears with a short warning
        /// (<see cref="SpawnTelegraph"/>). Rarely, one is an elite.</para>
        /// </summary>
        private void SpawnEnemies(Vector2 playerPos)
        {
            List<GameObject> enemies = config.IsOutsideZone(Zone) && config.outsideEnemyPrefabs.Count > 0
                ? config.outsideEnemyPrefabs
                : config.enemyPrefabs;
            // Enemies unlock floor by floor: the floor's lists are what this floor allows (empty = no limit, e.g. tests).
            var unlocked = new HashSet<GameObject>(config.enemyPrefabs.Concat(config.outsideEnemyPrefabs).Where(e => e));
            bool Allowed(GameObject e) => e && (unlocked.Count == 0 || unlocked.Contains(e));
            // a room can choose its own enemy types (the amount still comes from the floor's scaling); only the ones this
            // floor has unlocked count, and if none are, the room uses the floor's pool
            var template = GetComponent<RoomTemplate2>();
            if (template)
            {
                var own = template.enemyTypes.Where(Allowed).ToList();
                if (own.Count > 0) enemies = own;
            }
            if (enemies.Count == 0) return;

            // encounter sets: a hand-made fight for this room
            CurrentSet = null;
            if (TryPickSet(Allowed))
            {
                setPool = enemies;
                SpawnNextSetWave(announce: false);
                return;
            }

            int min = Mathf.Max(0, config.enemiesPerRoom.x);
            int max = Mathf.Max(min, config.enemiesPerRoom.y);
            int extra = Mathf.Max(0, Cells.w * Cells.h - 1);            // bigger rooms: +1 enemy's worth per extra cell
            int wanted = rng.Next(min, max + 1) + extra;
            int budget = Mathf.Max(1, Mathf.RoundToInt(wanted * 2 * BudgetScale)); // ~2 per enemy on average

            // (markers belong to encounter sets now: they never mix into the random fill)
            List<GameObject> group = Compose(enemies, budget);
            if (group.Count == 0) return;

            // Waves: big rooms keep the last ~40% back.
            waveNumber = 1;
            var wave1 = group;
            pendingWave = new List<GameObject>();
            if (Cells.w * Cells.h >= 4 && group.Count >= 4)
            {
                int first = Mathf.CeilToInt(group.Count * 0.6f);
                wave1 = group.GetRange(0, first);
                pendingWave = group.GetRange(first, group.Count - first);
            }

            int floorIndex = RunManager.Instance ? RunManager.Instance.FloorIndex : 0;
            bool elite = ForceElite || (rng.NextDouble() < 0.05 + 0.02 * floorIndex && RandomElites); // roll kept: same seeds
            int eliteIndex = -1;
            if (elite)
            {
                eliteIndex = wave1.FindIndex(p => p.GetComponent<EnemyBase>() is EnemyBase b && b.Role != EnemyRole.Filler);
                if (eliteIndex < 0) eliteIndex = 0;
            }

            if (PlaceGroup(wave1, playerPos, eliteIndex)) return;

            // Fallback (no nav data): the template's fixed spawn points.
            if (enemySpawns.Length == 0) return;
            var shuffled = new List<Transform>(enemySpawns);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
            for (int i = 0; i < Mathf.Min(wave1.Count, shuffled.Count); i++)
                if (shuffled[i]) Track(Instantiate(wave1[i], shuffled[i].position, Quaternion.identity, transform));
            pendingWave.Clear();
        }

        /// <summary>Choose this fight's encounter set (and its elite). False if the room has no set this floor can use.</summary>
        private bool TryPickSet(Func<GameObject, bool> allowed)
        {
            var markers = GetComponentsInChildren<EnemySpawnMarker>();
            if (markers.Length == 0) return false;
            var sets = markers.GroupBy(m => m.SetName).OrderBy(g => g.Key).ToList();
            // a set only counts if the floor has unlocked every enemy in it (a set is one designed fight: no half sets)
            var usable = sets.Where(g => AllSetsUsable || g.All(m => m.enemy == null || allowed(m.enemy))).ToList();
            if (!string.IsNullOrWhiteSpace(ForceSet))
            {
                var forced = sets.FirstOrDefault(g => g.Key == ForceSet.Trim().ToUpperInvariant());
                if (forced != null) usable = new List<IGrouping<string, EnemySpawnMarker>> { forced };
            }
            if (usable.Count == 0) return false;
            var set = usable[rng.Next(usable.Count)];
            CurrentSet = set.Key;
            var waves = set.GroupBy(m => Mathf.Max(1, m.wave)).OrderBy(g => g.Key).Select(g => g.ToList()).ToList();
            setWaves = new Queue<List<EnemySpawnMarker>>(waves);

            // elites: same odds as before, rolled once per fight; a non-filler in the first wave gets it
            int floorIndex = RunManager.Instance ? RunManager.Instance.FloorIndex : 0;
            eliteMarker = null;
            if (ForceElite || (rng.NextDouble() < 0.05 + 0.02 * floorIndex && RandomElites)) // roll kept: same seeds
            {
                eliteMarker = waves[0].FirstOrDefault(m => m.enemy && m.enemy.GetComponent<EnemyBase>() is EnemyBase b &&
                                                           b.Role != EnemyRole.Filler);
                if (eliteMarker == null) eliteMarker = waves[0][0];
            }
            return true;
        }

        /// <summary>Spawn the set's next wave that has anyone in it (markers roll their chance). False when none is left.</summary>
        private bool SpawnNextSetWave(bool announce)
        {
            while (setWaves != null && setWaves.Count > 0)
            {
                int spawned = 0;
                waveNumber++;
                foreach (var m in setWaves.Dequeue())
                {
                    if (m == null || rng.NextDouble() >= m.chance) continue;
                    GameObject prefab = m.enemy ? m.enemy : PickFor(setPool, 99); // "any": a type this room can use
                    if (prefab == null) continue;
                    Vector2 at = m.transform.position;
                    var brain = prefab.GetComponent<EnemyBase>();
                    if (!(brain && brain.PreferredSpawn == SpawnSpot.Air)) at.y += FeetToPivot(prefab) + 0.05f;
                    SpawnOne(prefab, at, m.elite || m == eliteMarker, waitForSpace: true);
                    spawned++;
                }
                if (spawned == 0) continue;
                if (announce)
                {
                    Sfx.Play("wave_horn", 1f, 0f);
                    DebugHUD.Message("Another wave!", 1.2f);
                }
                return true;
            }
            return false;
        }

        /// <summary>Pick enemies until the budget runs out, favoring roles and types the group doesn't have yet.</summary>
        private List<GameObject> Compose(List<GameObject> pool, int budget)
        {
            var group = new List<GameObject>();
            var counts = new Dictionary<GameObject, int>();
            var roles = new HashSet<EnemyRole>();
            for (int guard = 0; guard < 24 && budget > 0; guard++)
            {
                var affordable = pool.Where(p => p && Cost(p) <= budget && UnderCap(p)).ToList();
                if (affordable.Count == 0) break;
                float Weight(GameObject p)
                {
                    counts.TryGetValue(p, out int n);
                    var b = p.GetComponent<EnemyBase>();
                    float w = 1f / (1f + 1.5f * n);                       // diminishing repeats
                    if (b && !roles.Contains(b.Role)) w *= 2f;              // a new role is welcome
                    return w;
                }
                bool UnderCap(GameObject p) => !(p.GetComponent<EnemyBase>() is EnemyBase eb0) ||
                                               !counts.TryGetValue(p, out int k) || k < eb0.MaxPerRoom;
                float total = affordable.Sum(Weight);
                double roll = rng.NextDouble() * total;
                GameObject pick = affordable[affordable.Count - 1];
                foreach (var p in affordable) { roll -= Weight(p); if (roll <= 0) { pick = p; break; } }

                group.Add(pick);
                counts.TryGetValue(pick, out int c);
                counts[pick] = c + 1;
                if (pick.GetComponent<EnemyBase>() is EnemyBase eb) roles.Add(eb.Role);
                budget -= Cost(pick);
            }
            return group;
        }

        private static int Cost(GameObject prefab) => prefab.GetComponent<EnemyBase>() is EnemyBase b ? Mathf.Max(1, b.ThreatCost) : 2;

        /// <summary>
        /// Places enemies on the room's real surfaces via <see cref="SpawnPlanner"/> (by type preference, spread over the
        /// whole room, away from the player, doors and drop lanes), each appearing after a short warning.
        /// False if the room has no nav data.
        /// </summary>
        /// <summary>A hanging enemy (Wasp Nest) only spawns where a ceiling is at most this far above its flyer spot.</summary>
        private const float MaxHangReach = 3f;

        private bool PlaceGroup(List<GameObject> group, Vector2 playerPos, int eliteIndex, List<Vector2> reserved = null)
        {
            NavGraph graph = navArea ? navArea.Graph : null;
            if (graph == null || graph.Surfaces.Count == 0) return false;

            var surfaces = new List<SpawnPlanner.Surface>();
            foreach (var s in graph.Surfaces) surfaces.Add(new SpawnPlanner.Surface { xMin = s.xMin, xMax = s.xMax, y = s.y });

            var doorCenters = new List<Vector2>();
            var lanes = new List<Rect>();
            var size = new Vector2Int(Cells.w, Cells.h);
            var exits = openExits ?? OpenDoors.Select(d => (d.Side, DoorGeometry.Opening(d, size))).ToList();
            foreach (var (side, rect) in exits)
            {
                Rect o = rect;
                o.position += Bounds.min;
                if (side == Side.Left || side == Side.Right) doorCenters.Add(o.center);
                else if (side == Side.Up) lanes.Add(new Rect(o.xMin - 1f, Bounds.yMin, o.width + 2f, Bounds.height));
            }

            int ground = LayerMask.GetMask("Ground");
            bool Blocked(Vector2 p, bool air)
            {
                if (air) return Physics2D.OverlapCircle(p, 0.8f, ground) != null;
                // don't start on thorns, sap or a bounce pad
                foreach (var c in Physics2D.OverlapBoxAll(p + new Vector2(0f, 0.3f), new Vector2(1.6f, 0.8f), 0f))
                    if (c.GetComponent<Hazard>() || c.GetComponent<BouncePad>() || c.GetComponent<SapSurface>()) return true;
                // nor on top of a rope (Nov 29: a Spore Puff sat right where a rope comes up through a plank)
                foreach (var c in Physics2D.OverlapBoxAll(p + new Vector2(0f, 0.5f), new Vector2(2.6f, 1.4f), 0f))
                    if (c.GetComponent<Climbable>()) return true;
                return false;
            }

            var planner = new SpawnPlanner(surfaces, Bounds, playerPos, doorCenters, lanes, Blocked, rng);
            if (planner.SpotCount == 0) return false;
            foreach (var h in alive) if (h) planner.Reserve(h.transform.position); // second waves avoid the survivors
            if (reserved != null) foreach (var p in reserved) planner.Reserve(p);

            int placed = 0;
            for (int i = 0; i < group.Count; i++)
            {
                GameObject prefab = group[i];
                var brain = prefab.GetComponent<EnemyBase>();
                Vector2 bodySize = prefab.GetComponent<BoxCollider2D>() is BoxCollider2D bc ? bc.size : Vector2.one;
                bool hangs = brain && brain.HangsFromCeiling;
                // hangers need a ceiling close above the spot (flyer spots are 4 above a surface), so the nest ends up
                // within slashing reach of that surface, not up at the top of a tall room
                bool Headroom(SpawnPlanner.Spot s) => hangs ? s.InAir && Physics2D.Raycast(s.Position, Vector2.up, MaxHangReach, ground) :
                    s.InAir || bodySize.y < 1.6f ||
                    !Physics2D.OverlapBox(s.Position + Vector2.up * (bodySize.y * 0.5f + 0.15f),
                                          new Vector2(bodySize.x * 0.9f, bodySize.y), 0f, ground);
                SpawnPlanner.Spot? spot = planner.Take(brain ? brain.PreferredSpawn : SpawnSpot.Anywhere,
                                                       brain ? brain.MinSpawnWidth : 2.5f, Headroom);
                if (spot == null) continue; // this one doesn't fit the room (e.g. no low ceiling for a nest); try the rest
                Vector2 pos = spot.Value.Position;
                if (!spot.Value.InAir) pos.y += FeetToPivot(prefab) + 0.05f; // stand the collider's bottom on the surface
                SpawnOne(prefab, pos, i == eliteIndex);
                placed++;
            }
            return placed > 0;
        }

        /// <summary>Create an enemy (hidden), track it, and reveal it after the spawn warning.</summary>
        /// <param name="waitForSpace">Hand-placed spots: wait until the player isn't standing on it before appearing.</param>
        private void SpawnOne(GameObject prefab, Vector2 pos, bool elite, bool waitForSpace = false)
        {
            GameObject enemy = Instantiate(prefab, pos, Quaternion.identity, transform);
            enemy.SetActive(false);                                           // appears after the warning
            Track(enemy);
            StartCoroutine(SpawnIn(enemy, pos, elite, waitForSpace, alerted: waveNumber > 1));
        }

        /// <summary>Hand-placed spawns wait while the player is this close (so nothing appears on top of you).</summary>
        private const float SpawnClearance = 1.75f;

        /// <summary>A random enemy from the pool that fits the budget (cheapest if none fit).</summary>
        private GameObject PickFor(List<GameObject> pool, int budget)
        {
            var fits = pool.Where(p => p && Cost(p) <= Mathf.Max(1, budget)).ToList();
            if (fits.Count == 0) return pool.Where(p => p).OrderBy(Cost).FirstOrDefault();
            return fits[rng.Next(fits.Count)];
        }

        /// <summary>Warning effect where an enemy is about to appear, then the enemy itself.</summary>
        private System.Collections.IEnumerator SpawnIn(GameObject enemy, Vector2 pos, bool elite, bool waitForSpace, bool alerted = false)
        {
            while (waitForSpace && Vector2.Distance(lastPlayerPos, pos + Vector2.up * 0.5f) < SpawnClearance)
                yield return null;
            bool trunk = config != null && config.useTrunkZones && !config.IsOutsideZone(Zone);
            Color dust = trunk ? new Color(0.75f, 0.55f, 0.3f, 0.8f) : new Color(0.45f, 0.85f, 0.35f, 0.8f); // bark / leaves
            if (elite) dust = new Color(1f, 0.8f, 0.3f, 0.9f);
            Vector2 center = pos + Vector2.up * 0.4f;
            float end = Time.time + SpawnTelegraph;
            if (EnemyBase.IsOnScreen(center)) Sfx.Play("spawn", 0.5f);
            // plan this body's jumps during the warning (so the fight doesn't hitch when it first looks for routes)
            var nav = GetComponent<NavArea>();
            var box = enemy ? enemy.GetComponent<BoxCollider2D>() : null;
            var body = enemy ? enemy.GetComponent<Rigidbody2D>() : null;
            bool warm = !(nav && box && body && body.gravityScale > 0f);
            Vector2 half = box ? (box.size * 0.5f + Vector2.one * box.edgeRadius) * (Vector2)enemy.transform.lossyScale : Vector2.zero;
            half = new Vector2(Mathf.Abs(half.x), Mathf.Abs(half.y));
            while (Time.time < end)
            {
                if (!warm) warm = nav.Graph.WarmUp(half.x, half.y, -Physics2D.gravity.y * body.gravityScale, Time.fixedDeltaTime, 12);
                FxSprite.Spawn(ProceduralSprites.Ring, center, Vector2.one * 2.2f, Vector2.one * 0.3f, dust, 0.25f);
                Vector2 p = center + new Vector2((float)rng.NextDouble() * 1.6f - 0.8f, (float)rng.NextDouble() * 1.2f - 0.3f);
                FxSprite.Spawn(ProceduralSprites.SoftCircle, p, Vector2.one * 0.35f, Vector2.one * 0.1f, dust, 0.3f);
                yield return new WaitForSeconds(0.12f);
            }
            if (enemy == null) yield break;
            enemy.SetActive(true);
            FxSprite.Spawn(ProceduralSprites.SoftCircle, center, Vector2.one * 0.6f, Vector2.one * 2.2f,
                           new Color(dust.r, dust.g, dust.b, 0.5f), 0.2f);
            if (enemy.GetComponent<EnemyBase>() is EnemyBase b)
            {
                if (elite) b.MakeElite();
                if (alerted) b.AlertNow(); // later waves arrive knowing the fight is on
            }
        }

        /// <summary>Distance from a prefab's pivot down to the bottom of its body collider (world units).</summary>
        private static float FeetToPivot(GameObject prefab)
        {
            var col = prefab.GetComponent<BoxCollider2D>();
            float scaleY = Mathf.Abs(prefab.transform.localScale.y);
            return col ? (col.size.y * 0.5f - col.offset.y) * scaleY : 0.5f;
        }

        // ================================================================== variants, traversal, secrets

        /// <summary>
        /// Variant layers (for hand-made rooms, also used by the placeholder builder). Children named
        /// <c>Variant_&lt;Group&gt;_&lt;Option&gt;</c>: exactly one option per group stays on. Children named
        /// <c>Optional_&lt;Name&gt;</c> are on half the time; <c>Optional70_&lt;Name&gt;</c> sets the percent.
        /// Keep variant pieces non-essential: doors must stay reachable with any combination.
        /// </summary>
        private void ApplyVariants()
        {
            var groups = new Dictionary<string, List<GameObject>>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.StartsWith("Variant_"))
                {
                    string[] parts = n.Split('_');
                    if (parts.Length < 3) continue;
                    if (!groups.TryGetValue(parts[1], out var list)) groups[parts[1]] = list = new List<GameObject>();
                    list.Add(t.gameObject);
                }
                else if (n.StartsWith("Optional"))
                {
                    int underscore = n.IndexOf('_');
                    if (underscore < 0) continue;
                    string digits = n.Substring(8, underscore - 8);
                    float chance = int.TryParse(digits, out int pct) ? Mathf.Clamp01(pct / 100f) : 0.5f;
                    t.gameObject.SetActive(rng.NextDouble() < chance);
                }
            }
            foreach (var list in groups.Values)
            {
                int keep = rng.Next(list.Count);
                for (int i = 0; i < list.Count; i++) list[i].SetActive(i == keep);
            }
        }

        /// <summary>Traversal rooms: shinies on the highest surfaces (the reward for climbing).</summary>
        public void SpawnTraversalShinies()
        {
            NavGraph graph = navArea ? navArea.Graph : null;
            if (graph == null) return;
            var spots = graph.Surfaces.Where(s => s.Width >= 1.5f && s.y < Bounds.yMax - 2.5f)
                                      .OrderByDescending(s => s.y).ToList();
            var placed = new List<Vector2>();
            foreach (var s in spots)
            {
                if (placed.Count >= 6) break;
                var p = new Vector2((s.xMin + s.xMax) * 0.5f, s.y + 0.8f);
                if (placed.Any(q => Vector2.Distance(p, q) < 3f)) continue;
                ShinyPickup.Spawn(p, transform, placed.Count == 0 ? 4 : 2); // the highest one is worth more
                placed.Add(p);
            }
        }

        /// <summary>Open a door that was hidden (secret wall broken).</summary>
        public void RevealDoor(GameObject blocker)
        {
            for (int i = 0; i < doors.Count; i++)
                if (doors[i].blocker == blocker) doors[i] = (blocker, true);
            ApplyBlockers(sealAll: State == RoomState.Locked);
        }

        /// <summary>Adds an enemy made mid-fight (a nest's wasps) to the fight: the room clears only once it's dead too.</summary>
        public void AddToFight(GameObject enemy)
        {
            if (State == RoomState.Locked) Track(enemy);
        }

        /// <summary>
        /// An enemy that turns into others (a Bat Roost bursting into bats) leaves the fight without dying. Add its
        /// replacements first (<see cref="AddToFight"/>), so the room doesn't count as cleared in between.
        /// </summary>
        public void LeaveFight(GameObject enemy)
        {
            if (enemy && enemy.TryGetComponent(out Health h)) alive.Remove(h);
            NextWaveOrClear();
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
            NextWaveOrClear();
        }

        /// <summary>After an enemy is gone: the next wave if the current one is all dead, or clear the room.</summary>
        private void NextWaveOrClear()
        {
            // Encounter sets: the next wave once the current one is all dead (Dec 2026; was "down to one", Nov 29).
            if (setWaves != null && setWaves.Count > 0 && alive.Count == 0 && State == RoomState.Locked &&
                SpawnNextSetWave(announce: true))
                return;
            // Fallback fill: the second wave once the first is all dead.
            if (pendingWave.Count > 0 && alive.Count == 0 && State == RoomState.Locked)
            {
                var wave = pendingWave;
                pendingWave = new List<GameObject>();
                waveNumber++;
                Sfx.Play("wave_horn", 1f, 0f);
                DebugHUD.Message("Another wave!", 1.2f);
                if (PlaceGroup(wave, lastPlayerPos, -1)) return;
            }
            if (alive.Count == 0 && State == RoomState.Locked) Clear();
        }

        private void Clear()
        {
            bool wasLocked = State == RoomState.Locked;
            State = RoomState.Cleared;
            Cleared?.Invoke(this);      // rewards appear first (a totem rises)...
            AnyCleared?.Invoke(this);
            if (wasLocked && isActiveAndEnabled) StartCoroutine(OpenDoorsSoon());
            else ApplyBlockers(sealAll: false); // never sealed (an empty room)
        }

        /// <summary>How long the sealed doors rumble before they open after a fight.</summary>
        private const float DoorRumbleTime = 1f;
        /// <summary>A reward totem takes this long to rise (ItemTotem); the doors wait for it first.</summary>
        private const float RewardRiseTime = 0.5f;

        /// <summary>
        /// After a fight (decided Nov 30): the doors (and lock spikes) shake and puff dust for a second, then open, so
        /// you don't drop through a floor door the moment the last enemy dies. With a reward, the totem rises first and
        /// the doors open a second after it's up. Only the art shakes; the colliders stay put.
        /// </summary>
        private System.Collections.IEnumerator OpenDoorsSoon()
        {
            if (GivesRewardOnClear) yield return new WaitForSeconds(RewardRiseTime);

            var shakers = new List<(Transform t, Vector3 home)>();
            var hidden = new List<SpriteRenderer>();
            var dustAt = new List<Bounds>();
            foreach (var (blocker, connected) in doors)
            {
                if (!blocker || !connected || !blocker.activeInHierarchy) continue; // only doors that will open
                if (blocker.TryGetComponent(out Collider2D bc)) dustAt.Add(bc.bounds);
                if (blocker.TryGetComponent(out SpriteRenderer sr) && sr.enabled)
                {
                    // shake a copy of the art, not the collider (you may be standing on a floor door)
                    var copy = new GameObject("DoorRumble").AddComponent<SpriteRenderer>();
                    copy.transform.SetParent(blocker.transform.parent, false);
                    copy.transform.localPosition = blocker.transform.localPosition;
                    copy.transform.localRotation = blocker.transform.localRotation;
                    copy.transform.localScale = blocker.transform.localScale;
                    copy.sprite = sr.sprite; copy.drawMode = sr.drawMode; copy.tileMode = sr.tileMode; copy.size = sr.size;
                    copy.sharedMaterial = sr.sharedMaterial; copy.color = sr.color;
                    copy.sortingLayerID = sr.sortingLayerID; copy.sortingOrder = sr.sortingOrder;
                    sr.enabled = false;
                    hidden.Add(sr);
                    shakers.Add((copy.transform, copy.transform.localPosition));
                }
            }
            foreach (var l in GetComponentsInChildren<LockedOnly>()) if (!l.AlwaysShown) shakers.Add((l.transform, l.transform.localPosition));

            if (shakers.Count > 0 || dustAt.Count > 0)
            {
                Sfx.Play("door_lock", 0.8f, 0f, 0.55f); // a low rumble
                CameraShake.Add(0.12f);
            }
            float start = Time.time, nextDust = 0f;
            while (Time.time < start + DoorRumbleTime)
            {
                float amp = Mathf.Lerp(0.03f, 0.1f, (Time.time - start) / DoorRumbleTime); // builds up
                foreach (var (t, home) in shakers)
                    if (t) t.localPosition = home + (Vector3)(UnityEngine.Random.insideUnitCircle * amp);
                if (Time.time >= nextDust)
                {
                    nextDust = Time.time + 0.15f;
                    foreach (var b in dustAt)
                    {
                        var p = new Vector2(UnityEngine.Random.Range(b.min.x, b.max.x), UnityEngine.Random.Range(b.min.y, b.max.y));
                        FxSprite.Spawn(ProceduralSprites.SoftCircle, p, Vector2.one * 0.3f, Vector2.one * 0.9f,
                                       new Color(0.75f, 0.65f, 0.5f, 0.55f), 0.35f);
                    }
                }
                yield return null;
            }
            foreach (var (t, home) in shakers)
            {
                if (!t) continue;
                t.localPosition = home;
                if (t.name == "DoorRumble") Destroy(t.gameObject);
            }
            foreach (var sr in hidden) if (sr) sr.enabled = true;
            Sfx.Play("door_unlock", 1f, 0f);
            ApplyBlockers(sealAll: false);
        }

        private void ApplyBlockers(bool sealAll)
        {
            foreach (var (blocker, connected) in doors)
                if (blocker) blocker.SetActive(!connected || sealAll);
            // Lock Spikes (Dec 2): the ones by an open door only while the room is sealed for a fight (and not right under
            // you: they wait until you step off); the rest are always there
            SplitLockSpikes();
            foreach (var l in GetComponentsInChildren<LockedOnly>(true))
            {
                if (sealAll && !l.AlwaysShown && !l.gameObject.activeSelf && PlayerBody() is Collider2D pb && l.Overlaps(pb))
                {
                    if (isActiveAndEnabled) StartCoroutine(ShowWhenClear(l));
                    continue;
                }
                l.SetShown(sealAll);
            }
            if (navArea) navArea.MarkDirty(); // doors changed the walkable floor
        }

        private Collider2D playerBody;

        private Collider2D PlayerBody()
        {
            if (playerBody == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) playerBody = pc.GetComponent<Collider2D>();
            }
            return playerBody;
        }

        /// <summary>Door spikes that would pop up under you wait until you've stepped off them.</summary>
        private System.Collections.IEnumerator ShowWhenClear(LockedOnly spikes)
        {
            while (spikes && State == RoomState.Locked && PlayerBody() is Collider2D pb && spikes.Overlaps(pb)) yield return null;
            if (spikes && State == RoomState.Locked) spikes.SetShown(true);
        }

        private bool spikesSplit;

        /// <summary>
        /// Once, when the doors are known: Lock Spikes within 2.5 of a connected door (or open exit) move to their own
        /// layer that's shown only while the room is sealed; everything else on the layer stays up from the start. Works on
        /// the baked spike boxes (a box near a door moves whole) and moves the tiles under them too.
        /// </summary>
        private void SplitLockSpikes()
        {
            if (spikesSplit) return;
            spikesSplit = true;
            var zones = new List<Rect>();
            const float near = 2.5f;
            foreach (var (blocker, connected) in doors)
                if (blocker && connected && blocker.TryGetComponent(out Collider2D bc))
                {
                    bool was = blocker.activeSelf;
                    if (!was) blocker.SetActive(true); // bounds need an active collider
                    Bounds b = bc.bounds;
                    if (!was) blocker.SetActive(false);
                    zones.Add(Rect.MinMaxRect(b.min.x - near, b.min.y - near, b.max.x + near, b.max.y + near));
                }
            foreach (var (_, r) in OpenExits)
                zones.Add(Rect.MinMaxRect(Bounds.xMin + r.xMin - near, Bounds.yMin + r.yMin - near,
                                          Bounds.xMin + r.xMax + near, Bounds.yMin + r.yMax + near));

            foreach (var l in GetComponentsInChildren<LockedOnly>(true).ToList())
            {
                var map = l.GetComponent<UnityEngine.Tilemaps.Tilemap>();
                Transform baked = l.transform.Find("BakedSpikes");
                if (map == null || baked == null) continue; // not a Lock Spikes layer: leave it locked-only
                l.AlwaysShown = true;
                var doorBoxes = new List<BoxCollider2D>();
                foreach (var box in baked.GetComponentsInChildren<BoxCollider2D>(true))
                {
                    Vector2 c = box.transform.TransformPoint(box.offset);
                    Vector2 sz = Vector2.Scale(box.size, box.transform.lossyScale);
                    var rect = new Rect(c - new Vector2(Mathf.Abs(sz.x), Mathf.Abs(sz.y)) * 0.5f, new Vector2(Mathf.Abs(sz.x), Mathf.Abs(sz.y)));
                    if (zones.Any(z => z.Overlaps(rect))) doorBoxes.Add(box);
                }
                if (doorBoxes.Count == 0) continue;

                // a twin layer for the door spikes: same place, same look, shown only while sealed
                var twin = new GameObject(l.name + "_Doors");
                twin.transform.SetParent(l.transform.parent, false);
                twin.transform.localPosition = l.transform.localPosition;
                twin.transform.localRotation = l.transform.localRotation;
                twin.transform.localScale = l.transform.localScale;
                twin.layer = l.gameObject.layer;
                var twinMap = twin.AddComponent<UnityEngine.Tilemaps.Tilemap>();
                twinMap.color = map.color;
                twinMap.tileAnchor = map.tileAnchor;
                twinMap.orientation = map.orientation;
                if (l.TryGetComponent(out UnityEngine.Tilemaps.TilemapRenderer lr))
                {
                    var tr = twin.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>();
                    tr.sharedMaterial = lr.sharedMaterial;
                    tr.sortingLayerID = lr.sortingLayerID;
                    tr.sortingOrder = lr.sortingOrder;
                }
                var twinBaked = new GameObject("BakedSpikes").transform;
                twinBaked.SetParent(twin.transform, false);
                twinBaked.localPosition = baked.localPosition;
                foreach (var box in doorBoxes)
                {
                    // move the tiles under this box, then the box
                    Vector2 c = box.transform.TransformPoint(box.offset);
                    Vector2 half = Vector2.Scale(box.size, box.transform.lossyScale) * 0.5f;
                    half = new Vector2(Mathf.Abs(half.x), Mathf.Abs(half.y));
                    Vector3Int a = map.WorldToCell(c - half + Vector2.one * 0.05f), b = map.WorldToCell(c + half - Vector2.one * 0.05f);
                    for (int x = Mathf.Min(a.x, b.x); x <= Mathf.Max(a.x, b.x); x++)
                    for (int y = Mathf.Min(a.y, b.y); y <= Mathf.Max(a.y, b.y); y++)
                    {
                        var cell = new Vector3Int(x, y, 0);
                        var tile = map.GetTile(cell);
                        if (tile == null) continue;
                        twinMap.SetTile(cell, tile);
                        twinMap.SetTransformMatrix(cell, map.GetTransformMatrix(cell));
                        map.SetTile(cell, null);
                    }
                    box.transform.SetParent(twinBaked, true);
                }
                twin.AddComponent<LockedOnly>(); // shown only while sealed
                twin.SetActive(false);
            }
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
