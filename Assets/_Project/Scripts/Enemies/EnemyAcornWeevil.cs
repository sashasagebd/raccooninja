using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// ACORN WEEVIL (Canopy floor 2+, Dec 2026). A slow-moving turret: it crawls along any surface like the Caterpillar
    /// (floors, walls, ceilings, around corners) at a crawl, and every <see cref="fireInterval"/> s it stops, points its
    /// snout at you (<b>yellow</b> blink: the shot can be parried away) and spits a seed straight at you. On a ceiling it
    /// shoots down, on a wall sideways, on the floor up at you: shots come from every direction.
    /// Hits knock it off its surface (it re-grabs where it lands), so it's also a fine pogo target. No ceiling drop.
    /// </summary>
    public class EnemyAcornWeevil : EnemyCrawler
    {
        public override int ThreatCost => 2;
        public override EnemyRole Role => EnemyRole.Ranged;
        public override float MinSpawnWidth => 2f;
        protected override bool CanCeilingDrop => false;

        [Header("Turret")]
        [SerializeField] private float detectRange = 12f;
        [Tooltip("Seconds between shots (from the end of one to the start of the next aim).")]
        [SerializeField] private float fireInterval = 2.2f;
        [Tooltip("Stops and aims this long before spitting (the warning).")]
        [SerializeField] private float aimTime = 0.6f;
        [Tooltip("Holds still this long after a shot.")]
        [SerializeField] private float recoverTime = 0.3f;
        [Tooltip("Shots per volley (one aim, then this many in a row).")]
        [SerializeField, Min(1)] private int shotsPerVolley = 1;
        [SerializeField] private float volleyGap = 0.18f;
        [SerializeField] private ProjectileSettings seed = new()
        {
            damage = 1, knockback = 7f, speed = 6.5f, gravity = 0f, lifetime = 4f, radius = 0.22f, health = 1,
            color = new Color(0.62f, 0.42f, 0.2f),
        };
        [SerializeField] private Color aimTell = new(1f, 0.95f, 0.5f);

        private enum Fire { Crawl, Aim, Shoot, Recover }
        private Fire fire = Fire.Crawl;
        private float fireUntil, nextShotAt = -1f;
        private int shotsLeft;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // projectile attacker: not limited by the melee attack slots
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (!Attached && fire != Fire.Crawl) fire = Fire.Crawl; // knocked loose: the shot is cancelled
            switch (fire)
            {
                case Fire.Crawl:
                    if (nextShotAt < 0f && IsAlerted) nextShotAt = now + fireInterval * 0.5f; // first shot comes quicker
                    if (Crawling && IsAlerted && nextShotAt >= 0f && now >= nextShotAt && DistanceToPlayer < detectRange &&
                        IsOnScreen(transform.position) && CanShootPlayer() && AttackTokens.TryRanged(this))
                    {
                        fire = Fire.Aim;
                        fireUntil = now + aimTime * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f);
                        FaceAlongSurface();
                        PlayAnim("aim");
                        Sound("telegraph", 0.6f, 1.4f);
                        return Vector2.zero;
                    }
                    PlayAnim("idle");
                    return base.Think(v, now); // crawl on
                case Fire.Aim:
                    if (now >= fireUntil) { fire = Fire.Shoot; shotsLeft = shotsPerVolley; fireUntil = now; }
                    return Vector2.zero; // holds still (kinematic: it stays put)
                case Fire.Shoot:
                    if (now >= fireUntil)
                    {
                        Spit();
                        shotsLeft--;
                        fireUntil = now + volleyGap;
                        if (shotsLeft <= 0) { fire = Fire.Recover; fireUntil = now + recoverTime; }
                    }
                    return Vector2.zero;
                case Fire.Recover:
                    if (now >= fireUntil) { fire = Fire.Crawl; nextShotAt = now + fireInterval; ResetStuckTimer(); }
                    return Vector2.zero;
            }
            return Vector2.zero;
        }

        /// <summary>Turn so its snout (the way it walks) points toward your side.</summary>
        private void FaceAlongSurface()
        {
            if (!player) return;
            Vector2 tangent = new(normal.y, -normal.x); // walking direction for facing = +1
            float side = Vector2.Dot(PlayerCenter - pos, tangent);
            if (Mathf.Abs(side) > 0.1f) Face(side > 0f ? 1 : -1);
        }

        private void Spit()
        {
            if (!player) return;
            Vector2 tangent = new Vector2(normal.y, -normal.x) * facing;
            Vector2 origin = pos + normal * 0.25f + tangent * 0.45f; // the snout tip
            Vector2 dir = PlayerCenter - origin;
            if (dir.sqrMagnitude < 0.01f) dir = normal;
            EnemyProjectile.Spawn(origin, dir.normalized, seed, by: name);
            Sound("spore", 0.7f, 1.6f);
            PlayAnim("shoot");
        }

        protected override void OnStaggered() => fire = Fire.Crawl;
        protected override void OnAIDisabled() => fire = Fire.Crawl;

        protected override Color TintColor(float now) => fire == Fire.Aim ? Blink(now, aimTell) : base.TintColor(now);
    }
}
