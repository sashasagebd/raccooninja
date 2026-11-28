using System;
using UnityEngine;

namespace Raccooninja
{
    public enum MoveState { Idle, Run, Jump, Fall, Dash, Hurt }

    /// <summary>
    /// Hollow Knight-style platforming: near-instant accel, custom gravity (heavier falling),
    /// variable jump height, coyote time, jump buffering, and a short horizontal dash.
    /// Gravity is applied manually (Rigidbody gravityScale = 0) so the curve is fully tunable.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(PlayerInputReader))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Run")]
        [SerializeField] private float maxSpeed = 8.5f;
        [SerializeField] private float groundAccel = 150f;
        [Tooltip("How quickly you slow to a stop on the ground. Lower = longer slide. Stop distance ≈ maxSpeed² / (2 × this).")]
        [SerializeField] private float groundDecel = 45f;
        [SerializeField] private float airAccel = 120f;
        [Tooltip("High = you stop drifting almost immediately when you let go mid-air.")]
        [SerializeField] private float airDecel = 160f;
        [Tooltip("Used when pushing opposite to your current motion. Very high = instant turnaround.")]
        [SerializeField] private float turnAccel = 400f;

        [Header("Jump")]
        [SerializeField] private float jumpHeight = 3.8f;
        [SerializeField] private float timeToApex = 0.46f;
        [SerializeField] private float airJumpHeight = 2.8f;
        [Tooltip("Gravity multiplier while falling or after releasing jump.")]
        [SerializeField] private float fallGravityMultiplier = 1.35f;
        [Tooltip("Upward velocity is multiplied by this when jump is released early.")]
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.35f;
        [SerializeField] private float maxFallSpeed = 16f;
        [Tooltip("Near the top of a held jump (|vertical speed| below this), gravity is reduced for a brief hang.")]
        [SerializeField] private float apexHangSpeed = 2.5f;
        [SerializeField, Range(0.1f, 1f)] private float apexGravityMultiplier = 0.45f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBuffer = 0.12f;

        [Header("Dash")]
        [SerializeField] private float dashSpeed = 22f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.45f;
        [SerializeField] private float dashBuffer = 0.1f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private float groundCheckDepth = 0.08f;
        [Tooltip("Enemy bodies are solid; count standing on one as grounded so you can jump off it.")]
        [SerializeField] private bool standOnEnemies = true;

        [Header("Visual")]
        [Tooltip("Child holding the sprite/animator. Flipped on X for facing.")]
        [SerializeField] private Transform visual;

        public bool IsGrounded { get; private set; }
        public int Facing { get; private set; } = 1;
        public bool IsDashing { get; private set; }
        public Vector2 Velocity => rb.linearVelocity;
        public MoveState State { get; private set; }
        public int DashDirection => dashDirection;
        public Collider2D BodyCollider => col;

        // Hooks for upgrade effects / VFX / SFX
        public event Action<int> DashStarted;      // direction
        public event Action DashEnded;             // finished or cancelled
        public event Action<float> Landed;         // fall speed at impact
        public event Action<bool> Jumped;          // true = air (double) jump

        [Tooltip("Shadow Dash: invulnerability that lingers after the dash ends.")]
        [SerializeField] private float shadowDashGrace = 0.15f;

        [Header("Upgrade caps")]
        [Tooltip("Soft cap on the move-speed bonus from upgrades (0.5 = +50%).")]
        [SerializeField] private float maxMoveSpeedBonus = 0.5f;

        /// <summary>Set by combat while focusing/parrying: no horizontal movement or jumping.</summary>
        public bool Rooted { get; set; }
        /// <summary>When true, facing does not change (e.g., during an attack).</summary>
        public bool FacingLocked { get; set; }

        // Surface effects (e.g. sap). Set every physics step by the surface while you're in it,
        // consumed and reset by FixedUpdate.
        private float surfaceSpeedMultiplier = 1f;
        private float surfaceJumpMultiplier = 1f;

        /// <summary>Called each physics step by a surface the player is touching. The strongest effect wins.</summary>
        public void ApplySurface(float speedMultiplier, float jumpMultiplier)
        {
            surfaceSpeedMultiplier = Mathf.Min(surfaceSpeedMultiplier, speedMultiplier);
            surfaceJumpMultiplier = Mathf.Min(surfaceJumpMultiplier, jumpMultiplier);
        }

        private Rigidbody2D rb;
        private Collider2D col;
        private PlayerInputReader input;
        private PlayerStats stats;
        private Health health;

        private float gravity;      // negative
        private float jumpVelocity;
        private float airJumpVelocity;

        private float lastGroundedTime = float.NegativeInfinity;
        private bool isJumping;
        private bool jumpWasCut;
        private int airJumpsUsed;
        private bool airDashAvailable = true;
        private float dashEndTime;
        private float nextDashTime;
        private int dashDirection;
        private float controlLockedUntil;
        private bool hurtLock;
        private bool wasGrounded = true;
        private float lastFallSpeed;
        private float nextDashMultiplier = 1f;
        private float nextDashBonusUntil;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            input = GetComponent<PlayerInputReader>();
            stats = GetComponent<PlayerStats>();
            health = GetComponent<Health>();
            if (GetComponent<PlayerSfx>() == null) gameObject.AddComponent<PlayerSfx>(); // sound needs no prefab setup

            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (col.sharedMaterial == null)
                col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

            if (groundMask.value == 0) groundMask = LayerMask.GetMask("Ground");
            if (standOnEnemies) groundMask |= LayerMask.GetMask("Enemy");
            RecalculateJump();
        }

        private void OnValidate() => RecalculateJump();

        private void RecalculateJump()
        {
            // Kinematics: h = v^2 / 2g, t = v / g  =>  g = 2h / t^2, v = 2h / t
            gravity = -2f * jumpHeight / (timeToApex * timeToApex);
            jumpVelocity = 2f * jumpHeight / timeToApex;
            airJumpVelocity = Mathf.Sqrt(2f * -gravity * airJumpHeight);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float now = Time.time;
            Vector2 v = rb.linearVelocity;

            UpdateGrounded(v);
            if (IsGrounded && !wasGrounded) Landed?.Invoke(lastFallSpeed);
            wasGrounded = IsGrounded;
            lastFallSpeed = Mathf.Max(0f, -v.y);
            if (IsGrounded)
            {
                lastGroundedTime = now;
                jumpWasCut = false;
                airJumpsUsed = 0;
                airDashAvailable = true;
            }

            // --- Dash overrides everything ---
            if (IsDashing)
            {
                if (now >= dashEndTime) EndDash(ref v);
                else
                {
                    rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
                    State = MoveState.Dash;
                    return;
                }
            }

            bool controlLocked = now < controlLockedUntil;
            if (!controlLocked) hurtLock = false;
            float moveX = (controlLocked || Rooted) ? 0f : input.Move.x;

            // --- Horizontal ---
            if (!controlLocked)
            {
                float speedBonus = stats ? Mathf.Min(stats.Get(StatType.MoveSpeed), maxMoveSpeedBonus) : 0f;
                float target = moveX * maxSpeed * (1f + speedBonus) * surfaceSpeedMultiplier;
                bool accelerating = Mathf.Abs(target) > 0.01f;
                bool turning = accelerating && v.x * target < 0f;
                float rate;
                if (turning) rate = turnAccel;
                else if (accelerating) rate = IsGrounded ? groundAccel : airAccel;
                else rate = IsGrounded ? groundDecel : airDecel;
                v.x = Mathf.MoveTowards(v.x, target, rate * dt);
            }

            if (moveX != 0f && !FacingLocked) SetFacing((int)Mathf.Sign(moveX));

            // --- Jump ---
            if (!controlLocked && !Rooted && input.JumpBuffered(jumpBuffer))
            {
                bool coyote = now - lastGroundedTime <= coyoteTime;
                int maxAirJumps = stats ? Mathf.RoundToInt(stats.Get(StatType.ExtraAirJumps)) : 0;
                if (coyote)
                {
                    v.y = jumpVelocity * surfaceJumpMultiplier;
                    lastGroundedTime = float.NegativeInfinity; // consume coyote
                    isJumping = true;
                    jumpWasCut = false;
                    input.ClearJump();
                    Jumped?.Invoke(false);
                }
                else if (airJumpsUsed < maxAirJumps)
                {
                    float heightMult = stats ? stats.Multiplier(StatType.AirJumpHeight) : 1f;
                    v.y = airJumpVelocity * Mathf.Sqrt(heightMult); // height scales with velocity²
                    airJumpsUsed++;
                    isJumping = true;
                    jumpWasCut = false;
                    input.ClearJump();
                    Jumped?.Invoke(true);
                }
            }

            // Variable jump height: releasing early cuts upward speed.
            if (isJumping && !input.JumpHeld && v.y > 0f)
            {
                v.y *= jumpCutMultiplier;
                isJumping = false;
                jumpWasCut = true;
            }
            if (v.y <= 0f) isJumping = false;

            // --- Gravity ---
            bool rising = v.y > 0f && !jumpWasCut;
            float g = rising ? gravity : gravity * fallGravityMultiplier;
            bool apexHang = !IsGrounded && !jumpWasCut && input.JumpHeld && Mathf.Abs(v.y) < apexHangSpeed;
            if (apexHang) g = gravity * apexGravityMultiplier;
            v.y = Mathf.Max(v.y + g * dt, -maxFallSpeed);

            // --- Dash start ---
            if (!controlLocked && !Rooted && now >= nextDashTime && (IsGrounded || airDashAvailable)
                && input.DashBuffered(dashBuffer))
            {
                input.ClearDash();
                StartDash(moveX != 0f ? (int)Mathf.Sign(moveX) : Facing);
                rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
                return;
            }

            rb.linearVelocity = v;
            UpdateState(v);
            surfaceSpeedMultiplier = surfaceJumpMultiplier = 1f;
        }

        private void UpdateGrounded(Vector2 v)
        {
            Bounds b = col.bounds;
            var center = new Vector2(b.center.x, b.min.y - groundCheckDepth * 0.5f);
            var size = new Vector2(b.size.x * 0.9f, groundCheckDepth);
            IsGrounded = v.y <= 0.01f && Physics2D.OverlapBox(center, size, 0f, groundMask) != null;
        }

        private void UpdateState(Vector2 v)
        {
            if (hurtLock) State = MoveState.Hurt;
            else if (IsGrounded) State = Mathf.Abs(v.x) > 0.1f ? MoveState.Run : MoveState.Idle;
            else State = v.y > 0f ? MoveState.Jump : MoveState.Fall;
        }

        private void StartDash(int direction)
        {
            IsDashing = true;
            isJumping = false;
            dashDirection = direction;
            SetFacing(direction);
            // Extra Shadow Dash copies make the dash longer (same speed, more time = more distance).
            float bonus = Time.time <= nextDashBonusUntil ? nextDashMultiplier : 1f;
            nextDashBonusUntil = 0f; // one-shot
            dashEndTime = Time.time + dashDuration * (stats ? stats.Multiplier(StatType.DashDistance) : 1f) * bonus;
            nextDashTime = Time.time + dashCooldown;
            if (!IsGrounded) airDashAvailable = false;
            if (health && stats && stats.Get(StatType.DashInvulnerable) > 0f) health.SetInvulnerable(true);
            State = MoveState.Dash;
            DashStarted?.Invoke(direction);
        }

        /// <summary>Dashing with Shadow Dash's invulnerability.</summary>
        public bool IsShadowDashing => IsDashing && stats && stats.Get(StatType.DashInvulnerable) > 0f;

        private void EndDash(ref Vector2 v)
        {
            // Shadow Dash: keep i-frames a moment past the dash, so you don't get clipped by the attack you just
            // dashed through (an attack hitbox usually outlasts the 0.16 s dash).
            if (health && stats && stats.Get(StatType.DashInvulnerable) > 0f) health.GrantInvulnerability(shadowDashGrace);
            IsDashing = false;
            // Stop sharply at the end of a dash, keeping run speed only if you're still holding that way.
            bool holding = input.Move.x != 0f && (int)Mathf.Sign(input.Move.x) == dashDirection;
            v = new Vector2(holding ? dashDirection * maxSpeed : 0f, 0f);
            if (health) health.SetInvulnerable(false);
            DashEnded?.Invoke();
        }

        public void SetFacing(int dir)
        {
            if (dir == 0) return;
            Facing = dir > 0 ? 1 : -1;
            if (visual)
            {
                Vector3 s = visual.localScale;
                s.x = Mathf.Abs(s.x) * Facing;
                visual.localScale = s;
            }
        }

        /// <summary>Make the dash available right now (cooldown and air dash reset).</summary>
        public void RefreshDash()
        {
            nextDashTime = 0f;
            airDashAvailable = true;
        }

        /// <summary>The next dash started before <paramref name="expiresAt"/> lasts <paramref name="multiplier"/>× as long.</summary>
        public void SetNextDashBonus(float multiplier, float expiresAt)
        {
            nextDashMultiplier = Mathf.Max(1f, multiplier);
            nextDashBonusUntil = expiresAt;
        }

        /// <summary>Bounce upward after a successful down-slash. Refreshes air jumps and dash.</summary>
        public void Pogo(float upwardVelocity)
        {
            CancelDash();
            isJumping = false; // pogo height is fixed; releasing jump doesn't cut it
            jumpWasCut = false;
            airJumpsUsed = 0;
            airDashAvailable = true;
            Vector2 v = rb.linearVelocity;
            rb.linearVelocity = new Vector2(v.x, upwardVelocity);
        }

        /// <summary>Small horizontal push back when your slash connects.</summary>
        public void Recoil(float horizontalVelocity, float duration = 0.08f)
        {
            if (IsDashing) return;
            rb.linearVelocity = new Vector2(horizontalVelocity, rb.linearVelocity.y);
            controlLockedUntil = Mathf.Max(controlLockedUntil, Time.time + duration);
        }

        /// <summary>Knockback from taking damage. Locks input briefly.</summary>
        public void Knockback(Vector2 velocity, float lockDuration)
        {
            CancelDash();
            rb.linearVelocity = velocity;
            controlLockedUntil = Time.time + lockDuration;
            hurtLock = true;
            State = MoveState.Hurt;
        }

        public void Teleport(Vector2 position)
        {
            CancelDash();
            rb.position = position;
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
        }

        private void CancelDash()
        {
            if (!IsDashing) return;
            IsDashing = false;
            if (health) health.SetInvulnerable(false);
            DashEnded?.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            var c = GetComponent<Collider2D>();
            if (!c) return;
            Bounds b = c.bounds;
            Gizmos.color = IsGrounded ? Color.green : Color.red;
            Gizmos.DrawWireCube(new Vector3(b.center.x, b.min.y - groundCheckDepth * 0.5f),
                                new Vector3(b.size.x * 0.9f, groundCheckDepth));
        }
    }
}
