using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// BAT (made by a Bat Roost, Nov 29). Tiny and fragile (one slash). Flutters around you erratically, and every
    /// couple of seconds squeaks, pauses a beat and swoops straight at you (contact damage). Pogo off it for height
    /// (it dies). Costs no budget and drops one shiny.
    /// </summary>
    public class EnemyBat : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override EnemyRole Role => EnemyRole.Filler;
        public override int ThreatCost => 1;

        private enum State { Flutter, Pause, Swoop }

        [SerializeField] private float flySpeed = 5.5f;
        [SerializeField] private float acceleration = 22f;
        [SerializeField] private float swoopSpeed = 11f;
        [SerializeField] private float swoopTime = 0.4f;
        [SerializeField] private float pauseTime = 0.25f;
        [SerializeField] private Vector2 swoopEvery = new(1.6f, 3f);
        [SerializeField] private Color swoopTell = new(1f, 0.15f, 0.15f);

        private State state = State.Flutter;
        private float stateUntil, nextJitterAt, nextSwoopAt;
        private Vector2 jitter, swoopDir;

        protected override bool IsHunting => true;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f;
            ignoresAttackLimit = true;
            nextSwoopAt = Time.time + Random.Range(swoopEvery.x, swoopEvery.y);
        }

        /// <summary>Burst out of the roost with this velocity.</summary>
        public void Scatter(Vector2 velocity)
        {
            if (rb) rb.linearVelocity = velocity;
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (!player) return Vector2.MoveTowards(v, Vector2.zero, acceleration * Dt);
            Vector2 pos = transform.position;
            switch (state)
            {
                case State.Flutter:
                    if (now >= nextJitterAt)
                    {
                        nextJitterAt = now + Random.Range(0.25f, 0.5f);
                        jitter = Random.insideUnitCircle * 2.2f + Vector2.up * 1.6f; // erratic, a bit above you
                    }
                    v = Vector2.MoveTowards(v, Steer((Vector2)player.position + jitter - pos), acceleration * Dt);
                    if (now >= nextSwoopAt && DistanceToPlayer < 7f && CanSeePlayer())
                    {
                        state = State.Pause;
                        stateUntil = now + pauseTime;
                        Sound("telegraph", 0.35f, 2.4f);
                    }
                    break;
                case State.Pause:
                    v = Vector2.MoveTowards(v, Vector2.zero, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        swoopDir = ((Vector2)player.position + Vector2.up * 0.4f - pos).normalized;
                        state = State.Swoop;
                        stateUntil = now + swoopTime;
                    }
                    break;
                case State.Swoop:
                    v = swoopDir * swoopSpeed;
                    if (now >= stateUntil || Physics2D.OverlapCircle(pos + swoopDir * 0.4f, 0.2f, groundMask))
                    {
                        state = State.Flutter;
                        nextSwoopAt = now + Random.Range(swoopEvery.x, swoopEvery.y);
                    }
                    break;
            }
            if (Mathf.Abs(v.x) > 0.2f) Face(v.x > 0 ? 1 : -1);
            PlayAnim(state == State.Swoop ? "swoop" : "idle");
            return v;
        }

        private Vector2 Steer(Vector2 to) => to.sqrMagnitude > 0.01f ? to.normalized * Mathf.Min(flySpeed, to.magnitude * 3f) : Vector2.zero;

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            Vector2 away = (Vector2)transform.position - info.SourcePosition;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            rb.linearVelocity = away.normalized * kb;
            state = State.Flutter;
            StartKnockback();
        }

        protected override Vector2 KnockbackDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, knockbackDrag * Dt);
        protected override Vector2 IdleDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, 20f * Dt);

        protected override Color TintColor(float now) => state == State.Pause ? Blink(now, swoopTell) : baseColor;
    }
}
