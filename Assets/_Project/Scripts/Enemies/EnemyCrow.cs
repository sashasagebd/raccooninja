using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CROW BOMBER (Canopy, Trunk outcrops). Flies above the player and drops acorn bombs after a
    /// red-blink telegraph. Bombs explode on the ground or on contact (unparryable): dash out of the
    /// blast. You can also pogo off a bomb to pop it. No gravity, so knockback pushes it in any direction.
    /// </summary>
    public class EnemyCrow : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override EnemyRole Role => EnemyRole.Ranged;

        private enum State { Patrol, Track, Windup }

        [Header("Flight")]
        [SerializeField] private float flySpeed = 5f;
        [SerializeField] private float acceleration = 14f;
        [Tooltip("Height above the player it tries to hover at.")]
        [SerializeField] private float hoverHeight = 4.5f;
        [Tooltip("Stays at least this far below any ceiling above the player.")]
        [SerializeField] private float ceilingMargin = 1.2f;
        [SerializeField] private float patrolRange = 4f;
        [SerializeField] private float patrolHeight = 3.5f;
        [SerializeField] private float detectRange = 12f;

        [Header("Bombing")]
        [SerializeField] private float dropInterval = 1.8f;
        [SerializeField] private float windupTime = 0.45f;
        [Tooltip("Drops once it's within this horizontal distance of the player.")]
        [SerializeField] private float dropAlignTolerance = 0.8f;
        [SerializeField] private ProjectileSettings bomb = ProjectileSettings.AcornBomb;

        [Header("Colors")]
        [SerializeField] private Color dropTell = new(1f, 0.15f, 0.15f);

        private State state = State.Patrol;
        private float stateUntil;
        private float nextDrop;
        private Vector2 home;
        private int patrolDir = 1;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // projectile attacker: not limited by the melee attack slots
            rb.gravityScale = 0f;
        }

        protected override void Start()
        {
            base.Start();
            home = transform.position;
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            Vector2 pos = transform.position;
            Vector2 goal;
            bool sees = player && (DistanceToPlayer < detectRange || IsAlerted);

            switch (state)
            {
                case State.Patrol:
                    if (sees) { state = State.Track; goto case State.Track; }
                    float px = home.x + patrolDir * patrolRange;
                    if (Mathf.Abs(pos.x - px) < 0.3f || WallAhead(1f)) patrolDir = -patrolDir;
                    goal = new Vector2(home.x + patrolDir * patrolRange, home.y + patrolHeight);
                    break;

                case State.Track:
                    if (!player || (!IsAlerted && DistanceToPlayer > detectRange * 1.5f)) { state = State.Patrol; goal = pos; break; }
                    goal = HoverPoint();
                    if (now >= nextDrop && Mathf.Abs(player.position.x - pos.x) < dropAlignTolerance && AttackTokens.TryRanged(this))
                    {
                        state = State.Windup;
                        stateUntil = now + windupTime;
                        Sound("telegraph");
                    }
                    break;

                case State.Windup:
                    goal = pos; // hover in place while telegraphing
                    if (now >= stateUntil)
                    {
                        DropBomb(v);
                        nextDrop = now + dropInterval;
                        state = State.Track;
                    }
                    break;

                default:
                    goal = pos;
                    break;
            }

            PlayAnim(state == State.Windup ? "drop" : "idle"); // legs open, bomb ready
            Vector2 to = goal - pos;
            Vector2 desired = to.sqrMagnitude > 0.0025f ? to.normalized * Mathf.Min(flySpeed, to.magnitude * 3f) : Vector2.zero;
            v = Vector2.MoveTowards(v, desired, acceleration * Dt);
            if (Mathf.Abs(v.x) > 0.2f) Face(v.x > 0 ? 1 : -1);
            return v;
        }

        /// <summary>Above the player, clamped under the ceiling.</summary>
        private Vector2 HoverPoint()
        {
            Vector2 p = player.position;
            float y = p.y + hoverHeight;
            RaycastHit2D ceiling = Physics2D.Raycast(p, Vector2.up, hoverHeight + ceilingMargin + 1f, groundMask);
            if (ceiling) y = Mathf.Min(y, ceiling.point.y - ceilingMargin);
            return new Vector2(p.x, Mathf.Max(y, p.y + 2f));
        }

        private void DropBomb(Vector2 v)
        {
            Vector2 spawn = (Vector2)transform.position + Vector2.down * 0.5f;
            var dir = new Vector2(v.x * 0.15f, -1f);
            EnemyProjectile.Spawn(spawn, dir, bomb);
            Sound("bomb_drop");
        }

        // Flying: knockback in any direction, and drag on both axes.
        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            Vector2 away = (Vector2)transform.position - info.SourcePosition;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            rb.linearVelocity = away.normalized * kb + Vector2.up * 1.5f;
            StartKnockback();
        }

        protected override Vector2 KnockbackDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, knockbackDrag * Dt);
        protected override Vector2 IdleDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, 20f * Dt);

        protected override void OnAIDisabled()
        {
            if (state == State.Windup) state = State.Track;
        }

        protected override void OnStaggered()
        {
            if (state == State.Windup) state = State.Track; // cancel the drop
        }

        protected override Color TintColor(float now) => state == State.Windup ? Blink(now, dropTell) : baseColor;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectRange);
        }
    }
}
