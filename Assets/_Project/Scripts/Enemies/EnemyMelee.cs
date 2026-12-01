using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Ground melee enemy ("Ronin Rat"): patrol → notice → duel → telegraph → lunge slash → recover.
    /// Parrying the slash staggers it (stunned + takes extra damage).
    /// <para><b>Duelist (AI v3, Nov 30):</b> it only closes in when it can get an attack slot or you're open (recovering
    /// from a slash or a whiffed parry, healing, just landed). Otherwise it holds a spot just outside its reach on your
    /// level, on the side of you with fewer enemies, and feints: a quick step in and back out.</para>
    /// <para><b>Backstep + thrust (Ronin Rat only, Dec 2026):</b> now and then it hops back out of reach (sometimes after
    /// you hit it, sometimes when you walk into its reach, sometimes after its own slash), then dashes in with a long
    /// parryable thrust. Off for the enemies cloned from it (Termite Soldier, Rat King, King Rat).</para>
    /// </summary>
    public class EnemyMelee : EnemyBase, IParryable
    {
        private enum State { Patrol, Notice, Chase, Windup, Attack, Recover, Staggered, Backstep, ThrustWindup, Thrust }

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
        [Tooltip("The thrust's tell (Dec 2026): amber, so it reads apart from the slash's yellow. Still parryable.")]
        [SerializeField] private Color thrustTell = new(1f, 0.72f, 0.3f);

        [Header("Duel (AI v3)")]
        [Tooltip("Where it waits for its turn: this far from you (scaled a little per rat).")]
        [SerializeField] private Vector2 holdRange = new(3.2f, 5f);
        [Tooltip("Seconds between feints while holding (random in range).")]
        [SerializeField] private Vector2 feintEvery = new(1.5f, 3f);
        [Tooltip("After a slash or thrust recovers, this long before it may start another (it spaces and feints meanwhile).")]
        [SerializeField] private float attackCooldown = 0f;

        [Header("Backstep + thrust (Ronin Rat, Dec 2026)")]
        [Tooltip("Hops back out of reach now and then, then dashes in with a thrust. On for the Ronin Rat only.")]
        [SerializeField] private bool backsteps = false;
        [Tooltip("Chance to hop back after you hit it (not while staggered: parry punishes are safe).")]
        [SerializeField, Range(0f, 1f)] private float backstepWhenHit = 0.5f;
        [Tooltip("Chance to hop back when you come into its reach (rolled once per approach), instead of slashing.")]
        [SerializeField, Range(0f, 1f)] private float backstepWhenClose = 0.3f;
        [Tooltip("Chance to hop back at the end of its own slash's recovery.")]
        [SerializeField, Range(0f, 1f)] private float backstepAfterSlash = 0.35f;
        [SerializeField] private float backstepCooldown = 2f;
        [Tooltip("Hop velocity: x away from you, y up.")]
        [SerializeField] private Vector2 backstepVelocity = new(9f, 5f);
        [SerializeField] private float thrustWindup = 0.4f;
        [SerializeField] private float thrustTime = 0.22f;
        [SerializeField] private float thrustSpeed = 17f;
        [Tooltip("Only thrusts if you're within this distance after the hop (else it goes back to dueling).")]
        [SerializeField] private float thrustRange = 6.5f;
        [Tooltip("Recovery after a thrust (a bit longer than the slash's: it's the punish window).")]
        [SerializeField] private float thrustRecover = 0.55f;

        private State state = State.Patrol;
        private float stateUntil;
        private float lookAroundAt;
        private float nextFeintAt, feintUntil;
        private float nextBackstepAt, backstepStartedAt, nextAttackAt;
        private bool backstepQueued, closeRolled, recoveringFromSlash, attackedThisCycle;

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
            if (backstepQueued)
            {
                backstepQueued = false;
                if ((state == State.Chase || state == State.Recover) && TryBackstep(ref v, now)) return v;
            }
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

                    if (distance > attackRange + 1.5f) closeRolled = false;
                    if (Sees && grounded && sameLevel && distance < attackRange)
                    {
                        if (now < nextAttackAt) { v = Hold(v, now); break; } // just attacked: give you a breather
                        // you came into its reach: sometimes it hops back (and thrusts) instead of slashing
                        if (!closeRolled)
                        {
                            closeRolled = true;
                            if (backsteps && Random.value < backstepWhenClose && TryBackstep(ref v, now)) break;
                        }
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
                        recoveringFromSlash = true;
                        v.x = facing * lungeSpeed;
                        if (attackHitbox) attackHitbox.SetActive(true);
                    }
                    break;

                case State.Attack:
                    if (!GroundAhead()) v.x = 0f;
                    if (now >= stateUntil)
                    {
                        if (attackHitbox) attackHitbox.SetActive(false);
                        attackedThisCycle = true;
                        Enter(State.Recover, recoverTime);
                    }
                    break;

                case State.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        ReleaseAttackToken();
                        if (attackedThisCycle) nextAttackAt = now + attackCooldown;
                        attackedThisCycle = false;
                        state = State.Chase;
                        bool afterSlash = recoveringFromSlash;
                        recoveringFromSlash = false;
                        if (backsteps && afterSlash && Random.value < backstepAfterSlash) TryBackstep(ref v, now);
                    }
                    break;

                case State.Backstep:
                {
                    // airborne hop: physics owns the velocity; on landing, thrust if you're in range and a slot is free
                    bool landed = now - backstepStartedAt > 0.15f && IsGrounded;
                    if (!landed && now < stateUntil) break;
                    v.x = 0f;
                    state = State.Chase; // (lets it turn to face you)
                    FacePlayer();
                    bool sameLevel = player && Mathf.Abs(player.position.y - transform.position.y) < 1.4f;
                    if (Sees && sameLevel && distance <= thrustRange && now >= nextAttackAt && TryTakeAttackToken())
                        Enter(State.ThrustWindup, thrustWindup);
                    break;
                }

                case State.ThrustWindup:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    if (now >= stateUntil)
                    {
                        Enter(State.Thrust, thrustTime);
                        v.x = facing * thrustSpeed;
                        if (attackHitbox) attackHitbox.SetActive(true);
                    }
                    break;

                case State.Thrust:
                    if (!GroundAhead()) v.x = 0f;
                    if (now >= stateUntil)
                    {
                        if (attackHitbox) attackHitbox.SetActive(false);
                        attackedThisCycle = true;
                        Enter(State.Recover, thrustRecover);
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

        /// <summary>Hop back away from you, if it's on the ground, off cooldown and there's floor (and no wall) behind.</summary>
        private bool TryBackstep(ref Vector2 v, float now)
        {
            if (!backsteps || now < nextBackstepAt || !IsGrounded || IsNavBusy || !player) return false;
            FacePlayer();
            int back = -facing;
            Vector2 p = transform.position;
            if (Physics2D.Raycast(p, Vector2.right * back, 2.2f, groundMask)) return false; // wall behind
            if (!Physics2D.Raycast(p + new Vector2(back * 0.8f, 0f), Vector2.down, 1.6f, standMask) ||
                !Physics2D.Raycast(p + new Vector2(back * 2f, 0f), Vector2.down, 1.6f, standMask)) return false; // ledge behind
            ReleaseAttackToken();
            ResetNav();
            nextBackstepAt = now + backstepCooldown;
            backstepStartedAt = now;
            Enter(State.Backstep, 0.6f);
            v = new Vector2(back * backstepVelocity.x, backstepVelocity.y);
            Sound("dash", 0.6f, 1.4f);
            return true;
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
                case State.Windup:
                case State.ThrustWindup: PlayAnim("windup", 0f); Sound("telegraph"); break; // hold the raised-blade pose
                case State.Attack:
                case State.Thrust: PlayAnim("attack"); Sound("enemy_attack"); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.Windup || state == State.Attack || state == State.ThrustWindup || state == State.Thrust ||
                state == State.Backstep) return; // committed to the attack (and keeps facing you mid-hop)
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
            recoveringFromSlash = false;
            float until = Time.time + duration;
            if (state != State.Staggered || until > stateUntil) Enter(State.Staggered, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, damageMultiplier);
        }

        protected override void OnHurt(DamageInfo info)
        {
            // Getting hit reveals you: start chasing right away.
            if (player) { lastSeenPos = player.position; lastSeenTime = Time.time; }
            if (state == State.Patrol || state == State.Notice) state = State.Chase;
            // a hit sometimes makes it hop back (after the knockback ends) and come back with a thrust
            if (backsteps && (state == State.Chase || state == State.Recover) && Random.value < backstepWhenHit)
                backstepQueued = true;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.ThrustWindup => Blink(now, thrustTell),
            State.Thrust => thrustTell,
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
