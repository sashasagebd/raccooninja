using System;
using System.Collections.Generic;

namespace Raccooninja
{
    /// <summary>
    /// Plans a navigation jump by flying candidate arcs against the room's colliders, lowest first, and keeping the
    /// first one that comes down on the target surface (Nov 30). The old launch only raised the arc to clear things
    /// rooted on the floor; a platform overhead (or a post hanging into the way) bounced the enemy back, and it tried
    /// the same jump forever (the "rat keeps jumping into the stump" bug: 445 of 1135 jumps in the Canopy rooms).
    /// Pure C#: the offline audit (Tools/Tests/NavJumps) runs exactly this.
    /// </summary>
    public static class NavJump
    {
        /// <summary>Fastest sideways launch allowed (faster arcs look like teleporting).</summary>
        public const float MaxSpeedX = 14f;
        /// <summary>Extra clearance around the body while planning, so small physics differences don't clip a corner.</summary>
        public const float Margin = 0.04f;

        [ThreadStatic] private static List<NavBox> near;

        /// <param name="fromX">Body center x at takeoff.</param>
        /// <param name="fromY">Body center y at takeoff (the feet are fromY − halfHeight).</param>
        /// <param name="dt">The physics step (arcs are flown the way the physics engine integrates them).</param>
        /// <returns>False if no arc from here lands on the target surface.</returns>
        /// <param name="landX">Where the body center should come down (see <see cref="NavGraph.PlanFor"/>).</param>
        public static bool Plan(NavGraph g, NavEdge e, float fromX, float fromY, float landX, float halfWidth, float halfHeight,
                                float gravity, float dt, out float vx, out float vy)
        {
            vx = vy = 0f;
            if (g == null || e == null || gravity <= 0f) return false;
            NavSurface to = g.Surfaces[e.To];
            float toY = to.y + halfHeight + 0.02f;

            // only the boxes anywhere near the flight
            near ??= new List<NavBox>();
            near.Clear();
            float x0 = Math.Min(fromX, landX) - halfWidth - 1f, x1 = Math.Max(fromX, landX) + halfWidth + 1f;
            foreach (var b in g.Solids) if (b.xMax > x0 && b.xMin < x1) near.Add(b);

            // lowest arc first; take the lowest one whose slightly higher neighbor also works (a safety margin)
            bool prevOk = false;
            float pvx = 0f, pvy = 0f, firstVx = 0f, firstVy = 0f;
            bool any = false;
            float baseApex = Math.Max(fromY, toY);
            for (float extra = 0.3f; extra <= 6.5f; extra += 0.4f)
            {
                float apex = baseApex + extra;
                float cvy = (float)Math.Sqrt(2f * gravity * (apex - fromY));
                float t = cvy / gravity + (float)Math.Sqrt(2f * Math.Max(0.01f, apex - toY) / gravity);
                float cvx = (landX - fromX) / Math.Max(0.1f, t);
                bool ok = Math.Abs(cvx) <= MaxSpeedX &&
                          Fly(g, near, e.To, fromX, fromY, cvx, cvy, halfWidth, halfHeight, gravity, dt, Margin) == e.To;
                if (ok)
                {
                    if (prevOk) { vx = pvx; vy = pvy; return true; }
                    if (!any) { any = true; firstVx = cvx; firstVy = cvy; }
                    pvx = cvx; pvy = cvy;
                }
                prevOk = ok;
            }
            if (!any) return false;
            vx = firstVx; vy = firstVy;
            return true;
        }

        /// <summary>
        /// Fly a body (semi-implicit Euler, like the physics engine) until it lands. Returns the surface it lands on,
        /// −1 if it bumps into something, lands on a bounce pad or on no surface, or is still flying after 3 s.
        /// </summary>
        public static int Fly(NavGraph g, List<NavBox> boxes, int target, float x, float y, float vx, float vy,
                              float halfWidth, float halfHeight, float gravity, float dt, float margin)
        {
            float hw = halfWidth + margin, top = halfHeight + margin;
            for (float t = 0f; t < 3f; t += dt)
            {
                float prevFeet = y - halfHeight;
                vy -= gravity * dt;
                x += vx * dt;
                y += vy * dt;
                float feet = y - halfHeight;
                foreach (var b in boxes)
                {
                    bool overlapX = Math.Min(x + hw, b.xMax) - Math.Max(x - hw, b.xMin) > 0f;
                    if (!overlapX) continue;
                    if (b.oneWay)
                    {
                        // planks only stop something coming down onto them from above
                        if (vy <= 0f && prevFeet >= b.yMax - 0.02f && feet < b.yMax) return Landed(g, x, b.yMax);
                        continue;
                    }
                    if (Math.Min(y + top, b.yMax) - Math.Max(feet, b.yMin) <= 0f) continue;
                    if (vy <= 0f && prevFeet >= b.yMax - 0.1f) return b.bounce ? -1 : Landed(g, x, b.yMax);
                    return -1; // bumped into it
                }
            }
            return -1;
        }

        private static int Landed(NavGraph g, float x, float topY) => g.SurfaceAt(x, topY);
    }
}
