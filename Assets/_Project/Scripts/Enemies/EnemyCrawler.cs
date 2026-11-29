using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CATERPILLAR CRAWLER (Canopy). Slowly crawls along any surface: across floors, around ledges onto walls, up walls
    /// onto ceilings, and on around (Hollow Knight crawlid-style). No attack: it only hurts on contact. Teaches the pogo
    /// (down-slash it from above) and reading a crawler's loop.
    /// While attached it has no gravity and its whole body rotates to the surface (feet on the surface, upside down on
    /// ceilings). A hit knocks it loose: it falls and re-attaches when it lands. Jump-through planks it only walks on
    /// top of (it turns around at their ends instead of curling under).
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

        private Vector2 normal = Vector2.up;   // points away from the surface it's on
        private bool attached;
        private float regrabAt, progressAt;
        private Vector2 progressPos;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[6];
        private ContactFilter2D solidFilter;

        protected override void Awake()
        {
            base.Awake();
            solidFilter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false };
            rb.gravityScale = looseGravity;
        }

        private Vector2 Tangent => new Vector2(normal.y, -normal.x) * facing; // walking direction along the surface
        private float HalfLength => bodyCollider ? ((BoxCollider2D)bodyCollider).size.x * 0.5f * Mathf.Abs(transform.localScale.x) : 0.8f;
        private float HalfHeight => bodyCollider ? ((BoxCollider2D)bodyCollider).size.y * 0.5f * Mathf.Abs(transform.localScale.y) : 0.4f;

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (!attached)
            {
                // falling: grab the floor when it lands
                if (IsGrounded && now >= regrabAt) Attach(Vector2.up, rb.position);
                v.x = Mathf.MoveTowards(v.x, 0f, 6f * Dt);
                return v;
            }

            Vector2 p = rb.position;
            Vector2 t = Tangent;
            float hl = HalfLength, hh = HalfHeight;

            // lost the surface entirely (it moved, or we were pushed off): let go
            if (!Cast(p, -normal, hh + 0.35f, out RaycastHit2D under)) { Detach(now); return v; }
            bool onPlank = under.collider.usedByEffector;

            // inner corner: a wall ahead → climb onto it (planks and doors you just turn at)
            if (Cast(p, t, hl + 0.08f, out RaycastHit2D wall))
            {
                if (onPlank || wall.collider.usedByEffector) Face(-facing);
                else Attach(-t, wall.point - t * hh + normal * (hl - hh + 0.05f));
                return Vector2.zero;
            }

            // outer corner: nothing under the front end → curl around the edge onto the face below it
            Vector2 front = p + t * hl * 0.85f;
            if (!Cast(front, -normal, hh + 0.3f, out _))
            {
                if (onPlank) { Face(-facing); return Vector2.zero; }
                // find the face we're curling onto: cast back from just past the edge, below the surface level
                Vector2 probe = p - normal * (hh + 0.35f) + t * (hl + 0.4f);
                if (Cast(probe, -t, hl + 0.8f, out RaycastHit2D face) && !face.collider.usedByEffector)
                {
                    Vector2 corner = face.point + normal * 0.35f;      // ≈ the edge itself
                    Attach(t, corner + t * hh - normal * (hl * 0.6f + 0.05f));
                    return Vector2.zero;
                }
                Face(-facing); // nothing to curl onto (a free-standing sliver): turn around
                return Vector2.zero;
            }

            // stuck check: no progress for a second → drop off and try again
            if (Vector2.Distance(p, progressPos) > 0.2f) { progressPos = p; progressAt = now; }
            else if (now - progressAt > 1.2f) { Detach(now); return v; }

            return t * speed - normal * 0.6f; // crawl along, pressed lightly onto the surface
        }

        /// <summary>Stick to a surface with this normal, body centered at <paramref name="at"/>.</summary>
        private void Attach(Vector2 newNormal, Vector2 at)
        {
            normal = newNormal.normalized;
            attached = true;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.position = at;
            rb.rotation = Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg; // local up = the surface normal
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, rb.rotation));
            progressPos = at;
            progressAt = Time.time;
        }

        /// <summary>Let go: upright again, falls with gravity until it lands.</summary>
        private void Detach(float now)
        {
            if (!attached) return;
            attached = false;
            normal = Vector2.up;
            rb.gravityScale = looseGravity;
            rb.rotation = 0f;
            transform.rotation = Quaternion.identity;
            regrabAt = now + regrabDelay;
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

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            Detach(Time.time); // a hit knocks it off its wall or ceiling
            base.ApplyKnockback(info, kb);
        }
    }
}
