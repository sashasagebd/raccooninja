using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Raccooninja
{
    // ======================================================================================
    // Generation v2: rooms of different sizes on a fine cell grid, connected through door
    // SLOTS (3 per cell edge), so doors can sit at different heights/positions while still
    // lining up between neighbors. Pure C# (no scene access) so it can be tested outside Unity.
    // Grid rows go DOWN: row 0 is the top of the floor.
    // ======================================================================================

    /// <summary>A rectangle of grid cells. (x, y) is the top-left cell; y grows downward.</summary>
    public struct CellRect
    {
        public int x, y, w, h;
        public CellRect(int x, int y, int w, int h) { this.x = x; this.y = y; this.w = w; this.h = h; }
        public int xMax => x + w - 1;
        public int yMax => y + h - 1;
        public bool Contains(Vector2Int c) => c.x >= x && c.x <= xMax && c.y >= y && c.y <= yMax;
        public override string ToString() => $"({x},{y} {w}x{h})";
    }

    /// <summary>One door of a room template: on the given SIDE of the given local cell, in slot 0..2.</summary>
    public class DoorInfo
    {
        /// <summary>Local cell inside the template (0,0 = top-left cell).</summary>
        public Vector2Int Cell;
        public Side Side;
        /// <summary>Side doors: 0 = low, 1 = mid, 2 = high. Top/bottom doors: 0 = left, 1 = center, 2 = right.</summary>
        public int Slot;
        /// <summary>Can the player get to this door from inside the room with the base moves? (Needed to LEAVE through it.)</summary>
        public bool Reachable = true;
    }

    /// <summary>Generator-facing description of a room template (built from a RoomTemplate2 prefab).</summary>
    public class TemplateInfo
    {
        public Vector2Int Size = Vector2Int.one;
        public RoomTypeMask Allowed = RoomTypeMask.All;
        public float Weight = 1f;
        public List<DoorInfo> Doors = new();
        /// <summary>Whatever the caller wants back (the prefab).</summary>
        public object Source;
        /// <summary>The room's one idea ("bridge", "pogo pit", "sap pool"…). A floor avoids repeating ideas.</summary>
        public string Idea = "";

        /// <summary>Newer room types borrow an existing type's templates (see <see cref="RoomTypes.TemplateType"/>).</summary>
        public bool Allows(RoomType t) => (Allowed & (RoomTypeMask)(1 << (int)RoomTypes.TemplateType(t))) != 0;

        public IEnumerable<int> Slots(Vector2Int localCell, Side side, bool reachableOnly) =>
            Doors.Where(d => d.Cell == localCell && d.Side == side && (!reachableOnly || d.Reachable)).Select(d => d.Slot).Distinct();
    }

    public class GenConnection
    {
        public GenRoom A, B;
        /// <summary>Absolute cells on each side of the shared edge.</summary>
        public Vector2Int CellA, CellB;
        /// <summary>The edge as seen from A (B sees the opposite side).</summary>
        public Side SideA;
        /// <summary>Chosen door slot (same for both rooms). -1 until templates are assigned.</summary>
        public int Slot = -1;

        public GenRoom Other(GenRoom r) => r == A ? B : A;
        public Side SideOf(GenRoom r) => r == A ? SideA : SideUtil.Opposite(SideA);
        public Vector2Int CellOf(GenRoom r) => r == A ? CellA : CellB;
        public Vector2Int LocalCellOf(GenRoom r) => CellOf(r) - new Vector2Int(r.Rect.x, r.Rect.y);
    }

    public class GenRoom
    {
        public int Id;
        public CellRect Rect;
        public RoomType Type = RoomType.Combat;
        public RoomZone Zone = RoomZone.Inside;
        public bool OnCriticalPath;
        public int Depth;
        public readonly List<GenConnection> Connections = new();
        /// <summary>For critical-path rooms: the connection leading to the next room on the path.</summary>
        public GenConnection NextOnPath;
        public TemplateInfo Template;
        /// <summary>Exit room only: the bottom-edge door you drop through to the next floor.</summary>
        public Vector2Int ExitCell;
        public int ExitSlot = -1;
        /// <summary>Kept as a dead end for a special room (shop, bath, secret, challenge): nothing else attaches to it.</summary>
        public bool Reserved => ReservedFor.HasValue;
        /// <summary>The special room type this branch was made for.</summary>
        public RoomType? ReservedFor;
    }

    public class LayoutV2
    {
        public int Width, Height;
        public readonly List<GenRoom> Rooms = new();
        public GenRoom Start, Exit;
        /// <summary>Rolled while laying out (each gets an extra side branch); used when assigning room types.</summary>
        public bool WantSecret, WantChallenge;
        private GenRoom[,] grid;

        public LayoutV2(int w, int h) { Width = w; Height = h; grid = new GenRoom[w, h]; }

        public GenRoom RoomAt(Vector2Int c) => InBounds(c) ? grid[c.x, c.y] : null;
        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;

        public bool IsFree(CellRect r)
        {
            if (r.x < 0 || r.y < 0 || r.xMax >= Width || r.yMax >= Height) return false;
            for (int x = r.x; x <= r.xMax; x++)
            for (int y = r.y; y <= r.yMax; y++)
                if (grid[x, y] != null) return false;
            return true;
        }

        public GenRoom Add(CellRect r)
        {
            var room = new GenRoom { Id = Rooms.Count, Rect = r };
            for (int x = r.x; x <= r.xMax; x++)
            for (int y = r.y; y <= r.yMax; y++)
                grid[x, y] = room;
            Rooms.Add(room);
            return room;
        }
    }

    public struct LayoutSettingsV2
    {
        public int Width, Height, TargetRooms;
        public bool IncludeShop;
        /// <summary>A bath (pay to heal) on this floor. Like the shop: always a 1×1 dead end.</summary>
        public bool IncludeBath;
        public float DownChance;
        public int MaxSidewaysSteps;
        public bool UseZones;
        public int InsideMin, InsideMax;
        public float OutsideBranchChance;
        public bool MarkShafts;
        /// <summary>Chance a spare dead end becomes a challenge room (elite fight, item totem).</summary>
        public float ChallengeChance;
        /// <summary>Chance a spare dead end becomes a secret room behind a breakable wall.</summary>
        public float SecretChance;
        /// <summary>Chance one main-path room becomes a traversal room (no enemies, shinies up high): a breather.</summary>
        public float TraversalChance;
    }

    public static class FloorLayoutGeneratorV2
    {
        /// <summary>
        /// Builds a floor and assigns a template to every room so all doors line up.
        /// Retries with fresh randomness if a layout can't be satisfied. Returns null if it never succeeds.
        /// </summary>
        public static LayoutV2 Generate(LayoutSettingsV2 s, IList<TemplateInfo> inside, IList<TemplateInfo> outside,
                                        Random rng, int maxAttempts = 80)
        {
            if (inside == null || inside.Count == 0) throw new ArgumentException("No inside templates.");
            if (outside == null || outside.Count == 0) outside = inside;
            if (!s.UseZones) { s.InsideMin = 0; s.InsideMax = s.Width - 1; }

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                LayoutV2 layout = TryLayout(s, inside, outside, rng);
                if (layout == null) continue;
                ComputeDepths(layout);
                AssignTypes(layout, s, rng);
                if (AssignTemplates(layout, inside, outside, rng)) return layout;
            }
            return null;
        }

        // ------------------------------------------------------------------ footprints & connections

        private static List<Vector2Int> Shapes(IList<TemplateInfo> pool) =>
            pool.Select(t => t.Size).ToList(); // duplicates = more weight for common sizes

        private static LayoutV2 TryLayout(LayoutSettingsV2 s, IList<TemplateInfo> inside, IList<TemplateInfo> outside, Random rng)
        {
            var L = new LayoutV2(Mathf.Max(1, s.Width), Mathf.Max(1, s.Height));
            List<Vector2Int> insideShapes = Shapes(inside), outsideShapes = Shapes(outside);
            bool InsideCols(CellRect r) => r.x >= s.InsideMin && r.xMax <= s.InsideMax;
            bool OutsideCols(CellRect r) => r.xMax < s.InsideMin || r.x > s.InsideMax;

            // --- start room on the top row
            var startOptions = new List<CellRect>();
            foreach (var sh in insideShapes.Distinct())
                for (int x = s.InsideMin; x + sh.x - 1 <= s.InsideMax; x++)
                    startOptions.Add(new CellRect(x, 0, sh.x, sh.y));
            if (startOptions.Count == 0) return null;
            GenRoom current = L.Add(startOptions[rng.Next(startOptions.Count)]);
            current.OnCriticalPath = true;
            L.Start = current;

            int pathBudget = Mathf.Max(2, s.TargetRooms - Mathf.Max(1, s.TargetRooms / 4));
            int dir = rng.Next(2) == 0 ? -1 : 1;
            int sideways = 0;

            for (int guard = 0; guard < 200; guard++)
            {
                bool atBottom = current.Rect.yMax == L.Height - 1;
                int pathCount = L.Rooms.Count;
                bool overBudget = pathCount >= pathBudget;
                bool goDown = overBudget || rng.NextDouble() < s.DownChance || sideways >= s.MaxSidewaysSteps;

                GenRoom next = null;
                if (!goDown) next = PlaceSide(L, current, dir, insideShapes, InsideCols, rng)
                                    ?? PlaceSide(L, current, -dir, insideShapes, InsideCols, rng);
                if (next != null) sideways++;
                else
                {
                    if (atBottom) { L.Exit = current; break; }
                    next = PlaceBelow(L, current, insideShapes, InsideCols, rng);
                    if (next == null)
                    {
                        // Can't drop here: try sideways instead.
                        next = PlaceSide(L, current, dir, insideShapes, InsideCols, rng)
                               ?? PlaceSide(L, current, -dir, insideShapes, InsideCols, rng);
                        if (next == null) return null;
                        sideways++;
                    }
                    else
                    {
                        sideways = 0;
                        dir = rng.Next(2) == 0 ? -1 : 1;
                    }
                }
                next.OnCriticalPath = true;
                current.NextOnPath = current.Connections[^1];
                current = next;
            }
            if (L.Exit == null) return null;

            // --- shop / bath floors: reserve a 1×1 dead end for each first (they only go in 1×1 rooms)
            int reserve = (s.IncludeShop ? 1 : 0) + (s.IncludeBath ? 1 : 0);
            for (int k = 0; k < reserve; k++)
            {
                RoomType nookType = k == 0 && s.IncludeShop ? RoomType.Shop : RoomType.Bath;
                var one = new List<Vector2Int> { Vector2Int.one };
                var options = new List<(GenRoom parent, CellRect rect, Side side, int row)>();
                if (insideShapes.Contains(Vector2Int.one)) options.AddRange(BranchOptions(L, one, InsideCols));
                if (s.UseZones && outsideShapes.Contains(Vector2Int.one)) options.AddRange(BranchOptions(L, one, OutsideCols));
                if (options.Count > 0)
                {
                    var (parent, rect, side, row) = options[rng.Next(options.Count)];
                    GenRoom b = L.Add(rect);
                    b.Zone = s.UseZones && OutsideCols(rect) ? RoomZone.Outside : RoomZone.Inside;
                    b.ReservedFor = nookType;
                    ConnectSide(parent, b, side, row);
                }
            }

            // --- optional roles decided now, so each gets its own extra side branch (any size; bigger suits the challenge)
            L.WantSecret = rng.NextDouble() < s.SecretChance;
            L.WantChallenge = rng.NextDouble() < s.ChallengeChance;
            int roleBranches = (L.WantSecret ? 1 : 0) + (L.WantChallenge ? 1 : 0);
            for (int k = 0; k < roleBranches; k++)
            {
                RoomType role = k == 0 && L.WantSecret ? RoomType.Secret : RoomType.Challenge;
                var options = BranchOptions(L, insideShapes, InsideCols);
                if (s.UseZones) options.AddRange(BranchOptions(L, outsideShapes, OutsideCols));
                if (options.Count == 0) break;
                var (parent, rect, side, row) = options[rng.Next(options.Count)];
                GenRoom b = L.Add(rect);
                b.Zone = s.UseZones && OutsideCols(rect) ? RoomZone.Outside : RoomZone.Inside;
                b.ReservedFor = role;
                ConnectSide(parent, b, side, row);
            }

            // --- side branches (dead ends), zone rolled first like v1
            for (int guard = 0; L.Rooms.Count < s.TargetRooms && guard < 60; guard++)
            {
                bool wantOutside = s.UseZones && rng.NextDouble() < s.OutsideBranchChance;
                var options = BranchOptions(L, wantOutside ? outsideShapes : insideShapes, wantOutside ? OutsideCols : InsideCols);
                if (options.Count == 0 && s.UseZones)
                {
                    wantOutside = !wantOutside;
                    options = BranchOptions(L, wantOutside ? outsideShapes : insideShapes, wantOutside ? OutsideCols : InsideCols);
                }
                if (options.Count == 0) break;
                var (parent, rect, side, row) = options[rng.Next(options.Count)];
                GenRoom b = L.Add(rect);
                b.Zone = s.UseZones && OutsideCols(rect) ? RoomZone.Outside : RoomZone.Inside;
                ConnectSide(parent, b, side, row);
            }
            return L;
        }

        private static GenRoom PlaceBelow(LayoutV2 L, GenRoom cur, List<Vector2Int> shapes, Func<CellRect, bool> zoneOk, Random rng)
        {
            var options = new List<CellRect>();
            int y = cur.Rect.yMax + 1;
            foreach (var sh in shapes.Distinct())
                for (int x = cur.Rect.x - sh.x + 1; x <= cur.Rect.xMax; x++)
                {
                    var r = new CellRect(x, y, sh.x, sh.y);
                    if (L.IsFree(r) && zoneOk(r)) options.Add(r);
                }
            if (options.Count == 0) return null;
            var rect = options[rng.Next(options.Count)];
            GenRoom n = L.Add(rect);
            // shared columns
            int c0 = Mathf.Max(cur.Rect.x, rect.x), c1 = Mathf.Min(cur.Rect.xMax, rect.xMax);
            int col = rng.Next(c0, c1 + 1);
            var conn = new GenConnection
            {
                A = cur, B = n, SideA = Side.Down,
                CellA = new Vector2Int(col, cur.Rect.yMax), CellB = new Vector2Int(col, rect.y),
            };
            cur.Connections.Add(conn);
            n.Connections.Add(conn);
            return n;
        }

        private static GenRoom PlaceSide(LayoutV2 L, GenRoom cur, int dir, List<Vector2Int> shapes, Func<CellRect, bool> zoneOk, Random rng)
        {
            var options = new List<(CellRect rect, int row)>();
            foreach (var sh in shapes.Distinct())
            {
                int x = dir > 0 ? cur.Rect.xMax + 1 : cur.Rect.x - sh.x;
                for (int y = cur.Rect.y - sh.y + 1; y <= cur.Rect.yMax; y++)
                {
                    var r = new CellRect(x, y, sh.x, sh.y);
                    if (!L.IsFree(r) || !zoneOk(r)) continue;
                    int r0 = Mathf.Max(cur.Rect.y, r.y), r1 = Mathf.Min(cur.Rect.yMax, r.yMax);
                    options.Add((r, rng.Next(r0, r1 + 1)));
                }
            }
            if (options.Count == 0) return null;
            var (rect, row) = options[rng.Next(options.Count)];
            GenRoom n = L.Add(rect);
            ConnectSide(cur, n, dir > 0 ? Side.Right : Side.Left, row);
            return n;
        }

        private static void ConnectSide(GenRoom a, GenRoom b, Side sideFromA, int row)
        {
            var conn = new GenConnection
            {
                A = a, B = b, SideA = sideFromA,
                CellA = new Vector2Int(sideFromA == Side.Right ? a.Rect.xMax : a.Rect.x, row),
                CellB = new Vector2Int(sideFromA == Side.Right ? b.Rect.x : b.Rect.xMax, row),
            };
            a.Connections.Add(conn);
            b.Connections.Add(conn);
        }

        private static List<(GenRoom parent, CellRect rect, Side side, int row)> BranchOptions(
            LayoutV2 L, List<Vector2Int> shapes, Func<CellRect, bool> zoneOk)
        {
            var list = new List<(GenRoom, CellRect, Side, int)>();
            foreach (var parent in L.Rooms)
            {
                if (parent == L.Exit || parent.Reserved) continue;
                foreach (int dir in new[] { -1, 1 })
                foreach (var sh in shapes.Distinct())
                {
                    int x = dir > 0 ? parent.Rect.xMax + 1 : parent.Rect.x - sh.x;
                    for (int y = parent.Rect.y - sh.y + 1; y <= parent.Rect.yMax; y++)
                    {
                        var r = new CellRect(x, y, sh.x, sh.y);
                        if (!L.IsFree(r) || !zoneOk(r)) continue;
                        // connect on the lowest shared row (easiest to walk into)
                        int row = Mathf.Min(parent.Rect.yMax, r.yMax);
                        list.Add((parent, r, dir > 0 ? Side.Right : Side.Left, row));
                    }
                }
            }
            return list;
        }

        // ------------------------------------------------------------------ types

        private static void ComputeDepths(LayoutV2 L)
        {
            foreach (var r in L.Rooms) r.Depth = -1;
            var q = new Queue<GenRoom>();
            L.Start.Depth = 0;
            q.Enqueue(L.Start);
            while (q.Count > 0)
            {
                var r = q.Dequeue();
                foreach (var c in r.Connections)
                {
                    var o = c.Other(r);
                    if (o.Depth >= 0) continue;
                    o.Depth = r.Depth + 1;
                    q.Enqueue(o);
                }
            }
        }

        private static void AssignTypes(LayoutV2 L, LayoutSettingsV2 s, Random rng)
        {
            foreach (var r in L.Rooms) r.Type = RoomType.Combat;
            if (s.MarkShafts)
                foreach (var r in L.Rooms)
                    if (r.OnCriticalPath && r.Rect.h >= 2 && r.Rect.h > r.Rect.w
                        && r.Connections.Any(c => c.SideOf(r) == Side.Up) && r.NextOnPath != null && r.NextOnPath.SideOf(r) == Side.Down)
                        r.Type = RoomType.Shaft;
            L.Start.Type = RoomType.Start;
            L.Exit.Type = RoomType.Exit;

            var deadEnds = L.Rooms.Where(r => !r.OnCriticalPath && r.Connections.Count == 1)
                .OrderByDescending(r => r.Zone == RoomZone.Outside).ThenByDescending(r => r.Depth).ThenBy(_ => rng.Next())
                .ToList();
            // Shop first, so it gets a 1×1 room (shops are always 1×1, a calm nook): a 1×1 dead end, else a 1×1 combat
            // room off the main path, else one on it (a shop you walk through). The generator reserves a 1×1 dead end
            // on shop floors, so the fallbacks are rare.
            bool Small(GenRoom r) => r.Rect.w == 1 && r.Rect.h == 1;
            void PlaceNook(RoomType type)
            {
                GenRoom nook = deadEnds.FirstOrDefault(Small) ??
                               L.Rooms.Where(r => r.Type == RoomType.Combat && Small(r))
                                      .OrderBy(r => r.OnCriticalPath).ThenBy(_ => rng.Next()).FirstOrDefault();
                if (nook != null) { nook.Type = type; deadEnds.Remove(nook); }
            }
            // Branches made for a role get it (if they're still dead ends).
            foreach (var r in L.Rooms.Where(r => r.ReservedFor.HasValue && deadEnds.Contains(r)).ToList())
            {
                r.Type = r.ReservedFor.Value;
                deadEnds.Remove(r);
            }
            bool Has(RoomType t) => L.Rooms.Any(r => r.Type == t);
            if (s.IncludeShop && !Has(RoomType.Shop)) PlaceNook(RoomType.Shop);
            if (s.IncludeBath && !Has(RoomType.Bath)) PlaceNook(RoomType.Bath); // the bath works the same way: a calm 1×1 dead end
            AssignOptionalRoles(L, s, deadEnds, rng);
            if (deadEnds.Count > 0) { deadEnds[0].Type = RoomType.Treasure; deadEnds.RemoveAt(0); }
            else
            {
                // No spare dead end: an off-path combat room, then one on the main path (as before), and only if there
                // are none, an optional room (treasure outranks secret/challenge).
                GenRoom pick = L.Rooms.Where(r => r.Type == RoomType.Combat && !r.OnCriticalPath).OrderBy(_ => rng.Next()).FirstOrDefault()
                            ?? L.Rooms.Where(r => r.Type == RoomType.Combat || r.Type == RoomType.Traversal).OrderBy(_ => rng.Next()).FirstOrDefault()
                            ?? L.Rooms.FirstOrDefault(r => r.Type == RoomType.Secret)
                            ?? L.Rooms.FirstOrDefault(r => r.Type == RoomType.Challenge);
                if (pick != null) pick.Type = RoomType.Treasure;
            }
        }

        /// <summary>
        /// Pacing roles (after treasure/shop/bath have their rooms): spare dead ends may become a CHALLENGE (elite
        /// fight, totem reward) or a SECRET (hidden behind a breakable wall). One room in the middle of the main path
        /// may become a TRAVERSAL breather (no enemies, shinies up high).
        /// </summary>
        private static void AssignOptionalRoles(LayoutV2 L, LayoutSettingsV2 s, List<GenRoom> deadEnds, Random rng)
        {
            // treasure takes deadEnds[0] after this method; leave it alone
            var spare = deadEnds.Skip(1).Where(r => r.Type == RoomType.Combat).ToList();
            bool Has(RoomType t) => L.Rooms.Any(r => r.Type == t);
            if (spare.Count > 0 && L.WantSecret && !Has(RoomType.Secret))
            {
                var secret = spare[rng.Next(spare.Count)];
                secret.Type = RoomType.Secret;
                spare.Remove(secret);
                deadEnds.Remove(secret);
            }
            if (spare.Count > 0 && L.WantChallenge && !Has(RoomType.Challenge))
            {
                // prefer bigger rooms for the elite fight
                var challenge = spare.OrderByDescending(r => r.Rect.w * r.Rect.h).ThenBy(_ => rng.Next()).First();
                challenge.Type = RoomType.Challenge;
                deadEnds.Remove(challenge);
            }
            if (rng.NextDouble() < s.TraversalChance)
            {
                // a main-path combat room from the middle third of the path (not next to start or exit)
                var path = new List<GenRoom>();
                for (GenRoom r = L.Start; r != null && path.Count < 100; r = r.NextOnPath?.Other(r)) { path.Add(r); if (r == L.Exit) break; }
                var middle = path.Where((r, i) => i >= 2 && i <= path.Count - 3 && r.Type == RoomType.Combat).ToList();
                if (middle.Count > 0) middle[rng.Next(middle.Count)].Type = RoomType.Traversal;
            }
        }

        // ------------------------------------------------------------------ templates & door slots

        /// <summary>
        /// Must THIS room be able to reach its door on connection c? Path rooms leave through NextOnPath;
        /// dead-end branches are entered and left the same way, so both ends of a branch link must be reachable.
        /// </summary>
        private static bool NeedsReach(GenRoom r, GenConnection c)
        {
            if (r.OnCriticalPath && c == r.NextOnPath) return true;
            GenRoom o = c.Other(r);
            bool branchLink = !(r.OnCriticalPath && o.OnCriticalPath);
            return branchLink && c.SideOf(r) != Side.Up; // walking back out of a branch
        }

        private static bool AssignTemplates(LayoutV2 L, IList<TemplateInfo> inside, IList<TemplateInfo> outside, Random rng)
        {
            foreach (var c in L.Rooms.SelectMany(r => r.Connections)) c.Slot = -1;
            foreach (var r in L.Rooms) r.Template = null;

            // BFS order from the start so neighbors are mostly assigned before a room picks its template.
            var order = L.Rooms.OrderBy(r => r.Depth).ToList();
            var usedTemplates = new HashSet<object>();
            var usedIdeas = new HashSet<string>();
            foreach (var room in order)
            {
                IList<TemplateInfo> pool = room.Zone == RoomZone.Outside ? outside : inside;
                var candidates = Candidates(room, pool, room.Type).ToList();
                if (candidates.Count == 0 && room.Type == RoomType.Shaft) candidates = Candidates(room, pool, RoomType.Combat).ToList();
                if (candidates.Count == 0) return false;

                // Variety: avoid reusing a template, or repeating a room's idea, on the same floor.
                room.Template = PickWeighted(candidates, rng, t =>
                    t.Weight * (usedTemplates.Contains(t.Source) ? 0.15f : 1f) *
                    (!string.IsNullOrEmpty(t.Idea) && usedIdeas.Contains(t.Idea) ? 0.4f : 1f));
                usedTemplates.Add(room.Template.Source);
                if (!string.IsNullOrEmpty(room.Template.Idea)) usedIdeas.Add(room.Template.Idea);

                // Fix slots for links to already-assigned neighbors.
                foreach (var c in room.Connections)
                {
                    GenRoom o = c.Other(room);
                    if (o.Template == null || c.Slot >= 0) continue;
                    var common = CommonSlots(room, o, c).ToList();
                    if (common.Count == 0) return false;
                    c.Slot = common[rng.Next(common.Count)];
                }

                if (room == L.Exit)
                {
                    var exits = room.Template.Doors
                        .Where(d => d.Side == Side.Down && d.Cell.y == room.Rect.h - 1 && d.Reachable).ToList();
                    var pick = exits[rng.Next(exits.Count)];
                    room.ExitCell = new Vector2Int(room.Rect.x + pick.Cell.x, room.Rect.y + pick.Cell.y);
                    room.ExitSlot = pick.Slot;
                }
            }
            return L.Rooms.SelectMany(r => r.Connections).All(c => c.Slot >= 0);
        }

        private static IEnumerable<TemplateInfo> Candidates(GenRoom room, IList<TemplateInfo> pool, RoomType type)
        {
            foreach (var t in pool)
            {
                if (t.Size.x != room.Rect.w || t.Size.y != room.Rect.h || !t.Allows(type)) continue;
                bool ok = true;
                foreach (var c in room.Connections)
                {
                    GenRoom o = c.Other(room);
                    var mine = t.Slots(c.LocalCellOf(room), c.SideOf(room), NeedsReach(room, c));
                    if (o.Template != null)
                    {
                        var theirs = o.Template.Slots(c.LocalCellOf(o), c.SideOf(o), NeedsReach(o, c));
                        if (!mine.Intersect(theirs).Any()) { ok = false; break; }
                    }
                    else if (!mine.Any()) { ok = false; break; }
                }
                if (ok && room.Type == RoomType.Exit)
                    ok = t.Doors.Any(d => d.Side == Side.Down && d.Cell.y == t.Size.y - 1 && d.Reachable);
                if (ok) yield return t;
            }
        }

        private static IEnumerable<int> CommonSlots(GenRoom r, GenRoom o, GenConnection c) =>
            r.Template.Slots(c.LocalCellOf(r), c.SideOf(r), NeedsReach(r, c))
             .Intersect(o.Template.Slots(c.LocalCellOf(o), c.SideOf(o), NeedsReach(o, c)));

        private static TemplateInfo PickWeighted(List<TemplateInfo> list, Random rng, Func<TemplateInfo, float> weight)
        {
            float total = list.Sum(t => Mathf.Max(0.01f, weight(t)));
            double roll = rng.NextDouble() * total;
            foreach (var t in list)
            {
                roll -= Mathf.Max(0.01f, weight(t));
                if (roll <= 0) return t;
            }
            return list[^1];
        }
    }

    /// <summary>
    /// Where door slots sit inside a cell (in world units from the cell's bottom-left corner). Shared by the room
    /// builder, the runtime and the validator so everything agrees.
    /// </summary>
    public static class DoorGeometry
    {
        public static readonly Vector2 CellSize = new(24f, 16f);
        public const float SideDoorHeight = 3.5f;
        public const float VerticalDoorWidth = 4f;
        public const float Wall = 1f;

        /// <summary>Bottom of a side door's opening, measured from the cell's bottom. Slot 0 = low (floor level).</summary>
        public static float SideDoorBottom(int slot) => Wall + slot * 5f;      // 1, 6, 11
        /// <summary>Left edge of a top/bottom opening, measured from the cell's left. Slot 0 = left.</summary>
        public static float VerticalDoorLeft(int slot) => 3f + slot * 7f;      // 3, 10, 17

        /// <summary>Opening rectangle in the ROOM's local space (origin = room bottom-left), for a door on local cell.</summary>
        public static Rect Opening(DoorInfo d, Vector2Int roomSizeCells)
        {
            float cellLeft = d.Cell.x * CellSize.x;
            float cellBottom = (roomSizeCells.y - 1 - d.Cell.y) * CellSize.y;
            float roomW = roomSizeCells.x * CellSize.x, roomH = roomSizeCells.y * CellSize.y;
            return d.Side switch
            {
                Side.Left => new Rect(0f, cellBottom + SideDoorBottom(d.Slot), Wall, SideDoorHeight),
                Side.Right => new Rect(roomW - Wall, cellBottom + SideDoorBottom(d.Slot), Wall, SideDoorHeight),
                Side.Down => new Rect(cellLeft + VerticalDoorLeft(d.Slot), 0f, VerticalDoorWidth, Wall),
                _ => new Rect(cellLeft + VerticalDoorLeft(d.Slot), roomH - Wall, VerticalDoorWidth, Wall),
            };
        }
    }
}
