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
        private Vector2 pos;                   // center while attached (we move it ourselves)
        private Vector2 normal = Vector2.up;   // points away from the surface it's on
        private Vector2 cornerPivot, cornerFrom, cornerTo;
        private float cornerT;
        private float regrabAt, crawlProgressAt, windupEnd, nextDropAt;
        private Vector2 crawlProgressPos;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[6];
        private ContactFilter2D solidFilter;

        protected override void Awake()
        {
            base.Awake();
            solidFilter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false };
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
                    bestNormal = -dir;
                    bestPoint = hit.point;
                }
            if (bestNormal != Vector2.zero) Attach(bestNormal, bestPoint + bestNormal * hh);
        }

        private Vector2 Tangent => TangentOf(normal);
        private Vector2 TangentOf(Vector2 n) => new Vector2(n.y, -n.x) * facing; // walking direction along the surface
        private float HalfHeight => bodyCollider is BoxCollider2D b ? (b.size.y * 0.5f + b.edgeRadius) * Mathf.Abs(transform.localScale.y) : 0.3f;
        private bool Attached => mode != Mode.Loose;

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
                            Attach(Vector2.up, new Vector2(rb.position.x + dx, floor.point.y + HalfHeight));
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
                    // swinging around an outer edge: a quarter circle of radius hh around the corner
                    cornerT += step / (hh * Mathf.PI * 0.5f);
                    float a = Mathf.Min(cornerT, 1f) * Mathf.PI * 0.5f;
                    look = (cornerFrom * Mathf.Cos(a) + cornerTo * Mathf.Sin(a)).normalized;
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
                        normal = -t;
                        look = normal;
                        break;
                    }

                    Vector2 next = pos + t * step;
                    if (OutsideRoom(next)) { Face(-facing); break; } // safety net: never leave its room

                    // outer corner: no surface under the next spot → swing around the edge onto the face below it
                    if (!Cast(next, -n, hh + 0.1f, out _))
                    {
                        // find that face: cast back along the surface from just under its level
                        Vector2 under0 = next - n * (hh + 0.05f);
                        if (onPlank || !Cast(under0, -t, step + 0.6f, out RaycastHit2D face) || face.collider.usedByEffector)
                        {
                            Face(-facing); // a plank end, or nothing to curl onto: turn around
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

        /// <summary>On a ceiling, the player below within reach, nothing in between, on screen.</summary>
        private bool CanDrop(float now)
        {
            if (!player || now < nextDropAt || IsBlind || normal.y > -0.7f) return false;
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
                // a jump-through plank only counts as something to stand on from above
                if (c.usedByEffector && Vector2.Dot(dir, Vector2.down) < 0.9f) continue;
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
