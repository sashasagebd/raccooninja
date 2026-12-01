using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// TOAD SHAMAN (Canopy floor 2+, Dec 2026). Job: <b>support: kill me first</b>. A squat toad that hangs back from the
    /// fight and croaks a <b>bark shield</b> onto one ally at a time (the one nearest you): a ring around the ally and a
    /// line back to the toad show it. The shield blocks the next hit completely, then breaks; the toad recasts a few
    /// seconds later. Kill the toad and its shield drops. It keeps its distance and hops away if you get close.
    /// Harmless on its own except for contact.
    /// </summary>
    public class EnemyToadShaman : EnemyBase
    {
        public override int ThreatCost => 2;
        public override EnemyRole Role => EnemyRole.Ranged; // hangs back
        public override int MaxPerRoom => 1;

        private enum State { Idle, Cast, Hop }

        [Header("Shield")]
        [Tooltip("Shields allies within this distance of it.")]
        [SerializeField] private float castRange = 11f;
        [Tooltip("Croaks this long before the shield appears (green blink): hit it to stop the cast.")]
        [SerializeField] private float castTime = 0.8f;
        [Tooltip("After a shield breaks (or a cast is stopped), this long before it casts again.")]
        [SerializeField] private float recastDelay = 4f;
        [Tooltip("First cast this long after it notices you.")]
        [SerializeField] private float firstCastDelay = 1.2f;

        [Header("Keeping away")]
        [SerializeField] private float detectRange = 11f;
        [Tooltip("Tries to stay about this far from you.")]
        [SerializeField] private float keepDistance = 6.5f;
        [SerializeField] private float walkSpeed = 2f;
        [Tooltip("You get this close: it hops away.")]
        [SerializeField] private float hopTrigger = 2.6f;
        [SerializeField] private Vector2 hopVelocity = new(6.5f, 9f);
        [SerializeField] private float hopCooldown = 2.2f;

        [Header("Look")]
        [SerializeField] private Color castColor = new(0.5f, 1f, 0.45f);

        private State state = State.Idle;
        private float stateUntil, nextCastAt = -1f, nextHopAt;
        private EnemyBase castTarget;
        private BarkShield shield;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;

        protected override void Start()
        {
            base.Start();
            PlayAnim("idle");
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Idle:
                    if (!player || !IsAlerted)
                    {
                        v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                        break;
                    }
                    if (nextCastAt < 0f) nextCastAt = now + firstCastDelay;
                    // too close: hop away from you
                    if (IsGrounded && now >= nextHopAt && Mathf.Abs(ToPlayer.x) < hopTrigger && Mathf.Abs(ToPlayer.y) < 2f)
                    {
                        float away = -Mathf.Sign(ToPlayer.x == 0f ? facing : ToPlayer.x);
                        if (WallBehindAt(away)) away = -away; // cornered: hop over you instead
                        v = new Vector2(away * hopVelocity.x, hopVelocity.y);
                        Face((int)away);
                        nextHopAt = now + hopCooldown;
                        Enter(State.Hop, 0.25f);
                        Sound("jump", 0.6f, 1.3f);
                        break;
                    }
                    if (shield == null && now >= nextCastAt && IsGrounded && PickTarget(out castTarget))
                    {
                        v.x = 0f;
                        FacePlayer();
                        Enter(State.Cast, castTime);
                        Sound("telegraph", 0.7f, 0.6f); // a low croak
                        break;
                    }
                    v = HoldDistance(v, keepDistance, walkSpeed);
                    if (Mathf.Abs(ToPlayer.x) > 0.3f) FacePlayer();
                    break;

                case State.Cast:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (castTarget == null || castTarget.IsDead) { Enter(State.Idle, 0f); nextCastAt = now + 0.5f; break; }
                    if (now >= stateUntil)
                    {
                        shield = BarkShield.Apply(castTarget, this);
                        castTarget = null;
                        Enter(State.Idle, 0f);
                    }
                    break;

                case State.Hop:
                    if (now >= stateUntil && IsGrounded) Enter(State.Idle, 0f);
                    break;
            }
            return v;
        }

        private bool WallBehindAt(float dir) =>
            Physics2D.Raycast(transform.position, new Vector2(dir, 0f), 1.5f, groundMask) || !GroundAheadDir(dir);

        private bool GroundAheadDir(float dir)
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(dir * 1.2f, 0f);
            return Physics2D.Raycast(origin, Vector2.down, 2.5f, groundMask);
        }

        /// <summary>The ally to shield: alive, in its room, in range, not shielded, not another shaman; nearest to you.</summary>
        private bool PickTarget(out EnemyBase best)
        {
            best = null;
            float bestScore = float.MaxValue;
            Vector2 me = transform.position, p = player ? (Vector2)player.position : me;
            foreach (var e in AllActive)
            {
                if (e == null || e == this || e.IsDead || e is EnemyToadShaman || e.IsBoss) continue;
                if (e is EnemyBat || e is EnemyWasp || e is EnemyTermiteWorker) continue; // one-hit swarm: not worth a shield
                if (room != null && e.HomeRoom != room) continue;
                if (e.GetComponent<BarkShield>()) continue;
                Vector2 at = e.transform.position;
                if (Vector2.Distance(me, at) > castRange) continue;
                float score = Vector2.Distance(at, p);
                if (score < bestScore) { bestScore = score; best = e; }
            }
            return best != null;
        }

        /// <summary>Called by its shield when it breaks or drops.</summary>
        public void ShieldGone(BarkShield s, bool broken)
        {
            if (s != shield) return;
            shield = null;
            nextCastAt = Time.time + recastDelay;
        }

        /// <summary>A hit while croaking stops the cast.</summary>
        protected override void OnHurt(DamageInfo info)
        {
            if (state != State.Cast) return;
            castTarget = null;
            nextCastAt = Time.time + recastDelay * 0.5f;
            Enter(State.Idle, 0f);
        }

        protected override void OnDeath(DamageInfo info)
        {
            if (shield) shield.Remove(broken: false);
        }

        private void OnDestroy()
        {
            if (shield) shield.Remove(broken: false);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.Cast: PlayAnim("cast"); break;
                case State.Hop: PlayAnim("hop", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void OnStaggered() => OnAIDisabled();

        protected override void OnAIDisabled()
        {
            if (state == State.Cast) { castTarget = null; nextCastAt = Time.time + 1f; }
            state = State.Idle;
        }

        protected override Color TintColor(float now) => state == State.Cast ? Blink(now, castColor) : baseColor;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = castColor;
            Gizmos.DrawWireSphere(transform.position, castRange);
        }
    }
}
