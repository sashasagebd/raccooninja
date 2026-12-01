using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// BARK BEETLE (Trunk). Patrols; when it sees the player on roughly the same level it scoots back
    /// (red telegraph) and CHARGES in a straight line. The charge is unparryable and can't be knocked back.
    /// Charging into a wall STUNS it (counts as staggered: ×2 damage, no contact damage, Exploit Weakness
    /// applies). Bait it into walls. Its shell is a fine pogo target.
    /// <para>Horn toss (Dec 2026 enemy review, anti-air): when you're right above it (on a platform over it, or hanging
    /// over it in the air) it blinks red and flicks its horn straight up: a tall unparryable hitbox over it. Standing
    /// over it isn't safe, and a pogo needs to bounce away, not keep sitting on it.</para>
    /// </summary>
    public class EnemyBeetle : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Floor; // needs a long lane to charge down
        public override float MinSpawnWidth => 8f;
        public override int ThreatCost => 3;

        private enum State { Patrol, Windup, Charge, Stunned, Recover, TossTell, Toss }

        [Header("Patrol & detection")]
        [SerializeField] private float patrolSpeed = 1.2f;
        [SerializeField] private float detectRange = 10f;
        [Tooltip("Only charges if the player is within this vertical distance.")]
        [SerializeField] private float maxHeightDifference = 1.5f;

        [Header("Charge")]
        [SerializeField] private EnemyHitbox chargeHitbox;
        [SerializeField] private float windupTime = 0.6f;
        [SerializeField] private float windupScootSpeed = 1.2f;
        [SerializeField] private float chargeSpeed = 13f;
        [SerializeField] private float maxChargeTime = 1.4f;
        [SerializeField] private float recoverTime = 0.8f;

        [Tooltip("Charges carry it off ledges instead of stopping at them.")]
        [SerializeField] private bool chargeOffLedges;

        [Header("Horn toss (anti-air, Dec 2026)")]
        [SerializeField] private bool canHornToss = true;
        [Tooltip("Tosses when you're within this distance sideways of its middle...")]
        [SerializeField] private float tossReach = 1.4f;
        [Tooltip("...and between 0.8 and this far above it.")]
        [SerializeField] private float tossHeight = 3.5f;
        [SerializeField] private float tossTell = 0.45f;
        [SerializeField] private float tossActive = 0.2f;
        [SerializeField] private float tossRecover = 0.5f;
        [SerializeField] private float tossCooldown = 1.6f;
        [SerializeField] private int tossDamage = 1;
        [SerializeField] private float tossKnockback = 12f;

        [Header("Wall stun")]
        [SerializeField] private float wallStunTime = 1.3f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Colors")]
        [SerializeField] private Color chargeTell = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color stunColor = new(0.5f, 0.6f, 1f);

        private State state = State.Patrol;
        private float stateUntil, nextTossAt;
        private EnemyHitbox tossHitbox;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state != State.Patrol || IsNavBusy;

        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;

        /// <summary>Uses the beetle's own stun state (same as hitting a wall mid-charge).</summary>
        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            StopCharge();
            ReleaseAttackToken();
            float until = Time.time + duration;
            if (state != State.Stunned || until > stateUntil) Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, damageMultiplier);
        }

        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == chargeHitbox || (hitbox && hitbox == tossHitbox);

        protected override void Awake()
        {
            base.Awake();
            if (chargeHitbox)
            {
                chargeHitbox.Parryable = false;
                chargeHitbox.SetActive(false);
            }
            if (canHornToss)
            {
                // a tall column over its back (the horn flick), from its top up to tossHeight
                Vector2 half = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size * 0.5f + b.offset : new Vector2(0.7f, 0.4f);
                float h = tossHeight - 0.2f;
                tossHitbox = NewAttackHitbox("HornToss", new Vector2(tossReach * 1.6f, h), new Vector2(0f, half.y + h * 0.5f - 0.2f),
                                             parryable: false, tossDamage, tossKnockback);
            }
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Patrol:
                    if (PlayerOverhead() && IsGrounded && now >= nextTossAt && TryTakeAttackToken())
                    {
                        Enter(State.TossTell, ReactionDelay(tossTell));
                        v.x = 0f;
                        break;
                    }
                    if (PlayerInChargeLane() && IsGrounded && !IsNavBusy)
                    {
                        if (TryTakeAttackToken())
                        {
                            FacePlayer();
                            Enter(State.Windup, windupTime);
                            break;
                        }
                    }
                    // Player below and reachable by dropping: head down to their level.
                    if (Sees && player && player.position.y < transform.position.y - 1.5f && navProfile.canDrop)
                    {
                        v = NavigateTo(v, player.position, patrolSpeed * 2f);
                        break;
                    }
                    if (IsNavBusy) { v = NavigateTo(v, lastSeenPos, patrolSpeed * 2f); break; }
                    // AI v3: once alerted, line up a charge lane on your level instead of pacing
                    if (IsAlerted && player) { v = MoveToSpot(v, SpotPrefs.Charger(4f, detectRange * 0.8f), patrolSpeed * 2f); break; }
                    if (!GroundAhead() || WallAhead()) Face(-facing);
                    v.x = facing * patrolSpeed;
                    break;

                case State.Windup:
                    v.x = -facing * windupScootSpeed; // rear back before the charge
                    if (now >= stateUntil)
                    {
                        Enter(State.Charge, maxChargeTime);
                        if (chargeHitbox) chargeHitbox.SetActive(true);
                    }
                    break;

                case State.Charge:
                    v.x = facing * chargeSpeed;
                    if (WallAhead(0.9f))
                    {
                        StopCharge();
                        Enter(State.Stunned, wallStunTime);
                        Sound("bonk");
                        health.IncomingDamageMultiplier = stunDamageMultiplier;
                        CameraShake.Add(0.2f);
                        v = new Vector2(-facing * 3f, 3f); // bounce off the wall
                    }
                    else if ((!chargeOffLedges && !GroundAhead(0.9f)) || now >= stateUntil)
                    {
                        StopCharge();
                        Enter(State.Recover, recoverTime);
                        v.x = 0f;
                    }
                    break;

                case State.TossTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil)
                    {
                        tossHitbox.SetActive(true);
                        Enter(State.Toss, tossActive);
                        Sound("slash", 0.9f, 0.7f);
                        if (IsGrounded) v.y = 4f; // a little hop sells the flick
                    }
                    break;

                case State.Toss:
                    v.x = 0f;
                    if (now >= stateUntil)
                    {
                        tossHitbox.SetActive(false);
                        nextTossAt = now + tossCooldown;
                        Enter(State.Recover, tossRecover);
                    }
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        Enter(State.Recover, 0.3f);
                    }
                    break;

                case State.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        ReleaseAttackToken();
                        ResetNav();
                        state = State.Patrol;
                    }
                    break;
            }
            return v;
        }

        private bool PlayerInChargeLane()
        {
            if (!player) return false;
            Vector2 to = ToPlayer;
            return Mathf.Abs(to.x) < detectRange && Mathf.Abs(to.y) < maxHeightDifference && CanSeePlayer();
        }

        /// <summary>You're right over it (a platform above, or in the air over its back), with nothing solid in between.</summary>
        private bool PlayerOverhead()
        {
            if (!canHornToss || !tossHitbox || !player || !IsAlerted || IsBlind) return false;
            Vector2 to = ToPlayer;
            if (Mathf.Abs(to.x) > tossReach || to.y < 0.8f || to.y > tossHeight) return false;
            return !Physics2D.Linecast(transform.position, PlayerCenter, groundMask);
        }

        private void StopCharge()
        {
            if (chargeHitbox) chargeHitbox.SetActive(false);
            if (tossHitbox) tossHitbox.SetActive(false);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.Windup: PlayAnim("windup", 0f); Sound("telegraph_heavy"); break; // reared-up pose
                case State.TossTell: PlayAnim("windup", 0f); Sound("telegraph_heavy", 0.8f, 1.3f); break;
                case State.Charge: PlayAnim("charge"); Sound("charge"); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.Windup || state == State.Charge || state == State.TossTell || state == State.Toss) return;
            base.Face(dir);
        }

        // The charge can't be knocked back (it's committed). Other states react normally.
        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (state == State.Charge) return;
            base.ApplyKnockback(info, kb);
        }

        protected override void OnAIDisabled()
        {
            StopCharge();
            ReleaseAttackToken();
            if (state != State.Stunned) state = State.Patrol;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.Windup or State.TossTell => Blink(now, chargeTell),
            State.Charge or State.Toss => chargeTell,
            State.Stunned => stunColor,
            _ => baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position, new Vector3(detectRange * 2f, maxHeightDifference * 2f, 0f));
            if (canHornToss)
                Gizmos.DrawWireCube(transform.position + Vector3.up * (0.8f + tossHeight) * 0.5f, new Vector3(tossReach * 2f, tossHeight - 0.8f, 0f));
        }
    }
}
