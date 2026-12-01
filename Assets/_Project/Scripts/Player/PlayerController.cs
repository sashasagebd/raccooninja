using System;
using UnityEngine;

namespace Raccooninja
{
    public enum MoveState { Idle, Run, Jump, Fall, Dash, Hurt, Climb, WallSlide }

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
        [Tooltip("Pogo orbs: a double jump used this long before reaching an orb turns into the orb bounce (refunded).")]
        [SerializeField] private float orbJumpBuffer = 0.12f;
        [Tooltip("Pogo orbs: Jump still counts this long after leaving an orb's reach.")]
        [SerializeField] private float orbGrace = 0.08f;

        [Header("Dash")]
        [SerializeField] private float dashSpeed = 22f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.45f;

        [Header("Sprint (Dec 2)")]
        [Tooltip("Keep holding Dash after a dash on the ground and you sprint at this speed (run is maxSpeed).")]
        [SerializeField] private float sprintSpeed = 12f;
        [Tooltip("How quickly a sprint skids to a stop when you turn around on the ground.")]
        [SerializeField] private float sprintSkidDecel = 90f;
        [SerializeField] private float dashBuffer = 0.1f;

        [Header("Wall jump (base kit, Dec 2026)")]
        [Tooltip("Wall jumps you get without an item, per airtime (reset when you land or grab a rope). Wall Runner's Wraps / Wall Cling Claws: unlimited.")]
        [SerializeField] private int baseWallJumps = 1;

        [Header("Wall Runner's Wraps (item: wall slide + wall jump)")]
        [SerializeField] private float wallSlideSpeed = 3f;
        [Tooltip("Kick-off speed: x away from the wall, y up.")]
        [SerializeField] private Vector2 wallJumpVelocity = new(9.5f, 13.5f);
        [Tooltip("After a wall jump, horizontal input is ignored this long so you actually leave the wall.")]
        [SerializeField] private float wallJumpLock = 0.15f;

        [Header("Movement items")]
        [Tooltip("Glider Leaf: the slowest you fall while gliding.")]
        [SerializeField] private float glideFallSpeed = 2.2f;
        [Tooltip("Glider Leaf: air currents push this much harder while gliding.")]
        [SerializeField] private float glideWindBoost = 2f;
        [Tooltip("Wall Cling Claws: seconds you can hang on walls/ceilings per airtime.")]
        [SerializeField] private float maxClingTime = 1.5f;
        [Tooltip("Wall Cling Claws: move speed while hanging from a ceiling (fraction of run speed).")]
        [SerializeField] private float ceilingCrawlSpeed = 0.45f;
        [Tooltip("Meteor Dive: falling speed of the dive.")]
        [SerializeField] private float diveSpeed = 28f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private float groundCheckDepth = 0.08f;
        [Tooltip("Enemy bodies are solid; count standing on one as grounded so you can jump off it (only while it can't hurt you: staggered, a dummy).")]
        [SerializeField] private bool standOnEnemies = true;

        [Header("Visual")]
        [Tooltip("Child holding the sprite/animator. Flipped on X for facing.")]
        [SerializeField] private Transform visual;

        public bool IsGrounded { get; private set; }
        /// <summary>Wall Runner's Wraps: sliding down a wall (holding toward it while falling).</summary>
        public bool IsWallSliding { get; private set; }
        /// <summary>The wall you're touching in the air with Wall Runner's Wraps: -1 left, 1 right, 0 none.</summary>
        public int WallSide { get; private set; }
        public event Action WallJumped;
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

        [Header("Mantle (pull up onto a ledge you almost made)")]
        [SerializeField] private bool mantleEnabled = true;
        [Tooltip("How far above your feet a ledge top can be and still be mantled (player is 1.5 tall).")]
        [SerializeField] private float mantleReach = 0.9f;
        [Tooltip("Only while not rising faster than this (a jump that will clear the ledge isn't interrupted).")]
        [SerializeField] private float mantleMaxRiseSpeed = 2.5f;
        [SerializeField] private float mantleTime = 0.1f;

        [Header("Ropes")]
        [SerializeField] private float climbUpSpeed = 4.5f;
        [SerializeField] private float climbDownSpeed = 6.5f;
        [Tooltip("Jumping off a rope: fraction of a normal jump.")]
        [SerializeField] private float ropeJumpMultiplier = 0.85f;

        [Header("Air currents")]
        [Tooltip("How quickly an air current changes your vertical speed (on top of cancelling gravity).")]
        [SerializeField] private float windAcceleration = 60f;

        [Header("Jump-through platforms")]
        [Tooltip("How long collision with a jump-through platform stays off after pressing Down on it.")]
        [SerializeField] private float dropThroughTime = 0.3f;

        /// <summary>On a rope.</summary>
        public bool IsClimbing => rope != null;
        public float ClimbSpeed => IsClimbing ? rb.linearVelocity.y : 0f;
        private Climbable rope;
        private float nextGrabAllowed;
        private readonly Collider2D[] probe = new Collider2D[8];
        private bool downWasHeld;
        private readonly System.Collections.Generic.List<(Collider2D col, float until)> droppingThrough = new();

        /// <summary>Pulled up onto a ledge (for sound/animation).</summary>
        public event Action Mantled;
        public bool IsMantling => mantleUntil > 0f;
        private float mantleStart, mantleUntil, nextMantleAllowed;
        private Vector2 mantleFrom, mantleTo;
        private int mantleDir;
        private int ledgeMask = -1;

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
        private float conveyorX; // Sap Conveyor (Dec 2026): carried along while standing on one (set each step)

        /// <summary>Called each physics step by a conveyor you're standing on: its belt speed (the strongest wins).</summary>
        public void ApplyConveyor(float speed)
        {
            if (Mathf.Abs(speed) > Mathf.Abs(conveyorX)) conveyorX = speed;
        }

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
        private float lastAirJumpTime = float.NegativeInfinity;
        private int airDashesUsed;          // dashes since you left the ground (Momentum Sandals adds more)
        private float dashEndTime;
        private float nextDashTime;
        private int dashDirection;
        private float controlLockedUntil;
        private bool hurtLock;
        /// <summary>The stair ramp you're standing on (null on flat ground).</summary>
        private OneWaySlope groundSlope;
        /// <summary>Last step moved along a ramp (moving up it is still "grounded").</summary>
        private bool slopeWalking;
        private bool wasGrounded = true;
        private float lastFallSpeed;
        private float nextDashMultiplier = 1f;
        private int lastWallTouch;
        private int wallJumpsUsed; // base-kit wall jumps used this airtime
        private float wallJumpLockUntil;
        private readonly Collider2D[] wallHits = new Collider2D[4];
        private float nextDashBonusUntil;
        private float clingTimeLeft;
        private float diveStartY, diveStartTime;
        private readonly Collider2D[] ceilingHits = new Collider2D[4];

        /// <summary>Dashes allowed before you land: 1, plus Momentum Sandals.</summary>
        public int MaxAirDashes => 1 + (stats ? Mathf.RoundToInt(stats.Get(StatType.ExtraAirDashes)) : 0);
        /// <summary>Glider Leaf: falling slowly with Jump held.</summary>
        public bool IsGliding { get; private set; }
        /// <summary>
        /// Sprinting (Dec 2): hold Dash after a dash and you keep going at sprint speed. On the ground it lasts while you
        /// hold Dash and the direction; a jump keeps it in the air while you hold the direction (landing still holding
        /// Dash keeps it going). Turning, letting go, a wall jump, getting hurt or grabbing a rope ends it.
        /// </summary>
        public bool IsSprinting { get; private set; }
        private int sprintDir;
        private bool sprintArmed;  // a dash happened and Dash is still held: sprint once you're on the ground
        private float nextSprintDustAt;
        /// <summary>Wall Cling Claws: hanging on a wall (WallSide) or a ceiling.</summary>
        public bool IsClinging { get; private set; }
        public bool IsClingingToCeiling { get; private set; }
        /// <summary>Meteor Dive: plunging straight down.</summary>
        public bool IsDiving { get; private set; }
        /// <summary>Meteor Dive landed: where (feet) and how far it fell.</summary>
        public event Action<Vector2, float> DiveImpact;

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
            int slopeLayer = LayerMask.NameToLayer("Slope"); // stair ramps (OneWaySlope)
            if (slopeLayer >= 0) groundMask |= 1 << slopeLayer;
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
            PogoOrb.Track(col.bounds, !IsGrounded); // which orbs are in reach (glow, grace window)
            if (IsGrounded)
            {
                lastGroundedTime = now;
                jumpWasCut = false;
                airJumpsUsed = 0;
                airDashesUsed = 0;
                wallJumpsUsed = 0;
                clingTimeLeft = maxClingTime;
            }

            RestoreDropThrough(now);

            // --- Rope: climbing replaces normal movement ---
            if (!IsDashing && !IsMantling && UpdateRope(ref v, now)) { IsSprinting = false; return; }

            // --- Jump-through platforms: Down while standing on one drops you through it ---
            bool downHeld = input.Move.y < 0f;
            if (downHeld && !downWasHeld && IsGrounded && !IsDashing) TryDropThrough(ref v, now);
            downWasHeld = downHeld;

            // --- Mantle: finish the pull-up before anything else ---
            if (IsMantling)
            {
                float k = Mathf.Clamp01((now - mantleStart) / mantleTime);
                // up first, then over the edge (reads as a pull-up rather than a slide)
                Vector2 p = new(Mathf.Lerp(mantleFrom.x, mantleTo.x, k * k), Mathf.Lerp(mantleFrom.y, mantleTo.y, Mathf.Sqrt(k)));
                rb.MovePosition(p);
                rb.linearVelocity = Vector2.zero;
                if (k >= 1f)
                {
                    mantleUntil = 0f;
                    rb.position = mantleTo;
                    rb.linearVelocity = new Vector2(mantleDir * maxSpeed * 0.6f, 0f); // keep flowing forward
                }
                return;
            }

            // --- Meteor Dive: straight down until something stops it ---
            if (IsDiving && UpdateDive(now)) return;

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
            Vector2 wind = WindAt();
            if (IsGliding) wind.x *= glideWindBoost; // Glider Leaf: currents carry you further

            // --- Wall Runner's Wraps: touching a wall in the air (slide, wall jump, dash refresh) ---
            UpdateWall(moveX);

            UpdateSprint(moveX, controlLocked, now);

            // --- Horizontal ---
            if (!controlLocked && now >= wallJumpLockUntil)
            {
                float speedBonus = stats ? Mathf.Min(stats.Get(StatType.MoveSpeed), maxMoveSpeedBonus) : 0f;
                float top = IsSprinting ? sprintSpeed : maxSpeed;
                float target = moveX * top * (1f + speedBonus) * surfaceSpeedMultiplier + wind.x + (IsGrounded ? conveyorX : 0f);
                bool accelerating = Mathf.Abs(target) > 0.01f;
                bool turning = accelerating && v.x * target < 0f;
                float rate;
                // turning out of a sprint on the ground: a short skid instead of the instant turnaround
                if (turning && IsGrounded && Mathf.Abs(v.x) > maxSpeed + 0.5f) rate = sprintSkidDecel;
                else if (turning) rate = turnAccel;
                else if (accelerating) rate = IsGrounded ? groundAccel : airAccel;
                else rate = IsGrounded ? groundDecel : airDecel;
                v.x = Mathf.MoveTowards(v.x, target, rate * dt);
            }

            if (IsWallSliding && !FacingLocked) SetFacing(-WallSide); // face away from the wall while sliding
            else if (moveX != 0f && !FacingLocked && now >= wallJumpLockUntil) SetFacing((int)Mathf.Sign(moveX));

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
                else if (WallSide != 0 && CanWallJump)
                {
                    if (!WallItemOwned) wallJumpsUsed++;
                    // wall jump: kick away from the wall; refreshes the double jump
                    v = new Vector2(-WallSide * wallJumpVelocity.x, wallJumpVelocity.y);
                    SetFacing(-WallSide);
                    wallJumpLockUntil = now + wallJumpLock;
                    IsSprinting = false; // wall jumps don't carry a sprint (decided Dec 2)
                    sprintArmed = false;
                    airJumpsUsed = 0;
                    isJumping = true;
                    jumpWasCut = false;
                    IsWallSliding = false;
                    input.ClearJump();
                    WallJumped?.Invoke();
                    Jumped?.Invoke(true);
                }
                else if (PogoOrb.TryJumpOff(orbGrace, out float orbVelocity))
                {
                    // Cuphead-style: jump off a pogo orb you're touching, or just left (grace), before using the
                    // double jump. With no double jump, the jump buffer makes an early press fire on contact.
                    OrbJump(ref v, orbVelocity);
                }
                else if (airJumpsUsed < maxAirJumps)
                {
                    float heightMult = stats ? stats.Multiplier(StatType.AirJumpHeight) : 1f;
                    v.y = airJumpVelocity * Mathf.Sqrt(heightMult); // height scales with velocity²
                    airJumpsUsed++;
                    lastAirJumpTime = now;
                    isJumping = true;
                    jumpWasCut = false;
                    input.ClearJump();
                    Jumped?.Invoke(true);
                }
            }

            // Pogo orbs: a double jump pressed just before reaching an orb becomes the orb bounce (and is refunded).
            if (!IsGrounded && now - lastAirJumpTime <= orbJumpBuffer && PogoOrb.TryJumpOff(0f, out float lateOrb))
            {
                lastAirJumpTime = float.NegativeInfinity;
                OrbJump(ref v, lateOrb);
            }

            // Variable jump height: releasing early cuts upward speed.
            if (isJumping && !input.JumpHeld && v.y > 0f)
            {
                v.y *= jumpCutMultiplier;
                isJumping = false;
                jumpWasCut = true;
            }
            if (v.y <= 0f) isJumping = false;

            // --- Wall Cling Claws: hang on a wall (toward it) or a ceiling (Up), up to maxClingTime per airtime ---
            UpdateCling(ref v, moveX, now);

            // --- Gravity ---
            bool rising = v.y > 0f && !jumpWasCut;
            float g = rising ? gravity : gravity * fallGravityMultiplier;
            bool apexHang = !IsGrounded && !jumpWasCut && input.JumpHeld && Mathf.Abs(v.y) < apexHangSpeed;
            if (apexHang) g = gravity * apexGravityMultiplier;
            v.y = Mathf.Max(v.y + g * dt, -maxFallSpeed);
            if (IsWallSliding) v.y = Mathf.Max(v.y, -wallSlideSpeed);
            // air currents: up-currents cancel gravity and carry you toward their speed; down-currents push you down
            if (wind.y > 0f) v.y = Mathf.MoveTowards(v.y, wind.y, (-g + windAcceleration) * dt);
            else if (wind.y < 0f) v.y = Mathf.MoveTowards(v.y, wind.y - 4f, windAcceleration * dt);
            // Glider Leaf: hold Jump while falling to drift down slowly
            IsGliding = stats && stats.Get(StatType.Glide) > 0f && !IsGrounded && !IsClimbing && !IsWallSliding &&
                        !IsClinging && input.JumpHeld && !isJumping && v.y < 0f && !(wind.y < 0f);
            if (IsGliding) v.y = Mathf.Max(v.y, -glideFallSpeed);
            if (IsClinging) v = IsClingingToCeiling ? new Vector2(v.x, 0.5f) : Vector2.zero;

            // --- Stair ramps: follow the slope instead of falling (no sliding while standing still) ---
            bool wasSlopeWalking = slopeWalking;
            slopeWalking = false;
            if (groundSlope != null && IsGrounded && !isJumping && !hurtLock && wind.y <= 0f && !IsClinging)
            {
                v.y = v.x * groundSlope.Gradient;
                slopeWalking = true;
            }
            else if (wasSlopeWalking && IsGrounded && !isJumping && v.y > 0f) v.y = 0f; // stepped off the top onto flat ground

            // --- Dash start ---
            // --- Meteor Dive: Down + Dash in the air ---
            if (!controlLocked && !Rooted && now >= nextDashTime && !IsGrounded && input.Move.y < -0.5f &&
                stats && stats.Get(StatType.MeteorDive) > 0f && input.DashBuffered(dashBuffer))
            {
                input.ClearDash();
                StartDive();
                return;
            }

            if (!controlLocked && !Rooted && now >= nextDashTime && (IsGrounded || airDashesUsed < MaxAirDashes)
                && input.DashBuffered(dashBuffer))
            {
                input.ClearDash();
                StartDash(moveX != 0f ? (int)Mathf.Sign(moveX) : Facing);
                rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
                return;
            }

            if (TryMantle(v, moveX, controlLocked, now)) return;

            rb.linearVelocity = v;
            UpdateState(v);
            surfaceSpeedMultiplier = surfaceJumpMultiplier = 1f;
            conveyorX = 0f;
        }

        /// <summary>
        /// Ledge forgiveness: in the air, holding toward a ledge whose top is just above your feet (≤ mantleReach) with
        /// room to stand on it → pull up onto it. Doesn't trigger on enemies, while rising fast, or right after a mantle.
        /// </summary>
        /// <summary>Bounce off a pogo orb: fixed height like a pogo; refreshes the air jump (not the dash).</summary>
        private void OrbJump(ref Vector2 v, float orbVelocity)
        {
            v.y = orbVelocity * Mathf.Sqrt(stats ? stats.Multiplier(StatType.PogoHeight) : 1f);
            isJumping = false;
            jumpWasCut = false;
            airJumpsUsed = 0;
            input.ClearJump();
            Jumped?.Invoke(true);
        }

        private bool TryMantle(Vector2 v, float moveX, bool controlLocked, float now)
        {
            if (!mantleEnabled || IsGrounded || controlLocked || Rooted || moveX == 0f || now < nextMantleAllowed) return false;
            if (v.y > mantleMaxRiseSpeed) return false;
            if (ledgeMask < 0) ledgeMask = LayerMask.GetMask("Ground");
            int dir = (int)Mathf.Sign(moveX);
            Bounds b = col.bounds;
            float front = dir > 0 ? b.max.x : b.min.x;

            // something solid right in front of the lower body (we're against a ledge's side)
            var wallProbe = new Vector2(front + dir * 0.08f, b.min.y + 0.15f);
            if (Physics2D.OverlapBox(wallProbe, new Vector2(0.12f, 0.2f), 0f, ledgeMask) == null) return false;

            // find the ledge top just ahead, scanning down from above the reach
            var from = new Vector2(front + dir * 0.25f, b.min.y + mantleReach + 0.05f);
            if (Physics2D.OverlapPoint(from, ledgeMask)) return false;        // wall goes higher than we can reach
            RaycastHit2D hit = Physics2D.Raycast(from, Vector2.down, mantleReach + 0.1f, ledgeMask);
            if (!hit || hit.normal.y < 0.7f) return false;
            float top = hit.point.y;
            if (top <= b.min.y + 0.05f) return false;                         // already level: just walk on

            // room to stand up there
            float halfW = b.extents.x, centerAboveFeet = b.center.y - b.min.y;
            var standCenter = new Vector2(front + dir * (halfW + 0.1f), top + centerAboveFeet + 0.03f);
            if (Physics2D.OverlapBox(standCenter, new Vector2(b.size.x * 0.9f, b.size.y * 0.95f), 0f, ledgeMask)) return false;

            mantleDir = dir;
            mantleStart = now;
            mantleUntil = now + mantleTime;
            nextMantleAllowed = now + mantleTime + 0.2f;
            Vector2 offset = rb.position - (Vector2)b.center; // rigidbody position vs collider center
            mantleFrom = rb.position;
            mantleTo = standCenter + offset;
            rb.linearVelocity = Vector2.zero;
            isJumping = false;
            State = MoveState.Jump;
            Mantled?.Invoke();
            return true;
        }

        private void UpdateGrounded(Vector2 v)
        {
            Bounds b = col.bounds;
            var center = new Vector2(b.center.x, b.min.y - groundCheckDepth * 0.5f);
            var size = new Vector2(b.size.x * 0.9f, groundCheckDepth);
            IsGrounded = false;
            groundSlope = null;
            if (v.y > 0.01f && !slopeWalking) return; // (walking up a ramp moves you upward but you're still on it)
            int n = Physics2D.OverlapBox(center, size, 0f, new ContactFilter2D { useLayerMask = true, layerMask = groundMask }, probe);
            for (int i = 0; i < n; i++)
            {
                if (probe[i] == null || IsDroppingThrough(probe[i])) continue;
                // a stair ramp holds you if your feet are on or above its surface where you stand (not while passing
                // up through it); keep looking in case flat ground is under you too
                if (probe[i].TryGetComponent(out OneWaySlope ramp))
                {
                    if (b.min.y < ramp.SurfaceY(b.center.x) - 0.12f) continue;
                    IsGrounded = true;
                    if (ramp.SpansX(b.center.x)) groundSlope = ramp;
                    continue;
                }
                // a jump-through platform only holds you if your feet are above its top (not while passing up through it)
                if (probe[i].GetComponent<PlatformEffector2D>() && b.min.y < probe[i].bounds.max.y - 0.1f) continue;
                // an enemy is only ground while it can't hurt you (staggered, a dummy); otherwise its contact damage applies
                if (probe[i].GetComponentInParent<EnemyBase>() is EnemyBase enemy && enemy.HurtsOnContact) continue;
                IsGrounded = true;
                if (groundSlope == null) return;
            }
        }

        // ---------------------------------------------------------------- air currents

        private readonly Collider2D[] windProbe = new Collider2D[8];

        /// <summary>Combined wind velocity of the air currents the player's body overlaps (x: push, y: lift/push down).</summary>
        private Vector2 WindAt()
        {
            Bounds b = col.bounds;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.NoFilter();
            int n = Physics2D.OverlapBox(b.center, b.size * 0.8f, 0f, filter, windProbe);
            Vector2 w = Vector2.zero;
            for (int i = 0; i < n; i++)
                if (windProbe[i] && windProbe[i].GetComponent<AirCurrent>() is AirCurrent a)
                    w += a.direction.normalized * a.speed;
            return w;
        }

        // ---------------------------------------------------------------- ropes

        /// <summary>Grab a rope (hold Up while touching it) or move along the one you're on. True while climbing.</summary>
        private bool UpdateRope(ref Vector2 v, float now)
        {
            if (rope == null)
            {
                if (input.Move.y == 0f || now < nextGrabAllowed || Rooted || now < controlLockedUntil) return false;
                // Up grabs a rope you're touching; Down (while standing) grabs one hanging below your feet
                bool down = input.Move.y < 0f;
                if (down && !IsGrounded) return false;
                Climbable found = FindRope(down);
                if (found == null) return false;
                rope = found;
                isJumping = false;
                airJumpsUsed = 0;
                airDashesUsed = 0;
                wallJumpsUsed = 0;
            }
            if (rope == null || !rope.isActiveAndEnabled) { LeaveRope(now); return false; }

            Bounds b = col.bounds;
            float y = input.Move.y;
            float vy = y > 0f ? climbUpSpeed : y < 0f ? -climbDownSpeed : 0f;
            // stop at the top (hands at the end of the rope); fall off past the bottom
            if (vy > 0f && b.center.y >= rope.Top - 0.4f)
            {
                // at the top: climb up onto a plank (or ledge) the rope leads to
                if (ClimbOffTop(b, now)) return false;
                vy = 0f;
            }
            // climbing down through a jump-through plank: let it pass (ropes act as ladders through plank floors)
            bool onlyPlanksBelow = vy < 0f && PassPlanksBelow(now);
            if (b.max.y < rope.Bottom + 0.2f || (vy < 0f && IsGrounded && !onlyPlanksBelow)) { LeaveRope(now); return false; }

            // jump off (left/right aims it)
            if (input.JumpBuffered(jumpBuffer))
            {
                input.ClearJump();
                LeaveRope(now);
                float dir = input.Move.x != 0f ? Mathf.Sign(input.Move.x) : 0f;
                v = new Vector2(dir * maxSpeed, jumpVelocity * ropeJumpMultiplier);
                isJumping = true;
                jumpWasCut = false;
                rb.linearVelocity = v;
                Jumped?.Invoke(false);
                return true;
            }
            // dash off
            if (now >= nextDashTime && input.DashBuffered(dashBuffer))
            {
                LeaveRope(now);
                return false; // normal dash code handles it this step
            }

            if (input.Move.x != 0f && !FacingLocked) SetFacing((int)Mathf.Sign(input.Move.x));
            // hug the rope: slide toward its center
            float dx = rope.X - b.center.x;
            v = new Vector2(Mathf.Clamp(dx / Time.fixedDeltaTime, -10f, 10f) * 0.5f, vy);
            rb.linearVelocity = v;
            State = MoveState.Climb;
            return true;
        }

        /// <summary>
        /// While climbing down: switch off collision with jump-through planks right under the feet (kept off briefly
        /// and refreshed while you keep climbing). True if only planks (no real ground) are under you.
        /// </summary>
        private bool PassPlanksBelow(float now)
        {
            Bounds b = col.bounds;
            var center = new Vector2(b.center.x, b.min.y - 0.15f);
            int n = Physics2D.OverlapBox(center, new Vector2(b.size.x * 0.9f, 0.3f), 0f,
                new ContactFilter2D { useLayerMask = true, layerMask = groundMask }, probe);
            bool solid = false;
            for (int i = 0; i < n; i++)
            {
                var c = probe[i];
                if (c == null) continue;
                if (c.GetComponent<PlatformEffector2D>() == null) { solid = true; continue; }
                if (!IsDroppingThrough(c)) { Physics2D.IgnoreCollision(col, c, true); droppingThrough.Add((c, now + dropThroughTime)); }
                else for (int k = 0; k < droppingThrough.Count; k++)
                        if (droppingThrough[k].col == c) droppingThrough[k] = (c, now + dropThroughTime);
            }
            return !solid;
        }

        /// <summary>At a rope's top, holding Up: if there's something to stand on right above (a plank the rope runs
        /// through, or a ledge), pop up onto it.</summary>
        private bool ClimbOffTop(Bounds b, float now)
        {
            if (ledgeMask < 0) ledgeMask = LayerMask.GetMask("Ground");
            // look for a surface top between the rope's top and a little above it
            var from = new Vector2(rope.X, rope.Top + 1.2f);
            RaycastHit2D hit = Physics2D.Raycast(from, Vector2.down, 2.4f, ledgeMask);
            if (!hit || hit.normal.y < 0.7f || hit.point.y < b.min.y) return false;
            float top = hit.point.y;
            float centerAboveFeet = b.center.y - b.min.y;
            var stand = new Vector2(rope.X, top + centerAboveFeet + 0.03f);
            // room to stand? (ignore the plank itself, we're coming up through it)
            int n = Physics2D.OverlapBox(stand, new Vector2(b.size.x * 0.9f, b.size.y * 0.95f), 0f,
                new ContactFilter2D { useLayerMask = true, layerMask = ledgeMask }, probe);
            for (int i = 0; i < n; i++) if (probe[i] && probe[i] != hit.collider) return false;
            Vector2 offset = rb.position - (Vector2)b.center;
            rb.position = stand + offset;
            rb.linearVelocity = Vector2.zero;
            LeaveRope(now);
            Mantled?.Invoke();
            return true;
        }

        private Climbable FindRope(bool belowFeet = false)
        {
            Bounds b = col.bounds;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.NoFilter();
            Vector2 center = belowFeet ? new Vector2(b.center.x, b.min.y - 0.6f) : (Vector2)b.center;
            Vector2 size = belowFeet ? new Vector2(b.size.x * 0.6f, 1.2f) : new Vector2(b.size.x * 0.8f, b.size.y * 0.8f);
            int n = Physics2D.OverlapBox(center, size, 0f, filter, probe);
            for (int i = 0; i < n; i++)
                if (probe[i] && probe[i].GetComponent<Climbable>() is Climbable c) return c;
            return null;
        }

        /// <summary>Let go of the rope (brief cooldown so holding Up doesn't re-grab instantly).</summary>
        public void LeaveRope(float now)
        {
            if (rope == null) return;
            rope = null;
            nextGrabAllowed = now + 0.25f;
        }

        // ---------------------------------------------------------------- jump-through platforms

        private void TryDropThrough(ref Vector2 v, float now)
        {
            Bounds b = col.bounds;
            var center = new Vector2(b.center.x, b.min.y - groundCheckDepth);
            int n = Physics2D.OverlapBox(center, new Vector2(b.size.x * 0.9f, groundCheckDepth * 2f), 0f,
                new ContactFilter2D { useLayerMask = true, layerMask = groundMask }, probe);
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                if (probe[i] == null || probe[i].GetComponent<PlatformEffector2D>() == null) continue;
                Physics2D.IgnoreCollision(col, probe[i], true);
                droppingThrough.Add((probe[i], now + dropThroughTime));
                any = true;
            }
            if (!any) return;
            IsGrounded = false;
            lastGroundedTime = float.NegativeInfinity; // no coyote jump back up
            v.y = -3f;
        }

        private bool IsDroppingThrough(Collider2D c)
        {
            foreach (var d in droppingThrough) if (d.col == c) return true;
            return false;
        }

        private void RestoreDropThrough(float now)
        {
            for (int i = droppingThrough.Count - 1; i >= 0; i--)
            {
                if (droppingThrough[i].until > now && droppingThrough[i].col) continue;
                if (droppingThrough[i].col) Physics2D.IgnoreCollision(col, droppingThrough[i].col, false);
                droppingThrough.RemoveAt(i);
            }
        }

        /// <summary>Starts, keeps or ends the sprint (see <see cref="IsSprinting"/>).</summary>
        private void UpdateSprint(float moveX, bool controlLocked, float now)
        {
            if (!input.DashHeld) sprintArmed = false;
            int dir = Mathf.Abs(moveX) > 0.1f ? (int)Mathf.Sign(moveX) : 0;
            if (hurtLock || Rooted || IsWallSliding || IsClinging) { IsSprinting = false; return; }
            if (controlLocked) return; // a slash's recoil: the sprint picks up again right after
            if (IsSprinting)
            {
                // ground: hold Dash and the direction; air: just the direction (a sprint jump keeps its speed)
                bool keep = dir == sprintDir && (!IsGrounded || input.DashHeld);
                if (!keep) IsSprinting = false;
            }
            else if (sprintArmed && IsGrounded && dir != 0 && input.DashHeld)
            {
                IsSprinting = true; // e.g. you air-dashed and landed still holding Dash
                sprintDir = dir;
            }
            // dust at your feet while sprinting on the ground
            if (IsSprinting && IsGrounded && now >= nextSprintDustAt)
            {
                nextSprintDustAt = now + 0.1f;
                Vector2 feet = new(col.bounds.center.x - sprintDir * 0.3f, col.bounds.min.y + 0.1f);
                FxSprite.Spawn(ProceduralSprites.SoftCircle, feet, Vector2.one * 0.25f, Vector2.one * 0.55f,
                               new Color(0.85f, 0.8f, 0.7f, 0.5f), 0.25f);
            }
        }

        private void UpdateState(Vector2 v)
        {
            if (hurtLock) State = MoveState.Hurt;
            else if (IsWallSliding || (IsClinging && !IsClingingToCeiling)) State = MoveState.WallSlide;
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
            if (!IsGrounded) airDashesUsed++;
            sprintArmed = true; // keep holding Dash to sprint once you're on the ground
            IsSprinting = false;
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
            // Still holding Dash after a dash on the ground: straight into a sprint
            bool sprint = holding && IsGrounded && input.DashHeld;
            if (sprint) { IsSprinting = true; sprintDir = dashDirection; }
            v = new Vector2(holding ? dashDirection * (sprint ? sprintSpeed : maxSpeed) : 0f, 0f);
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

        /// <summary>
        /// Wall Runner's Wraps: in the air next to a wall (not a jump-through plank, not an enemy) you can wall jump;
        /// holding toward it while falling slides you down slowly; touching a new wall refreshes the dash.
        /// </summary>
        /// <summary>Wall Runner's Wraps or Wall Cling Claws: unlimited wall jumps (and their extras).</summary>
        private bool WallItemOwned => stats && (stats.Get(StatType.WallRunner) > 0f || stats.Get(StatType.WallCling) > 0f);
        /// <summary>A wall jump is available: an item, or a base-kit one left this airtime (Dec 2026).</summary>
        private bool CanWallJump => WallItemOwned || wallJumpsUsed < baseWallJumps;
        /// <summary>Base-kit wall jumps left before you land (for UI and effects).</summary>
        public int WallJumpsLeft => WallItemOwned ? int.MaxValue : Mathf.Max(0, baseWallJumps - wallJumpsUsed);

        private void UpdateWall(float moveX)
        {
            IsWallSliding = false;
            WallSide = 0;
            bool owned = WallItemOwned;
            // Dec 2026: walls are detected in the base kit too (one wall jump per airtime); sliding, the dash refresh and
            // clinging still need the items
            if ((!owned && baseWallJumps <= 0) || IsGrounded || IsClimbing || IsDashing) { lastWallTouch = 0; return; }
            if (TouchingWall(1)) WallSide = 1;
            else if (TouchingWall(-1)) WallSide = -1;
            if (WallSide != 0 && WallSide != lastWallTouch && stats && stats.Get(StatType.WallRunner) > 0f) RefreshDash();
            lastWallTouch = WallSide;
            bool pressing = moveX != 0f && (int)Mathf.Sign(moveX) == WallSide;
            IsWallSliding = WallSide != 0 && pressing && rb.linearVelocity.y < 0f && !Rooted && stats && stats.Get(StatType.WallRunner) > 0f;
        }

        /// <summary>
        /// Wall Cling Claws: in the air, holding toward a wall (not a plank) or Up under a ceiling, you hang there until
        /// you let go, press Down, jump (a wall jump off walls) or run out of cling time (reset when you land).
        /// You can creep along a ceiling slowly.
        /// </summary>
        private void UpdateCling(ref Vector2 v, float moveX, float now)
        {
            bool was = IsClinging;
            IsClinging = IsClingingToCeiling = false;
            if (!stats || stats.Get(StatType.WallCling) <= 0f || IsGrounded || IsClimbing || Rooted || clingTimeLeft <= 0f) return;
            if (input.Move.y < -0.5f || v.y > 0.5f) return; // dropping off, or rising (a jump just happened)
            bool wall = WallSide != 0 && moveX != 0f && (int)Mathf.Sign(moveX) == WallSide;
            bool ceiling = !wall && input.Move.y > 0.5f && TouchingCeiling();
            if (!wall && !ceiling) return;
            IsClinging = true;
            IsClingingToCeiling = ceiling;
            clingTimeLeft -= Time.fixedDeltaTime;
            if (ceiling) v.x = moveX * maxSpeed * ceilingCrawlSpeed;
            if (!was) { airJumpsUsed = 0; isJumping = false; } // grabbing on gives your air jump back
        }

        private bool TouchingCeiling()
        {
            Bounds b = col.bounds;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = LayerMask.GetMask("Ground"), useTriggers = false };
            int n = Physics2D.OverlapBox(new Vector2(b.center.x, b.max.y + 0.08f), new Vector2(b.size.x * 0.8f, 0.12f), 0f, filter, ceilingHits);
            for (int i = 0; i < n; i++)
                if (ceilingHits[i] && !ceilingHits[i].usedByEffector) return true;
            return false;
        }

        // ---------------------------------------------------------------- Meteor Dive

        private void StartDive()
        {
            CancelDash();
            IsDiving = true;
            isJumping = false;
            diveStartY = rb.position.y;
            diveStartTime = Time.time;
            nextDashTime = Time.time + dashCooldown;
            if (health) health.SetInvulnerable(true); // a falling attack: you crash through
            rb.linearVelocity = new Vector2(0f, -diveSpeed);
            State = MoveState.Fall;
        }

        /// <summary>Keep plunging (true = this frame is handled). Lands on the ground, a plank or an enemy.</summary>
        private bool UpdateDive(float now)
        {
            Bounds b = col.bounds;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = LayerMask.GetMask("Ground", "Enemy"), useTriggers = false };
            bool hit = IsGrounded || Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y - 0.15f), new Vector2(b.size.x * 0.9f, 0.3f), 0f, filter, probe) > 0;
            if (!hit && now - diveStartTime < 2.5f && !IsClimbing)
            {
                rb.linearVelocity = new Vector2(0f, -diveSpeed);
                State = MoveState.Fall;
                return true;
            }
            EndDive(impact: hit);
            return true; // this frame belongs to the landing (keeps the hop)
        }

        private void EndDive(bool impact)
        {
            if (!IsDiving) return;
            IsDiving = false;
            if (health)
            {
                health.SetInvulnerable(false);
                health.GrantInvulnerability(0.3f); // don't get clipped by what you landed on
            }
            if (!impact) return;
            float height = Mathf.Max(0f, diveStartY - rb.position.y);
            rb.linearVelocity = new Vector2(0f, 6f); // a little hop off the impact
            CameraShake.Add(Mathf.Clamp(0.15f + height * 0.03f, 0.15f, 0.5f));
            DiveImpact?.Invoke(new Vector2(rb.position.x, col.bounds.min.y), height);
        }

        /// <summary>Grappling Tail: fling the player toward a point (input briefly locked); refreshes the air jump and dash.</summary>
        public void Yank(Vector2 velocity, float lockDuration)
        {
            CancelDash();
            EndDive(impact: false);
            LeaveRope(Time.time);
            mantleUntil = 0f;
            rb.linearVelocity = velocity;
            controlLockedUntil = Time.time + lockDuration;
            isJumping = false;
            jumpWasCut = true; // full gravity on the way: the arc is the yank's
            airJumpsUsed = 0;
            airDashesUsed = 0;
        }

        private bool TouchingWall(int dir)
        {
            Bounds b = col.bounds;
            var center = new Vector2(b.center.x + dir * (b.extents.x + 0.06f), b.center.y + 0.1f);
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = LayerMask.GetMask("Ground"), useTriggers = false };
            int n = Physics2D.OverlapBox(center, new Vector2(0.1f, b.size.y * 0.6f), 0f, filter, wallHits);
            for (int i = 0; i < n; i++)
                if (wallHits[i] && !wallHits[i].usedByEffector) return true; // planks don't count as walls
            return false;
        }

        /// <summary>Make the dash available right now (cooldown and air dash reset).</summary>
        public void RefreshDash()
        {
            nextDashTime = 0f;
            airDashesUsed = 0;
        }

        /// <summary>The next dash started before <paramref name="expiresAt"/> lasts <paramref name="multiplier"/>× as long.</summary>
        public void SetNextDashBonus(float multiplier, float expiresAt)
        {
            nextDashMultiplier = Mathf.Max(1f, multiplier);
            nextDashBonusUntil = expiresAt;
        }

        /// <summary>Bounce upward (down-slash pogo, mushroom pad). Refreshes air jumps, not the dash (decided Nov 28).</summary>
        public void Pogo(float upwardVelocity)
        {
            CancelDash();
            isJumping = false; // pogo height is fixed; releasing jump doesn't cut it
            jumpWasCut = false;
            airJumpsUsed = 0;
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
            EndDive(impact: false);
            LeaveRope(Time.time);
            rb.linearVelocity = velocity;
            controlLockedUntil = Time.time + lockDuration;
            hurtLock = true;
            State = MoveState.Hurt;
        }

        /// <summary>Teleport, keeping a downward speed (a floor change: you're still falling, now down the new floor's chute).</summary>
        public void TeleportFalling(Vector2 position, float minFallSpeed)
        {
            float vy = Mathf.Min(rb.linearVelocity.y, -minFallSpeed);
            Teleport(position);
            rb.linearVelocity = new Vector2(0f, vy);
        }

        public void Teleport(Vector2 position)
        {
            CancelDash();
            EndDive(impact: false);
            mantleUntil = 0f;
            LeaveRope(Time.time);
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
