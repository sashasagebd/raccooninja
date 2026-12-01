using System;
using System.Collections.Generic;
using System.Linq;
using Random = System.Random;

namespace Raccooninja
{
    // Generation v3: rooms of any size placed freely and joined by corridors (Gungeon-style). Pure logic on a 1-unit
    // tile grid, y UP, so it can be tested outside Unity. See Docs/GameDesign.md §5 "Generation v3".

    /// <summary>Integer rectangle in tiles (x, y = bottom-left; half-open: [x, x+w) × [y, y+h)).</summary>
    public struct IRect
    {
        public int x, y, w, h;
        public IRect(int x, int y, int w, int h) { this.x = x; this.y = y; this.w = w; this.h = h; }
        public int xMax => x + w;
        public int yMax => y + h;
        public IRect Grow(int m) => new(x - m, y - m, w + 2 * m, h + 2 * m);
        public bool Overlaps(IRect o) => x < o.xMax && o.x < xMax && y < o.yMax && o.y < yMax;
        public bool Contains(int px, int py) => px >= x && px < xMax && py >= y && py < yMax;
        public static IRect Union(IRect a, IRect b)
        {
            int x0 = Math.Min(a.x, b.x), y0 = Math.Min(a.y, b.y);
            return new IRect(x0, y0, Math.Max(a.xMax, b.xMax) - x0, Math.Max(a.yMax, b.yMax) - y0);
        }
        public override string ToString() => $"[{x},{y} {w}x{h}]";
    }

    /// <summary>
    /// What a door is for on the main path (Dec 2026). <b>In</b>: the path enters the room here. <b>Out</b>: the path
    /// leaves here (in an exit room: the floor hole, so it must be on the bottom). Rooms with no In (or no Out) use any
    /// door for that. Side rooms are entered through their In door too. A room is used flipped when that makes its doors
    /// fit.
    /// </summary>
    public enum DoorRole { Any, In, Out }

    /// <summary>
    /// A doorway on a room's edge, in room-local tiles. Side exits: A = bottom y, Len = height.
    /// Top/bottom exits: A = left x, Len = width.
    /// </summary>
    public class ExitV3
    {
        public Side Side;
        public int A, Len;
        public bool Reachable = true;
        public DoorRole Role;
        /// <summary>Gated door (not Reachable): needs one of these. Only secret rooms are led through it.</summary>
        public MoveNeed Needs;
        public bool Gated => !Reachable && Needs != MoveNeed.None;
        /// <summary>Index into the room template's door list.</summary>
        public int Door;
    }

    public class TemplateV3
    {
        public int W, H;
        public RoomTypeMask Allowed = RoomTypeMask.All;
        public float Weight = 1f;
        public string Idea = "";
        public List<ExitV3> Exits = new();
        public object Source;
        /// <summary>The path must enter through an In door / leave through an Out door when the room has one.</summary>
        public bool HasIn => Exits.Any(e => e.Role == DoorRole.In);
        public bool HasOut => Exits.Any(e => e.Role == DoorRole.Out);

        /// <summary>True if the room may be used as this type: its own bit, or the type it borrows templates from
        /// (old rooms only store e.g. Shop, which baths borrow).</summary>
        public bool Allows(RoomType t) => (Allowed & (RoomTypes.Bit(t) | RoomTypes.Bit(RoomTypes.TemplateType(t)))) != 0;
        /// <summary>Made for exactly this one type (e.g. the bath room): always preferred for it, never used for others.</summary>
        public bool DedicatedTo(RoomType t) => Allowed == RoomTypes.Bit(t);
        /// <summary>Shop/bath-sized (a 1×1 nook or a tall 16×24 one).</summary>
        public bool IsSmall => W * H <= 24 * 24;

        /// <summary>Fixed path (Dec 2026): one of the user's finished rooms (Rooms/&lt;area&gt;/Finished). Tried before mock-ups.</summary>
        public bool Finished;
        /// <summary>Fixed path: false if none of the room's encounter sets can spawn on this floor (it then can't be a fight).</summary>
        public bool FightsHere = true;

        /// <summary>The room may also be used flipped left↔right (it isn't symmetric). See <see cref="FloorLayoutGeneratorV3.AddMirrors"/>.</summary>
        public bool CanMirror;
        /// <summary>This is the flipped copy of <see cref="Original"/>.</summary>
        public bool Mirrored;
        public TemplateV3 Original;
        /// <summary>Identity for repeat avoidance: a room and its mirrored copy count as the same room.</summary>
        public object Key => Source ?? (Original != null ? Original.Key : this);

        /// <summary>Flipped left↔right: left and right exits swap, top/bottom exits move to the mirrored x.</summary>
        public TemplateV3 MirroredCopy()
        {
            var m = new TemplateV3 { W = W, H = H, Allowed = Allowed, Weight = Weight, Idea = Idea, Source = Source,
                                     Finished = Finished, FightsHere = FightsHere };
            foreach (var e in Exits)
                m.Exits.Add(new ExitV3
                {
                    Side = e.Side == Side.Left ? Side.Right : e.Side == Side.Right ? Side.Left : e.Side,
                    A = e.Side is Side.Left or Side.Right ? e.A : W - e.A - e.Len,
                    Len = e.Len, Reachable = e.Reachable, Needs = e.Needs, Door = e.Door, Role = e.Role,
                });
            return m;
        }
    }

    /// <summary>Hazard (thorn tunnels) is no longer generated (Dec 2026: hallways stay plain, no traps).</summary>
    public enum CorridorKind { Tunnel, Shaft, Drop, Hazard }

    public class CorridorV3
    {
        public CorridorKind Kind;
        public RoomV3 A, B;           // A = the room it leaves from (parent), B = the new room
        public ExitV3 ExitA, ExitB;
        /// <summary>Walkable space (world tiles).</summary>
        public List<IRect> Interior = new();
        /// <summary>Walls/floors/ceilings to build (world tiles), plus stepping stones inside hazard corridors.</summary>
        public List<IRect> Solids = new();
        public List<IRect> Ropes = new();
        /// <summary>Jump-through planks (one tile tall rows): the landing at the top of a climbable shaft.</summary>
        public List<IRect> Planks = new();
        public List<IRect> Thorns = new();
        public List<IRect> PogoOrbs = new();
        /// <summary>Floor tiles you can stand on (for shinies / a lone enemy).</summary>
        public List<(int x, int y)> FloorSpots = new();
        public IRect Bounds;          // interior + walls
        public bool TwoWay;           // can be walked both ways (branches)
        /// <summary>Leaves the parent through a gated door (into a secret room): open, no cracked wall.</summary>
        public bool Gated;
        public int Length;
        public bool HasShinies, HasEnemy;
    }

    public class RoomV3
    {
        public int Id;
        public TemplateV3 T;
        public int X, Y;
        public RoomType Type = RoomType.Combat;
        public RoomZone Zone = RoomZone.Inside;
        public bool OnPath;
        public int Depth;
        public RoomV3 Parent;
        public RoomV3 NextOnPath;
        public CorridorV3 Incoming;
        public readonly HashSet<ExitV3> Used = new();
        public ExitV3 FloorExit;      // exit room: the hole to the next floor
        /// <summary>Fixed path: filled by a mock-up because no finished room fit this slot.</summary>
        public bool Fallback;
        public IRect Rect => new(X, Y, T.W, T.H);
    }

    public class LayoutV3
    {
        public readonly List<RoomV3> Rooms = new();
        public readonly List<CorridorV3> Corridors = new();
        public readonly List<RoomV3> Path = new();
        public RoomV3 Start, Exit;
        /// <summary>The chute above the start room's ceiling door you fall in through from the floor above (null if the
        /// start room has no ceiling door). Also in <see cref="Corridors"/> (A = B = the start room).</summary>
        public CorridorV3 Entry;
        /// <summary>Where the player appears: the top of the entry chute (world tiles; only set with <see cref="Entry"/>).</summary>
        public (float x, float y) EntrySpawn;
        public IRect Bounds;
        /// <summary>The rooms' In/Out doors made the floor impossible, so it was built ignoring them.</summary>
        public bool DoorRolesIgnored;
    }

    public struct LayoutSettingsV3
    {
        public int RoomCount;
        /// <summary>
        /// Fixed path (Dec 2026, GameDesign "Direction"): exactly this many fights between the start and the exit; a
        /// treasure and a challenge room every floor; no traversal room, no extra branch fights; finished rooms before
        /// mock-ups; fights only in rooms with an encounter set usable on this floor. 0 = the older random flow.
        /// </summary>
        public int PathFights;
        public bool IncludeShop, IncludeBath;
        public float ChallengeChance, SecretChance, TraversalChance;
        public bool UseZones;
        public float OutsideChance;
        public int MinCorridor, MaxCorridor;
        /// <summary>Chance a side link is a shaft (the rest are tunnels).</summary>
        public float ShaftChance;
        public float ShinyChance, EnemyChance;
        /// <summary>Rooms (<see cref="TemplateV3.Key"/>) used on earlier floors of this run: picked much less often.</summary>
        public HashSet<object> SeenThisRun;

        public static LayoutSettingsV3 Default(int roomCount) => new()
        {
            RoomCount = roomCount, ChallengeChance = 0.5f, SecretChance = 0.45f, TraversalChance = 0.6f,
            OutsideChance = 0.5f, MinCorridor = 2, MaxCorridor = 10, ShaftChance = 0.25f,
            ShinyChance = 0.3f, EnemyChance = 0.2f,
        };
    }

    public static class FloorLayoutGeneratorV3
    {
        public const int TunnelHeight = 4;   // corridor headroom (exits are 3–3.5 tall)
        public const int ShaftWidth = 4;
        /// <summary>How tall the entry chute above the start room is (you fall down it from the floor above).</summary>
        public const int EntryChuteLength = 30;

        /// <summary>Builds a floor (retrying with fresh randomness). Null if it never succeeds.</summary>
        public static LayoutV3 Generate(LayoutSettingsV3 s, IList<TemplateV3> inside, IList<TemplateV3> outside, Random rng,
                                        int maxAttempts = 60)
        {
            if (inside == null || inside.Count == 0) throw new ArgumentException("No templates.");
            if (outside == null || outside.Count == 0) outside = inside;
            honorRoles = true;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                var L = TryGenerate(s, inside, outside, rng);
                if (L != null) return L;
            }
            // safety net: In/Out doors made this floor impossible (too few rooms that fit): build it ignoring them
            if (!inside.Concat(outside).Any(t => t.HasIn || t.HasOut)) return null;
            honorRoles = false;
            try
            {
                for (int attempt = 0; attempt < maxAttempts; attempt++)
                {
                    var L = TryGenerate(s, inside, outside, rng);
                    if (L != null) { L.DoorRolesIgnored = true; return L; }
                }
                return null;
            }
            finally { honorRoles = true; }
        }

        /// <summary>False only while <see cref="Generate"/> retries a floor ignoring In/Out doors.</summary>
        [ThreadStatic] private static bool honorRolesOff;
        private static bool honorRoles { get => !honorRolesOff; set => honorRolesOff = !value; }
        /// <summary>The path must leave this room through its Out door / enter it through its In door.</summary>
        private static bool OutOnly(TemplateV3 t) => honorRoles && t.HasOut;
        private static bool InOnly(TemplateV3 t) => honorRoles && t.HasIn;

        // ------------------------------------------------------------------ flow + placement

        private class Ctx
        {
            public LayoutSettingsV3 S;
            public IList<TemplateV3> Inside, Outside;
            public Random Rng;
            public LayoutV3 L;
            public readonly List<IRect> Blocked = new(); // rooms, corridors, reserved space (with walls)
            public readonly HashSet<object> UsedHere = new(); // rooms already on this floor
        }

        /// <summary>Pick weight for a room already on this floor / seen earlier in the run (rarely repeats, never fails).</summary>
        public const float RepeatOnFloor = 0.03f, RepeatInRun = 0.1f;

        /// <summary>
        /// Adds a flipped copy of every room with <see cref="TemplateV3.CanMirror"/>. The pair shares the room's weight,
        /// so a room comes up as often as before, half the time mirrored. <paramref name="mirror"/> builds the copy
        /// (the game computes it from the real door openings); default <see cref="TemplateV3.MirroredCopy"/>.
        /// </summary>
        public static void AddMirrors(List<TemplateV3> list, Func<TemplateV3, TemplateV3> mirror = null)
        {
            int n = list.Count;
            for (int i = 0; i < n; i++)
            {
                var t = list[i];
                if (!t.CanMirror || t.Mirrored) continue;
                var m = mirror != null ? mirror(t) : t.MirroredCopy();
                t.Weight *= 0.5f;
                m.Weight = t.Weight;
                m.Mirrored = true;
                m.CanMirror = false;
                m.Original = t;
                list.Add(m);
            }
        }

        private static LayoutV3 TryGenerate(LayoutSettingsV3 s, IList<TemplateV3> inside, IList<TemplateV3> outside, Random rng)
        {
            var c = new Ctx { S = s, Inside = inside, Outside = outside, Rng = rng, L = new LayoutV3() };
            bool fixedPath = s.PathFights > 0;
            int total = Math.Max(5, s.RoomCount);
            int pathLen = fixedPath ? s.PathFights + 2 : Math.Min(total - 1, Math.Max(4, (int)Math.Round(total * 0.55)));

            // ---- main path: start → fights → exit, always sideways or down
            // a room made just for the start (e.g. the Canopy's Start Clearing) always wins over rooms that merely allow it
            var starts = inside.Where(t => t.Allows(RoomType.Start) && t.Exits.Count > 0).ToList();
            var startOnly = starts.Where(t => t.DedicatedTo(RoomType.Start)).ToList();
            var startT = Pick(c, startOnly.Count > 0 ? startOnly : starts);
            if (startT == null) return null;
            var start = AddRoom(c, startT, 0, 0, RoomType.Start, null);
            start.OnPath = true;
            c.L.Start = start;
            c.L.Path.Add(start);
            AddEntryChute(c, start);
            int traversal = fixedPath ? -1
                : s.TraversalChance > 0 && pathLen >= 5 && rng.NextDouble() < s.TraversalChance ? rng.Next(2, pathLen - 2) : -1;
            for (int i = 1; i < pathLen; i++)
            {
                RoomType role = i == pathLen - 1 ? RoomType.Exit : i == traversal ? RoomType.Traversal : RoomType.Combat;
                RoomV3 prev = c.L.Path[^1];
                RoomV3 next = PlaceLinked(c, prev, role, pathMode: true, inside);
                if (next == null) return null;
                next.OnPath = true;
                prev.NextOnPath = next;
                c.L.Path.Add(next);
            }
            c.L.Exit = c.L.Path[^1];

            // ---- branches: required first, then optional, then filler fights
            var roles = new List<RoomType> { RoomType.Treasure };
            if (s.IncludeShop) roles.Add(RoomType.Shop);
            if (s.IncludeBath) roles.Add(RoomType.Bath);
            bool secret = rng.NextDouble() < s.SecretChance;
            if (fixedPath || rng.NextDouble() < s.ChallengeChance) roles.Add(RoomType.Challenge);
            int required = 1 + (s.IncludeShop ? 1 : 0) + (s.IncludeBath ? 1 : 0) + (fixedPath ? 1 : 0); // fixed: challenge too
            int fillers = fixedPath ? 0 : Math.Max(0, total - pathLen - roles.Count - (secret ? 1 : 0));
            for (int k = 0; k < fillers; k++) roles.Add(RoomType.Combat);
            if (secret) roles.Add(RoomType.Secret); // last, so it can also hang off a filler fight's gated door

            for (int k = 0; k < roles.Count; k++)
            {
                RoomType role = roles[k];
                // attach to a path room (not the exit); filler fights may also hang off other fillers (2-deep branches)
                var parents = c.L.Path.Where(r => r != c.L.Exit).ToList();
                if (role == RoomType.Combat) parents.AddRange(c.L.Rooms.Where(r => !r.OnPath && r.Type == RoomType.Combat));
                if (role == RoomType.Secret)
                    parents.AddRange(c.L.Rooms.Where(r => !r.OnPath && r.Type == RoomType.Combat && HasFreeGatedExit(r)));
                Shuffle(parents, rng);
                // a secret tries rooms with a free gated door first
                if (role == RoomType.Secret) parents = parents.OrderBy(r => HasFreeGatedExit(r) ? 0 : 1).ToList();
                RoomV3 placed = null;
                foreach (var parent in parents)
                {
                    bool outsideZone = s.UseZones && rng.NextDouble() < s.OutsideChance;
                    placed = PlaceLinked(c, parent, role, pathMode: false, outsideZone ? outside : inside);
                    if (placed != null) { if (outsideZone) placed.Zone = RoomZone.Outside; break; }
                }
                if (placed == null && k < required) return null; // treasure / shop / bath must exist
            }

            // ---- bounds
            IRect b = c.L.Rooms[0].Rect;
            foreach (var r in c.L.Rooms) b = IRect.Union(b, r.Rect);
            foreach (var cor in c.L.Corridors) b = IRect.Union(b, cor.Bounds);
            c.L.Bounds = b;
            return c.L;
        }

        /// <summary>
        /// Floor transitions (Dec 2026): a tall chute down into the start room's ceiling door, so changing floors is a long
        /// fall instead of a teleport. Uses the ceiling door nearest the middle; none = no chute (you appear at the spawn).
        /// </summary>
        private static void AddEntryChute(Ctx c, RoomV3 start)
        {
            var up = start.T.Exits.Where(e => e.Side == Side.Up).OrderBy(e => Math.Abs(e.A + e.Len / 2f - start.T.W / 2f)).FirstOrDefault();
            if (up == null) return;
            int x0 = start.X + up.A, y0 = start.Y + start.T.H;
            var cor = new CorridorV3 { Kind = CorridorKind.Drop, A = start, B = start, ExitA = up, ExitB = up,
                                       Length = EntryChuteLength, TwoWay = false };
            cor.Interior.Add(new IRect(x0, y0, up.Len, EntryChuteLength));
            var cells = new HashSet<(int, int)>();
            for (int x = x0 - 1; x <= x0 + up.Len; x++)
            for (int y = y0; y <= y0 + EntryChuteLength; y++)
                if (x < x0 || x >= x0 + up.Len || y == y0 + EntryChuteLength) cells.Add((x, y));
            cor.Solids.AddRange(MergeCells(cells));
            cor.Bounds = cor.Interior[0].Grow(1);
            start.Used.Add(up);
            c.L.Corridors.Add(cor);
            c.Blocked.Add(cor.Bounds);
            c.L.Entry = cor;
            c.L.EntrySpawn = (x0 + up.Len / 2f, y0 + EntryChuteLength - 2.5f);
        }

        private static RoomV3 AddRoom(Ctx c, TemplateV3 t, int x, int y, RoomType type, RoomV3 parent)
        {
            var r = new RoomV3 { Id = c.L.Rooms.Count, T = t, X = x, Y = y, Type = type, Parent = parent,
                                 Depth = parent == null ? 0 : parent.Depth + 1 };
            c.L.Rooms.Add(r);
            c.Blocked.Add(r.Rect);
            c.UsedHere.Add(t.Key);
            return r;
        }

        /// <summary>Find a template + exit pair + corridor that fits next to <paramref name="parent"/>, and place it.</summary>
        private static RoomV3 PlaceLinked(Ctx c, RoomV3 parent, RoomType role, bool pathMode, IList<TemplateV3> pool)
        {
            bool fixedPath = c.S.PathFights > 0;
            bool fight = role is RoomType.Combat or RoomType.Challenge;
            var candidates = pool.Where(t => t.Allows(role) && Suits(t, role) && (!fixedPath || !fight || t.FightsHere)).ToList();
            // rooms made just for this role (e.g. the bath room) win over rooms that merely allow it
            var dedicated = candidates.Where(t => t.DedicatedTo(role)).ToList();
            if (dedicated.Count > 0) candidates = dedicated;
            // fixed path: finished rooms not yet on this floor first, then fresh mock-ups, then anything (a repeat)
            var tiers = !fixedPath ? new List<List<TemplateV3>> { candidates } : new List<List<TemplateV3>>
            {
                candidates.Where(t => t.Finished && !c.UsedHere.Contains(t.Key)).ToList(),
                candidates.Where(t => !t.Finished && !c.UsedHere.Contains(t.Key)).ToList(),
                candidates,
            };
            foreach (var tier in tiers)
            {
                var placed = PlaceFrom(c, parent, role, pathMode, tier);
                if (placed != null) return placed;
            }
            return null;
        }

        private static RoomV3 PlaceFrom(Ctx c, RoomV3 parent, RoomType role, bool pathMode, List<TemplateV3> candidates)
        {
            candidates = new List<TemplateV3>(candidates);
            for (int tries = 0; tries < 10 && candidates.Count > 0; tries++)
            {
                TemplateV3 t = Pick(c, candidates);
                candidates.Remove(t);
                var options = Options(c, parent, t, role, pathMode);
                if (options.Count == 0) continue;
                var (x, y, cor) = options[c.Rng.Next(options.Count)];
                var room = AddRoom(c, t, x, y, role, parent);
                room.Fallback = c.S.PathFights > 0 && !t.Finished;
                cor.A = parent;
                cor.B = room;
                parent.Used.Add(cor.ExitA);
                room.Used.Add(cor.ExitB);
                room.Incoming = cor;
                c.L.Corridors.Add(cor);
                c.Blocked.Add(cor.Bounds);
                DecideContents(c, cor);
                if (role == RoomType.Exit)
                {
                    room.FloorExit = FloorHoleFor(room);
                    room.Used.Add(room.FloorExit);
                    // keep the space under the hole clear (you fall out of the floor there)
                    int hx = room.X + room.FloorExit.A;
                    c.Blocked.Add(new IRect(hx - 1, room.Y - 6, room.FloorExit.Len + 2, 6));
                }
                return room;
            }
            return null;
        }

        private static bool Suits(TemplateV3 t, RoomType role) => role switch
        {
            RoomType.Shop or RoomType.Bath => t.IsSmall,
            RoomType.Exit => t.Exits.Any(e => e.Side == Side.Down && e.Reachable && (!OutOnly(t) || e.Role == DoorRole.Out)),
            _ => true,
        };

        private static ExitV3 FloorHoleFor(RoomV3 r) =>
            r.T.Exits.Where(e => e.Side == Side.Down && e.Reachable && !r.Used.Contains(e) && (!OutOnly(r.T) || e.Role == DoorRole.Out))
                     .OrderBy(e => e.A).FirstOrDefault()
            ?? r.T.Exits.First(e => e.Side == Side.Down && e.Reachable && (!OutOnly(r.T) || e.Role == DoorRole.Out));

        private static TemplateV3 Pick(Ctx c, List<TemplateV3> list)
        {
            if (list.Count == 0) return null;
            float W(TemplateV3 t) => Math.Max(0.01f, t.Weight) *
                (c.UsedHere.Contains(t.Key) ? RepeatOnFloor : c.S.SeenThisRun != null && c.S.SeenThisRun.Contains(t.Key) ? RepeatInRun : 1f);
            float total = list.Sum(W);
            double roll = c.Rng.NextDouble() * total;
            foreach (var t in list) { roll -= W(t); if (roll <= 0) return t; }
            return list[^1];
        }

        private static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
        }

        // ------------------------------------------------------------------ connection options

        /// <summary>Every valid (position, corridor) for template t joined to parent through one free exit pair.</summary>
        private static List<(int x, int y, CorridorV3 cor)> Options(Ctx c, RoomV3 parent, TemplateV3 t, RoomType role, bool pathMode)
        {
            var result = new List<(int, int, CorridorV3)>();
            var rng = c.Rng;
            // gated doors (need an ability or a clever pogo) only ever lead to a secret room, never the path or a required room
            bool gatedOk = role == RoomType.Secret && !pathMode;
            foreach (var pe in parent.T.Exits)
            {
                if (parent.Used.Contains(pe)) continue;
                if (!pe.Reachable && !(gatedOk && pe.Gated)) continue;
                // door roles: the path leaves through the parent's Out door (if it has one); branches never take it
                if (pathMode ? OutOnly(parent.T) && pe.Role != DoorRole.Out : honorRoles && pe.Role == DoorRole.Out) continue;
                if (pe.Side == Side.Left || pe.Side == Side.Right)
                {
                    Side want = pe.Side == Side.Right ? Side.Left : Side.Right;
                    foreach (var ce in t.Exits)
                    {
                        if (ce.Side != want) continue;
                        if (InOnly(t) && ce.Role != DoorRole.In) continue; // entered through its In door
                        if (!pathMode && !ce.Reachable) continue; // you must be able to walk back out of a branch
                        // a couple of random corridor shapes per exit pair
                        for (int k = 0; k < 2; k++)
                        {
                            var opt = SideLink(c, parent, pe, t, ce, pathMode, role);
                            if (opt.HasValue) { opt.Value.Item3.Gated = pe.Gated; result.Add(opt.Value); }
                        }
                    }
                }
                else if (pe.Side == Side.Down && pathMode)
                {
                    // straight drop into the new room's ceiling (one way: main path only)
                    foreach (var ce in t.Exits)
                    {
                        if (ce.Side != Side.Up) continue;
                        if (InOnly(t) && ce.Role != DoorRole.In) continue;
                        int len = rng.Next(Math.Max(2, c.S.MinCorridor), 9);
                        int w = Math.Min(pe.Len, ce.Len);
                        int ex = parent.X + pe.A;                // world x of the drop
                        int x = ex - ce.A, y = parent.Y - len - t.H;
                        var cor = new CorridorV3 { Kind = CorridorKind.Drop, ExitA = pe, ExitB = ce, Length = len, TwoWay = false };
                        cor.Interior.Add(new IRect(ex, y + t.H, w, len));
                        if (Finish(c, cor, parent, new IRect(x, y, t.W, t.H))) result.Add((x, y, cor));
                    }
                }
            }
            // a secret prefers a gated door (the gate is the secret; otherwise it hides behind a cracked wall)
            if (gatedOk && result.Any(o => o.Item3.Gated)) result.RemoveAll(o => !o.Item3.Gated);
            return result;
        }

        private static bool HasFreeGatedExit(RoomV3 r) => r.T.Exits.Any(e => e.Gated && !r.Used.Contains(e));

        /// <summary>A side-to-side link: flat or stepped tunnel, or a shaft (big height change). No traps (Dec 2026).</summary>
        private static (int, int, CorridorV3)? SideLink(Ctx c, RoomV3 parent, ExitV3 pe, TemplateV3 t, ExitV3 ce, bool pathMode, RoomType role)
        {
            var rng = c.Rng;
            var s = c.S;
            bool right = pe.Side == Side.Right;
            int pFloor = parent.Y + pe.A;                      // world y of the parent exit's floor
            int pWallX = right ? parent.X + parent.T.W : parent.X; // the corridor starts here (going away from parent)

            CorridorKind kind;
            int dy, len, run1 = 0;
            double roll = rng.NextDouble();
            if (roll < s.ShaftChance)
            {
                // shaft: big height change. Main path only goes down; branches can go up (a rope gets you back)
                kind = CorridorKind.Shaft;
                int mag = rng.Next(4, 11);
                dy = pathMode ? -mag : (rng.Next(2) == 0 ? -mag : mag);
                run1 = rng.Next(2, 6);
                len = run1 + ShaftWidth + rng.Next(2, 6);
            }
            else
            {
                kind = CorridorKind.Tunnel;
                dy = pathMode ? -rng.Next(0, 4) : rng.Next(-3, 3);
                if (rng.NextDouble() < 0.5) dy = 0;            // most tunnels are flat
                len = rng.Next(Math.Max(2, s.MinCorridor), s.MaxCorridor + 1);
            }

            int cFloor = pFloor + dy;
            int x = right ? pWallX + len : pWallX - len - t.W;
            int y = cFloor - ce.A;
            // every side-to-side corridor works both ways (main-path shafts used to be drop-only; Nov 28: you can always go back)
            var cor = new CorridorV3 { Kind = kind, ExitA = pe, ExitB = ce, Length = len, TwoWay = true };

            // corridor interior, laid out left → right between the two rooms' walls
            int xl = right ? pWallX : x + t.W;                 // left end (inclusive)
            int xr = right ? x : pWallX;                       // right end (exclusive)
            int fl = right ? pFloor : cFloor, fr = right ? cFloor : pFloor;
            int top = Math.Max(fl, fr) + TunnelHeight;
            switch (kind)
            {
                case CorridorKind.Shaft:
                {
                    int sxL = right ? xl + run1 : xr - run1 - ShaftWidth; // shaft starts this far from the parent
                    int low = Math.Min(fl, fr);
                    cor.Interior.Add(new IRect(xl, fl, sxL - xl, TunnelHeight));
                    cor.Interior.Add(new IRect(sxL, low, ShaftWidth, top - low));
                    cor.Interior.Add(new IRect(sxL + ShaftWidth, fr, xr - sxL - ShaftWidth, TunnelHeight));
                    // rope: every shaft, so you can always climb back (main-path ones too). It runs up through a jump-through
                    // plank level with the upper tunnel's floor, so at the top you climb onto the plank and walk off
                    // (a rope ending in open air left you stuck: fixed Nov 28). Coming down: Down drops through it or
                    // grabs the rope.
                    {
                        int high = Math.Max(fl, fr);
                        cor.Planks.Add(new IRect(sxL, high - 1, ShaftWidth, 1));
                        cor.Ropes.Add(new IRect(sxL + ShaftWidth / 2, low, 1, high - low));
                    }
                    break;
                }
                default:
                {
                    int mid = xl + (xr - xl) / 2;
                    cor.Interior.Add(new IRect(xl, fl, mid - xl, top - fl));
                    cor.Interior.Add(new IRect(mid, fr, xr - mid, top - fr));
                    break;
                }
            }
            if (!Finish(c, cor, parent, new IRect(x, y, t.W, t.H))) return null;
            return (x, y, cor);
        }

        /// <summary>Walls around the interior, overlap checks, floor spots. False if it collides with anything.</summary>
        private static bool Finish(Ctx c, CorridorV3 cor, RoomV3 parent, IRect child)
        {
            if (cor.Interior.Count == 0 || cor.Interior.Any(r => r.w <= 0 || r.h <= 0)) return false;
            IRect inner = cor.Interior[0];
            foreach (var r in cor.Interior) inner = IRect.Union(inner, r);
            cor.Bounds = inner.Grow(1);

            // the new room may not touch anything (1 tile gap); the corridor may only touch its two rooms
            IRect childGrown = child.Grow(1);
            foreach (var b in c.Blocked) if (childGrown.Overlaps(b)) return false;
            IRect parentRect = parent.Rect;
            foreach (var b in c.Blocked)
            {
                if (b.x == parentRect.x && b.y == parentRect.y && b.w == parentRect.w && b.h == parentRect.h) continue;
                if (cor.Bounds.Overlaps(b)) return false;
            }
            if (cor.Bounds.Overlaps(child) && !TouchesOnlyEdge(cor, child)) return false;

            // walls: every tile next to the interior that isn't interior or inside one of the two rooms
            var grid = new HashSet<(int, int)>();
            foreach (var r in cor.Interior)
                for (int x = r.x; x < r.xMax; x++)
                for (int y = r.y; y < r.yMax; y++) grid.Add((x, y));
            var wall = new HashSet<(int, int)>();
            foreach (var (x, y) in grid)
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var n = (x + dx, y + dy);
                    if (grid.Contains(n) || parentRect.Contains(n.Item1, n.Item2) || child.Contains(n.Item1, n.Item2)) continue;
                    wall.Add(n);
                }
            cor.Solids.AddRange(MergeCells(wall));

            // floor spots: interior tiles with a wall right below them (not thorns)
            foreach (var (x, y) in grid)
                if (wall.Contains((x, y - 1)) && !cor.Thorns.Any(t => t.Contains(x, y)) && grid.Contains((x, y + 1)))
                    cor.FloorSpots.Add((x, y));
            return true;
        }

        /// <summary>The corridor's wall ring may overlap the child's own wall column/row where the exit is; that's fine.</summary>
        private static bool TouchesOnlyEdge(CorridorV3 cor, IRect child)
        {
            foreach (var r in cor.Interior) if (r.Overlaps(child)) return false;
            return true;
        }

        private static void DecideContents(Ctx c, CorridorV3 cor)
        {
            if (cor.FloorSpots.Count < 3) return;
            cor.HasShinies = c.Rng.NextDouble() < c.S.ShinyChance;
            cor.HasEnemy = !cor.HasShinies && cor.Kind == CorridorKind.Tunnel && cor.Length >= 6 && c.Rng.NextDouble() < c.S.EnemyChance;
        }

        /// <summary>Greedy rectangle merge of a set of tiles (rows first).</summary>
        public static List<IRect> MergeCells(HashSet<(int x, int y)> cells)
        {
            var result = new List<IRect>();
            var left = new HashSet<(int, int)>(cells);
            foreach (var (x0, y0) in cells.OrderBy(p => p.y).ThenBy(p => p.x))
            {
                if (!left.Contains((x0, y0))) continue;
                int x1 = x0;
                while (left.Contains((x1 + 1, y0))) x1++;
                int y1 = y0;
                while (Enumerable.Range(x0, x1 - x0 + 1).All(xx => left.Contains((xx, y1 + 1)))) y1++;
                for (int xx = x0; xx <= x1; xx++)
                for (int yy = y0; yy <= y1; yy++) left.Remove((xx, yy));
                result.Add(new IRect(x0, y0, x1 - x0 + 1, y1 - y0 + 1));
            }
            return result;
        }
    }
}
