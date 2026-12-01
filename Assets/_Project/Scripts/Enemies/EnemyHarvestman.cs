using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// HARVESTMAN (Nov 30): a long-legged spider on the back wall. It crawls through everything in the room (platforms,
    /// ledges, walls; only the room's outer walls hold it in) and just follows you, slowly and steadily. Contact damage only:
    /// it's pressure, so you can't park somewhere safe. One or two slashes; pogo off it.
    /// </summary>
    public class EnemyHarvestman : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override EnemyRole Role => EnemyRole.Filler;
        public override int ThreatCost => 1;

        [SerializeField] private float crawlSpeed = 2.3f;
        [SerializeField] private float acceleration = 6f;
        [SerializeField] private float detectRange = 9f;
        [Tooltip("It aims at you plus a little wobble, so it doesn't sit exactly on your head.")]
        [SerializeField] private float wobble = 0.6f;

        private Rect arena;
        private bool hasArena;
        private float wobbleSeed;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f;
            ignoresAttackLimit = true; // contact only: not limited by the melee attack slots
            wobbleSeed = Random.value * 10f;
        }

        protected override void Start()
        {
            base.Start();
            // through every solid in the room (the room's outer walls are kept as a clamp below)
            if (bodyCollider)
            {
                Rect r = navArea ? navArea.Bounds : new Rect((Vector2)transform.position - Vector2.one * 30f, Vector2.one * 60f);
                foreach (var c in Physics2D.OverlapBoxAll(r.center, r.size, 0f, groundMask))
                    if (c) Physics2D.IgnoreCollision(bodyCollider, c, true);
            }
            hasArena = EnemyProjectile.ArenaAt(transform.position, out arena);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (!player || !IsAlerted) return Vector2.MoveTowards(v, Vector2.zero, acceleration * Dt);
            Vector2 pos = rb.position;
            Vector2 goal = PlayerCenter + new Vector2(Mathf.Sin(now * 1.3f + wobbleSeed), Mathf.Cos(now * 1.7f + wobbleSeed)) * wobble;
            Vector2 to = goal - pos;
            Vector2 desired = to.sqrMagnitude > 0.01f ? to.normalized * Mathf.Min(crawlSpeed, to.magnitude * 2f) : Vector2.zero;
            v = Vector2.MoveTowards(v, desired, acceleration * Dt);
            if (Mathf.Abs(v.x) > 0.2f) Face(v.x > 0 ? 1 : -1);
            PlayAnim("walk", Mathf.Clamp(v.magnitude / crawlSpeed, 0.3f, 1.5f));
            return v;
        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!hasArena || !rb) return;
            // the room's outer walls hold it in
            Vector2 h = BodyHalf;
            Vector2 p = rb.position;
            Vector2 c = new Vector2(Mathf.Clamp(p.x, arena.xMin + h.x, arena.xMax - h.x), Mathf.Clamp(p.y, arena.yMin + h.y, arena.yMax - h.y));
            if (c != p)
            {
                rb.position = c;
                Vector2 vel = rb.linearVelocity;
                if (c.x != p.x) vel.x = 0f;
                if (c.y != p.y) vel.y = 0f;
                rb.linearVelocity = vel;
            }
        }

        // Crawling on the wall: knockback in any direction, and drag on both axes.
        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            Vector2 away = (Vector2)transform.position - info.SourcePosition;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            rb.linearVelocity = away.normalized * kb * 0.8f;
            StartKnockback();
        }

        protected override Vector2 KnockbackDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, 30f * Dt);
        protected override Vector2 IdleDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, 20f * Dt);
    }
}
