using System;
using System.Collections.Generic;

namespace Raccooninja
{
    /// <summary>Axis-aligned box in world units (pure C#, no Unity types, so the graph can be unit-tested).</summary>
    public struct NavBox
    {
        public float xMin, yMin, xMax, yMax;
        /// <summary>A jump-through plank: solid only to something coming down onto it from above.</summary>
        public bool oneWay;
        /// <summary>A bounce pad (mushroom): landing on it throws you, so a jump must not end there.</summary>
        public bool bounce;
        public NavBox(float xMin, float yMin, float xMax, float yMax, bool oneWay = false, bool bounce = false)
        { this.xMin = xMin; this.yMin = yMin; this.xMax = xMax; this.yMax = yMax; this.oneWay = oneWay; this.bounce = bounce; }
    }

    /// <summary>A walkable top edge: the floor or a platform.</summary>
    public class NavSurface
    {
        public int Id;
        public float xMin, xMax, y;
        /// <summary>Parts of this surface that are jump-through planks (Down drops through them).</summary>
        public readonly List<(float a, float b)> OneWaySpans = new();
        public float Width => xMax - xMin;
        public bool ContainsX(float x, float pad = 0f) => x >= xMin - pad && x <= xMax + pad;
    }

    /// <summary>DropThrough (Dec 2): step down through a jump-through plank (TakeoffX = LandingX).</summary>
    public enum NavEdgeKind { Drop, Jump, Ramp, DropThrough }

    /// <summary>A walkable jump-through ramp (stair tiles), from one end to the other (world units).</summary>
    public struct NavRamp
    {
        public float x0, y0, x1, y1;
        public NavRamp(float x0, float y0, float x1, float y1) { this.x0 = x0; this.y0 = y0; this.x1 = x1; this.y1 = y1; }
    }

    /// <summary>A way to get from one surface to another.</summary>
    public class NavEdge
    {
        public int From, To;
        public NavEdgeKind Kind;
        /// <summary>X on the From surface where the move starts (drops: the edge you walk off).</summary>
        public float TakeoffX;
        /// <summary>X on the To surface where you land.</summary>
        public float LandingX;
        /// <summary>To.y − From.y (negative = going down).</summary>
        public float Rise;
        /// <summary>Horizontal distance covered in the air.</summary>
        public float Gap;
        /// <summary>How high above the takeoff surface the jump has to get: the rise, or the top of anything in the way
        /// (a stump, a post, a ledge corner) if that's higher. A profile can only use jumps it can climb this high.</summary>
        public float Climb;
        /// <summary>The thing in the way (stump, post, stalk): its top and x-range. Top = -∞ if nothing is in the way.
        /// The launch uses it to make sure the whole body (not just the arc's peak) clears it.</summary>
        public float ObstacleY = float.NegativeInfinity, ObstacleX0, ObstacleX1;
    }

    /// <summary>What an enemy is able to do. Edges outside its abilities are ignored when it plans a path.</summary>
    [Serializable]
    public struct NavProfile
    {
        public bool canDrop;
        public float maxDrop;
        public float maxJumpUp;
        public float maxJumpGap;

        public bool CanNavigate => canDrop || maxJumpUp > 0f;

        public bool Allows(NavEdge e) => e.Kind switch
        {
            NavEdgeKind.Ramp => true, // anything that walks can walk a ramp
            NavEdgeKind.Drop or NavEdgeKind.DropThrough => canDrop && -e.Rise <= (maxDrop > 0f ? maxDrop : float.MaxValue),
            _ => maxJumpUp > 0f && Math.Max(e.Rise, e.Climb) <= maxJumpUp && e.Gap <= maxJumpGap,
        };
    }

    /// <summary>
    /// Platform graph for one area (a room): surfaces + drop/jump edges, and path finding over it.
    /// Solid platforms aren't one-way, so a jump up must take off from a spot NOT underneath the target.
    /// </summary>
    public class NavGraph
    {
        public readonly List<NavSurface> Surfaces = new();
        public readonly List<NavEdge> Edges = new();
        /// <summary>The colliders the graph was built from (the jump planner flies arcs against them).</summary>
        public readonly List<NavBox> Solids = new();
        private readonly List<List<NavEdge>> outgoing = new();
        private readonly Dictionary<(NavEdge, int, int), JumpPlan> jumpPlans = new();

        /// <summary>Where a body of a given size takes off and lands for a jump (ok = false: it has no clean arc).</summary>
        public struct JumpPlan { public bool ok; public float takeoffX, landX; }

        /// <summary>
        /// The takeoff and landing spots for a body this size (cached per size). The edge's own spots suit a body about
        /// 1 wide; a wider one (Spider, Brute) or one coming down next to a stump needs to start further back or land
        /// further in. Tries shifts of up to 3 units in all and keeps the smallest that flies clean. Jumps with no
        /// clean arc (a platform overhead, a post in the way) are left out of that enemy's routes.
        /// </summary>
        public JumpPlan PlanFor(NavEdge e, float halfWidth, float halfHeight, float gravity, float dt)
        {
            if (e.Kind != NavEdgeKind.Jump) return new JumpPlan { ok = true, takeoffX = e.TakeoffX, landX = e.LandingX };
            var key = (e, (int)Math.Round(halfWidth * 100f), (int)Math.Round(halfHeight * 100f));
            if (jumpPlans.TryGetValue(key, out var plan)) return plan;
            NavSurface A = Surfaces[e.From], B = Surfaces[e.To];
            int dir = e.LandingX >= e.TakeoffX ? 1 : -1;
            plan = new JumpPlan { ok = false, takeoffX = e.TakeoffX, landX = e.LandingX };
            for (int sum = 0; sum <= 6 && !plan.ok; sum++)
            for (int k = 0; k <= sum && !plan.ok; k++)
            {
                float tx = e.TakeoffX - dir * 0.5f * k, lx = e.LandingX + dir * 0.5f * (sum - k);
                if (!A.ContainsX(tx) || lx < B.xMin + 0.2f || lx > B.xMax - 0.2f) continue;
                if (NavJump.Plan(this, e, tx, A.y + halfHeight, lx, halfWidth, halfHeight, gravity, dt, out _, out _))
                    plan = new JumpPlan { ok = true, takeoffX = tx, landX = lx };
            }
            jumpPlans[key] = plan;
            return plan;
        }

        /// <summary>
        /// Plan up to <paramref name="max"/> not-yet-planned jumps for a body this size (spread over the spawn warning so
        /// the fight doesn't hitch when enemies first look for routes). Returns true when they're all done.
        /// </summary>
        public bool WarmUp(float halfWidth, float halfHeight, float gravity, float dt, int max)
        {
            foreach (var e in Edges)
            {
                if (e.Kind != NavEdgeKind.Jump || jumpPlans.ContainsKey((e, (int)Math.Round(halfWidth * 100f), (int)Math.Round(halfHeight * 100f)))) continue;
                if (max-- <= 0) return false;
                PlanFor(e, halfWidth, halfHeight, gravity, dt);
            }
            return true;
        }

        public bool JumpFeasible(NavEdge e, float halfWidth, float halfHeight, float gravity, float dt) =>
            PlanFor(e, halfWidth, halfHeight, gravity, dt).ok;

        // Tuning (world units)
        public const float MinSurfaceWidth = 1.2f;   // narrower tops (wall tops, posts) aren't walkable for AI
        public const float BodyClearance = 1.2f;     // something lower than this over a surface blocks it
        public const float DropReach = 3.5f;         // how far past an edge a drop can land
        public const float LandingInset = 0.8f;      // land this far inside the target's edge
        public const float JumpClearance = 1.2f;     // take off this far from the target's edge (room for the body to rise)

        /// <param name="maxSurfaceY">Surfaces above this (e.g. the top of a ceiling) are ignored.</param>
        /// <param name="ramps">Stair ramps: each one whose ends both meet a surface becomes a walk edge both ways.</param>
        public static NavGraph Build(IList<NavBox> solids, float maxSurfaceY = float.MaxValue, IList<NavRamp> ramps = null)
        {
            var g = new NavGraph();
            g.Solids.AddRange(solids);
            g.BuildSurfaces(solids);
            g.Surfaces.RemoveAll(sf => sf.y > maxSurfaceY);
            for (int i = 0; i < g.Surfaces.Count; i++) g.Surfaces[i].Id = i;
            for (int i = 0; i < g.Surfaces.Count; i++) g.outgoing.Add(new List<NavEdge>());
            g.BuildEdges(solids);
            if (ramps != null) g.BuildRampEdges(ramps);
            return g;
        }

        // ------------------------------------------------------------------ surfaces

        private void BuildSurfaces(IList<NavBox> solids)
        {
            var raw = new List<(float a, float b, float y, bool oneWay)>();
            for (int i = 0; i < solids.Count; i++)
            {
                NavBox s = solids[i];
                var intervals = new List<(float a, float b)> { (s.xMin, s.xMax) };
                // Remove parts covered by something sitting right on top (e.g. a pillar on the floor, a wall).
                for (int j = 0; j < solids.Count; j++)
                {
                    if (i == j) continue;
                    NavBox o = solids[j];
                    if (o.yMin < s.yMax + BodyClearance && o.yMax > s.yMax + 0.01f)
                        intervals = Subtract(intervals, o.xMin, o.xMax);
                }
                foreach (var (a, b) in intervals) raw.Add((a, b, s.yMax, s.oneWay));
            }
            // Merge touching pieces at the same height (floor segments next to closed door blockers, tiles…).
            raw.Sort((p, q) => p.y != q.y ? p.y.CompareTo(q.y) : p.a.CompareTo(q.a));
            var merged = new List<(float a, float b, float y, List<(float, float)> oneWay)>();
            foreach (var r in raw)
            {
                if (merged.Count > 0)
                {
                    var last = merged[^1];
                    if (Math.Abs(last.y - r.y) < 0.05f && r.a <= last.b + 0.05f)
                    {
                        if (r.oneWay) last.oneWay.Add((r.a, r.b));
                        merged[^1] = (last.a, Math.Max(last.b, r.b), last.y, last.oneWay);
                        continue;
                    }
                }
                var spans = new List<(float, float)>();
                if (r.oneWay) spans.Add((r.a, r.b));
                merged.Add((r.a, r.b, r.y, spans));
            }
            foreach (var (a, b, y, oneWay) in merged)
                if (b - a >= MinSurfaceWidth)
                {
                    var sf = new NavSurface { Id = Surfaces.Count, xMin = a, xMax = b, y = y };
                    sf.OneWaySpans.AddRange(oneWay);
                    Surfaces.Add(sf);
                }
        }

        private static List<(float, float)> Subtract(List<(float a, float b)> intervals, float cutA, float cutB)
        {
            var result = new List<(float, float)>();
            foreach (var (a, b) in intervals)
            {
                if (cutB <= a || cutA >= b) { result.Add((a, b)); continue; }
                if (cutA > a) result.Add((a, cutA));
                if (cutB < b) result.Add((cutB, b));
            }
            return result;
        }

        // ------------------------------------------------------------------ edges

        private bool SolidAt(IList<NavBox> solids, float x, float y) =>
            Any(solids, s => x > s.xMin && x < s.xMax && y > s.yMin && y < s.yMax);

        private static bool Any(IList<NavBox> list, Func<NavBox, bool> f)
        {
            for (int i = 0; i < list.Count; i++) if (f(list[i])) return true;
            return false;
        }

        private void Add(NavEdge e)
        {
            Edges.Add(e);
            outgoing[e.From].Add(e);
        }

        private void BuildEdges(IList<NavBox> solids)
        {
            BuildDropThroughEdges();
            BuildJumpThroughEdges(solids);
            foreach (var A in Surfaces)
            foreach (var B in Surfaces)
            {
                if (A == B) continue;

                // ---- drops: walk off A's left/right end and fall onto B
                if (B.y < A.y - 0.3f)
                {
                    foreach (int dir in new[] { -1, 1 })
                    {
                        float edgeX = dir > 0 ? A.xMax : A.xMin;
                        // can't walk off if something solid is right past the edge (a wall)
                        if (SolidAt(solids, edgeX + dir * 0.4f, A.y + 0.6f)) continue;
                        float land = Clamp(edgeX + dir * 1.0f, B.xMin + LandingInset, B.xMax - LandingInset);
                        if ((land - edgeX) * dir < 0.3f)
                        {
                            // B only sticks out a little past the edge (a ledge just under this one): a body walking off
                            // still comes down on it, just closer in (Dec 2: these drops were thrown away)
                            float near = edgeX + dir * 0.6f;
                            if (near < B.xMin + 0.2f || near > B.xMax - 0.2f) continue;
                            land = near;
                        }
                        if (Math.Abs(land - edgeX) > DropReach) continue;
                        // the fall column must not hit another surface first (that one gets its own edge)
                        bool intercepted = false;
                        foreach (var C in Surfaces)
                            if (C != A && C != B && C.y < A.y - 0.01f && C.y > B.y + 0.01f && C.ContainsX(land, 0.4f))
                            { intercepted = true; break; }
                        if (intercepted) continue;
                        Add(new NavEdge { From = A.Id, To = B.Id, Kind = NavEdgeKind.Drop, TakeoffX = edgeX, LandingX = land,
                                          Rise = B.y - A.y, Gap = Math.Abs(land - edgeX) });
                    }
                }

                // ---- jumps
                float rise = B.y - A.y;
                bool disjoint = B.xMin > A.xMax || B.xMax < A.xMin;
                if (rise > 0.3f)
                {
                    // Take off from the part of A that is NOT under B (platforms are solid from below).
                    NavEdge best = null;
                    foreach (int dir in new[] { -1, 1 }) // dir = which side of B we approach from
                    {
                        float takeoff = dir > 0 ? Math.Min(A.xMax, B.xMin - JumpClearance) : Math.Max(A.xMin, B.xMax + JumpClearance);
                        if (!A.ContainsX(takeoff) || B.ContainsX(takeoff, 0.5f)) continue;
                        float land = dir > 0 ? Math.Min(B.xMin + LandingInset, B.xMax) : Math.Max(B.xMax - LandingInset, B.xMin);
                        // head clearance above the takeoff (except B itself)
                        bool blocked = false;
                        foreach (var s in solids)
                            if (takeoff > s.xMin && takeoff < s.xMax && s.yMin > A.y + 0.01f && s.yMin < B.y + 1.5f &&
                                !(Math.Abs(s.yMax - B.y) < 0.05f && s.xMin <= B.xMin + 0.05f && s.xMax >= B.xMax - 0.05f))
                            { blocked = true; break; }
                        if (blocked) continue;
                        float over = ObstacleTop(solids, takeoff, land, Math.Max(A.y, B.y), out float ox0, out float ox1);
                        var e = new NavEdge { From = A.Id, To = B.Id, Kind = NavEdgeKind.Jump, TakeoffX = takeoff, LandingX = land,
                                              Rise = rise, Gap = Math.Abs(land - takeoff),
                                              Climb = Math.Max(rise, over - A.y), ObstacleY = over, ObstacleX0 = ox0, ObstacleX1 = ox1 };
                        if (best == null || e.Gap < best.Gap) best = e;
                    }
                    if (best != null) Add(best);
                }
                else if (disjoint && (Math.Abs(rise) <= 0.3f || -rise > 0.3f))
                {
                    // across a gap (level, or down to a far platform a drop can't reach)
                    bool right = B.xMin > A.xMax;
                    float takeoff = right ? A.xMax - 0.3f : A.xMin + 0.3f;
                    float land = right ? B.xMin + LandingInset : B.xMax - LandingInset;
                    // Something sticking up in between (a stump or post between two floor pieces): hop over it, taking
                    // off further back so the body has room to rise before it reaches it.
                    float over = ObstacleTop(solids, takeoff, land, Math.Max(A.y, B.y), out float ox0, out float ox1);
                    if (over > float.NegativeInfinity)
                    {
                        takeoff = right ? Math.Max(A.xMin + 0.3f, A.xMax - JumpClearance) : Math.Min(A.xMax - 0.3f, A.xMin + JumpClearance);
                        land = right ? Math.Min(B.xMax - 0.3f, B.xMin + JumpClearance) : Math.Max(B.xMin + 0.3f, B.xMax - JumpClearance);
                    }
                    float gap = Math.Abs(land - takeoff);
                    if (rise < -0.3f && gap <= DropReach && over == float.NegativeInfinity) continue; // a plain drop covers it
                    Add(new NavEdge { From = A.Id, To = B.Id, Kind = NavEdgeKind.Jump, TakeoffX = takeoff, LandingX = land,
                                      Rise = rise, Gap = gap, Climb = Math.Max(rise, over - A.y),
                                      ObstacleY = over, ObstacleX0 = ox0, ObstacleX1 = ox1 });
                }
            }
        }

        /// <summary>
        /// Jump UP through a jump-through plank onto it (Dec 2026: a ledge running wall to wall with plank gaps, the
        /// "Ronin_Rat" room, had no way up for enemies: ordinary jumps only take off from floor not under the target).
        /// One edge per plank span over each lower surface: a straight-up jump from under the span's middle, if nothing
        /// solid (or another surface) is in the way. The flight check (NavJump) already passes up through planks.
        /// </summary>
        private void BuildJumpThroughEdges(IList<NavBox> solids)
        {
            foreach (var B in Surfaces)
            foreach (var (pa, pb) in B.OneWaySpans)
            foreach (var A in Surfaces)
            {
                float rise = B.y - A.y;
                if (A == B || rise <= 0.3f) continue;
                float lo = Math.Max(pa + 0.5f, A.xMin + 0.3f), hi = Math.Min(pb - 0.5f, A.xMax - 0.3f);
                if (hi < lo) continue;
                float x = (lo + hi) * 0.5f;
                bool blocked = false;
                foreach (var sb in solids)
                    if (!sb.oneWay && x > sb.xMin - 0.3f && x < sb.xMax + 0.3f && sb.yMax > A.y + 0.01f && sb.yMin < B.y + 1.5f)
                    { blocked = true; break; }
                if (blocked) continue;
                foreach (var C in Surfaces)
                    if (C != A && C != B && C.y > A.y + 0.01f && C.y < B.y - 0.01f && C.ContainsX(x, 0.4f)) { blocked = true; break; }
                if (blocked) continue;
                Add(new NavEdge { From = A.Id, To = B.Id, Kind = NavEdgeKind.Jump, TakeoffX = x, LandingX = x,
                                  Rise = rise, Gap = 0f, Climb = rise });
            }
        }

        /// <summary>
        /// Drop through a jump-through plank onto the first surface below it (Dec 2: a plank floor running wall to wall
        /// stranded every enemy on it). One edge per lower surface it can land on, at the middle of the overlap.
        /// </summary>
        private void BuildDropThroughEdges()
        {
            foreach (var A in Surfaces)
            foreach (var (pa, pb) in A.OneWaySpans)
            foreach (var B in Surfaces)
            {
                if (B == A || B.y >= A.y - 0.3f) continue;
                float lo = Math.Max(pa + 0.5f, B.xMin + 0.5f), hi = Math.Min(pb - 0.5f, B.xMax - 0.5f);
                if (hi < lo) continue;
                // the part of that overlap where nothing in between catches the fall first
                float best = float.NaN, bestScore = float.MinValue;
                for (float x = lo; x <= hi + 0.001f; x += 0.5f)
                {
                    bool caught = false;
                    foreach (var C in Surfaces)
                        if (C != A && C != B && C.y < A.y - 0.01f && C.y > B.y + 0.01f && C.ContainsX(x, 0.5f)) { caught = true; break; }
                    if (caught) continue;
                    float score = -Math.Abs(x - (lo + hi) / 2f); // prefer the middle
                    if (score > bestScore) { bestScore = score; best = x; }
                }
                if (float.IsNaN(best)) continue;
                Add(new NavEdge { From = A.Id, To = B.Id, Kind = NavEdgeKind.DropThrough, TakeoffX = best, LandingX = best,
                                  Rise = B.y - A.y, Gap = 0f });
            }
        }

        /// <summary>Ramps join the surface at their low end to the one at their high end (walked both ways).</summary>
        private void BuildRampEdges(IList<NavRamp> ramps)
        {
            foreach (var r in ramps)
            {
                bool lowFirst = r.y0 <= r.y1;
                float lx = lowFirst ? r.x0 : r.x1, ly = lowFirst ? r.y0 : r.y1;
                float hx = lowFirst ? r.x1 : r.x0, hy = lowFirst ? r.y1 : r.y0;
                int up = hx > lx ? 1 : -1;
                int low = SurfaceNear(lx - up * 0.5f, ly), high = SurfaceNear(hx + up * 0.5f, hy);
                if (low < 0 || high < 0 || low == high) continue;
                float len = Math.Abs(hx - lx);
                // take off a step before the ramp's foot / top, land a step past its other end
                Add(new NavEdge { From = low, To = high, Kind = NavEdgeKind.Ramp, TakeoffX = lx - up * 0.3f, LandingX = hx + up * 0.8f,
                                  Rise = hy - ly, Gap = len, Climb = 0f });
                Add(new NavEdge { From = high, To = low, Kind = NavEdgeKind.Ramp, TakeoffX = hx + up * 0.3f, LandingX = lx - up * 0.8f,
                                  Rise = ly - hy, Gap = len, Climb = 0f });
            }
        }

        /// <summary>A surface at height y (±0.3) that reaches x (±0.6), or −1.</summary>
        private int SurfaceNear(float x, float y)
        {
            foreach (var s in Surfaces)
                if (Math.Abs(s.y - y) < 0.3f && s.ContainsX(x, 0.6f)) return s.Id;
            return -1;
        }

        /// <summary>
        /// Top of the highest thing standing in the way between two x's (rooted at or just above <paramref name="baseY"/>,
        /// sticking up past it), or -∞ if the way is clear. Things floating well above (platforms overhead) don't count.
        /// A wall up to the ceiling gives a huge top, so no profile can make that jump.
        /// </summary>
        private static float ObstacleTop(IList<NavBox> solids, float x0, float x1, float baseY, out float spanMin, out float spanMax)
        {
            float lo = Math.Min(x0, x1) + 0.05f, hi = Math.Max(x0, x1) - 0.05f;
            float top = float.NegativeInfinity;
            spanMin = float.MaxValue; spanMax = float.MinValue; // x-range of everything sticking up in between
            for (int i = 0; i < solids.Count; i++)
            {
                NavBox s = solids[i];
                if (s.xMax <= lo || s.xMin >= hi) continue;
                if (s.yMax <= baseY + 0.05f || s.yMin > baseY + 1.5f) continue;
                if (s.yMax > top) top = s.yMax;
                spanMin = Math.Min(spanMin, s.xMin);
                spanMax = Math.Max(spanMax, s.xMax);
            }
            return top;
        }

        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

        // ------------------------------------------------------------------ queries

        /// <summary>The surface an agent standing with its feet at (x, y) is on, or -1.</summary>
        /// <param name="xPad">How far past a surface's end still counts (a body hanging over the edge is still on it).</param>
        public int SurfaceAt(float x, float y, float tolerance = 0.35f, float xPad = 0.3f)
        {
            int best = -1;
            float bestDy = tolerance;
            foreach (var s in Surfaces)
            {
                if (!s.ContainsX(x, xPad)) continue;
                float dy = Math.Abs(y - s.y);
                if (dy <= bestDy) { bestDy = dy; best = s.Id; }
            }
            return best;
        }

        /// <summary>The highest surface at or below (x, y) within maxDistance (for targets that are mid-jump).</summary>
        public int SurfaceBelow(float x, float y, float maxDistance = 30f)
        {
            int best = -1;
            float bestY = float.MinValue;
            foreach (var s in Surfaces)
            {
                if (!s.ContainsX(x, 0.3f) || s.y > y + 0.35f || y - s.y > maxDistance) continue;
                if (s.y > bestY) { bestY = s.y; best = s.Id; }
            }
            return best;
        }

        /// <summary>
        /// Cheapest route from (surface, x) to the goal surface using only edges the profile allows.
        /// Cost = walking distance + air distance + a small penalty per jump/drop. Returns null if unreachable.
        /// </summary>
        /// <param name="usable">Optional extra test per edge (this body can make the jump, it isn't banned after failing).</param>
        public List<NavEdge> FindPath(int start, float startX, int goal, NavProfile profile, Func<NavEdge, bool> usable = null)
        {
            if (start < 0 || goal < 0) return null;
            if (start == goal) return new List<NavEdge>();
            Costs(start, startX, profile, usable, out _, out _, out var via, goal);
            if (via[goal] == null) return null;
            var path = new List<NavEdge>();
            for (int s = goal; s != start; s = via[s].From) path.Insert(0, via[s]);
            return path;
        }

        /// <summary>
        /// Travel cost from (start, startX) to every surface (float.MaxValue = unreachable), and the x you arrive at.
        /// Used to rate positions (TacticalSpots): the cost to stand at x on surface s is dist[s] + |arriveX[s] − x|.
        /// </summary>
        public void Costs(int start, float startX, NavProfile profile, Func<NavEdge, bool> usable,
                          out float[] dist, out float[] arriveX, out NavEdge[] via, int stopAt = -1)
        {
            int n = Surfaces.Count;
            dist = new float[n];
            var xAt = arriveX = new float[n];
            via = new NavEdge[n];
            var done = new bool[n];
            if (start < 0) { for (int i = 0; i < n; i++) dist[i] = float.MaxValue; return; }
            for (int i = 0; i < n; i++) dist[i] = float.MaxValue;
            dist[start] = 0f;
            xAt[start] = startX;

            for (int iter = 0; iter < n; iter++)
            {
                int u = -1;
                float best = float.MaxValue;
                for (int i = 0; i < n; i++) if (!done[i] && dist[i] < best) { best = dist[i]; u = i; }
                if (u < 0 || u == stopAt) break;
                done[u] = true;
                foreach (var e in outgoing[u])
                {
                    if (!profile.Allows(e) || (usable != null && !usable(e))) continue;
                    float cost = dist[u] + Math.Abs(xAt[u] - e.TakeoffX) + e.Gap + (e.Kind == NavEdgeKind.Jump ? 3f : e.Kind == NavEdgeKind.DropThrough ? 2f : 1f);
                    if (cost < dist[e.To])
                    {
                        dist[e.To] = cost;
                        xAt[e.To] = e.LandingX;
                        via[e.To] = e;
                    }
                }
            }
        }
    }
}
