using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// LEAF MANTIS (Canopy and Trunk). A patient duelist as tall as the raccoon. It waits disguised as a leaf until you
    /// come close, then alternates between two moves:
    /// <list type="bullet">
    /// <item><b>Guard</b> (steady green glow): your slashes are blocked and it <b>counters</b> at once (unparryable).
    ///   Wait it out (it's left open for a moment) or <b>pogo its head</b> to break the guard (long stagger, ×2 damage).
    ///   Item effects (Claw Wave, lightning, burn…) still hit it while it guards.</item>
    /// <item><b>Lunge</b> (yellow tell): a fast double slash. <b>Parryable</b>: a parry staggers it.</item>
    /// </list>
    /// It guards more often when you're close and swinging. Rewards reading it instead of mashing.
    /// </summary>
    public class EnemyMantis : EnemyBase, IParryable
    {
        public override int ThreatCost => 3;
        public override float MinSpawnWidth => 2.5f;

        private enum State { Hidden, Notice, Stalk, Guard, Counter, LungeWindup, Lunge, Recover, Open, Stunned }

        [Header("Movement")]
        [SerializeField] private float stalkSpeed = 2.4f;
        [SerializeField] private float revealRange = 5f;
        [SerializeField] private float detectRange = 9f;
        [SerializeField] private float engageRange = 2.8f;

        [Header("Guard")]
        [SerializeField] private float guardTime = 1.2f;
        [Tooltip("Left open (can't act) after a guard runs out without a counter.")]
        [SerializeField] private float openTime = 0.8f;
        [SerializeField] private float guardCooldown = 2f;
        [Tooltip("Chance to guard (instead of lunge) when you're swinging nearby.")]
        [SerializeField, Range(0f, 1f)] private float guardChanceWhenAttacked = 0.75f;
        [SerializeField, Range(0f, 1f)] private float guardChance = 0.35f;
        [SerializeField] private int counterDamage = 1;
        [SerializeField] private float counterKnockback = 13f;
        [SerializeField] private float counterReach = 2.6f;
        [SerializeField] private float pogoBreakStun = 1.4f;

        [Header("Lunge (double slash)")]
        [SerializeField] private float lungeWindup = 0.32f;
        [SerializeField] private float lungeSpeed = 9f;
        [SerializeField] private float slashActive = 0.12f;
        [SerializeField] private float slashGap = 0.14f;
        [SerializeField] private float recoverTime = 0.5f;
        [SerializeField] private int slashDamage = 1;
        [SerializeField] private float slashKnockback = 10f;
        [SerializeField] private float parryStun = 1.2f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Colors")]
        [SerializeField] private Color guardColor = new(0.45f, 1f, 0.5f);
        [SerializeField] private Color lungeTell = new(1f, 0.95f, 0.6f);
        [SerializeField] private Color counterColor = new(1f, 0.2f, 0.2f);

        private State state = State.Hidden;
        private float stateUntil, nextGuardAt, lastPlayerSwingNear, nextDecisionAt;
        private int slashIndex;
        private EnemyHitbox slashHitbox;
        private PlayerCombat playerCombat;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state != State.Hidden;
        /// <summary>A hidden mantis keeps its ambush: it doesn't shout, and alerts don't reveal it.</summary>
        protected override bool CanNotice => state != State.Hidden;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == slashHitbox;
        public override bool IsImmobilized => state == State.Stunned || state == State.Open || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;
        private bool Guarding => state == State.Guard;

        protected override void Awake()
        {
            base.Awake();
            var go = new GameObject("SlashHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.6f, 1.3f);
            box.offset = new Vector2(0.9f, 0.1f); // in front; flips with the root
            slashHitbox = go.AddComponent<EnemyHitbox>();
            slashHitbox.Parryable = true;
            slashHitbox.Damage = slashDamage;
            slashHitbox.Knockback = slashKnockback;
            slashHitbox.SetActive(false);
            health.DamageFilters.Add(GuardFilter);
        }

        protected override void Start()
        {
            base.Start();
            if (player) playerCombat = player.GetComponent<PlayerCombat>();
            PlayAnim("idle", 0f); // still as a leaf
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        // ---------------------------------------------------------------- guard

        /// <summary>Blocks the player's slashes while guarding (and counters). Effects and pogos get through.</summary>
        private bool GuardFilter(DamageInfo info)
        {
            if (!Guarding || !info.IsSlash) return false;
            bool downSlash = info.Source && info.Source.TryGetComponent(out PlayerCombat pc) && pc.CurrentAttack == AttackDirection.Down;
            if (downSlash)
            {
                // pogo on its head: the guard shatters
                Sound("break", 0.8f, 1.4f);
                FxSprite.Ring(transform.position + Vector3.up * 0.6f, 1f, guardColor, 0.15f);
                Stun(pogoBreakStun, stunDamageMultiplier);
                return true; // this hit is spent breaking the guard (you still bounce)
            }
            Sound("bonk", 0.9f, 1.6f);
            FxSprite.Ring(transform.position, 0.7f, guardColor, 0.1f);
            Counter();
            return true;
        }

        private void Counter()
        {
            FacePlayer();
            state = State.Counter;
            stateUntil = Time.time + 0.25f;
            PlayAnim("slash", 0f);
            Sound("slash", 1f, 1.3f);
            // instant strike: the slash you just swung put you in reach
            if (player && DistanceToPlayer <= counterReach && player.TryGetComponent(out Health ph))
                ph.TakeDamage(new DamageInfo
                {
                    Amount = counterDamage, SourcePosition = transform.position, Knockback = counterKnockback,
                    Parryable = false, SourceTeam = Team.Enemy, Source = gameObject,
                });
            Vector2 tip = (Vector2)transform.position + new Vector2(facing * 1.2f, 0.2f);
            FxSprite.Spawn(ProceduralSprites.Square, tip, new Vector2(1.6f, 0.15f), new Vector2(2f, 0.05f), counterColor, 0.12f);
        }

        // ---------------------------------------------------------------- AI

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (playerCombat && playerCombat.IsAttacking && DistanceToPlayer < engageRange + 1.5f) lastPlayerSwingNear = now;

            switch (state)
            {
                case State.Hidden:
                    v.x = 0f;
                    if (player && DistanceToPlayer < revealRange && CanSeePlayer()) Enter(State.Notice, ReactionDelay(0.3f));
                    break;

                case State.Notice:
                    v.x = 0f;
                    FacePlayer();
                    if (now >= stateUntil) Enter(State.Stalk, 0f);
                    break;

                case State.Stalk:
                    if (!Sees && !RemembersPlayer) { ResetNav(); v.x = 0f; break; }
                    float dx = Mathf.Abs(ToPlayer.x), dy = Mathf.Abs(ToPlayer.y);
                    if (dx <= engageRange && dy < 1.5f && IsGrounded && !IsNavBusy)
                    {
                        v.x = 0f;
                        FacePlayer();
                        if (now < nextDecisionAt) break;
                        nextDecisionAt = now + 0.35f * AIDifficulty.ReactionScale; // one choice per beat, not per step
                        bool swinging = now - lastPlayerSwingNear < 0.6f;
                        if (now >= nextGuardAt && Random.value < (swinging ? guardChanceWhenAttacked : guardChance))
                            Enter(State.Guard, guardTime);
                        else if (TryTakeAttackToken())
                            Enter(State.LungeWindup, lungeWindup * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f));
                        break;
                    }
                    // AI v3: wait on a perch above you, then drop in when it gets a slot or you're open
                    bool goIn = AttackTokens.WouldGrant(this) || PlayerOpening;
                    if (!goIn || (player && !CanReach(player.position)))
                        v = MoveToSpot(v, SpotPrefs.Perch(1.5f, 4.5f), stalkSpeed);
                    else v = NavigateTo(v, Sees ? (Vector2)player.position : lastSeenPos, stalkSpeed);
                    break;

                case State.Guard:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    FacePlayer();
                    if (now >= stateUntil) { nextGuardAt = now + guardCooldown; Enter(State.Open, openTime); }
                    break;

                case State.Counter:
                    v.x = 0f;
                    if (now >= stateUntil) { nextGuardAt = now + guardCooldown; Enter(State.Recover, 0.35f); }
                    break;

                case State.LungeWindup:
                    v.x = 0f;
                    if (now >= stateUntil) { slashIndex = 0; StartSlash(now); }
                    break;

                case State.Lunge:
                    v.x = slashIndex == 0 ? facing * lungeSpeed : facing * lungeSpeed * 0.4f;
                    if (WallAhead(0.6f) || !GroundAhead(0.6f)) v.x = 0f;
                    if (now >= stateUntil)
                    {
                        slashHitbox.SetActive(false);
                        if (slashIndex == 0) { slashIndex = 1; stateUntil = now + slashGap; state = State.Recover; nextSecondSlash = true; }
                        else Enter(State.Recover, recoverTime);
                    }
                    break;

                case State.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 50f * Dt);
                    if (now < stateUntil) break;
                    if (nextSecondSlash) { nextSecondSlash = false; StartSlash(now); break; }
                    ReleaseAttackToken();
                    Enter(State.Stalk, 0f);
                    break;

                case State.Open:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil) Enter(State.Stalk, 0f);
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil) { health.IncomingDamageMultiplier = 1f; ReleaseAttackToken(); Enter(State.Stalk, 0f); }
                    break;
            }
            return v;
        }

        private bool nextSecondSlash;

        private void StartSlash(float now)
        {
            state = State.Lunge;
            stateUntil = now + slashActive;
            slashHitbox.SetActive(true);
            PlayAnim("slash", 0f);
            Sound("slash", 0.9f, slashIndex == 0 ? 1.2f : 1.4f);
        }

        private void Stun(float duration, float multiplier)
        {
            slashHitbox.SetActive(false);
            nextSecondSlash = false;
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, stunDamageMultiplier);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 6f, 3f);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.Guard: PlayAnim("guard", 0f); Sound("telegraph", 0.7f, 1.5f); break;
                case State.LungeWindup: PlayAnim("windup", 0f); Sound("telegraph", 0.9f, 1.2f); break;
                case State.Stunned: case State.Open: PlayAnim("stunned", 0f); break;
                case State.Hidden: PlayAnim("idle", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.LungeWindup || state == State.Lunge) return;
            base.Face(dir);
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (player) { lastSeenPos = player.position; lastSeenTime = Time.time; }
            if (state == State.Hidden || state == State.Notice) Enter(State.Stalk, 0f);
        }

        protected override void OnStaggered() { slashHitbox.SetActive(false); nextSecondSlash = false; }

        protected override void OnAIDisabled()
        {
            slashHitbox.SetActive(false);
            nextSecondSlash = false;
            ReleaseAttackToken();
            if (state != State.Stunned) state = State.Hidden;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.Guard => guardColor,
            State.Counter => counterColor,
            State.LungeWindup => Blink(now, lungeTell),
            State.Lunge => lungeTell,
            State.Stunned => staggerTint,
            State.Open => Color.Lerp(baseColor, staggerTint, 0.5f),
            _ => baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = guardColor;
            Gizmos.DrawWireSphere(transform.position, revealRange);
            Gizmos.color = lungeTell;
            Gizmos.DrawWireSphere(transform.position, engageRange);
        }
    }
}
