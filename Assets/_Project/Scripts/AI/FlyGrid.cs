using System;
using System.Collections.Generic;

namespace Raccooninja
{
    /// <summary>
    /// Flyer navigation (Nov 30): a grid of open-air cells over an area (half-tile cells), with solid boxes grown by the
    /// flyer's radius so a free cell means "its body fits here". Jump-through platforms aren't in it: flyers pass through
    /// them. A* paths (8 directions, no corner cutting) pulled tight with line-of-sight, plus a step-count field for picking
    /// reachable attack spots. Pure logic (no UnityEngine), so it's tested offline (Tools/Tests/FlyNav).
    /// </summary>
    public sealed class FlyGrid
    {
        public const float Cell = 0.5f;
        public readonly float X0, Y0;
        public readonly int W, H;
        private readonly bool[] blocked;

        private FlyGrid(float x0, float y0, int w, int h)
        {
            X0 = x0; Y0 = y0; W = w; H = h;
            blocked = new bool[w * h];
        }

        /// <param name="solids">Solid boxes (xMin, yMin, xMax, yMax), world units. Leave out jump-through platforms.</param>
        /// <param name="radius">The flyer's radius: cells closer than this to a solid are blocked.</param>
        public static FlyGrid Build(float xMin, float yMin, float xMax, float yMax,
                                    IEnumerable<(float x0, float y0, float x1, float y1)> solids, float radius)
        {
            int w = Math.Max(1, (int)Math.Ceiling((xMax - xMin) / Cell));
            int h = Math.Max(1, (int)Math.Ceiling((yMax - yMin) / Cell));
            var g = new FlyGrid(xMin, yMin, w, h);
            // the area's own edge counts as a wall
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                g.CenterOf(x, y, out float cx, out float cy);
                if (cx - radius < xMin || cx + radius > xMax || cy - radius < yMin || cy + radius > yMax) g.blocked[y * w + x] = true;
            }
            foreach (var s in solids)
            {
                int ax = Math.Max(0, (int)Math.Floor((s.x0 - radius - xMin) / Cell));
                int bx = Math.Min(w - 1, (int)Math.Floor((s.x1 + radius - xMin) / Cell));
                int ay = Math.Max(0, (int)Math.Floor((s.y0 - radius - yMin) / Cell));
                int by = Math.Min(h - 1, (int)Math.Floor((s.y1 + radius - yMin) / Cell));
                for (int y = ay; y <= by; y++)
                for (int x = ax; x <= bx; x++)
                {
                    g.CenterOf(x, y, out float cx, out float cy);
                    // distance from the cell centre to the box
                    float dx = Math.Max(0f, Math.Max(s.x0 - cx, cx - s.x1)), dy = Math.Max(0f, Math.Max(s.y0 - cy, cy - s.y1));
                    if (dx * dx + dy * dy < radius * radius) g.blocked[y * w + x] = true;
                }
            }
            return g;
        }

        // ------------------------------------------------------------------ cells

        public void CenterOf(int cx, int cy, out float x, out float y) { x = X0 + (cx + 0.5f) * Cell; y = Y0 + (cy + 0.5f) * Cell; }
        public bool CellOf(float x, float y, out int cx, out int cy)
        {
            cx = (int)Math.Floor((x - X0) / Cell);
            cy = (int)Math.Floor((y - Y0) / Cell);
            return cx >= 0 && cy >= 0 && cx < W && cy < H;
        }
        public bool Free(int cx, int cy) => cx >= 0 && cy >= 0 && cx < W && cy < H && !blocked[cy * W + cx];
        public bool IsFree(float x, float y) => CellOf(x, y, out int cx, out int cy) && Free(cx, cy);

        /// <summary>The free cell centre nearest to a point (searching outward up to <paramref name="maxRing"/> cells).</summary>
        public bool NearestFree(float x, float y, out float fx, out float fy, int maxRing = 10)
        {
            fx = x; fy = y;
            CellOf(x, y, out int cx, out int cy);
            if (Free(cx, cy)) { CenterOf(cx, cy, out fx, out fy); return true; }
            for (int r = 1; r <= maxRing; r++)
            {
                float best = float.MaxValue;
                int bx = 0, by = 0;
                for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue; // the ring only
                    if (!Free(cx + dx, cy + dy)) continue;
                    float d = dx * dx + dy * dy;
                    if (d < best) { best = d; bx = cx + dx; by = cy + dy; }
                }
                if (best < float.MaxValue) { CenterOf(bx, by, out fx, out fy); return true; }
            }
            return false;
        }

        /// <summary>The body fits all along the straight line from a to b.</summary>
        public bool ClearLine(float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            int steps = Math.Max(1, (int)Math.Ceiling(len / (Cell * 0.5f)));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (!IsFree(ax + dx * t, ay + dy * t)) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ search

        private static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] DY = { 0, 0, 1, -1, 1, -1, 1, -1 };
        private static readonly int[] Cost = { 10, 10, 10, 10, 14, 14, 14, 14 };

        private bool CanStep(int x, int y, int k)
        {
            int nx = x + DX[k], ny = y + DY[k];
            if (!Free(nx, ny)) return false;
            return k < 4 || Free(x + DX[k], y) && Free(x, y + DY[k]); // no cutting corners
        }

        /// <summary>Path cost (×10 per cell) from a point to every cell; -1 = unreachable.</summary>
        public int[] CostField(float x, float y)
        {
            var dist = new int[W * H];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            if (!NearestFree(x, y, out float fx, out float fy)) return dist;
            CellOf(fx, fy, out int sx, out int sy);
            var open = new MinHeap();
            dist[sy * W + sx] = 0;
            open.Push(sy * W + sx, 0);
            while (open.Count > 0)
            {
                open.Pop(out int cur, out int d);
                if (d > dist[cur]) continue;
                int cx = cur % W, cy = cur / W;
                for (int k = 0; k < 8; k++)
                {
                    if (!CanStep(cx, cy, k)) continue;
                    int n = (cy + DY[k]) * W + cx + DX[k];
                    int nd = d + Cost[k];
                    if (dist[n] >= 0 && dist[n] <= nd) continue;
                    dist[n] = nd;
                    open.Push(n, nd);
                }
            }
            return dist;
        }

        /// <summary>Cost (×10 per cell) of the cell at a point in a field from <see cref="CostField"/>; -1 if none.</summary>
        public int CostAt(int[] field, float x, float y) =>
            field != null && CellOf(x, y, out int cx, out int cy) ? field[cy * W + cx] : -1;

        /// <summary>
        /// A* from a to b (both snapped to the nearest free cell), pulled tight: the waypoints after the start, ending at b's
        /// cell. False if b can't be reached.
        /// </summary>
        public bool FindPath(float ax, float ay, float bx, float by, List<(float x, float y)> path)
        {
            path.Clear();
            if (!NearestFree(ax, ay, out float sax, out float say) || !NearestFree(bx, by, out float sbx, out float sby)) return false;
            CellOf(sax, say, out int sx, out int sy);
            CellOf(sbx, sby, out int tx, out int ty);
            int start = sy * W + sx, goal = ty * W + tx;
            var g = new Dictionary<int, int> { [start] = 0 };
            var from = new Dictionary<int, int>();
            var open = new MinHeap();
            open.Push(start, H8(sx, sy, tx, ty));
            int expanded = 0;
            bool found = start == goal;
            while (!found && open.Count > 0 && expanded++ < 6000)
            {
                open.Pop(out int cur, out _);
                if (cur == goal) { found = true; break; }
                int cx = cur % W, cy = cur / W, cg = g[cur];
                for (int k = 0; k < 8; k++)
                {
                    if (!CanStep(cx, cy, k)) continue;
                    int nx = cx + DX[k], ny = cy + DY[k], n = ny * W + nx, ng = cg + Cost[k];
                    if (g.TryGetValue(n, out int old) && old <= ng) continue;
                    g[n] = ng;
                    from[n] = cur;
                    open.Push(n, ng + H8(nx, ny, tx, ty));
                }
            }
            if (!found && !g.ContainsKey(goal)) return false;

            // cells back from the goal, then keep only the corners (line of sight between kept points)
            var cells = new List<int>();
            for (int c = goal; ; c = from[c]) { cells.Add(c); if (c == start || !from.ContainsKey(c)) break; }
            cells.Reverse();
            float px = ax, py = ay;
            int i = 0;
            while (i < cells.Count - 1)
            {
                int j = cells.Count - 1;
                while (j > i + 1)
                {
                    CenterOf(cells[j] % W, cells[j] / W, out float jx, out float jy);
                    if (ClearLine(px, py, jx, jy)) break;
                    j--;
                }
                CenterOf(cells[j] % W, cells[j] / W, out float wx, out float wy);
                path.Add((wx, wy));
                px = wx; py = wy;
                i = j;
            }
            if (path.Count == 0) path.Add((sbx, sby));
            return true;
        }

        private static int H8(int ax, int ay, int bx, int by)
        {
            int dx = Math.Abs(ax - bx), dy = Math.Abs(ay - by);
            return 10 * Math.Max(dx, dy) + 4 * Math.Min(dx, dy);
        }

        /// <summary>A tiny binary min-heap of (cell, priority).</summary>
        private sealed class MinHeap
        {
            private readonly List<(int item, int pri)> h = new();
            public int Count => h.Count;
            public void Push(int item, int pri)
            {
                h.Add((item, pri));
                int i = h.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (h[p].pri <= h[i].pri) break;
                    (h[p], h[i]) = (h[i], h[p]);
                    i = p;
                }
            }
            public void Pop(out int item, out int pri)
            {
                (item, pri) = h[0];
                h[0] = h[h.Count - 1];
                h.RemoveAt(h.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, r = l + 1, m = i;
                    if (l < h.Count && h[l].pri < h[m].pri) m = l;
                    if (r < h.Count && h[r].pri < h[m].pri) m = r;
                    if (m == i) break;
                    (h[m], h[i]) = (h[i], h[m]);
                    i = m;
                }
            }
        }
    }
}
