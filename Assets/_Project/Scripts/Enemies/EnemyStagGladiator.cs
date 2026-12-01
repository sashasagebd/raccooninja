using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// STAG GLADIATOR (Trunk floor 2+, Dec 2026). A heavy stag beetle that uses the room against you; positioning decides
    /// everything.
    /// <list type="bullet">
    /// <item><b>Front guard:</b> its horns block slashes from the front (clank). Its back is open. It turns slowly.</item>
    /// <item><b>Horn sweep</b> (yellow): a wide arc in front. Parryable → long stagger, guard down (×2).</item>
    /// <item><b>Grab and throw</b> (red, close): catches you in its horns and throws you, toward thorns if there are any
    /// nearby. A missed grab overreaches: an opening.</item>
    /// <item><b>Ground stomp</b> (red): you've been behind it or on its back too long: a hop and a landing shockwave along
    /// the floor. Jump it.</item>
    /// </list>
    /// </summary>
    public class EnemyStagGladiator : EnemyBase, IParryable
    {
        public override int ThreatCost => 5;
        public override int MaxPerRoom => 1;
        public override float MinSpawnWidth => 5f;
        public override int AttackWeight => 2;

        private enum State { Engage, SweepTell, Sweep, GrabTell, Grab, Hold, Overreach, StompTell, StompAir, Recover, Turning, Stunned }

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 1.6f;
        [SerializeField] private float detectRange = 11f;
        [Tooltip("Turning around to face you takes this long (your window to hit its back).")]
        [SerializeField] private float turnTime = 0.55f;

        [Header("Sweep")]
        [SerializeField] private float sweepRange = 3.2f;
        [SerializeField] private float sweepTell = 0.55f;
        [SerializeField] private float sweepActive = 0.2f;
        [SerializeField] private float sweepRecover = 0.6f;
        [SerializeField] private float parryStun = 1.8f;

        [Header("Grab and throw")]
        [SerializeField] private float grabRange = 1.9f;
        [SerializeField] private float grabTell = 0.45f;
        [SerializeField] private float grabActive = 0.22f;
        [SerializeField] private float holdTime = 0.4f;
        [SerializeField] private Vector2 throwVelocity = new(15f, 7f);
        [SerializeField] private int throwDamage = 1;
        [Tooltip("Looks this far for thorns to throw you into.")]
        [SerializeField] private float hazardLook = 9f;
        [SerializeField] private float overreachTime = 0.9f;

        [Header("Stomp")]
        [Tooltip("You've been behind it (or on it) this long: it stomps.")]
        [SerializeField] private float behindTimeToStomp = 0.6f;
        [SerializeField] private float stompTell = 0.4f;
        [SerializeField] private float stompHop = 7f;
        [SerializeField] private float shockRange = 3.2f;
        [SerializeField] private float stompRecover = 0.6f;

        [Header("Hits")]
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockback = 13f;
        [SerializeField] private float clankRecoil = 7f;
        [SerializeField] private float attackGap = 0.6f;

        [Header("Colors")]
        [SerializeField] private Color parryTell = new(1f, 0.95f, 0.55f);
        [SerializeField] private Color redTell = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color guardFlash = new(1f, 1f, 0.8f);

        private State state = State.Engage;
        private float stateUntil, nextAttackAt, behindTime, clankUntil;
        private bool leftGround;
        private EnemyHitbox sweepBox, shockBox;
        private PlayerController held;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool IsAttackHitbox(EnemyHitbox h) => h == sweepBox || h == shockBox;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;
        private bool GuardUp => state != State.Stunned && state != State.Overreach && state != State.Recover;

        protected override void Awake()
        {
            base.Awake();
            Vector2 size = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size : new Vector2(1.6f, 1.4f);
            sweepBox = NewAttackHitbox("SweepHitbox", new Vector2(2.4f, size.y + 0.6f), new Vector2(size.x * 0.5f + 0.9f, 0.1f), true, damage, knockback);
            shockBox = NewAttackHitbox("ShockHitbox", new Vector2(shockRange * 2f + size.x, 0.8f), new Vector2(0f, -size.y * 0.5f + 0.35f), false, damage, knockback);
            health.DamageFilters.Add(GuardFilter);
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        // ---------------------------------------------------------------- guard

        /// <summary>Slashes from in front of it clank off its horns (unless it's open).</summary>
        private bool GuardFilter(DamageInfo info)
        {
            if (!info.IsSlash || !GuardUp) return false;
            float dx = info.SourcePosition.x - transform.position.x;
            bool front = Mathf.Abs(dx) < 0.05f || Mathf.Sign(dx) == facing;
            bool above = bodyCollider && info.SourcePosition.y > bodyCollider.bounds.max.y;
            if (!front || above) return false; // the back and the top are open
            clankUntil = Time.time + 0.1f;
            Sound("bonk", 0.9f, 1.6f);
            FxSprite.Ring((Vector2)transform.position + new Vector2(facing * BodyHalf.x, 0.2f), 0.6f, guardFlash, 0.1f);
            if (info.Source && info.Source.TryGetComponent(out PlayerController pc)) pc.Recoil(Mathf.Sign(dx) * clankRecoil, 0.12f);
            return true;
        }

        // ---------------------------------------------------------------- AI

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Engage:
                {
                    if (!player || !IsAlerted) { v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt); break; }
                    Vector2 to = PlayerCenter - (Vector2)transform.position;
                    bool behind = Mathf.Abs(to.x) > 0.2f && Mathf.Sign(to.x) != facing;
                    bool onBack = bodyCollider && PlayerFeet.y > bodyCollider.bounds.max.y - 0.2f && Mathf.Abs(to.x) < BodyHalf.x + 0.6f;
                    bool close = Mathf.Abs(to.x) < shockRange + 0.5f && Mathf.Abs(to.y) < 2.5f;
                    behindTime = (behind || onBack) && close ? behindTime + Dt : 0f;

                    if (IsGrounded && now >= nextAttackAt)
                    {
                        if (behindTime >= behindTimeToStomp && TryTakeMeleeToken())
                        {
                            v.x = 0f;
                            Enter(State.StompTell, ReactionDelay(stompTell));
                            break;
                        }
                        bool level = Mathf.Abs(to.y) < 1.6f;
                        if (!behind && level && Mathf.Abs(to.x) <= grabRange && TryTakeMeleeToken())
                        {
                            v.x = 0f;
                            Enter(State.GrabTell, ReactionDelay(grabTell));
                            break;
                        }
                        if (!behind && level && Mathf.Abs(to.x) <= sweepRange && TryTakeMeleeToken())
                        {
                            v.x = 0f;
                            Enter(State.SweepTell, ReactionDelay(sweepTell));
                            break;
                        }
                    }
                    if (behind && !onBack) { Enter(State.Turning, turnTime); v.x = 0f; break; } // slow to turn
                    v = Mathf.Abs(to.x) > grabRange * 0.8f ? NavigateTo(v, player.position, walkSpeed) : new Vector2(0f, v.y);
                    break;
                }

                case State.Turning:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil) { FacePlayer(); Enter(State.Engage, 0f); }
                    break;

                case State.SweepTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil) { sweepBox.SetActive(true); Enter(State.Sweep, sweepActive); Sound("slash", 1f, 0.7f); }
                    break;

                case State.Sweep:
                    v.x = facing * 2f;
                    if (now >= stateUntil) { sweepBox.SetActive(false); v.x = 0f; Enter(State.Recover, sweepRecover); }
                    break;

                case State.GrabTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil) { Enter(State.Grab, grabActive); Sound("slash", 0.9f, 0.9f); }
                    break;

                case State.Grab:
                    v.x = facing * 4f;
                    if (TryGrab()) { v.x = 0f; Enter(State.Hold, holdTime); break; }
                    if (now >= stateUntil) { v.x = 0f; Enter(State.Overreach, overreachTime); } // missed: overreached
                    break;

                case State.Hold:
                    v.x = 0f;
                    if (held == null || !held.isActiveAndEnabled) { Enter(State.Recover, sweepRecover); break; }
                    {
                        Vector2 horns = (Vector2)transform.position + new Vector2(facing * (BodyHalf.x + 0.6f), 0.6f);
                        Vector2 body = held.BodyCollider ? (Vector2)held.BodyCollider.bounds.center : (Vector2)held.transform.position;
                        held.Yank(Vector2.ClampMagnitude((horns - body) / Dt, 25f), 0.12f);
                    }
                    if (now >= stateUntil) Throw();
                    break;

                case State.Overreach:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil) EndAttack(now);
                    break;

                case State.StompTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        v = new Vector2(0f, stompHop);
                        leftGround = false;
                        Enter(State.StompAir, 1.5f);
                        Sound("jump", 0.8f, 0.6f);
                    }
                    break;

                case State.StompAir:
                    if (!IsGrounded) leftGround = true;
                    if ((leftGround && IsGrounded) || now >= stateUntil)
                    {
                        shockBox.SetActive(true);
                        CameraShake.Add(0.3f);
                        Sound("boss_slam", 0.8f, 1.2f);
                        FxSprite.Spawn(ProceduralSprites.SoftCircle, Feet, new Vector2(1f, 0.4f), new Vector2(shockRange * 2.2f, 0.8f),
                                       new Color(0.7f, 0.55f, 0.4f, 0.7f), 0.25f);
                        Enter(State.Recover, stompRecover);
                    }
                    break;

                case State.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (shockBox.isActiveAndEnabled && now >= stateUntil - stompRecover + 0.15f) shockBox.SetActive(false);
                    if (now >= stateUntil) EndAttack(now);
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil) { health.IncomingDamageMultiplier = 1f; EndAttack(now); }
                    break;
            }
            return v;
        }

        private void EndAttack(float now)
        {
            sweepBox.SetActive(false);
            shockBox.SetActive(false);
            held = null;
            ReleaseAttackToken();
            nextAttackAt = now + attackGap;
            behindTime = 0f;
            Enter(State.Engage, 0f);
        }

        private bool TryGrab()
        {
            Vector2 at = (Vector2)transform.position + new Vector2(facing * (BodyHalf.x + 0.6f), 0.1f);
            var c = Physics2D.OverlapBox(at, new Vector2(1.3f, 1.6f), 0f, LayerMask.GetMask("Player"));
            if (!c) return false;
            var pc = c.GetComponentInParent<PlayerController>();
            var h = c.GetComponentInParent<Health>();
            if (!pc || (h && (h.IsInvulnerable || h.IsDead))) return false;
            held = pc;
            Sound("hurt", 0.6f, 0.8f);
            return true;
        }

        /// <summary>Throw toward thorns within reach if there are any, else forward (away from a wall behind you).</summary>
        private void Throw()
        {
            if (!held) { Enter(State.Recover, sweepRecover); return; }
            int dir = ThrowDirection();
            held.Yank(new Vector2(dir * throwVelocity.x, throwVelocity.y), 0.45f);
            if (held.TryGetComponent(out Health h))
                h.TakeDamage(new DamageInfo
                {
                    Amount = throwDamage, SourcePosition = transform.position, Knockback = 0f, Parryable = false,
                    SourceTeam = Team.Enemy, Source = gameObject,
                });
            Sound("charge", 0.9f, 0.8f);
            CameraShake.Add(0.2f);
            held = null;
            Enter(State.Recover, sweepRecover);
        }

        private int ThrowDirection()
        {
            int best = facing;
            float bestDist = float.MaxValue;
            Vector2 from = transform.position;
            foreach (var hz in FindObjectsByType<Hazard>(FindObjectsSortMode.None))
            {
                if (!hz || !hz.isActiveAndEnabled || hz.GetComponent<ThornBud>()) continue;
                Vector2 p = hz.transform.position;
                float d = Mathf.Abs(p.x - from.x);
                if (d > hazardLook || Mathf.Abs(p.y - from.y) > 4f) continue;
                if (d < bestDist) { bestDist = d; best = p.x >= from.x ? 1 : -1; }
            }
            // no thorns near: throw it forward, unless that's straight into a wall
            if (bestDist == float.MaxValue && Physics2D.Raycast(from, new Vector2(best, 0f), 3f, groundMask)) best = -best;
            return best;
        }

        private void Stun(float duration, float multiplier)
        {
            sweepBox.SetActive(false);
            shockBox.SetActive(false);
            held = null;
            ReleaseAttackToken();
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, 2f);
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (state == State.Hold) { held = null; Enter(State.Recover, sweepRecover); } // a hit makes it drop you
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.SweepTell: PlayAnim("sweep", 0f); Sound("telegraph", 0.9f, 0.8f); break;
                case State.Sweep: PlayAnim("sweep"); break;
                case State.GrabTell: PlayAnim("grab", 0f); Sound("telegraph_heavy", 0.9f, 0.9f); break;
                case State.Grab: case State.Hold: PlayAnim("grab"); break;
                case State.StompTell: case State.StompAir: PlayAnim("stomp", 0f); Sound("telegraph_heavy", 0.9f, 0.7f); break;
                case State.Stunned: case State.Overreach: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state is State.SweepTell or State.Sweep or State.GrabTell or State.Grab or State.Hold) return;
            base.Face(dir);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (state is State.Sweep or State.Grab or State.Hold or State.StompAir) return; // committed
            base.ApplyKnockback(info, kb);
        }

        protected override void OnAIDisabled()
        {
            sweepBox.SetActive(false);
            shockBox.SetActive(false);
            held = null;
            ReleaseAttackToken();
            if (state != State.Stunned) state = State.Engage;
        }

        protected override Color TintColor(float now)
        {
            if (now < clankUntil) return guardFlash;
            return state switch
            {
                State.SweepTell => Blink(now, parryTell),
                State.Sweep => parryTell,
                State.GrabTell or State.StompTell => Blink(now, redTell),
                State.Grab or State.StompAir => redTell,
                State.Stunned => staggerTint,
                _ => baseColor,
            };
        }
    }
}
