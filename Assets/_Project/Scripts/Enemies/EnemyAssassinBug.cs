using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// ASSASSIN BUG (Canopy floor 3+, Trunk 2+, Dec 2026). Fragile, patient and deadly: a fight about not panicking.
    /// <list type="bullet">
    /// <item><b>Stalk:</b> walks just outside its reach on your level, mirroring you.</item>
    /// <item><b>Feint:</b> a yellow tell, then no attack, baiting your parry; the next stab after a feint comes fast.</item>
    /// <item><b>Stab</b> (yellow): a long-reach thrust. Parryable → stunned (×2).</item>
    /// <item><b>Vanish:</b> hit it and it puffs into dust, then shimmers back in behind you (or on a nearby surface).
    /// It can't be hurt while gone.</item>
    /// </list>
    /// Only 2–3 hits: reading it right wins every trade.
    /// </summary>
    public class EnemyAssassinBug : EnemyBase, IParryable
    {
        public override int ThreatCost => 3;
        public override int MaxPerRoom => 2;

        private enum State { Stalk, StabTell, Stab, FeintTell, Recover, Vanished, Reappear, Stunned }

        [Header("Stalking")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float detectRange = 10f;
        [Tooltip("Holds about this far from you.")]
        [SerializeField] private float stalkDistance = 3.6f;
        [Tooltip("Seconds between attack attempts (random in the range).")]
        [SerializeField] private Vector2 attackGap = new(1.1f, 1.9f);
        [SerializeField, Range(0f, 1f)] private float feintChance = 0.4f;

        [Header("Stab")]
        [SerializeField] private float stabTell = 0.45f;
        [Tooltip("The tell right after a feint: fast.")]
        [SerializeField] private float quickStabTell = 0.2f;
        [SerializeField] private float stabSpeed = 15f;
        [SerializeField] private float stabTime = 0.2f;
        [SerializeField] private float stabRecover = 0.45f;
        [SerializeField] private float feintBack = 4f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockback = 11f;
        [SerializeField] private float parryStun = 1.1f;

        [Header("Vanish")]
        [SerializeField] private float vanishTime = 0.6f;
        [Tooltip("Shimmers this long before it's solid again (the warning).")]
        [SerializeField] private float shimmerTime = 0.35f;
        [SerializeField] private float vanishCooldown = 3f;
        [SerializeField] private float reappearBehind = 2.4f;

        [Header("Colors")]
        [SerializeField] private Color parryTell = new(1f, 0.95f, 0.55f);

        private State state = State.Stalk;
        private float stateUntil, nextAttackAt, nextVanishAt;
        private bool quickNext;
        private EnemyHitbox stabBox;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool IsAttackHitbox(EnemyHitbox h) => h == stabBox;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;
        protected override bool ContactDamageActive => base.ContactDamageActive && state != State.Vanished && state != State.Reappear;
        private bool Gone => state == State.Vanished || state == State.Reappear;

        protected override void Awake()
        {
            base.Awake();
            Vector2 size = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size : new Vector2(0.8f, 0.9f);
            // a long proboscis: reaches well in front
            stabBox = NewAttackHitbox("StabHitbox", new Vector2(1.8f, 0.5f), new Vector2(size.x * 0.5f + 0.8f, 0.05f), true, damage, knockback);
            health.DamageFilters.Add(_ => Gone); // can't be hurt while vanished
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f || Gone) return;
            Stun(duration, damageMultiplier);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Stalk:
                {
                    if (!player || !IsAlerted) { v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt); break; }
                    Vector2 to = PlayerCenter - (Vector2)transform.position;
                    bool level = Mathf.Abs(to.y) < 1.3f;
                    if (nextAttackAt <= 0f) nextAttackAt = now + Random.Range(attackGap.x, attackGap.y);
                    if (level && IsGrounded && now >= nextAttackAt && Mathf.Abs(to.x) < stalkDistance + 1.2f && TryTakeAttackToken())
                    {
                        v.x = 0f;
                        FacePlayer();
                        bool feint = !quickNext && Random.value < feintChance;
                        Enter(feint ? State.FeintTell : State.StabTell, ReactionDelay(quickNext ? quickStabTell : stabTell));
                        quickNext = false;
                        break;
                    }
                    v = level || !CanReach(PlayerFeet) ? HoldDistance(v, stalkDistance, walkSpeed) : NavigateTo(v, player.position, walkSpeed);
                    if (!IsNavBusy && Mathf.Abs(to.x) > 0.3f) FacePlayer();
                    break;
                }

                case State.FeintTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        // no stab: a little hop back, and the next one comes fast
                        v = new Vector2(-facing * feintBack, 3f);
                        quickNext = true;
                        ReleaseAttackToken();
                        nextAttackAt = now + 0.35f;
                        Enter(State.Stalk, 0f);
                    }
                    break;

                case State.StabTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        stabBox.SetActive(true);
                        Enter(State.Stab, stabTime);
                        Sound("slash", 0.8f, 1.6f);
                    }
                    break;

                case State.Stab:
                    v.x = GroundAhead() ? facing * stabSpeed : 0f;
                    if (now >= stateUntil) { stabBox.SetActive(false); Enter(State.Recover, stabRecover); }
                    break;

                case State.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        ReleaseAttackToken();
                        nextAttackAt = now + Random.Range(attackGap.x, attackGap.y);
                        Enter(State.Stalk, 0f);
                    }
                    break;

                case State.Vanished:
                    v = Vector2.zero;
                    if (now >= stateUntil) Reappear(now);
                    break;

                case State.Reappear:
                    v = Vector2.zero;
                    if (body) body.enabled = Mathf.Repeat(now * 18f, 1f) > 0.45f; // shimmer: blinks in
                    if (now >= stateUntil) Solid();
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        nextAttackAt = now + 0.6f;
                        Enter(State.Stalk, 0f);
                    }
                    break;
            }
            return v;
        }

        /// <summary>Hit (not stunned): it vanishes in a puff of dust.</summary>
        protected override void OnHurt(DamageInfo info)
        {
            if (IsDead || Gone || state == State.Stunned || Time.time < nextVanishAt) return;
            if (health.Current <= 0) return;
            stabBox.SetActive(false);
            ReleaseAttackToken();
            FxSprite.Spawn(ProceduralSprites.SoftCircle, transform.position, Vector2.one * 0.6f, Vector2.one * 2f,
                           new Color(0.55f, 0.5f, 0.45f, 0.7f), 0.35f);
            Sound("dash", 0.6f, 0.7f);
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            if (bodyCollider) bodyCollider.enabled = false;
            if (body) body.enabled = false;
            nextVanishAt = Time.time + vanishCooldown;
            Enter(State.Vanished, vanishTime);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (Gone) return; // it vanished instead
            base.ApplyKnockback(info, kb);
        }

        /// <summary>Behind you on your floor if there's room, else back where it was.</summary>
        private void Reappear(float now)
        {
            Vector2 at = transform.position;
            if (player)
            {
                int pf = playerController ? (playerController.transform.localScale.x >= 0f ? 1 : -1) : 1;
                foreach (int side in new[] { -pf, pf })
                {
                    Vector2 probe = PlayerCenter + new Vector2(side * reappearBehind, 0.3f);
                    if (Physics2D.OverlapCircle(probe, 0.4f, groundMask)) continue; // inside a wall
                    var floor = Physics2D.Raycast(probe, Vector2.down, 3f, groundMask);
                    if (!floor) continue;
                    at = floor.point + Vector2.up * (BodyHalf.y + 0.05f);
                    break;
                }
            }
            rb.position = at;
            transform.position = at;
            if (body) body.enabled = true;
            if (player) FacePlayer();
            Enter(State.Reappear, shimmerTime);
            Sound("telegraph", 0.5f, 2f);
        }

        private void Solid()
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            if (bodyCollider) bodyCollider.enabled = true;
            if (body) body.enabled = true;
            nextAttackAt = Time.time + 0.5f;
            Enter(State.Stalk, 0f);
        }

        private void Stun(float duration, float multiplier)
        {
            stabBox.SetActive(false);
            ReleaseAttackToken();
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, 2f);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 4f, 2f);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.StabTell: case State.FeintTell: PlayAnim("windup", 0f); Sound("telegraph", 0.7f, 1.5f); break;
                case State.Stab: PlayAnim("stab", 0f); break;
                case State.Stunned: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state is State.Stab or State.StabTell) return;
            base.Face(dir);
        }

        protected override void OnAIDisabled()
        {
            stabBox.SetActive(false);
            ReleaseAttackToken();
            if (Gone) Solid();
            if (state != State.Stunned) state = State.Stalk;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.StabTell or State.FeintTell => Blink(now, parryTell),
            State.Stab => parryTell,
            State.Stunned => staggerTint,
            _ => baseColor,
        };
    }
}
