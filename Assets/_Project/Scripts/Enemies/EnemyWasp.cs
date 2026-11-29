using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// WASP (made by a Wasp Nest). Tiny and fragile (one slash). Circles you loosely, then freezes in the air (red tell)
    /// and darts in a straight line (unparryable: dodge it). Its nest paces the darts so they come one at a time; with
    /// the nest dead it's frenzied (faster, darts more often). Pogo off it for free height (it dies).
    /// Costs no budget and drops no shinies.
    /// </summary>
    public class EnemyWasp : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override EnemyRole Role => EnemyRole.Filler;
        public override int ThreatCost => 1;

        private enum State { Orbit, Aim, Dart, Recover }

        [SerializeField] private float flySpeed = 4.5f;
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float orbitRadius = 3.5f;
        [SerializeField] private float orbitSpeed = 1.6f; // radians per second
        [SerializeField] private float aimTime = 0.4f;
        [SerializeField] private float dartSpeed = 13f;
        [SerializeField] private float dartTime = 0.45f;
        [SerializeField] private float recoverTime = 0.5f;
        [Tooltip("Without a nest pacing it: seconds between its own darts.")]
        [SerializeField] private float soloDartCooldown = 1.6f;
        [SerializeField] private float frenzyMultiplier = 1.4f;
        [SerializeField] private Color aimTell = new(1f, 0.15f, 0.15f);

        private State state = State.Orbit;
        private float stateUntil, angle, nextSoloDartAt, nextTryAt;
        private Vector2 dartDir;
        private EnemyWaspNest nest;
        private bool frenzied;

        protected override bool IsHunting => true;

        public void SetNest(EnemyWaspNest n) => nest = n;

        public void Frenzy()
        {
            if (frenzied) return;
            frenzied = true;
            flySpeed *= frenzyMultiplier;
            dartSpeed *= 1.15f;
            soloDartCooldown /= 2f;
        }

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f;
            ignoresAttackLimit = true; // darts are paced by the nest, not the melee slots
            angle = Random.value * Mathf.PI * 2f;
            nextTryAt = Time.time + Random.Range(0.8f, 1.6f);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (!player) return Vector2.MoveTowards(v, Vector2.zero, acceleration * Dt);
            Vector2 pos = transform.position;
            switch (state)
            {
                case State.Orbit:
                {
                    angle += orbitSpeed * (frenzied ? frenzyMultiplier : 1f) * Dt;
                    float r = orbitRadius + Mathf.Sin(now * 2.3f + angle) * 0.8f; // loose, wobbly circle
                    Vector2 goal = (Vector2)player.position + new Vector2(Mathf.Cos(angle) * r, Mathf.Abs(Mathf.Sin(angle)) * r * 0.7f + 1f);
                    v = Steer(v, goal - pos);
                    if (now >= nextTryAt && CanSeePlayer() && DistanceToPlayer < 7f)
                    {
                        nextTryAt = now + 0.3f;
                        bool go = nest && !nest.IsDead ? nest.TryDart() : now >= nextSoloDartAt;
                        if (go) { state = State.Aim; stateUntil = now + aimTime; Sound("telegraph", 0.5f, 2f); }
                    }
                    break;
                }
                case State.Aim:
                    v = Vector2.MoveTowards(v, Vector2.zero, 40f * Dt); // freeze in the air
                    if (now >= stateUntil)
                    {
                        dartDir = ((Vector2)player.position - pos).normalized;
                        state = State.Dart;
                        stateUntil = now + dartTime;
                        PlayAnim("dart", 0f);
                    }
                    break;

                case State.Dart:
                    v = dartDir * dartSpeed;
                    if (now >= stateUntil || Physics2D.Raycast(pos, dartDir, 0.5f, groundMask))
                    {
                        state = State.Recover;
                        stateUntil = now + recoverTime;
                        nextSoloDartAt = now + soloDartCooldown;
                        PlayAnim("idle");
                    }
                    break;

                case State.Recover:
                    v = Vector2.MoveTowards(v, Vector2.zero, 25f * Dt);
                    if (now >= stateUntil) { state = State.Orbit; nextTryAt = now + Random.Range(0.4f, 1f); }
                    break;
            }
            if (Mathf.Abs(v.x) > 0.2f && state != State.Aim) Face(v.x > 0 ? 1 : -1);
            else if (state == State.Aim) FacePlayer();
            return v;
        }

        private Vector2 Steer(Vector2 v, Vector2 to)
        {
            Vector2 desired = to.sqrMagnitude > 0.01f ? to.normalized * Mathf.Min(flySpeed, to.magnitude * 3f) : Vector2.zero;
            return Vector2.MoveTowards(v, desired, acceleration * Dt);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            Vector2 away = (Vector2)transform.position - info.SourcePosition;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            rb.linearVelocity = away.normalized * kb;
            StartKnockback();
            if (state != State.Orbit) { state = State.Recover; stateUntil = Time.time + recoverTime; }
        }

        protected override Vector2 KnockbackDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, knockbackDrag * Dt);
        protected override Vector2 IdleDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, 20f * Dt);

        protected override void OnStaggered() { if (state != State.Orbit) { state = State.Recover; stateUntil = Time.time + recoverTime; } }

        protected override Color TintColor(float now) => state switch
        {
            State.Aim => Blink(now, aimTell),
            State.Dart => aimTell,
            _ => frenzied ? Color.Lerp(baseColor, aimTell, 0.25f) : baseColor,
        };
    }
}
