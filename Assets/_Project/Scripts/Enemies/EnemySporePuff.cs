using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SPORE PUFF (Trunk). A rooted fungus. When the player is near it swells (red blink) and releases a
    /// fan of slow, gently homing spores. Spores hurt on touch (unparryable) but pop with one slash.
    /// Teaches positioning and area control. Can't be knocked back.
    /// </summary>
    public class EnemySporePuff : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Platform; // overlooks the fight
        public override float MinSpawnWidth => 2f;
        public override EnemyRole Role => EnemyRole.Ranged;

        private enum State { Idle, Windup, Cooldown }

        [Header("Spores")]
        [SerializeField] private float detectRange = 11f;
        [SerializeField] private float fireInterval = 3f;
        [SerializeField] private float windupTime = 0.6f;
        [SerializeField, Min(1)] private int sporeCount = 3;
        [Tooltip("Total fan angle in degrees.")]
        [SerializeField] private float spreadAngle = 50f;
        [Tooltip("Aim lifted upward by this much so spores arc over low cover.")]
        [SerializeField] private float upwardBias = 0.35f;
        [SerializeField] private ProjectileSettings spore = ProjectileSettings.Spore;

        [Header("Look")]
        [SerializeField] private Color fireTell = new(1f, 0.15f, 0.15f);
        [SerializeField] private float swellAmount = 0.25f;

        private State state = State.Idle;
        private float stateUntil;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // projectile attacker: not limited by the melee attack slots
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt); // rooted
            bool sees = player && DistanceToPlayer < detectRange && CanShootPlayer();

            switch (state)
            {
                case State.Idle:
                    if (sees && AttackTokens.TryRanged(this)) Enter(State.Windup, windupTime);
                    break;
                case State.Windup:
                    if (now >= stateUntil)
                    {
                        Fire();
                        Enter(State.Cooldown, fireInterval);
                    }
                    break;
                case State.Cooldown:
                    if (now >= stateUntil) state = State.Idle;
                    break;
            }

            // Swell up during the windup.
            if (body)
            {
                float t = state == State.Windup ? 1f - Mathf.Clamp01((stateUntil - now) / windupTime) : 0f;
                body.transform.localScale = bodyBaseScale * (1f + swellAmount * t);
            }
            return v;
        }

        private void Fire()
        {
            if (!player) return;
            Vector2 aim = (ToPlayer.normalized + Vector2.up * upwardBias).normalized;
            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.6f;
            for (int i = 0; i < sporeCount; i++)
            {
                float t = sporeCount == 1 ? 0.5f : i / (float)(sporeCount - 1);
                float angle = Mathf.Lerp(-spreadAngle * 0.5f, spreadAngle * 0.5f, t);
                Vector2 dir = Quaternion.Euler(0, 0, angle) * aim;
                EnemyProjectile.Spawn(origin, dir, spore, by: name);
            }
            Sound("spore");
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            if (s == State.Windup) Sound("telegraph", 0.8f, 0.8f);
        }

        protected override void OnStaggered() => OnAIDisabled(); // cancel the volley

        protected override void OnAIDisabled()
        {
            state = State.Idle;
            if (body) body.transform.localScale = bodyBaseScale;
        }

        protected override Color TintColor(float now) => state == State.Windup ? Blink(now, fireTell) : baseColor;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, detectRange);
        }
    }
}
