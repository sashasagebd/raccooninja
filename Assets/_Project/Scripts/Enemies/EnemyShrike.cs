using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SHRIKE DUELIST (Canopy floor 3+, Dec 2026). A butcher-bird fencer, a fight on its own (Silksong-style): every move
    /// depends on where you are.
    /// <list type="bullet">
    /// <item><b>Hop-slash</b> (yellow): beside you, a short hop forward with a slash. Parryable → stunned.</item>
    /// <item><b>Cross-up</b> (yellow): it jumps OVER you and slashes from behind as it lands. Parryable.</item>
    /// <item><b>Dive kick</b> (red): you're above it: it springs up past you and kicks down at you on an angle. Missing
    /// leaves it open on the ground.</item>
    /// <item><b>Perch + dive</b> (yellow): below half health it flutters up out of reach now and then, then dives at you.
    /// Parryable.</item>
    /// </list>
    /// </summary>
    public class EnemyShrike : EnemyBase, IParryable
    {
        public override int ThreatCost => 4;
        public override int MaxPerRoom => 1;
        public override float MinSpawnWidth => 4f;

        private enum State { Engage, HopTell, Hop, CrossTell, Cross, CrossSlash, KickTell, KickRise, Kick, Perch, DiveTell, Dive, Recover, Stunned }

        [Header("Movement")]
        [SerializeField] private float runSpeed = 4.2f;
        [SerializeField] private float detectRange = 11f;
        [Tooltip("Keeps about this far from you between attacks.")]
        [SerializeField] private float duelDistance = 3.2f;
        [SerializeField] private float attackGap = 0.7f;

        [Header("Hop-slash")]
        [SerializeField] private float hopTell = 0.4f;
        [SerializeField] private Vector2 hopVelocity = new(7.5f, 5f);
        [SerializeField] private float hopRecover = 0.35f;

        [Header("Cross-up")]
        [SerializeField] private float crossTell = 0.45f;
        [SerializeField] private float crossJump = 11f;
        [Tooltip("Lands this far past you.")]
        [SerializeField] private float crossPast = 1.3f;
        [SerializeField] private float crossSlashTime = 0.18f;
        [SerializeField] private float crossRecover = 0.4f;
        [Tooltip("Chance a ground attack is a cross-up instead of a hop-slash.")]
        [SerializeField, Range(0f, 1f)] private float crossChance = 0.45f;

        [Header("Dive kick (you're above it)")]
        [SerializeField] private float kickTell = 0.35f;
        [SerializeField] private float kickRiseSpeed = 14f;
        [SerializeField] private float kickSpeed = 15f;
        [SerializeField] private float kickRecover = 0.7f;
        [SerializeField] private float kickCooldown = 2.5f;

        [Header("Perch + dive (below half health)")]
        [SerializeField] private float perchTime = 1.3f;
        [SerializeField] private float perchCooldown = 6f;
        [SerializeField] private float diveTell = 0.4f;
        [SerializeField] private float diveSpeed = 14f;

        [Header("Hits")]
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockback = 11f;
        [SerializeField] private float parryStun = 1.3f;

        [Header("Colors")]
        [SerializeField] private Color parryTell = new(1f, 0.95f, 0.55f);
        [SerializeField] private Color redTell = new(1f, 0.15f, 0.15f);

        private State state = State.Engage;
        private float stateUntil, nextAttackAt, nextKickAt, nextPerchAt, gravity = 3f;
        private Vector2 diveDir, perchSpot;
        private EnemyHitbox slashBox, kickBox, diveBox;
        private bool leftGround;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool IsAttackHitbox(EnemyHitbox h) => h == slashBox || h == kickBox || h == diveBox;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;
        protected override bool ContactDamageActive => base.ContactDamageActive && state != State.Dive && state != State.Kick;

        protected override void Awake()
        {
            base.Awake();
            gravity = rb.gravityScale;
            Vector2 size = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size : new Vector2(0.9f, 1f);
            slashBox = NewAttackHitbox("SlashHitbox", new Vector2(1.4f, size.y + 0.2f), new Vector2(size.x * 0.5f + 0.5f, 0f), true, damage, knockback);
            kickBox = NewAttackHitbox("KickHitbox", size + new Vector2(0.4f, 0.3f), new Vector2(0f, -0.2f), false, damage, knockback + 2f);
            diveBox = NewAttackHitbox("DiveHitbox", size + Vector2.one * 0.3f, Vector2.zero, true, damage, knockback);
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Engage:
                {
                    if (!player || !IsAlerted) { v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt); break; }
                    Vector2 to = PlayerCenter - (Vector2)transform.position;
                    bool level = Mathf.Abs(to.y) < 1.3f;
                    bool above = to.y > 1.5f && Mathf.Abs(to.x) < 3.5f;
                    if (IsGrounded && !IsNavBusy && now >= nextAttackAt)
                    {
                        if (health.Current < health.Max * 0.5f && now >= nextPerchAt && TryTakeAttackToken())
                        {
                            StartPerch(now);
                            break;
                        }
                        if (above && now >= nextKickAt && TryTakeAttackToken())
                        {
                            v.x = 0f;
                            FacePlayer();
                            Enter(State.KickTell, ReactionDelay(kickTell));
                            break;
                        }
                        if (level && Mathf.Abs(to.x) <= 4.8f && Mathf.Abs(to.x) >= 1.2f && TryTakeAttackToken())
                        {
                            v.x = 0f;
                            FacePlayer();
                            bool cross = Random.value < crossChance && !WallBehindPlayer();
                            Enter(cross ? State.CrossTell : State.HopTell, ReactionDelay(cross ? crossTell : hopTell));
                            break;
                        }
                    }
                    // duel spacing: on your level, about duelDistance away
                    if (level || !CanReach(PlayerFeet)) v = HoldDistance(v, duelDistance, runSpeed);
                    else v = NavigateTo(v, player.position, runSpeed);
                    if (!IsNavBusy && Mathf.Abs(to.x) > 0.3f) FacePlayer();
                    break;
                }

                case State.HopTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        v = new Vector2(facing * hopVelocity.x, hopVelocity.y);
                        slashBox.SetActive(true);
                        leftGround = false;
                        Enter(State.Hop, 0.8f);
                        Sound("slash", 0.8f, 1.2f);
                    }
                    break;

                case State.Hop:
                    if (!IsGrounded) leftGround = true;
                    if ((leftGround && IsGrounded) || now >= stateUntil)
                    {
                        slashBox.SetActive(false);
                        v.x = 0f;
                        Enter(State.Recover, hopRecover);
                    }
                    break;

                case State.CrossTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        // a jump that comes down crossPast beyond you
                        float g = Mathf.Abs(Physics2D.gravity.y) * gravity;
                        float t = 2f * crossJump / g;
                        float targetX = player ? player.position.x + facing * crossPast : transform.position.x + facing * 4f;
                        v = new Vector2(Mathf.Clamp((targetX - transform.position.x) / t, -12f, 12f), crossJump);
                        leftGround = false;
                        Enter(State.Cross, 1.4f);
                        Sound("jump", 0.7f, 1.4f);
                    }
                    break;

                case State.Cross:
                    if (!IsGrounded) leftGround = true;
                    if ((leftGround && IsGrounded) || now >= stateUntil)
                    {
                        v.x = 0f;
                        FacePlayer(); // turns to slash back at you
                        slashBox.SetActive(true);
                        Enter(State.CrossSlash, crossSlashTime);
                        Sound("slash", 0.8f, 1.3f);
                    }
                    break;

                case State.CrossSlash:
                    v.x = facing * 3f;
                    if (now >= stateUntil) { slashBox.SetActive(false); v.x = 0f; Enter(State.Recover, crossRecover); }
                    break;

                case State.KickTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= stateUntil)
                    {
                        rb.gravityScale = 0f;
                        Enter(State.KickRise, 0.5f);
                        Sound("jump", 0.8f, 1.1f);
                    }
                    break;

                case State.KickRise:
                {
                    // spring up past your height, off to one side, then kick down at you
                    v = new Vector2(0f, kickRiseSpeed);
                    bool high = !player || transform.position.y > player.position.y + 1.6f;
                    if (high || now >= stateUntil || HeadBumped())
                    {
                        Vector2 to = player ? PlayerCenter - (Vector2)transform.position : Vector2.down;
                        diveDir = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.down;
                        if (diveDir.y > -0.3f) diveDir = new Vector2(diveDir.x, -0.3f).normalized; // always kicks downward
                        if (Mathf.Abs(diveDir.x) > 0.05f) Face(diveDir.x > 0 ? 1 : -1);
                        kickBox.SetActive(true);
                        Enter(State.Kick, 1f);
                        Sound("dash", 0.8f, 0.9f);
                    }
                    break;
                }

                case State.Kick:
                    v = diveDir * kickSpeed;
                    if (IsGrounded || now >= stateUntil || HitSolid(diveDir))
                    {
                        kickBox.SetActive(false);
                        rb.gravityScale = gravity;
                        v = Vector2.zero;
                        nextKickAt = now + kickCooldown;
                        CameraShake.Add(0.1f);
                        Enter(State.Recover, kickRecover); // the opening
                    }
                    break;

                case State.Perch:
                    v = FlyTo(v, perchSpot, 7f, 30f);
                    if (now >= stateUntil)
                    {
                        if (player) FacePlayer();
                        Enter(State.DiveTell, ReactionDelay(diveTell));
                    }
                    break;

                case State.DiveTell:
                    v = Vector2.MoveTowards(v, Vector2.zero, 30f * Dt);
                    if (now >= stateUntil)
                    {
                        Vector2 to = player ? PlayerCenter - (Vector2)transform.position : Vector2.down;
                        diveDir = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.down;
                        diveBox.SetActive(true);
                        Enter(State.Dive, 1.2f);
                        Sound("dash", 0.8f, 1.2f);
                    }
                    break;

                case State.Dive:
                    v = diveDir * diveSpeed;
                    if (IsGrounded || now >= stateUntil || HitSolid(diveDir))
                    {
                        diveBox.SetActive(false);
                        rb.gravityScale = gravity;
                        v = Vector2.zero;
                        Enter(State.Recover, kickRecover);
                    }
                    break;

                case State.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil)
                    {
                        ReleaseAttackToken();
                        nextAttackAt = now + attackGap;
                        Enter(State.Engage, 0f);
                    }
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        nextAttackAt = now + attackGap;
                        Enter(State.Engage, 0f);
                    }
                    break;
            }
            return v;
        }

        private void StartPerch(float now)
        {
            rb.gravityScale = 0f;
            float side = Random.value < 0.5f ? -1f : 1f;
            perchSpot = FreeSpotNear((player ? PlayerCenter : (Vector2)transform.position) + new Vector2(side * 4f, 4.5f));
            nextPerchAt = now + perchCooldown;
            Enter(State.Perch, perchTime);
            Sound("jump", 0.7f, 1.6f);
        }

        private bool WallBehindPlayer()
        {
            if (!player) return true;
            Vector2 p = PlayerCenter;
            return Physics2D.Raycast(p, new Vector2(facing, 0f), crossPast + 0.8f, groundMask) ||
                   !Physics2D.Raycast(p + new Vector2(facing * (crossPast + 0.3f), 0f), Vector2.down, 3f, groundMask);
        }

        private bool HeadBumped() => Physics2D.Raycast(transform.position, Vector2.up, BodyHalf.y + 0.2f, groundMask) is RaycastHit2D h &&
                                     h.collider && !h.collider.usedByEffector;

        private bool HitSolid(Vector2 dir)
        {
            foreach (var h in Physics2D.RaycastAll(transform.position, dir, Mathf.Max(BodyHalf.x, BodyHalf.y) + 0.2f, groundMask))
                if (h.collider && !h.collider.usedByEffector) return true;
            return false;
        }

        private void Stun(float duration, float multiplier)
        {
            slashBox.SetActive(false);
            kickBox.SetActive(false);
            diveBox.SetActive(false);
            rb.gravityScale = gravity;
            ReleaseAttackToken();
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, 2f);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 4f, 3f);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.HopTell: case State.CrossTell: PlayAnim("crouch", 0f); Sound("telegraph", 0.8f, 1.3f); break;
                case State.KickTell: PlayAnim("crouch", 0f); Sound("telegraph_heavy", 0.8f, 1.4f); break;
                case State.DiveTell: PlayAnim("air", 0f); Sound("telegraph", 0.8f, 1.5f); break;
                case State.Hop: case State.CrossSlash: PlayAnim("slash", 0f); break;
                case State.Cross: case State.KickRise: case State.Perch: PlayAnim("air"); break;
                case State.Kick: case State.Dive: PlayAnim("kick", 0f); break;
                case State.Stunned: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state is State.Hop or State.HopTell or State.Kick or State.Dive or State.CrossSlash) return;
            base.Face(dir);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (state is State.Kick or State.Dive or State.KickRise or State.Perch) return; // committed in the air
            base.ApplyKnockback(info, kb);
        }

        protected override void OnStaggered() => Stun(0.01f, 1f);

        protected override void OnAIDisabled()
        {
            slashBox.SetActive(false);
            kickBox.SetActive(false);
            diveBox.SetActive(false);
            rb.gravityScale = gravity;
            ReleaseAttackToken();
            if (state != State.Stunned) state = State.Engage;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.HopTell or State.CrossTell or State.DiveTell => Blink(now, parryTell),
            State.Hop or State.CrossSlash or State.Dive => parryTell,
            State.KickTell or State.KickRise => Blink(now, redTell),
            State.Kick => redTell,
            State.Stunned => staggerTint,
            _ => baseColor,
        };
    }
}
