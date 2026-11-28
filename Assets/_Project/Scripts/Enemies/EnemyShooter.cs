using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Ground shooter ("Termite Soldier"): a moving turret. Patrols; when it sees you it keeps a preferred distance
    /// (backs off if you're close, closes in if you're far, follows you DOWN but can't climb), and fires a straight,
    /// unparryable bolt every <see cref="fireInterval"/> seconds after a short red telegraph. Bolts fly LEVEL in the
    /// direction it faces (no tracking), so it only shoots when you're roughly at its height.
    /// Bolts can be slashed out of the air. Not limited by the melee attacker slots.
    /// </summary>
    public class EnemyShooter : EnemyBase
    {
        private enum State { Patrol, Notice, Engage }

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1.5f;
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float detectRange = 11f;
        [Tooltip("Backs away if you're closer than this.")]
        [SerializeField] private float preferredMin = 4f;
        [Tooltip("Walks closer if you're farther than this.")]
        [SerializeField] private float preferredMax = 8f;

        [Header("Shooting")]
        [Tooltip("Seconds between shots.")]
        [SerializeField] private float fireInterval = 1.5f;
        [Tooltip("Off: bolts fly level in the facing direction. On: bolts aim straight at you.")]
        [SerializeField] private bool aimAtPlayer;
        [Tooltip("With level shots, only fire when you're within this height of the muzzle (otherwise it would miss).")]
        [SerializeField] private float levelShotHeight = 2f;
        [Tooltip("Telegraph before each shot (part of the interval).")]
        [SerializeField] private float windupTime = 0.3f;
        [SerializeField] private Vector2 muzzleOffset = new(0.7f, 0.25f);
        [SerializeField] private ProjectileSettings shot = ProjectileSettings.Bolt;

        [Header("Colors")]
        [SerializeField] private Color shotTell = new(1f, 0.15f, 0.15f);

        private State state = State.Patrol;
        private float stateUntil;
        private float windupUntil;      // > 0 while telegraphing a shot
        private float nextWindupAt;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state != State.Patrol;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // projectile attacker: not limited by the melee attack slots
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Patrol:
                    if (!GroundAhead() || WallAhead()) Face(-facing);
                    v.x = facing * patrolSpeed;
                    if (Sees)
                    {
                        state = State.Notice;
                        stateUntil = now + 0.3f * AIDifficulty.ReactionScale;
                        FacePlayer();
                    }
                    break;

                case State.Notice:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    FacePlayer();
                    if (now >= stateUntil)
                    {
                        state = State.Engage;
                        nextWindupAt = now; // first shot right after noticing (still telegraphed)
                    }
                    break;

                case State.Engage:
                    v = Engage(v, now);
                    break;
            }
            return v;
        }

        private Vector2 Engage(Vector2 v, float now)
        {
            if (!Sees && !RemembersPlayer) { state = State.Patrol; ResetNav(); windupUntil = 0f; return v; }

            // ---- telegraphing a shot: plant feet, then fire
            if (windupUntil > 0f)
            {
                v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                if (now >= windupUntil)
                {
                    Fire();
                    windupUntil = 0f;
                    nextWindupAt = now + Mathf.Max(0.05f, fireInterval - windupTime); // shots are fireInterval apart
                }
                return v;
            }

            // ---- reposition to keep a comfortable range
            bool grounded = IsGrounded && !IsNavBusy;
            if (Sees && player)
            {
                float dx = player.position.x - transform.position.x;
                float dist = Mathf.Abs(dx);
                if (dist < preferredMin) v = WalkToward(v, transform.position.x - Mathf.Sign(dx) * 2f, moveSpeed);
                else if (dist > preferredMax) v = NavigateTo(v, player.position, moveSpeed);
                else v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                if (!IsNavBusy) FacePlayer();

                bool inLine = aimAtPlayer || Mathf.Abs(player.position.y - transform.position.y) < levelShotHeight;
                if (grounded && inLine && now >= nextWindupAt)
                {
                    FacePlayer();
                    windupUntil = now + windupTime;
                    v.x = 0f;
                }
            }
            else
            {
                // lost sight: go where it last saw you (drops down, can't climb)
                v = NavigateTo(v, lastSeenPos, moveSpeed);
            }
            return v;
        }

        private void Fire()
        {
            if (!player) return;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(muzzleOffset.x * facing, muzzleOffset.y);
            Vector2 dir = aimAtPlayer ? (Vector2)player.position - muzzle : new Vector2(facing, 0f);
            EnemyProjectile.Spawn(muzzle, dir, shot);
        }

        protected override void OnStaggered() => windupUntil = 0f;   // stagger cancels the shot
        protected override void OnAIDisabled() { windupUntil = 0f; ResetNav(); }

        protected override void OnHurt(DamageInfo info)
        {
            if (player) { lastSeenPos = player.position; lastSeenTime = Time.time; }
            if (state == State.Patrol) { state = State.Engage; nextWindupAt = Time.time + 0.4f; }
        }

        protected override Color TintColor(float now) => windupUntil > 0f ? Blink(now, shotTell) : baseColor;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectRange);
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, preferredMin);
            Gizmos.DrawWireSphere(transform.position, preferredMax);
        }
    }
}
