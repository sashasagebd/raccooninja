using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    // Flyers (Nov 30): pathing around solid geometry with the area's FlyGrid, passing through jump-through planks, and
    // getting unstuck. Used by the Crow Bomber, Sniper Crow, Bat and Wasp.
    public abstract partial class EnemyBase
    {
        private readonly List<(float x, float y)> flyPath = new();
        private int flyPathIndex;
        private Vector2 flyPathGoal;
        private float flyRepathAt, flyCheckAt, flyStuckUntil;
        private Vector2 flyCheckPos, flyNudge;
        private bool flyWanted;

        /// <summary>Its body radius for flying (cells closer than this to a solid are off limits).</summary>
        protected float FlyRadius => Mathf.Max(BodyHalf.x, BodyHalf.y) + 0.1f;
        /// <summary>The area's flyer grid for this body (null outside a nav area).</summary>
        protected FlyGrid FlyNav => navArea ? navArea.FlyGridFor(FlyRadius) : null;
        /// <summary>True for a moment after it stopped making progress: a good time to pick a new spot.</summary>
        protected bool FlyStuck => Time.time < flyStuckUntil;

        /// <summary>Flyers pass through jump-through planks (their pathing treats them as open air).</summary>
        protected void PassThroughPlanks()
        {
            if (!bodyCollider) return;
            Rect r = navArea ? navArea.Bounds : new Rect((Vector2)transform.position - Vector2.one * 30f, Vector2.one * 60f);
            foreach (var c in Physics2D.OverlapBoxAll(r.center, r.size, 0f, groundMask))
                if (c && c.usedByEffector && c.TryGetComponent(out PlatformEffector2D eff) && eff.useOneWay)
                    Physics2D.IgnoreCollision(bodyCollider, c, true);
        }

        /// <summary>A point the body fits at, as close to <paramref name="p"/> as possible.</summary>
        protected Vector2 FreeSpotNear(Vector2 p)
        {
            FlyGrid g = FlyNav;
            return g != null && g.NearestFree(p.x, p.y, out float x, out float y) ? new Vector2(x, y) : p;
        }

        /// <summary>The body fits all along the line (planks don't count: it flies through them).</summary>
        protected bool FlyLineClear(Vector2 a, Vector2 b)
        {
            FlyGrid g = FlyNav;
            return g == null ? !Physics2D.Linecast(a, b, groundMask) : g.ClearLine(a.x, a.y, b.x, b.y);
        }

        /// <summary>A projectile from <paramref name="a"/> would reach <paramref name="b"/>. Always, while shots pass through
        /// solids (<see cref="EnemyProjectile.PassThroughSolids"/>).</summary>
        protected bool ShotClear(Vector2 a, Vector2 b) => EnemyProjectile.PassThroughSolids || !Physics2D.Linecast(a, b, groundMask);

        /// <summary>
        /// Velocity toward <paramref name="goal"/>: straight there when the way is clear, otherwise along a path around
        /// solids (re-planned every 0.3 s or when the goal moves). Slows into the goal. Notices when it's stuck.
        /// </summary>
        protected Vector2 FlyTo(Vector2 v, Vector2 goal, float speed, float accel)
        {
            Vector2 pos = rb ? rb.position : (Vector2)transform.position;
            float now = Time.time;
            FlyGrid g = FlyNav;
            Vector2 target = goal;
            bool last = true;
            if (g != null && !g.ClearLine(pos.x, pos.y, goal.x, goal.y))
            {
                if (flyPath.Count == 0 || now >= flyRepathAt || (goal - flyPathGoal).sqrMagnitude > 2.25f)
                {
                    flyRepathAt = now + 0.3f;
                    flyPathGoal = goal;
                    flyPathIndex = 0;
                    if (!g.FindPath(pos.x, pos.y, goal.x, goal.y, flyPath)) flyPath.Clear();
                }
                // skip waypoints it can already see past, and ones it has reached
                while (flyPathIndex < flyPath.Count - 1 &&
                       (g.ClearLine(pos.x, pos.y, flyPath[flyPathIndex + 1].x, flyPath[flyPathIndex + 1].y) ||
                        Vector2.Distance(pos, new Vector2(flyPath[flyPathIndex].x, flyPath[flyPathIndex].y)) < 0.4f))
                    flyPathIndex++;
                if (flyPathIndex < flyPath.Count)
                {
                    target = new Vector2(flyPath[flyPathIndex].x, flyPath[flyPathIndex].y);
                    last = flyPathIndex == flyPath.Count - 1;
                }
                else target = FreeSpotNear(goal); // no path: get as close as the grid allows
            }
            else flyPath.Clear();

            Vector2 to = target - pos;
            float dist = to.magnitude;
            Vector2 desired = dist > 0.05f ? to / dist * (last ? Mathf.Min(speed, dist * 3f) : speed) : Vector2.zero;
            desired = Slide(g, pos, desired);
            if (now < flyStuckUntil) desired += flyNudge * speed * 0.6f;

            // stuck: wanted to move, but barely did
            flyWanted = desired.sqrMagnitude > 1.5f * 1.5f;
            if (now >= flyCheckAt)
            {
                if (flyWanted && Vector2.Distance(pos, flyCheckPos) < 0.25f && !IsImmobilized)
                {
                    flyStuckUntil = now + 0.5f;
                    flyRepathAt = 0f;
                    Vector2 n = Vector2.Perpendicular(desired.normalized);
                    flyNudge = Random.value < 0.5f ? n : -n;
                }
                flyCheckPos = pos;
                flyCheckAt = now + 0.6f;
            }
            return Vector2.MoveTowards(v, desired, accel * Dt);
        }

        /// <summary>Into a wall: keep the part of the motion that slides along it.</summary>
        private Vector2 Slide(FlyGrid g, Vector2 pos, Vector2 desired)
        {
            if (g == null || desired.sqrMagnitude < 0.01f) return desired;
            float look = 0.35f;
            Vector2 d = desired.normalized * look;
            if (g.IsFree(pos.x + d.x, pos.y + d.y)) return desired;
            bool xOk = g.IsFree(pos.x + d.x, pos.y), yOk = g.IsFree(pos.x, pos.y + d.y);
            if (xOk && !yOk) return new Vector2(desired.x, 0f).normalized * desired.magnitude;
            if (yOk && !xOk) return new Vector2(0f, desired.y).normalized * desired.magnitude;
            return desired;
        }
    }
}
