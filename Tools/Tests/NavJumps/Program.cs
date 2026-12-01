// Jump audit: builds every room's NavGraph the way the game does (colliders baked like RoomTools.Bake), then flies
// every jump edge each walking enemy may use with the game's own launch math (NavJump.Solve) and a simple box
// physics step. Reports jumps that bump into something or come down on the wrong surface (an enemy would retry
// them forever, the Nov 29 "rat keeps jumping into the stump" bug).
// Usage (from this folder): python3 export.py > rooms.txt && DOTNET_ROLL_FORWARD=Major dotnet run -c Release [room-filter] [-v]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Raccooninja;

static class Program
{
    record Enemy(string Name, float W, float H, NavProfile Nav);

    // From the Enemy_*.prefab root colliders × scale, and their navProfile (gravity scale 3 for all of them).
    static readonly Enemy[] Enemies =
    {
        new("RoninRat", 0.9f, 0.9f, Prof(5f, 6f)),
        new("Termite", 1.08f, 1.08f, Prof(3.2f, 4.5f)),
        new("Beetle", 1.3f, 0.8f, Prof(2.5f, 4.5f)),
        new("Pillbug", 1.4f, 0.8f, Prof(2.5f, 4.5f)),
        new("Mantis", 0.9f, 1.5f, Prof(4.5f, 6f)),
        new("Spider", 2.6f, 1.3f, Prof(5f, 7f)),
        new("Brute", 2.6f, 2.4f, Prof(2f, 4f)),
        new("Shrike", 0.9f, 1.0f, Prof(4.5f, 6f)),     // Dec 2026 duelists
        new("AssassinBug", 0.8f, 0.9f, Prof(4f, 6f)),
        new("Stag", 1.6f, 1.4f, Prof(2f, 4f)),
    };
    static NavProfile Prof(float up, float gap) => new NavProfile { canDrop = true, maxJumpUp = up, maxJumpGap = gap };

    const float Gravity = 9.81f * 3f, Dt = 0.02f;

    struct Box { public float x0, y0, x1, y1; public bool oneWay, bounce; }

    static int Main(string[] args)
    {
        string filter = args.FirstOrDefault(a => !a.StartsWith("-"));
        if (args.Contains("-down")) return DownAudit(filter, args.Contains("-v"));
        bool verbose = args.Contains("-v");
        var lines = File.ReadAllLines("rooms.txt");
        double totalMs = 0, worstMs = 0;
        int totalEdges = 0, totalFails = 0, totalExcluded = 0, totalShifted = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            if (!lines[i].StartsWith("ROOM ")) continue;
            var head = lines[i].Split(' ');
            string name = head[1];
            int W = int.Parse(head[2]), H = int.Parse(head[3]);
            var rows = lines.Skip(i + 1).Take(H).ToArray();
            if (filter != null && !name.Contains(filter)) continue;
            var boxes = Bake(rows, W, H);
            var solids = boxes.Select(b => new NavBox(b.x0, b.y0, b.x1, b.y1, b.oneWay, b.bounce)).ToList();
            var g = NavGraph.Build(solids, H - 1.5f);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int planned = 0;
            foreach (var en in Enemies)
            foreach (var e in g.Edges)
                if (e.Kind == NavEdgeKind.Jump && en.Nav.Allows(e)) { g.PlanFor(e, en.W / 2f, en.H / 2f, Gravity, Dt); planned++; }
            sw.Stop();
            totalMs += sw.Elapsed.TotalMilliseconds;
            worstMs = Math.Max(worstMs, sw.Elapsed.TotalMilliseconds / Math.Max(1, Enemies.Length));
            var fails = new List<string>();
            var excluded = new List<string>();
            foreach (var en in Enemies)
            foreach (var e in g.Edges)
            {
                if (e.Kind != NavEdgeKind.Jump || !en.Nav.Allows(e)) continue;
                totalEdges++;
                var A = g.Surfaces[e.From]; var B = g.Surfaces[e.To];
                string label = $"{en.Name,-8} jump ({e.TakeoffX:0.0},{A.y:0.0}) → ({e.LandingX:0.0},{B.y:0.0}) climb {e.Climb:0.0}";
                float hw = en.W / 2f, hh = en.H / 2f;
                if (!g.JumpFeasible(e, hw, hh, Gravity, Dt)) { totalExcluded++; excluded.Add("  " + label); continue; }
                // The game walks to within 0.15 of the takeoff, then plans from where it actually stands. Re-fly each
                // planned arc with a separate sim (no planning margin) to make sure it really lands.
                var plan = g.PlanFor(e, hw, hh, Gravity, Dt);
                if (plan.takeoffX != e.TakeoffX || plan.landX != e.LandingX) totalShifted++;
                foreach (float off in new[] { 0f, -0.15f, 0.15f })
                {
                    float x = plan.takeoffX + off, y = A.y + hh;
                    if (!A.ContainsX(x) || !NavJump.Plan(g, e, x, y, plan.landX, hw, hh, Gravity, Dt, out float vx, out float vy)) continue;
                    string r = Fly(g, boxes, en, e, x, vx, vy);
                    if (r == null) continue;
                    totalFails++;
                    fails.Add($"  {label}: {r} (takeoff {off:+0.00;-0.00;±0})");
                    break;
                }
            }
            Console.WriteLine($"{name}: {(fails.Count == 0 ? "ok" : fails.Count + " bad jump(s)")}" +
                              (excluded.Count > 0 ? $", {excluded.Count} jump(s) left out (no clean arc)" : ""));
            foreach (var f in fails) Console.WriteLine(f);
            if (verbose)
            {
                foreach (var f in excluded) Console.WriteLine(f + ": left out");
                if (args.Contains("-why"))
                    foreach (var en in Enemies)
                    foreach (var e in g.Edges)
                    {
                        if (e.Kind != NavEdgeKind.Jump || !en.Nav.Allows(e) || g.JumpFeasible(e, en.W / 2f, en.H / 2f, Gravity, Dt)) continue;
                        var A = g.Surfaces[e.From]; var B = g.Surfaces[e.To];
                        float hw = en.W / 2f, hh = en.H / 2f, x = e.TakeoffX, y = A.y + hh, toY = B.y + hh + 0.02f;
                        Console.WriteLine($"  why {en.Name} ({e.TakeoffX:0.0},{A.y:0.0})→({e.LandingX:0.0},{B.y:0.0}):");
                        foreach (float extra in new[] { 0.3f, 1f, 2f, 3.5f, 5f })
                        {
                            float apex = Math.Max(y, toY) + extra;
                            float vy = (float)Math.Sqrt(2f * Gravity * (apex - y));
                            float t = vy / Gravity + (float)Math.Sqrt(2f * Math.Max(0.01f, apex - toY) / Gravity);
                            float vx = (e.LandingX - x) / Math.Max(0.1f, t);
                            Console.WriteLine($"     +{extra}: vx {vx:0.0} → {Fly(g, boxes, en, e, x, vx, vy) ?? "lands"}");
                        }
                    }
                foreach (var sf in g.Surfaces) Console.WriteLine($"    surface {sf.Id}: x {sf.xMin}..{sf.xMax} y {sf.y}");
            }
        }
        Console.WriteLine($"\n{totalEdges} jumps checked: {totalFails} bad, {totalExcluded} left out of routes (no clean arc), {totalShifted} use a moved takeoff/landing for the body size.");
        Console.WriteLine($"Planning time: {totalMs:0} ms for all rooms × enemies; worst room ≈ {worstMs:0.0} ms per enemy type (paid once, the first time it plans there).");
        return totalFails == 0 ? 0 : 1;
    }

    /// <summary>
    /// Going down: for every walking enemy, every pair of surfaces A above B that the player could fall from A to
    /// (B is lower and some route of plain falling exists for a body ignoring the AI) but the enemy's graph has no path.
    /// Simplified: lists surface pairs with no path down, per enemy, so stranded ledges show up.
    /// </summary>
    static int DownAudit(string filter, bool verbose)
    {
        var lines = File.ReadAllLines("rooms.txt");
        int total = 0, rooms = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            if (!lines[i].StartsWith("ROOM ")) continue;
            var head = lines[i].Split(' ');
            string name = head[1];
            int W = int.Parse(head[2]), H = int.Parse(head[3]);
            var rows = lines.Skip(i + 1).Take(H).ToArray();
            if (filter != null && !name.Contains(filter)) continue;
            var boxes = Bake(rows, W, H);
            var g = NavGraph.Build(boxes.Select(b => new NavBox(b.x0, b.y0, b.x1, b.y1, b.oneWay, b.bounce)).ToList(), H - 1.5f);
            var en = Enemies[0]; // Ronin Rat: the most agile walker (if it can't, nobody can)
            var stuck = new List<string>();
            foreach (var A in g.Surfaces)
            {
                // the lowest surface reachable by a plain fall from either end (or through a plank)
                var below = g.Surfaces.Where(B => B.y < A.y - 0.3f).ToList();
                if (below.Count == 0) continue;
                bool anyDown = below.Any(B =>
                {
                    var path = g.FindPath(A.Id, (A.xMin + A.xMax) / 2f, B.Id, en.Nav,
                                          e => e.Kind != NavEdgeKind.Jump || g.JumpFeasible(e, en.W / 2f, en.H / 2f, Gravity, Dt));
                    return path != null;
                });
                if (!anyDown)
                    stuck.Add($"  surface {A.Id} x {A.xMin}..{A.xMax} y {A.y}: no way down ({below.Count} lower surfaces)");
            }
            if (stuck.Count > 0 || verbose)
            {
                Console.WriteLine($"{name}: {(stuck.Count == 0 ? "ok" : stuck.Count + " stranded")}");
                foreach (var s in stuck) Console.WriteLine(s);
                if (verbose) foreach (var e in g.Edges.Where(e => e.Kind != NavEdgeKind.Jump || e.Rise < 0))
                    Console.WriteLine($"    {e.Kind} {e.From}→{e.To} ({e.TakeoffX:0.0}→{e.LandingX:0.0}) rise {e.Rise:0.0}");
            }
            total += stuck.Count; rooms++;
        }
        Console.WriteLine($"\n{rooms} rooms: {total} surfaces with no way down for the Ronin Rat.");
        return 0;
    }

    /// <summary>Fly one jump. Null = landed on the target surface; otherwise what went wrong.</summary>
    static string Fly(NavGraph g, List<Box> boxes, Enemy en, NavEdge e, float x, float vx, float vy)
    {
        var A = g.Surfaces[e.From];
        float hw = en.W / 2f, hh = en.H / 2f;
        float y = A.y + hh;
        if (boxes.Any(b => !b.oneWay && Overlap(b, x, y, hw, hh))) return null; // can't stand there anyway
        for (float t = 0f; t < 2.5f; t += Dt)
        {
            float prevFeet = y - hh;
            vy -= Gravity * Dt;
            x += vx * Dt;
            y += vy * Dt;
            float feet = y - hh;
            foreach (var b in boxes)
            {
                if (b.oneWay)
                {
                    if (vy <= 0f && prevFeet >= b.y1 - 0.02f && feet < b.y1 && x + hw > b.x0 + 0.05f && x - hw < b.x1 - 0.05f)
                        return Landed(g, e, x, b.y1, "plank");
                    continue;
                }
                if (!Overlap(b, x, y, hw, hh)) continue;
                if (vy <= 0f && prevFeet >= b.y1 - 0.1f)
                    return b.bounce ? $"lands on a mushroom at ({x:0.0},{b.y1:0.0})" : Landed(g, e, x, b.y1, "");
                return $"bumps a block ({b.x0:0.#}..{b.x1:0.#}, {b.y0:0.#}..{b.y1:0.#}) at ({x:0.0},{y:0.0}), going {(vy > 0 ? "up" : "down")}";
            }
        }
        return "still in the air after 2.5 s";
    }

    static string Landed(NavGraph g, NavEdge e, float x, float topY, string what)
    {
        int s = g.SurfaceAt(x, topY);
        if (s == e.To) return null;
        return s < 0 ? $"lands at ({x:0.0},{topY:0.0}) on no surface {what}" : $"lands on surface {s} at ({x:0.0},{topY:0.0}) instead {what}";
    }

    static bool Overlap(Box b, float x, float y, float hw, float hh)
    {
        const float tol = 0.05f; // rounded body corners slide over tiny overlaps
        return Math.Min(x + hw, b.x1) - Math.Max(x - hw, b.x0) > tol && Math.Min(y + hh, b.y1) - Math.Max(y - hh, b.y0) > tol;
    }

    // ---- colliders, like RoomTools.Bake: solids merged rows first then upward; leaf platforms, planks: top half
    static List<Box> Bake(string[] rowsTopFirst, int W, int H)
    {
        char At(int x, int y) => rowsTopFirst[H - 1 - y][x];
        var solid = new bool[W, H]; var plat = new bool[W, H]; var plank = new bool[W, H]; var mush = new bool[W, H]; var trap = new bool[W, H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            char c = At(x, y);
            bool ring = x == 0 || y == 0 || x == W - 1 || y == H - 1;
            if ("#=^BWL".IndexOf(c) >= 0 || (ring && c == ' ')) solid[x, y] = true; // doors are sealed during a fight
            else if (c == '-') plat[x, y] = true;
            else if (c == '_' || c == '+') plank[x, y] = true;
            else if (c == 'M') mush[x, y] = true;
            else if (c == 'T') trap[x, y] = true;
        }
        var list = new List<Box>();
        foreach (var r in Merge(solid, W, H, false)) list.Add(r);
        foreach (var r in Merge(plat, W, H, true)) list.Add(new Box { x0 = r.x0, x1 = r.x1, y0 = r.y0 + 0.5f, y1 = r.y1 });
        foreach (var r in Merge(mush, W, H, true)) { var b = r; b.bounce = true; list.Add(b); }
        foreach (var r in Merge(trap, W, H, true)) list.Add(r);
        foreach (var r in Merge(plank, W, H, true)) list.Add(new Box { x0 = r.x0, x1 = r.x1, y0 = r.y0 + 0.5f, y1 = r.y1, oneWay = true });
        return list;
    }

    static List<Box> Merge(bool[,] filled, int w, int h, bool rowsOnly)
    {
        var used = new bool[w, h];
        var result = new List<Box>();
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (!filled[x, y] || used[x, y]) continue;
            int x1 = x;
            while (x1 + 1 < w && filled[x1 + 1, y] && !used[x1 + 1, y]) x1++;
            int y1 = y;
            if (!rowsOnly)
                while (y1 + 1 < h && Enumerable.Range(x, x1 - x + 1).All(i => filled[i, y1 + 1] && !used[i, y1 + 1])) y1++;
            for (int i = x; i <= x1; i++)
            for (int j = y; j <= y1; j++) used[i, j] = true;
            result.Add(new Box { x0 = x, y0 = y, x1 = x1 + 1, y1 = y1 + 1 });
        }
        return result;
    }
}
