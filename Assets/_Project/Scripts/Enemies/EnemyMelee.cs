using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Ground melee enemy ("Ronin Rat"): patrol → notice → duel → telegraph → lunge slash → recover.
    /// Parrying the slash staggers it (stunned + takes extra damage).
    /// <para><b>Duelist (AI v3, Nov 30):</b> it only closes in when it can get an attack slot or you're open (recovering
    /// from a slash or a whiffed parry, healing, just landed). Otherwise it holds a spot just outside its reach on your
    /// level, on the side of you with fewer enemies, and feints: a quick step in and back out.</para>
    /// </summary>
    public class EnemyMelee : EnemyBase, IParryable
    {
        private enum State { Patrol, Notice, Chase, Windup, Attack, Recover, Staggered }

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 2f;
        [SerializeField] private float chaseSpeed = 4.5f;
        [SerializeField] private float detectRange = 9f;
        [SerializeField] private float attackRange = 2.4f;

        [Header("Attack")]
        [SerializeField] private EnemyHitbox attackHitbox;
        [SerializeField] private bool attackParryable = true;
        [SerializeField] private float windupTime = 0.45f;
        [SerializeField] private float attackTime = 0.2f;
        [SerializeField] private float lungeSpeed = 11f;
        [SerializeField] private float recoverTime = 0.6f;

        [Header("Stagger (parried)")]
        [SerializeField] private float staggerTime = 1.2f;
        [SerializeField] private float staggerDamageMultiplier = 2f;

        [Header("Telegraph colors")]
        [SerializeField] private Color parryableTell = new(1f, 0.95f, 0.6f);
        [SerializeField] private Color unparryableTell = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color staggerColor = new(0.5f, 0.6f, 1f);

        [Header("Duel (AI v3)")]
        [Tooltip("Where it waits for its turn: this far from you (scaled a little per rat).")]
        [SerializeField] private Vector2 holdRange = new(3.2f, 5f);
        [Tooltip("Seconds between feints while holding (random in range).")]
        [SerializeField] private Vector2 feintEvery = new(1.5f, 3f);

        private State state = State.Patrol;
        private float stateUntil;
        private float lookAroundAt;
        private float nextFeintAt, feintUntil;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state == State.Chase || state == State.Notice;

        public override bool IsImmobilized => state == State.Staggered || base.IsImmobilized;
        public override bool IsStaggered => state == State.Staggered || base.IsStaggered;

        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == attackHitbox;

        protected override void Awake()
        {
            base.Awake();
            if (attackHitbox != null)
            {
                attackHitbox.Parryable = attackParryable;
                attackHitbox.SetActive(false);
            }
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            float distance = DistanceToPlayer;
            switch (state)
            {
                case State.Patrol:
                    if (!GroundAhead() || WallAhead()) Face(-facing);
                    v.x = facing * patrolSpeed;
                    if (Sees || IsAlerted)
                    {
                        // brief "noticed you" beat before giving chase (shorter deeper in the tree)
                        Enter(State.Notice, ReactionDelay(0.3f));
                        FacePlayer();
                    }
                    break;

                case State.Notice:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    FacePlayer();
                    if (now >= stateUntil) state = State.Chase;
                    break;

                case State.Chase:
                {
                    if (!Sees && !RemembersPlayer) { state = State.Patrol; ResetNav(); break; }
                    bool grounded = IsGrounded && !IsNavBusy;
                    bool sameLevel = player && Mathf.Abs(player.position.y - transform.position.y) < 1.4f;

                    if (Sees && grounded && sameLevel && distance < attackRange)
                    {
                        if (TryTakeAttackToken())
                        {
                            FacePlayer();
                            Enter(State.Windup, windupTime);
                            v.x = 0f;
                        }
                        else v = Hold(v, now); // wait for a free attack slot
                        break;
                    }

                    // Close in only with a free slot or when you're open; otherwise hold a spot and feint.
                    bool goIn = (AttackTokens.WouldGrant(this) || (PlayerOpening && distance < attackRange + 3f)) &&
                                !(AllyAheadOfMe() && !AttackTokens.Holds(this));
                    if (Sees && !goIn && grounded) { v = Hold(v, now); break; }
                    if (grounded && player && !CanReach(player.position)) { v = Hold(v, now); break; } // you're out of its reach

                    Vector2 target = Sees ? (Vector2)player.position : lastSeenPos;
                    bool atLastSeen = Mathf.Abs(target.x - transform.position.x) < 0.8f &&
                                      Mathf.Abs(target.y - transform.position.y) < 1.5f;
                    if (!Sees && atLastSeen && grounded)
                    {
                        // reached where it last saw you: look around until memory runs out
                        v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                        if (now >= lookAroundAt) { Face(-facing); lookAroundAt = now + 0.7f; }
                        break;
                    }
                    v = NavigateTo(v, target, PlayerOpening ? chaseSpeed * 1.25f : chaseSpeed);
                    break;
                }

                case State.Windup:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    if (now >= stateUntil)
                    {
                        Enter(State.Attack, attackTime);
                        v.x = facing * lungeSpeed;
                        if (attackHitbox) attackHitbox.SetActive(true);
                    }
                    break;

                case State.Attack:
                    if (!GroundAhead()) v.x = 0f;
                    if (now >= stateUntil)
                    {
                        if (attackHitbox) attackHitbox.SetActive(false);
                        Enter(State.Recover, recoverTime);
                    }
                    break;

                case State.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        ReleaseAttackToken();
                        state = State.Chase;
                    }
                    break;

                case State.Staggered:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        Enter(State.Recover, 0.2f);
                    }
                    break;
            }
            return v;
        }

        /// <summary>Hold a spot just outside reach (your free side), feinting now and then.</summary>
        private Vector2 Hold(Vector2 v, float now)
        {
            bool sameLevel = player && Mathf.Abs(player.position.y - transform.position.y) < 1.4f;
            if (now < feintUntil)
            {
                // the feint: a quick step at you, then back to the spot (no telegraph color: it's a bluff)
                FacePlayer();
                v.x = GroundAhead() && !WallAhead() && DistanceToPlayer > attackRange * 0.8f ? facing * chaseSpeed * 0.9f : 0f;
                return v;
            }
            v = MoveToSpot(v, SpotPrefs.Duelist(holdRange.x, holdRange.y), chaseSpeed * 0.85f);
            if (nextFeintAt <= 0f) nextFeintAt = now + Random.Range(feintEvery.x, feintEvery.y);
            if (now >= nextFeintAt && Sees && sameLevel && IsGrounded && !IsNavBusy && DistanceToPlayer < holdRange.y + 1.5f)
            {
                feintUntil = now + 0.22f;
                nextFeintAt = now + Random.Range(feintEvery.x, feintEvery.y);
            }
            return v;
        }

        protected override void OnAIDisabled()
        {
            if (attackHitbox) attackHitbox.SetActive(false);
            ReleaseAttackToken();
            ResetNav();
            if (state != State.Staggered) state = State.Patrol;
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.Windup: PlayAnim("windup", 0f); Sound("telegraph"); break; // hold the raised-blade pose
                case State.Attack: PlayAnim("attack"); Sound("enemy_attack"); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.Windup || state == State.Attack) return; // committed to the attack
            base.Face(dir);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stagger(staggerTime, staggerDamageMultiplier);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 6f, 3f);
        }

        /// <summary>Uses this enemy's own stagger state (cancels the attack, stagger color, ×damage).</summary>
        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            if (attackHitbox) attackHitbox.SetActive(false);
            ReleaseAttackToken();
            ResetNav();
            float until = Time.time + duration;
            if (state != State.Staggered || until > stateUntil) Enter(State.Staggered, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, damageMultiplier);
        }

        protected override void OnHurt(DamageInfo info)
        {
            // Getting hit reveals you: start chasing right away.
            if (player) { lastSeenPos = player.position; lastSeenTime = Time.time; }
            if (state == State.Patrol || state == State.Notice) state = State.Chase;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.Windup => Blink(now, attackParryable ? parryableTell : unparryableTell),
            State.Attack => attackParryable ? parryableTell : unparryableTell,
            State.Staggered => staggerColor,
            _ => baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
