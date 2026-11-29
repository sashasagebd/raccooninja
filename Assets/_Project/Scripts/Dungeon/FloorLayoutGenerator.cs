using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Raccooninja
{
    /// <summary>(Append new types at the end: templates store their allowed types as bits.)</summary>
    public enum RoomType { Start, Combat, Treasure, Shop, Exit, Boss, Shaft, Bath, Traversal, Challenge, Secret, Corridor }

    public static class RoomTypes
    {
        /// <summary>
        /// Which template type a room type borrows: newer types reuse existing templates, so old room prefabs (which
        /// store their allowed types as bits) keep working. Bath → shop nooks; Traversal/Challenge → combat rooms;
        /// Secret → treasure rooms.
        /// </summary>
        public static RoomTypeMask Bit(RoomType t) => (RoomTypeMask)(1 << (int)t);

        public static RoomType TemplateType(RoomType t) => t switch
        {
            RoomType.Bath => RoomType.Shop,
            RoomType.Traversal or RoomType.Challenge => RoomType.Combat,
            RoomType.Secret => RoomType.Treasure,
            _ => t,
        };
    }

    [Flags]
    public enum RoomTypeMask
    {
        None = 0,
        Start = 1 << (int)RoomType.Start,
        Combat = 1 << (int)RoomType.Combat,
        Treasure = 1 << (int)RoomType.Treasure,
        Shop = 1 << (int)RoomType.Shop,
        Exit = 1 << (int)RoomType.Exit,
        Boss = 1 << (int)RoomType.Boss,
        Shaft = 1 << (int)RoomType.Shaft,
        Bath = 1 << (int)RoomType.Bath,
        Traversal = 1 << (int)RoomType.Traversal,
        Challenge = 1 << (int)RoomType.Challenge,
        Secret = 1 << (int)RoomType.Secret,
        All = Start | Combat | Treasure | Shop | Exit | Boss | Shaft | Bath | Traversal | Challenge | Secret,
    }

    /// <summary>Inside = within the trunk columns (or everywhere when zones are off). Outside = leafy exterior.</summary>
    public enum RoomZone { Inside, Outside }

    /// <summary>Shape settings for one floor's layout. Built from a FloorConfig.</summary>
    public struct LayoutSettings
    {
        public int Width, Height, TargetRooms;
        public bool IncludeShop;
        /// <summary>Chance per critical-path step to drop a row (Canopy ≈ 0.4, Trunk ≈ 0.6).</summary>
        public float DownChance;
        /// <summary>Max sideways steps in one row before forcing a drop.</summary>
        public int MaxSidewaysSteps;
        /// <summary>When true, columns outside [InsideMin, InsideMax] are "outside the trunk".</summary>
        public bool UseZones;
        public int InsideMin, InsideMax;
        /// <summary>Chance to accept a branch room that would land outside (controls outcrop share).</summary>
        public float OutsideBranchChance;
        /// <summary>Mark critical-path rooms entered from above and exited below as Shaft rooms.</summary>
        public bool MarkShafts;

        public static LayoutSettings Default(int width, int height, int targetRooms, bool includeShop) => new()
        {
            Width = width, Height = height, TargetRooms = targetRooms, IncludeShop = includeShop,
            DownChance = 0.4f, MaxSidewaysSteps = 3,
            UseZones = false, InsideMin = 0, InsideMax = width - 1,
            OutsideBranchChance = 1f, MarkShafts = false,
        };
    }

    [Flags]
    public enum Side { None = 0, Up = 1, Down = 2, Left = 4, Right = 8, All = Up | Down | Left | Right }

    public static class SideUtil
    {
        public static readonly Side[] Each = { Side.Up, Side.Down, Side.Left, Side.Right };

        /// <summary>Grid offsets. Row 0 is the TOP of the floor; rows increase going down.</summary>
        public static Vector2Int Offset(Side s) => s switch
        {
            Side.Up => new Vector2Int(0, -1),
            Side.Down => new Vector2Int(0, 1),
            Side.Left => new Vector2Int(-1, 0),
            Side.Right => new Vector2Int(1, 0),
            _ => Vector2Int.zero,
        };

        public static Side Opposite(Side s) => s switch
        {
            Side.Up => Side.Down,
            Side.Down => Side.Up,
            Side.Left => Side.Right,
            Side.Right => Side.Left,
            _ => Side.None,
        };
    }

    public class RoomNode
    {
        public Vector2Int Cell;
        public RoomType Type = RoomType.Combat;
        public Side Connections;
        public bool OnCriticalPath;
        public RoomZone Zone = RoomZone.Inside;
        public int Depth; // steps from the start room

        public int ConnectionCount
        {
            get { int n = 0; foreach (var s in SideUtil.Each) if ((Connections & s) != 0) n++; return n; }
        }
    }

    public class FloorLayout
    {
        public int Width, Height;
        public readonly Dictionary<Vector2Int, RoomNode> Rooms = new();
        public RoomNode Start, Exit;

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;

        public RoomNode Add(Vector2Int cell)
        {
            var node = new RoomNode { Cell = cell };
            Rooms[cell] = node;
            return node;
        }

        public static void Connect(RoomNode a, RoomNode b)
        {
            Vector2Int d = b.Cell - a.Cell;
            Side s = SideUtil.Each.First(x => SideUtil.Offset(x) == d);
            a.Connections |= s;
            b.Connections |= SideUtil.Opposite(s);
        }
    }

    /// <summary>
    /// Spelunky-style layout: a critical path from a top-row start that only moves sideways or down,
    /// ending in an Exit room on the bottom row, plus sideways dead-end branches up to the room count.
    /// No Unity scene dependencies, so it's easy to unit test.
    /// </summary>
    public static class FloorLayoutGenerator
    {
        public static FloorLayout Generate(int width, int height, int targetRooms, bool includeShop, Random rng) =>
            Generate(LayoutSettings.Default(width, height, targetRooms, includeShop), rng);

        public static FloorLayout Generate(LayoutSettings settings, Random rng)
        {
            int width = Mathf.Max(2, settings.Width);
            int height = Mathf.Max(1, settings.Height);
            int targetRooms = settings.TargetRooms;
            var layout = new FloorLayout { Width = width, Height = height };

            int insideMin = 0, insideMax = width - 1;
            if (settings.UseZones)
            {
                insideMin = Mathf.Clamp(settings.InsideMin, 0, width - 1);
                insideMax = Mathf.Clamp(settings.InsideMax, insideMin, width - 1);
            }
            bool IsInside(int x) => x >= insideMin && x <= insideMax;
            int maxSideways = Mathf.Max(0, settings.MaxSidewaysSteps);

            // --- Critical path (always inside the trunk) ---
            var cell = new Vector2Int(rng.Next(insideMin, insideMax + 1), 0);
            RoomNode current = layout.Add(cell);
            current.OnCriticalPath = true;
            layout.Start = current;
            int dir = rng.Next(2) == 0 ? -1 : 1;
            int horizontalSteps = 0;
            // Reserve ~25% of the rooms for side branches (treasure/shop live in dead ends).
            int pathBudget = Mathf.Max(height, targetRooms - Mathf.Max(1, targetRooms / 4));

            while (true)
            {
                int rowsLeft = height - 1 - current.Cell.y;
                bool overBudget = layout.Rooms.Count + rowsLeft >= pathBudget; // keep the path within budget
                bool goDown = overBudget || rng.NextDouble() < settings.DownChance || horizontalSteps >= maxSideways;
                Vector2Int next = current.Cell + new Vector2Int(dir, 0);
                if (!goDown && (!layout.InBounds(next) || !IsInside(next.x) || layout.Rooms.ContainsKey(next)))
                    goDown = true;

                if (goDown)
                {
                    next = current.Cell + Vector2Int.up; // +y = one row lower
                    if (!layout.InBounds(next))
                    {
                        layout.Exit = current;
                        break;
                    }
                    dir = rng.Next(2) == 0 ? -1 : 1;
                    horizontalSteps = 0;
                }
                else horizontalSteps++;

                RoomNode n = layout.Add(next);
                n.OnCriticalPath = true;
                FloorLayout.Connect(current, n);
                current = n;
            }

            // Exit needs a hole in the floor to drop to the next level.
            layout.Exit.Connections |= Side.Down;

            // --- Side branches (dead ends) ---
            // Each new side room first rolls its zone: outside (leafy outcrop) with OutsideBranchChance,
            // otherwise inside. If that zone has no free spot, it falls back to the other zone.
            while (layout.Rooms.Count < targetRooms)
            {
                var spots = new List<(RoomNode parent, Vector2Int cell)>();
                foreach (RoomNode r in layout.Rooms.Values)
                {
                    if (r == layout.Exit) continue;
                    foreach (Side side in new[] { Side.Left, Side.Right })
                    {
                        Vector2Int c = r.Cell + SideUtil.Offset(side);
                        if (layout.InBounds(c) && !layout.Rooms.ContainsKey(c)) spots.Add((r, c));
                    }
                }
                if (spots.Count == 0) break;

                bool wantOutside = settings.UseZones && rng.NextDouble() < settings.OutsideBranchChance;
                var preferred = spots.Where(sp => IsInside(sp.cell.x) != wantOutside).ToList();
                var pool = preferred.Count > 0 ? preferred : spots;
                var pick = pool[rng.Next(pool.Count)];
                FloorLayout.Connect(pick.parent, layout.Add(pick.cell));
            }

            foreach (var r in layout.Rooms.Values)
                r.Zone = IsInside(r.Cell.x) ? RoomZone.Inside : RoomZone.Outside;

            ComputeDepths(layout);
            AssignTypes(layout, settings.IncludeShop, settings.MarkShafts, rng);
            return layout;
        }

        /// <summary>Linear boss floor: start → boss → exit, straight down.</summary>
        public static FloorLayout GenerateBoss(int width, Random rng)
        {
            var layout = new FloorLayout { Width = Mathf.Max(1, width), Height = 3 };
            int x = rng.Next(layout.Width);
            var start = layout.Add(new Vector2Int(x, 0));
            var boss = layout.Add(new Vector2Int(x, 1));
            var exit = layout.Add(new Vector2Int(x, 2));
            FloorLayout.Connect(start, boss);
            FloorLayout.Connect(boss, exit);
            exit.Connections |= Side.Down;
            start.Type = RoomType.Start;
            boss.Type = RoomType.Boss;
            exit.Type = RoomType.Exit;
            foreach (var r in layout.Rooms.Values) r.OnCriticalPath = true;
            layout.Start = start;
            layout.Exit = exit;
            ComputeDepths(layout);
            return layout;
        }

        private static void ComputeDepths(FloorLayout layout)
        {
            foreach (var r in layout.Rooms.Values) r.Depth = -1;
            var queue = new Queue<RoomNode>();
            layout.Start.Depth = 0;
            queue.Enqueue(layout.Start);
            while (queue.Count > 0)
            {
                RoomNode r = queue.Dequeue();
                foreach (Side s in SideUtil.Each)
                {
                    if ((r.Connections & s) == 0) continue;
                    if (!layout.Rooms.TryGetValue(r.Cell + SideUtil.Offset(s), out RoomNode n) || n.Depth >= 0) continue;
                    n.Depth = r.Depth + 1;
                    queue.Enqueue(n);
                }
            }
        }

        private static void AssignTypes(FloorLayout layout, bool includeShop, bool markShafts, Random rng)
        {
            foreach (var r in layout.Rooms.Values) r.Type = RoomType.Combat;

            // Shafts: critical-path rooms you drop into from above and leave through the floor.
            if (markShafts)
            {
                // Walk straight down each column; mark pass-through rooms as shafts, max 3 in a row
                // (the room after a run of 3 stays a normal combat room as a breather).
                const Side vertical = Side.Up | Side.Down;
                const int maxRun = 3;
                for (int x = 0; x < layout.Width; x++)
                {
                    int run = 0;
                    for (int y = 0; y < layout.Height; y++)
                    {
                        bool pass = layout.Rooms.TryGetValue(new Vector2Int(x, y), out RoomNode r)
                                    && r.OnCriticalPath && (r.Connections & vertical) == vertical;
                        if (!pass) { run = 0; continue; }
                        if (run < maxRun) { r.Type = RoomType.Shaft; run++; }
                        else run = 0;
                    }
                }
            }

            layout.Start.Type = RoomType.Start;
            layout.Exit.Type = RoomType.Exit;

            // Dead ends off the critical path → treasure, then shop. Prefer outside (leafy outcrops), then deepest.
            var deadEnds = layout.Rooms.Values
                .Where(r => !r.OnCriticalPath && r.ConnectionCount == 1)
                .OrderByDescending(r => r.Zone == RoomZone.Outside)
                .ThenByDescending(r => r.Depth).ThenBy(_ => rng.Next())
                .ToList();

            if (deadEnds.Count > 0) { deadEnds[0].Type = RoomType.Treasure; deadEnds.RemoveAt(0); }
            else
            {
                // No branches: put the treasure mid-path instead.
                var mid = layout.Rooms.Values.Where(r => r.Type == RoomType.Combat).ToList();
                if (mid.Count > 0) mid[rng.Next(mid.Count)].Type = RoomType.Treasure;
            }

            if (includeShop && deadEnds.Count > 0) deadEnds[0].Type = RoomType.Shop;
        }
    }
}
