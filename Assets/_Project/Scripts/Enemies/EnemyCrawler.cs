using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CATERPILLAR CRAWLER (Canopy). Slowly crawls along any surface: across floors, around ledges onto walls, up walls
    /// onto ceilings, down stairs, and on around (Hollow Knight crawlid-style). It only hurts on contact. Teaches the pogo
    /// (down-slash it from above) and reading a crawler's loop.
    ///
    /// <para>Movement follows the outline of the solid tiles: while attached the body is kinematic (physics never shoves
    /// it), its center stays exactly <c>HalfHeight</c> off the surface, inner corners turn it in place and outer corners
    /// swing it around the edge. Surfaces are tile faces, so normals are always one of the four axes. Since it only ever
    /// moves along solid faces, it stays inside any space walled in by blocks (door blockers count), and it also turns
    /// back at its room's edge as a safety net.</para>
    ///
    /// <para>On a ceiling with the player below (and nothing in between) it blinks, then lets go and drops on them; once
    /// it lands it grabs the floor and crawls on as usual. A hit knocks it loose (it re-grabs where it lands).
    /// Jump-through planks it only walks on top of (it turns around at their ends).</para>
    ///
    /// <para>Solid ramps (Dec 2026, "Slope" layer wedges) are surfaces too: its normal follows the ramp, it turns onto a
    /// wall or ramp at any angle, and at a sharp edge that isn't a tile corner it turns back. Jump-through stair ramps it
    /// ignores (as before).</para>
    ///
    /// <para>Hunting (Dec 2026 enemy review): once alerted, if you're more than a tile behind it along its surface, it
    /// turns around (at most once a second), so it creeps toward you instead of looping away. The Acorn Weevil too.</para>
    /// </summary>
    public class EnemyCrawler : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Platform; // fills out the platforms
        public override float MinSpawnWidth => 3f;
        public override int ThreatCost => 1;
        public override EnemyRole Role => EnemyRole.Filler;

        [Header("Crawler")]
        [SerializeField] private float speed = 1.6f;
        [Tooltip("Gravity while knocked loose (falling).")]
        [SerializeField] private float looseGravity = 3f;
        [Tooltip("After being knocked loose, it can't grab a surface again for this long.")]
        [SerializeField] private float regrabDelay = 0.35f;
        [Tooltip("How fast the body turns to a new surface (degrees per second).")]
        [SerializeField] private float turnSpeed = 900f;
        [Tooltip("Alerted: turns around when you're this far behind it along its surface (Dec 2026).")]
        [SerializeField] private float huntTurnDistance = 1f;
        [Tooltip("At most one hunting turn per this many seconds (and none this soon after a dead end turned it).")]
        [SerializeField] private float huntTurnCooldown = 1f;

        [Header("Ceiling drop")]
        [Tooltip("Drops when the player is at most this far below it...")]
        [SerializeField] private float dropHeight = 10f;
        [Tooltip("...and at most this far to either side.")]
        [SerializeField] private float dropReach = 1.1f;
        [Tooltip("Blink time before letting go (shorter at higher AI difficulty).")]
        [SerializeField] private float dropTelegraph = 0.45f;
        [SerializeField] private float dropGravity = 6f;
        [Tooltip("After landing from a drop, no new drop for this long.")]
        [SerializeField] private float dropCooldown = 3f;
        [SerializeField] private Color dropTell = new(1f, 0.45f, 0.3f);

        private enum Mode { Loose, Crawl, Corner, DropWindup }

        private Mode mode = Mode.Loose;
        protected Vector2 pos;                 // center while attached (we move it ourselves)
        protected Vector2 normal = Vector2.up; // points away from the surface it's on
        private Vector2 cornerPivot, cornerFrom, cornerTo;
        private float cornerT;
        private float regrabAt, crawlProgressAt, windupEnd, nextDropAt, nextHuntTurnAt;
        private Vector2 crawlProgressPos;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[6];
        private ContactFilter2D solidFilter;
        private int slopeLayer = -1;
        /// <summary>Most a surface may bend under it (ramp onto floor) and still be followed in one step.</summary>
        private const float MaxBend = 60f;

        protected override void Awake()
        {
            base.Awake();
            slopeLayer = LayerMask.NameToLayer("Slope");
            int mask = groundMask | (slopeLayer >= 0 ? 1 << slopeLayer : 0); // solid ramps are surfaces too (Dec 2026)
            solidFilter = new ContactFilter2D { useLayerMask = true, layerMask = mask, useTriggers = false };
            rb.gravityScale = looseGravity;
        }

        /// <summary>
        /// Spawn latched to the nearest surface: a marker placed against a wall or under a ceiling (Nov 29) spawns it
        /// clinging there instead of falling. Floor spawns grab the floor right away.
        /// </summary>
        protected override void Start()
        {
            base.Start();
            Physics2D.SyncTransforms();
            float hh = HalfHeight, best = float.MaxValue;
            Vector2 bestNormal = Vector2.zero, bestPoint = default;
            foreach (var dir in new[] { Vector2.down, Vector2.up, Vector2.left, Vector2.right })
                if (Cast(rb.position, dir, hh + 1.1f, out RaycastHit2D hit) && hit.distance < best)
                {
                    best = hit.distance;
                    bestNormal = hit.normal; // a ramp gives a slanted one
                    bestPoint = hit.point;
                }
            if (bestNormal != Vector2.zero) Attach(bestNormal, bestPoint + bestNormal * hh);
        }

        private Vector2 Tangent => TangentOf(normal);
        private Vector2 TangentOf(Vector2 n) => new Vector2(n.y, -n.x) * facing; // walking direction along the surface
        private float HalfHeight => bodyCollider is BoxCollider2D b ? (b.size.y * 0.5f + b.edgeRadius) * Mathf.Abs(transform.localScale.y) : 0.3f;
        protected bool Attached => mode != Mode.Loose;
        /// <summary>Crawling normally (not falling, turning a corner or winding up a drop).</summary>
        protected bool Crawling => mode == Mode.Crawl;
        /// <summary>Drops off ceilings onto the player (the Acorn Weevil doesn't).</summary>
        protected virtual bool CanCeilingDrop => true;
        /// <summary>A subclass paused it on purpose (the Acorn Weevil aiming): don't count that as stuck.</summary>
        protected void ResetStuckTimer() { crawlProgressPos = pos; crawlProgressAt = Time.time; }

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (mode == Mode.Loose)
            {
                // falling (knocked loose or dropping): grab the floor when it lands
                if (IsGrounded && now >= regrabAt)
                    foreach (float dx in new[] { 0f, 0.45f, -0.45f }) // center first, then either end (hanging over a ledge)
                        if (Cast(rb.position + Vector2.right * dx, Vector2.down, HalfHeight + 0.4f, out RaycastHit2D floor))
                        {
                            FacePlayer(); // after any fall (knocked loose or a ceiling drop), head for the player
                            Attach(floor.normal, floor.point + floor.normal * HalfHeight); // a ramp: lie along it
                            break;
                        }
                v.x = Mathf.MoveTowards(v.x, 0f, 6f * Dt);
                return v;
            }

            float hh = HalfHeight;
            float step = speed * SlowFactor * Dt;
            Vector2 look = normal; // which way the body should face this step

            switch (mode)
            {
                case Mode.DropWindup:
                    if (now >= windupEnd) { Drop(now); return rb.linearVelocity; }
                    break;

                case Mode.Corner:
                {
                    // swinging around an outer edge: an arc of radius hh around the corner
                    float turn = Mathf.Max(1f, Vector2.Angle(cornerFrom, cornerTo)) * Mathf.Deg2Rad;
                    cornerT += step / (hh * turn);
                    look = ((Vector2)Vector3.Slerp(cornerFrom, cornerTo, Mathf.Min(cornerT, 1f))).normalized;
                    pos = cornerPivot + look * hh;
                    if (cornerT >= 1f)
                    {
                        normal = cornerTo; look = normal; mode = Mode.Crawl;
                        pos += Tangent * 0.02f; // just past the edge, so the next surface check isn't on the corner itself
                    }
                    break;
                }

                case Mode.Crawl:
                {
                    Vector2 n = normal, t = Tangent;

                    // the surface under us vanished (or we were pushed off): let go
                    if (!Cast(pos, -n, hh + 0.35f, out RaycastHit2D under)) { Detach(now, looseGravity); return v; }
                    pos += n * (hh - under.distance); // stay glued exactly hh off the surface
                    bool onPlank = under.collider.usedByEffector;
                    // the surface bends a little (floor onto a ramp's top, a ramp onto the floor): follow it
                    if (Vector2.Angle(n, under.normal) is float bend && bend > 0.5f && bend <= MaxBend)
                    {
                        normal = under.normal; look = normal;
                        n = normal; t = Tangent;
                    }

                    // hunting: you're behind it along the surface → turn and creep toward you
                    if (IsAlerted && player && !IsBlind && now >= nextHuntTurnAt &&
                        Vector2.Dot(PlayerCenter - pos, t) < -huntTurnDistance)
                    {
                        Face(-facing);
                        t = Tangent;
                        nextHuntTurnAt = now + huntTurnCooldown;
                    }

                    if (CanDrop(now))
                    {
                        mode = Mode.DropWindup;
                        windupEnd = now + dropTelegraph * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f);
                        Sound("telegraph", 0.6f, 1.3f);
                        break;
                    }

                    // inner corner: a wall ahead → turn onto it (planks only count from above, so walls only)
                    if (Cast(pos, t, hh + step + 0.02f, out RaycastHit2D wall))
                    {
                        pos += t * (wall.distance - hh);
                        normal = wall.normal; // a wall, or a ramp rising ahead (the next step's glue settles the distance)
                        look = normal;
                        break;
                    }

                    Vector2 next = pos + t * step;
                    if (OutsideRoom(next)) { TurnBack(now); break; } // safety net: never leave its room

                    // outer corner: no surface under the next spot → swing around the edge onto the face below it
                    bool axis = Mathf.Abs(n.x) < 0.01f || Mathf.Abs(n.y) < 0.01f;
                    if (!Cast(next, -n, hh + (axis ? 0.1f : 0.35f), out _)) // on a ramp: look further, so its top end bends onto the floor
                    {
                        // find that face: cast back along the surface from just under its level
                        Vector2 under0 = next - n * (hh + 0.05f);
                        // only square tile corners swing around; a ramp's sharp end (or a plank end) turns it back
                        if (onPlank || !axis || !Cast(under0, -t, step + 0.6f, out RaycastHit2D face) || face.collider.usedByEffector ||
                            Vector2.Angle(face.normal, t) > 5f)
                        {
                            TurnBack(now); // a plank end, or nothing to curl onto: turn around
                            break;
                        }
                        cornerPivot = next - n * hh - t * face.distance;
                        cornerFrom = n;
                        cornerTo = t;
                        cornerT = 0f;
                        pos = cornerPivot + n * hh;
                        mode = Mode.Corner;
                        break;
                    }
                    pos = next;

                    // stuck check: no progress for a while → drop off and try again
                    if (Vector2.Distance(pos, crawlProgressPos) > 0.2f) { crawlProgressPos = pos; crawlProgressAt = now; }
                    else if (now - crawlProgressAt > 1.5f) { Detach(now, looseGravity); return v; }
                    break;
                }
            }

            rb.MovePosition(pos);
            float target = Mathf.Atan2(-look.x, look.y) * Mathf.Rad2Deg; // local up = the surface normal
            rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, target, turnSpeed * Dt));
            return Vector2.zero;
        }

        /// <summary>A dead end turned it: no hunting turn back toward it for a while (or it would pace at the edge).</summary>
        private void TurnBack(float now)
        {
            Face(-facing);
            nextHuntTurnAt = now + huntTurnCooldown * 1.5f;
        }

        /// <summary>On a ceiling, the player below within reach, nothing in between, on screen.</summary>
        private bool CanDrop(float now)
        {
            if (!CanCeilingDrop || !player || now < nextDropAt || IsBlind || normal.y > -0.7f) return false;
            Vector2 to = (Vector2)player.position - pos;
            if (Mathf.Abs(to.x) > dropReach || to.y > -0.8f || to.y < -dropHeight) return false;
            if (!IsOnScreen(pos)) return false;
            // planks in the way block it too (aim at the player's middle, not their feet on the floor)
            return !Physics2D.Linecast(pos, (Vector2)player.position + Vector2.up * 0.5f, groundMask);
        }

        /// <summary>Let go of the ceiling and fall on the player; normal crawling resumes once it lands.</summary>
        private void Drop(float now)
        {
            Detach(now, dropGravity);
            rb.linearVelocity = new Vector2(0f, -2f);
            nextDropAt = now + dropCooldown;
        }

        /// <summary>Stick to a surface with this normal, body centered at <paramref name="at"/>.</summary>
        private void Attach(Vector2 newNormal, Vector2 at)
        {
            normal = newNormal.normalized;
            mode = Mode.Crawl;
            pos = at;
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic; // we place it ourselves; the level must never shove it
            rb.position = at;
            rb.rotation = Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, rb.rotation));
            crawlProgressPos = at;
            crawlProgressAt = Time.time;
        }

        /// <summary>Let go: upright again, a normal physics body that falls until it lands.</summary>
        private void Detach(float now, float gravity)
        {
            bool wasAttached = Attached;
            mode = Mode.Loose;
            normal = Vector2.up;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = gravity;
            if (!wasAttached) return;
            rb.rotation = 0f;
            transform.rotation = Quaternion.identity;
            regrabAt = now + regrabDelay;
        }

        private bool OutsideRoom(Vector2 p)
        {
            if (room == null) return false;
            Rect b = room.Bounds;
            return p.x < b.xMin + 0.1f || p.x > b.xMax - 0.1f || p.y < b.yMin + 0.1f || p.y > b.yMax - 0.1f;
        }

        private bool Cast(Vector2 from, Vector2 dir, float dist, out RaycastHit2D hit)
        {
            int n = Physics2D.Raycast(from, dir, solidFilter, hits, dist);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c == null || c == bodyCollider || c.transform.IsChildOf(transform)) continue;
                // a jump-through plank only counts as something to stand on from above; jump-through stair ramps never
                if (c.usedByEffector && (c.gameObject.layer == slopeLayer || Vector2.Dot(dir, Vector2.down) < 0.9f)) continue;
                hit = hits[i];
                return true;
            }
            hit = default;
            return false;
        }

        // stunned or paused while attached: hold still on the surface (kinematic, so no velocity drift)
        protected override Vector2 IdleDecel(Vector2 v) => Attached ? Vector2.zero : base.IdleDecel(v);

        protected override Color TintColor(float now) => mode == Mode.DropWindup ? Blink(now, dropTell) : baseColor;

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            Detach(Time.time, looseGravity); // a hit knocks it off its wall or ceiling
            base.ApplyKnockback(info, kb);
        }
    }
}
