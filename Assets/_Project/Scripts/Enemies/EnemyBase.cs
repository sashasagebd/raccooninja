using System;
using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Shared enemy plumbing: solid body + contact damage (off while immobilized), knockback that
    /// briefly overrides AI, hit flash, training-dummy mode, shiny drop and death.
    /// Subclasses implement <see cref="Think"/> (one physics step of AI) and optionally override the hooks.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public abstract partial class EnemyBase : MonoBehaviour, IStaggerable
    {
        [Header("Senses")]
        [SerializeField] protected LayerMask groundMask;
        /// <summary>What it can stand on: Ground plus stair ramps (ramps aren't walls and don't block sight).</summary>
        protected LayerMask standMask;

        [Header("Reactions")]
        [Tooltip("0 = full knockback from player hits, 1 = immovable. Heavier enemies go higher.")]
        [SerializeField, Range(0f, 1f)] protected float hitKnockbackResist = 0.15f;
        [Tooltip("How long a hit takes over movement (AI can't cancel the knockback).")]
        [SerializeField] protected float knockbackStunTime = 0.2f;
        [Tooltip("Deceleration while knocked back. Lower = slides farther.")]
        [SerializeField] protected float knockbackDrag = 45f;
        [SerializeField] protected float knockbackLift = 3f;

        [Header("Body")]
        [Tooltip("Bodies are solid to the player. Heavier = harder for the player to shove around.")]
        [SerializeField] protected float bodyMass = 3f;
        [Tooltip("Contact-damage triggers are resized to the body plus this margin, so touching the solid body still hurts.")]
        [SerializeField] protected float contactPadding = 0.1f;
        [Tooltip("Damage when the player's body touches this enemy's solid body (any side, including its head).")]
        [SerializeField] protected int bodyContactDamage = 1;
        [SerializeField] protected float bodyContactKnockback = 10f;

        [Header("Rewards")]
        [SerializeField] protected int shinyDrop = 3;

        [Header("Visual")]
        [SerializeField] protected SpriteRenderer body;
        [SerializeField] protected Color staggerTint = new(0.5f, 0.6f, 1f);
        [SerializeField] protected Color hitFlashColor = Color.white;
        [Tooltip("With the 'Raccooninja/Sprite Flash' material: how strongly telegraph/stagger colors cover the sprite.")]
        [SerializeField, Range(0f, 1f)] protected float tintStrength = 0.65f;
        [Tooltip("With the 'Raccooninja/Sprite Flash' material: how strongly the hit flash covers the sprite.")]
        [SerializeField, Range(0f, 1f)] protected float hitFlashStrength = 0.9f;

        public const string FlashShaderName = "Raccooninja/Sprite Flash";
        private bool usesFlashShader;

        [Header("Wall impact")]
        [Tooltip("Knockback speed needed for hitting a wall to count as a slam (for Wall Slam).")]
        [SerializeField] protected float wallSlamMinSpeed = 4f;

        [Header("Navigation (AI v2)")]
        [Tooltip("What this enemy can do to get around: drop off ledges, jump up / across. Empty = stays on its platform.")]
        [SerializeField] protected NavProfile navProfile;
        [Tooltip("Crouch before a jump so it's readable.")]
        [SerializeField] protected float jumpTelegraph = 0.15f;
        [SerializeField] protected float repathInterval = 0.35f;

        [Header("Perception")]
        [Tooltip("Seconds it keeps hunting your last seen position after losing sight of you.")]
        [SerializeField] protected float memoryTime = 4f;
        [Tooltip("Ignore the 'max 2 melee attackers at once' limit (projectile enemies).")]
        [SerializeField] protected bool ignoresAttackLimit;

        public event Action<EnemyBase> Killed;
        /// <summary>Any enemy died (run stats).</summary>
        public static event Action<EnemyBase> AnyKilled;

        /// <summary>Raised when knockback drives an enemy into a wall (impact speed). Used by Wall Slam.</summary>
        public static event Action<EnemyBase, float> SlammedIntoWall;

        /// <summary>When false the enemy stands still like a training dummy (still takes hits/knockback).</summary>
        public bool AIEnabled { get; set; } = true;
        /// <summary>No contact damage while immobilized (staggered, stunned, or AI off).</summary>
        public virtual bool IsImmobilized => !AIEnabled || IsGenericStaggered;
        /// <summary>Staggered: ×damage, no contact damage, Exploit Weakness applies. Subclasses add their own stagger states.</summary>
        public virtual bool IsStaggered => IsGenericStaggered;
        public bool IsDead { get; private set; }
        /// <summary>Touching it hurts right now (false while staggered/immobilized). The player can only stand on (and
        /// jump off) enemies that don't (Nov 29: jumping off a dangerous enemy's head dodged its contact damage).</summary>
        public bool HurtsOnContact => contactDamageOn && !IsDead;

        /// <summary>Damage from this source is just touching the enemy (its body or contact hitbox), not an attack.</summary>
        public bool IsContactSource(GameObject source) =>
            source == gameObject || (source && source.TryGetComponent(out EnemyHitbox hb) && contactHitboxes.Contains(hb));

        // ---- slow (Sap Claws): moves at a fraction of its speed for a while
        private float slowUntil, slowFactor = 1f;
        public bool IsSlowed => Time.time < slowUntil;
        /// <summary>Speed multiplier from slows (1 when not slowed), for enemies that move themselves.</summary>
        protected float SlowFactor => IsSlowed ? slowFactor : 1f;
        /// <summary>Slow this enemy: it moves at <paramref name="factor"/> of its speed for <paramref name="seconds"/>.
        /// A stronger or longer slow replaces a weaker one.</summary>
        public void Slow(float factor, float seconds)
        {
            if (IsDead) return;
            if (!IsSlowed || factor <= slowFactor) slowFactor = Mathf.Clamp01(factor);
            slowUntil = Mathf.Max(slowUntil, Time.time + seconds);
        }

        private float staggeredUntil;
        private bool genericStaggerActive;
        private bool slammedThisKnockback;
        protected bool IsGenericStaggered => Time.time < staggeredUntil;

        protected Rigidbody2D rb;
        protected Health health;
        protected Transform player;
        protected int facing = 1;
        protected Color baseColor = Color.white;
        protected float knockbackUntil;

        private float flashUntil;
        private readonly List<EnemyHitbox> contactHitboxes = new();
        private bool contactDamageOn = true;

        // ---- AI v2 state
        protected Room room;
        /// <summary>The room it belongs to (null outside one). The Toad Shaman only shields enemies in its own room.</summary>
        public Room HomeRoom => room;
        protected NavArea navArea;
        protected Collider2D bodyCollider;
        protected Vector3 bodyBaseScale = Vector3.one;
        public bool IsGrounded { get; private set; }
        /// <summary>The player is within detection range and in line of sight this step.</summary>
        protected bool Sees { get; private set; }
        protected Vector2 lastSeenPos;
        protected float lastSeenTime = float.NegativeInfinity;
        protected bool RemembersPlayer => Time.time - lastSeenTime < memoryTime;
        /// <summary>How far this enemy notices the player. Subclasses return their detect range.</summary>
        protected virtual float DetectRange => 9f;

        /// <summary>Dropping (Dec 2): committed to a drop, walking off the edge (or sinking through a plank).</summary>
        private enum NavMove { Walking, Crouch, Airborne, Dropping }
        private NavMove navMove;
        private List<NavEdge> path;
        private float nextRepath, crouchUntil, launchedAt, navStuckUntil, progressTime, airStillTime;
        private const float MaxAirTime = 2.5f;
        private NavEdge pendingJump, flyingEdge, rampEdge, dropEdge;
        private float dropStartedAt, lastNavAt;
        /// <summary>The jump-through plank it's dropping through (collision with it is off until it's clear).</summary>
        private Collider2D throughPlank;
        private float throughUntil;
        private NavGraph.JumpPlan pendingPlan;
        private Vector2 progressPos;
        private int stuckCount;
        /// <summary>Jumps and drops that failed for this enemy (came down where it started): left out of its routes for a while.</summary>
        private readonly Dictionary<NavEdge, (int fails, float bannedUntil)> jumpFails = new();
        private float reachCheckedAt = -10f;
        private bool reachResult = true;
        private Vector2 reachTarget;

        /// <summary>
        /// Can it get to the surface under <paramref name="target"/> (re-checked at most every 0.4 s)? False when you're
        /// on a ledge it can't jump to: it then waits at the best spot it can reach instead of walking into a wall.
        /// </summary>
        protected bool CanReach(Vector2 target)
        {
            float now = Time.time;
            if (now - reachCheckedAt < 0.4f && (target - reachTarget).sqrMagnitude < 1f) return reachResult;
            reachCheckedAt = now;
            reachTarget = target;
            NavGraph g = navArea ? navArea.Graph : null;
            if (g == null) return reachResult = true;
            Vector2 feet = Feet;
            int cur = CurrentSurface(g);
            int goal = g.SurfaceBelow(target.x, target.y);
            if (cur < 0 || goal < 0 || cur == goal) return reachResult = true;
            if (!navProfile.CanNavigate) return reachResult = false;
            return reachResult = g.FindPath(cur, feet.x, goal, navProfile, UsableEdge) != null;
        }
        protected bool IsNavBusy => navMove != NavMove.Walking;
        protected bool IsCrouching => navMove == NavMove.Crouch;

        /// <summary>Projectile enemies and boss-room enemies ignore the melee attacker limit.</summary>
        public bool IgnoresAttackLimit => ignoresAttackLimit || InBossRoom;
        public bool InBossRoom => room != null && room.Type == RoomType.Boss;

        protected float Dt => Time.fixedDeltaTime;
        protected Vector2 ToPlayer => player ? (Vector2)(player.position - transform.position) : Vector2.zero;
        protected float DistanceToPlayer => player ? ToPlayer.magnitude : float.MaxValue;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            rb.freezeRotation = true;
            rb.mass = bodyMass;
            if (groundMask.value == 0) groundMask = LayerMask.GetMask("Ground");
            int slopeLayer = LayerMask.NameToLayer("Slope");
            standMask = slopeLayer >= 0 ? groundMask | (1 << slopeLayer) : groundMask;
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null) baseColor = body.color;
            usesFlashShader = body && body.sharedMaterial && body.sharedMaterial.shader &&
                              body.sharedMaterial.shader.name == FlashShaderName;
            if (usesFlashShader) baseColor = Color.white;

            bodyCollider = GetComponent<Collider2D>();
            if (body != null) bodyBaseScale = body.transform.localScale;
            RollPersonality();
            health.HitMultiplier = SneakScale;
            var bodyCol = GetComponent<BoxCollider2D>();
            foreach (var hb in GetComponentsInChildren<EnemyHitbox>(true))
            {
                if (IsAttackHitbox(hb)) continue;
                contactHitboxes.Add(hb);
                // The body is solid, so the player can never overlap a trigger smaller than it.
                if (bodyCol && hb.transform != transform && hb.TryGetComponent(out BoxCollider2D box))
                {
                    box.size = bodyCol.size + Vector2.one * (2f * contactPadding);
                    box.offset = bodyCol.offset;
                }
            }
        }

        /// <summary>Rounded corners (same outer size) for the body box.</summary>
        private const float BodyCornerRadius = 0.06f;

        /// <summary>
        /// A sharp-cornered box snags on the seam between two colliders at the same height (a jump-through plank
        /// butting onto a solid block, Nov 29: a Ronin Rat got stuck there). Rounded corners slide over it, like the
        /// player's capsule. Done in Start, after subclasses sized their attack boxes from the body (same outer size).
        /// </summary>
        private void RoundBodyCorners()
        {
            if (!(bodyCollider is BoxCollider2D box) || box.edgeRadius > 0f) return;
            float r = Mathf.Min(BodyCornerRadius, 0.25f * Mathf.Min(box.size.x, box.size.y));
            box.size -= Vector2.one * (2f * r);
            box.edgeRadius = r;
        }

        // ---------------------------------------------------------------- spawning

        /// <summary>Where this enemy likes to be placed when a room fills (read from the prefab by SpawnPlanner).</summary>
        public virtual SpawnSpot PreferredSpawn => SpawnSpot.Anywhere;
        /// <summary>Narrowest surface it can be placed on (patrollers need room to walk).</summary>
        public virtual float MinSpawnWidth => 2.5f;
        /// <summary>How much of a room's threat budget it uses (Caterpillar 1 … Beetle/Termite 3).</summary>
        public virtual int ThreatCost => 2;
        /// <summary>Its job in a group, so encounters mix roles instead of stacking one kind.</summary>
        public virtual EnemyRole Role => EnemyRole.Melee;
        /// <summary>Most of this type in one room's group (big enemies like the Quill Brute: 1).</summary>
        public virtual int MaxPerRoom => 99;
        /// <summary>Melee slots one attack from it uses (AttackTokens): heavy hitters like the Quill Brute use 2.</summary>
        public virtual int AttackWeight => 1;
        /// <summary>Hangs from a ceiling (Wasp Nest): spawns only where there's a ceiling above, and snaps up to it.</summary>
        public virtual bool HangsFromCeiling => false;
        /// <summary>A floor boss (Trophy Fangs gives a bigger fang for it).</summary>
        public virtual bool IsBoss => false;

        // ---------------------------------------------------------------- elites

        public bool IsElite { get; private set; }

        /// <summary>
        /// Elite version: +80% HP, much harder to knock around, more shinies, and a golden aura so it's readable.
        /// Call after the enemy is active.
        /// </summary>
        public void MakeElite()
        {
            if (IsElite || IsDead) return;
            IsElite = true;
            health.SetMax(Mathf.RoundToInt(health.Max * 1.8f), fill: true);
            hitKnockbackResist = Mathf.Min(0.9f, hitKnockbackResist + 0.3f);
            shinyDrop = shinyDrop * 2 + 2;
            var aura = new GameObject("EliteAura");
            aura.transform.SetParent(transform, false);
            aura.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            var sr = aura.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.sortingOrder = 3;
            aura.AddComponent<EliteAura>();
        }

        /// <summary>Play a sound effect, only if this enemy is on (or near) the screen.</summary>
        protected void Sound(string name, float volume = 1f, float pitch = 1f)
        {
            if (IsOnScreen(transform.position)) Sfx.Play(name, volume, 0.08f, pitch);
        }

        /// <summary>True if a world point is inside the main camera's view (plus a margin in viewport units).</summary>
        public static bool IsOnScreen(Vector3 worldPos, float margin = 0.1f)
        {
            Camera cam = Camera.main;
            if (cam == null) return true;
            Vector3 vp = cam.WorldToViewportPoint(worldPos);
            return vp.x > -margin && vp.x < 1f + margin && vp.y > -margin && vp.y < 1f + margin;
        }

        /// <summary>Body contact damage is on while this is true. Default: off while immobilized.</summary>
        protected virtual bool ContactDamageActive => !IsImmobilized;

        // ---------------------------------------------------------------- animation (Aseprite tags)

        private Animator anim;
        private int animState;

        /// <summary>
        /// Play an Aseprite tag on the art (the importer makes one Animator state per tag). No-op if the art has no
        /// such tag, so enemies without that animation keep their idle. speed 0 holds the tag's first frame.
        /// </summary>
        protected void PlayAnim(string tag, float speed = 1f)
        {
            if (anim == null) anim = GetComponentInChildren<Animator>();
            if (anim == null || anim.runtimeAnimatorController == null) return;
            anim.speed = speed;
            int hash = Animator.StringToHash(tag);
            if (hash == animState || !anim.HasState(0, hash)) return;
            animState = hash;
            anim.Play(hash, 0, 0f);
        }

        /// <summary>
        /// A trigger attack box made at runtime (Dec 2026 enemies), off until the subclass turns it on. Offset is local, so it
        /// flips with the root. Return it from <see cref="IsAttackHitbox"/> so it isn't treated as contact damage.
        /// </summary>
        protected EnemyHitbox NewAttackHitbox(string name, Vector2 size, Vector2 offset, bool parryable, int damage, float knockback)
        {
            var go = new GameObject(name);
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.offset = offset;
            var hb = go.AddComponent<EnemyHitbox>();
            hb.Parryable = parryable;
            hb.Damage = damage;
            hb.Knockback = knockback;
            hb.SetActive(false);
            return hb;
        }

        /// <summary>Hitboxes the subclass turns on/off itself (attacks). Everything else is contact damage.</summary>
        protected virtual bool IsAttackHitbox(EnemyHitbox hitbox) => false;

        protected virtual void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            if (!AllActive.Contains(this)) AllActive.Add(this);
        }

        protected virtual void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
            AttackTokens.Release(this);
            AllActive.Remove(this);
        }

        protected virtual void Start()
        {
            var p = FindAnyObjectByType<PlayerController>();
            if (p)
            {
                player = p.transform;
                playerController = p;
                playerCombatRef = p.GetComponent<PlayerCombat>();
                playerBody = p.GetComponent<Collider2D>();
            }
            room = GetComponentInParent<Room>();
            RoundBodyCorners();
            navArea = GetComponentInParent<NavArea>();
            if (navArea == null) navArea = NavArea.Find(transform.position);
        }

        private float conveyorX, conveyorPushed;

        /// <summary>Called each physics step by a Sap Conveyor this enemy stands on: its belt speed.</summary>
        public void ApplyConveyor(float speed)
        {
            if (Mathf.Abs(speed) > Mathf.Abs(conveyorX)) conveyorX = speed;
        }

        protected virtual void FixedUpdate()
        {
            if (IsDead) return;
            SetContactDamage(ContactDamageActive);
            UpdateGrounded();
            UpdatePerception();
            float now = Time.time;
            Vector2 v = rb.linearVelocity;
            v.x -= conveyorPushed; // last step's conveyor carry isn't the AI's own speed

            if (genericStaggerActive && !IsGenericStaggered) EndGenericStagger();

            if (now < knockbackUntil)
            {
                CheckWallSlam(v);
                v = KnockbackDecel(v); // physics owns the velocity; state timers keep running
            }
            else if (IsGenericStaggered)
                v = IdleDecel(v);
            else if (!AIEnabled)
            {
                OnAIDisabled();
                v = IdleDecel(v);
            }
            else
            {
                v = Think(v, now);
                // slowed: walkers on the ground and flyers move slower (mid-jump arcs are left alone so jumps still land)
                if (IsSlowed)
                {
                    bool flyer = rb.gravityScale == 0f;
                    if (flyer || IsGrounded) v.x *= slowFactor;
                    if (flyer) v.y *= slowFactor;
                }
            }

            // Sap Conveyor (Dec 2026): grounded walkers are carried along on top of whatever they're doing
            conveyorPushed = IsGrounded && rb.bodyType == RigidbodyType2D.Dynamic && rb.gravityScale > 0f ? conveyorX : 0f;
            conveyorX = 0f;
            v.x += conveyorPushed;
            v = FollowSlope(v, now);
            rb.linearVelocity = v;
            UpdateTint(now);
            if (NavDebug.ShowPaths) DrawIntent();
        }

        // ---------------------------------------------------------------- stagger

        /// <summary>
        /// Stagger this enemy: it stops acting, takes ×damageMultiplier damage and deals no contact damage.
        /// Enemies with their own stagger state (Ronin Rat, Beetle) override this to use it.
        /// </summary>
        public virtual void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            staggeredUntil = Mathf.Max(staggeredUntil, Time.time + duration);
            genericStaggerActive = true;
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, damageMultiplier);
            OnStaggered();
        }

        /// <summary>Cancel attacks here (called when a generic stagger starts).</summary>
        protected virtual void OnStaggered() { }

        private void EndGenericStagger()
        {
            genericStaggerActive = false;
            if (!IsStaggered) health.IncomingDamageMultiplier = 1f;
        }

        /// <summary>During player-caused knockback, hitting a wall fast enough counts as a slam (once per knockback).</summary>
        private void CheckWallSlam(Vector2 v)
        {
            if (slammedThisKnockback || Mathf.Abs(v.x) < wallSlamMinSpeed) return;
            var col = GetComponent<Collider2D>();
            float reach = (col ? col.bounds.extents.x : 0.5f) + 0.15f;
            if (!Physics2D.Raycast(transform.position, new Vector2(Mathf.Sign(v.x), 0f), reach, groundMask)) return;
            slammedThisKnockback = true;
            SlammedIntoWall?.Invoke(this, Mathf.Abs(v.x));
        }

        /// <summary>One physics step of AI. Return the new velocity.</summary>
        protected abstract Vector2 Think(Vector2 v, float now);

        /// <summary>Called each step while AI is off (training dummy). Turn off attacks here.</summary>
        protected virtual void OnAIDisabled() { }

        protected virtual Vector2 KnockbackDecel(Vector2 v)
        {
            v.x = Mathf.MoveTowards(v.x, 0f, knockbackDrag * Dt);
            return v;
        }

        protected virtual Vector2 IdleDecel(Vector2 v)
        {
            v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
            return v;
        }

        // ---------------------------------------------------------------- movement helpers

        protected virtual void Face(int dir)
        {
            if (dir == 0) return;
            facing = dir > 0 ? 1 : -1;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * facing;
            transform.localScale = scale;
        }

        protected void FacePlayer()
        {
            if (player) Face(ToPlayer.x >= 0f ? 1 : -1);
        }

        protected bool GroundAhead(float ahead = 0.7f, float depth = 1.6f)
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(facing * ahead, 0f);
            return Physics2D.Raycast(origin, Vector2.down, depth, standMask);
        }

        protected bool WallAhead(float distance = 0.8f) =>
            Physics2D.Raycast(transform.position, Vector2.right * facing, distance, groundMask);

        /// <summary>No ground between this enemy and the player.</summary>
        protected bool CanSeePlayer()
        {
            if (!player) return false;
            Vector2 to = ToPlayer;
            return !Physics2D.Raycast(transform.position, to.normalized, to.magnitude, groundMask);
        }


        // ================================================================== AI v2: perception, tokens, navigation

        private static readonly Collider2D[] groundHits = new Collider2D[8];
        /// <summary>The stair ramp it's standing on (null on flat ground).</summary>
        protected OneWaySlope GroundSlope { get; private set; }

        private void UpdateGrounded()
        {
            GroundSlope = null;
            UpdateThroughPlank();
            if (bodyCollider == null) { IsGrounded = true; return; }
            Bounds b = bodyCollider.bounds;
            int n = Physics2D.OverlapBoxNonAlloc(new Vector2(b.center.x, b.min.y - 0.05f), new Vector2(b.size.x * 0.98f, 0.12f), 0f,
                                                 groundHits, standMask);
            IsGrounded = false;
            for (int i = 0; i < n; i++)
            {
                var c = groundHits[i];
                if (c == null || c == bodyCollider || c == throughPlank) continue;
                if (c.TryGetComponent(out OneWaySlope ramp))
                {
                    // on it only with the feet at or above its surface (not while passing up through it)
                    if (b.min.y < ramp.SurfaceY(b.center.x) - 0.15f) continue;
                    if (ramp.SpansX(b.center.x)) GroundSlope = ramp;
                }
                IsGrounded = true;
            }
        }

        /// <summary>
        /// Walking on a stair ramp (Nov 30): move along its slope instead of into it, and don't slide down it while
        /// standing. Physics adds gravity after this, so it's pre-cancelled. Left alone while knocked back, launched by
        /// a jump, or anything else moving it upward faster than the slope.
        /// </summary>
        private Vector2 FollowSlope(Vector2 v, float now)
        {
            if (GroundSlope == null || now < knockbackUntil || navMove == NavMove.Airborne || rb.gravityScale == 0f) return v;
            float k = GroundSlope.Gradient;
            if (v.y > Mathf.Abs(v.x * k) + 0.1f) return v; // jumping off it
            v.y = v.x * k - Physics2D.gravity.y * rb.gravityScale * Dt;
            return v;
        }

        /// <summary>True while the enemy is actively after the player (subclasses report their chase states).</summary>
        protected virtual bool IsHunting => false;

        private float blindUntil;
        /// <summary>Lost in smoke: can't see or track the player for a while (heads for where it last saw them).</summary>
        public bool IsBlind => Time.time < blindUntil;

        /// <summary>Smoke Bomb: lose track of the player for this long.</summary>
        public void Blind(float seconds) => blindUntil = Mathf.Max(blindUntil, Time.time + seconds);

        private void UpdatePerception()
        {
            UpdateAwareness();
            if (IsBlind) { Sees = false; return; } // keeps lastSeenPos: it goes to look where you were
            Sees = player && DistanceToPlayer < DetectRange && (CanSeePlayer() || CanSeePoint(player.position + Vector3.up * 0.6f));
            if (Sees && !IsAlerted && CanNotice) BecomeAlerted(spread: true);
            // Once hunting, it keeps track of you nearby even without line of sight (standing on the platform above it
            // blocks the view, but it still knows where you are). Alerted (AI v3): it knows where you are for the rest
            // of the fight, so it never gets lost, but it still needs line of sight to shoot or strike.
            bool tracking = Sees || IsAlerted || (IsHunting && player && DistanceToPlayer < DetectRange * 1.3f);
            if (tracking)
            {
                lastSeenPos = player.position;
                lastSeenTime = Time.time;
            }
        }

        private bool CanSeePoint(Vector2 point)
        {
            Vector2 to = point - (Vector2)transform.position;
            return !Physics2D.Raycast(transform.position, to.normalized, to.magnitude, groundMask);
        }

        protected bool TryTakeAttackToken() => AttackTokens.TryAcquire(this);
        /// <summary>Melee slot even for enemies that ignore the limit with their projectiles.</summary>
        protected bool TryTakeMeleeToken() => AttackTokens.TryAcquire(this, melee: true);
        protected void ReleaseAttackToken() => AttackTokens.Release(this);

        protected Vector2 Feet => bodyCollider
            ? new Vector2(bodyCollider.bounds.center.x, bodyCollider.bounds.min.y)
            : (Vector2)transform.position;

        /// <summary>Forget the current route (e.g. after a stagger or state change).</summary>
        protected void ResetNav()
        {
            path = null;
            if (navMove == NavMove.Crouch || navMove == NavMove.Dropping) navMove = NavMove.Walking;
            dropEdge = null;
        }

        /// <summary>The surface it stands on. A body hanging over an edge (still touching it) counts as on it.</summary>
        private int CurrentSurface(NavGraph g)
        {
            Vector2 feet = Feet;
            int cur = g.SurfaceAt(feet.x, feet.y);
            if (cur < 0) cur = g.SurfaceAt(feet.x, feet.y, 0.6f); // perched on a corner
            if (cur < 0 && IsGrounded) cur = g.SurfaceAt(feet.x, feet.y, 0.6f, BodyHalf.x + 0.1f); // half over the edge
            return cur;
        }

        /// <summary>Collision with a plank it dropped through comes back once the body is clear of it.</summary>
        private void UpdateThroughPlank()
        {
            if (throughPlank == null) return;
            bool clear = !bodyCollider || bodyCollider.bounds.max.y < throughPlank.bounds.min.y - 0.05f ||
                         !bodyCollider.bounds.Intersects(throughPlank.bounds);
            if (Time.time < throughUntil || !clear) return;
            if (bodyCollider) Physics2D.IgnoreCollision(bodyCollider, throughPlank, false);
            throughPlank = null;
        }

        /// <summary>Start sinking through the plank under its feet. False if there's no plank there.</summary>
        private bool StartDropThrough()
        {
            if (!bodyCollider) return false;
            Bounds b = bodyCollider.bounds;
            int n = Physics2D.OverlapBoxNonAlloc(new Vector2(b.center.x, b.min.y - 0.05f), new Vector2(b.size.x * 0.98f, 0.12f), 0f,
                                                 groundHits, groundMask);
            for (int i = 0; i < n; i++)
            {
                var c = groundHits[i];
                if (c == null || c == bodyCollider || !c.usedByEffector || !c.TryGetComponent(out PlatformEffector2D eff) || !eff.useOneWay)
                    continue;
                if (throughPlank && throughPlank != c) Physics2D.IgnoreCollision(bodyCollider, throughPlank, false);
                throughPlank = c;
                throughUntil = Time.time + 0.35f;
                Physics2D.IgnoreCollision(bodyCollider, c, true);
                return true;
            }
            return false;
        }

        /// <summary>Walk toward an x on the current surface. Optionally refuses to walk off ledges.</summary>
        /// <param name="avoidRopes">Stop beside rope tops instead of on them (off for nav take-off points).</param>
        /// <param name="separate">Keep a little space from other enemies (off for precise moves like jump takeoffs).</param>
        protected Vector2 WalkToward(Vector2 v, float x, float speed, bool stopAtLedge = true, bool avoidRopes = true, bool separate = true)
        {
            if (avoidRopes) x = AvoidRopeTop(x);
            float dx = x - transform.position.x;
            int dir = Mathf.Abs(dx) > 0.2f ? (dx > 0 ? 1 : -1) : 0;
            if (dir != 0) Face(dir);
            v.x = dir == 0 || (stopAtLedge && !GroundAhead()) || WallAhead() ? 0f : dir * speed * persona.speed;
            if (separate) v.x += SeparationPush();
            return v;
        }

        /// <summary>
        /// Move toward a target anywhere in the area: walks on the same surface, otherwise follows a path over the
        /// platform graph (drops, telegraphed jumps) using this enemy's NavProfile. Falls back to walking (and
        /// stopping at ledges) when there's no graph, no route, or it got stuck.
        /// </summary>
        protected Vector2 NavigateTo(Vector2 v, Vector2 target, float speed)
        {
            float now = Time.time;

            // ---- mid-move states
            NavGraph g = navArea ? navArea.Graph : null;
            // a drop it stopped following (knocked back, switched to attacking) is stale: start over, no blame
            if (navMove == NavMove.Dropping && now - lastNavAt > 0.15f) { navMove = NavMove.Walking; dropEdge = null; path = null; }
            lastNavAt = now;
            if (navMove == NavMove.Airborne)
            {
                // Landed, came to rest on something (another body, a corner), or took too long: back to walking.
                airStillTime = Mathf.Abs(v.y) < 0.05f ? airStillTime + Dt : 0f;
                bool landed = IsGrounded && now - launchedAt > 0.1f && v.y <= 0.05f;
                if (landed || airStillTime > 0.15f || now - launchedAt > MaxAirTime)
                {
                    navMove = NavMove.Walking;
                    path = null;
                    airStillTime = 0f;
                    CheckJumpLanding(g);
                }
                else if (flyingEdge != null && flyingEdge.Kind != NavEdgeKind.Jump) return SteerFall(g, v, flyingEdge, speed);
                else return v; // keep the ballistic arc
            }
            if (navMove == NavMove.Dropping)
            {
                NavEdge d = dropEdge;
                if (d == null) navMove = NavMove.Walking;
                else if (!IsGrounded && now - dropStartedAt > 0.02f)
                {
                    // off the ledge (or through the plank): fall, steering onto the landing spot
                    navMove = NavMove.Airborne;
                    launchedAt = now;
                    flyingEdge = d;
                    dropEdge = null;
                    return SteerFall(g, v, d, speed);
                }
                else if (now - dropStartedAt > 1.2f)
                {
                    // never got off (blocked by your body, a wall it didn't expect): go another way for a while
                    BanJump(d, 4f);
                    navMove = NavMove.Walking;
                    dropEdge = null;
                    path = null;
                }
                else
                {
                    if (d.Kind == NavEdgeKind.DropThrough)
                    {
                        v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                        if (throughPlank == null && !StartDropThrough()) { BanJump(d, 4f); navMove = NavMove.Walking; dropEdge = null; path = null; }
                        return v;
                    }
                    int dir = d.LandingX >= d.TakeoffX ? 1 : -1;
                    Face(dir);
                    v.x = dir * Mathf.Max(speed, 2f) * persona.speed; // walk straight off: no ledge check
                    return v;
                }
            }
            if (navMove == NavMove.Crouch)
            {
                v.x = 0f;
                if (now < crouchUntil) return v;
                if (TryLaunch(g, pendingJump, out Vector2 launch))
                {
                    navMove = NavMove.Airborne;
                    launchedAt = now;
                    flyingEdge = pendingJump;
                    return launch;
                }
                // no clean arc from where it ended up standing: leave this jump out for a while and re-plan
                navMove = NavMove.Walking;
                BanJump(pendingJump, 4f);
                path = null;
                return v;
            }

            if (g == null || !navProfile.CanNavigate || now < navStuckUntil || !IsGrounded)
                return WalkToward(v, target.x, speed, separate: false);

            Vector2 feet = Feet;
            int cur = CurrentSurface(g);
            if (cur < 0 && GroundSlope != null && rampEdge != null)
            {
                // partway along a ramp: keep walking it to its other end
                int dir = rampEdge.LandingX >= transform.position.x ? 1 : -1;
                v = WalkToward(v, rampEdge.LandingX + dir * 0.3f, speed, stopAtLedge: false, avoidRopes: false, separate: false);
                TrackProgress(v);
                return v;
            }
            if (cur >= 0) rampEdge = null;
            int goal = g.SurfaceBelow(target.x, target.y);
            if (cur < 0 || goal < 0 || cur == goal)
            {
                path = null;
                return WalkToward(v, target.x, speed, separate: false);
            }

            if (path == null || path.Count == 0 || path[0].From != cur || now >= nextRepath)
            {
                path = g.FindPath(cur, feet.x, goal, navProfile, UsableEdge);
                nextRepath = now + repathInterval * AIDifficulty.ReactionScale;
            }
            if (path == null || path.Count == 0)
            {
                // Unreachable: get as close as possible without leaving this surface (callers with a better idea check
                // CanReach and pick a reachable spot instead).
                return WalkToward(v, target.x, speed, separate: false);
            }

            NavEdge edge = path[0];
            DrawPath(g);
            int dirToLanding = edge.LandingX >= edge.TakeoffX ? 1 : -1;

            if (edge.Kind == NavEdgeKind.Ramp)
            {
                // walk onto the ramp and up/down it (FollowSlope keeps the body on it)
                rampEdge = edge;
                v = WalkToward(v, edge.LandingX, speed, stopAtLedge: false, avoidRopes: false, separate: false);
            }
            else if (edge.Kind == NavEdgeKind.Drop)
            {
                // Walk to the edge, then commit: walk straight off it (no turning back halfway because the body is
                // already past the surface's end, the Dec 2 "confused at ledges" bug) and steer onto the landing.
                float dx = edge.TakeoffX - transform.position.x;
                if (dx * dirToLanding < BodyHalf.x + 0.6f)
                {
                    navMove = NavMove.Dropping;
                    dropEdge = edge;
                    dropStartedAt = now;
                    Face(dirToLanding);
                    v.x = dirToLanding * Mathf.Max(speed, 2f) * persona.speed;
                }
                else v = WalkToward(v, edge.TakeoffX, speed, stopAtLedge: false, avoidRopes: false, separate: false);
            }
            else if (edge.Kind == NavEdgeKind.DropThrough)
            {
                // Walk to the spot over the landing, stop, and sink through the plank.
                float dx = edge.TakeoffX - transform.position.x;
                if (Mathf.Abs(dx) > 0.25f)
                    v = WalkToward(v, edge.TakeoffX, Mathf.Min(speed, 1f + 4f * Mathf.Abs(dx)), avoidRopes: false, separate: false);
                else
                {
                    v.x = 0f;
                    navMove = NavMove.Dropping;
                    dropEdge = edge;
                    dropStartedAt = now;
                    if (!StartDropThrough()) { BanJump(edge, 4f); navMove = NavMove.Walking; dropEdge = null; path = null; }
                }
            }
            else
            {
                // the takeoff and landing that suit this body's size (a wide body starts further back)
                var plan = g.PlanFor(edge, BodyHalf.x, BodyHalf.y, BodyGravity, Dt);
                float dx = plan.takeoffX - transform.position.x;
                bool atTakeoff = Mathf.Abs(dx) < 0.15f;
                if (!atTakeoff)
                {
                    // slow down for the last bit so it stops on the spot
                    v = WalkToward(v, plan.takeoffX, Mathf.Min(speed, 1f + 4f * Mathf.Abs(dx)), avoidRopes: false, separate: false);
                    // Stopped short by a ledge or wall while heading to the takeoff: jump from here (the launch re-plans
                    // from where it stands, and leaves the jump out if there's no clean arc from there).
                    atTakeoff = Mathf.Abs(v.x) < 0.01f && Mathf.Abs(dx) < 1.2f;
                }
                if (atTakeoff)
                {
                    Face(dirToLanding);
                    v.x = 0f;
                    pendingJump = edge;
                    pendingPlan = plan;
                    navMove = NavMove.Crouch;
                    crouchUntil = now + jumpTelegraph * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f);
                }
            }
            TrackProgress(v);
            return v;
        }

        /// <summary>
        /// Falling after a drop: ease sideways onto the landing spot (a walk-off keeps its speed and could sail past a
        /// small ledge). Never pulls back under the ledge it left while still beside it.
        /// </summary>
        private Vector2 SteerFall(NavGraph g, Vector2 v, NavEdge e, float speed)
        {
            float x = transform.position.x, tx = e.LandingX;
            if (e.Kind == NavEdgeKind.Drop && g != null && e.From < g.Surfaces.Count && Feet.y > g.Surfaces[e.From].y - 0.2f)
            {
                int dir = e.LandingX >= e.TakeoffX ? 1 : -1;
                float clearX = e.TakeoffX + dir * (BodyHalf.x + 0.05f);
                tx = dir > 0 ? Mathf.Max(tx, clearX) : Mathf.Min(tx, clearX);
            }
            float max = Mathf.Max(speed, 2f) * persona.speed;
            float want = Mathf.Clamp((tx - x) * 4f, -max, max);
            v.x = Mathf.MoveTowards(v.x, want, 30f * Dt);
            return v;
        }

        /// <summary>Half the body's size (world units) and its gravity, for jump planning.</summary>
        protected Vector2 BodyHalf => bodyCollider ? (Vector2)bodyCollider.bounds.extents : new Vector2(0.5f, 0.5f);
        private float BodyGravity => -Physics2D.gravity.y * (rb ? rb.gravityScale : 1f);

        /// <summary>Edges this enemy may route over: jumps its body has a clean arc for, minus ones that just failed.</summary>
        private bool UsableEdge(NavEdge e)
        {
            if (jumpFails.TryGetValue(e, out var f) && Time.time < f.bannedUntil) return false;
            if (e.Kind != NavEdgeKind.Jump) return true;
            NavGraph g = navArea ? navArea.Graph : null;
            return g == null || g.JumpFeasible(e, BodyHalf.x, BodyHalf.y, BodyGravity, Dt);
        }

        /// <summary>Velocity for a clean arc from where it stands to the jump's landing spot (false: there isn't one).</summary>
        private bool TryLaunch(NavGraph g, NavEdge e, out Vector2 velocity)
        {
            velocity = Vector2.zero;
            if (g == null || e == null || bodyCollider == null) return false;
            Vector2 c = bodyCollider.bounds.center;
            float landX = pendingPlan.ok ? pendingPlan.landX : e.LandingX;
            if (!NavJump.Plan(g, e, c.x, c.y, landX, BodyHalf.x, BodyHalf.y, BodyGravity, Dt, out float vx, out float vy))
                return false;
            velocity = new Vector2(vx, vy);
            return true;
        }

        /// <summary>
        /// After a jump: came down back where it started (or nowhere)? Something knocked it off course (the player's
        /// body, a slow). Once is bad luck; twice in a row and it leaves that jump out for 6 s and goes another way, so
        /// it never repeats a jump into a wall (the Nov 29 Ronin Rat bug).
        /// </summary>
        private void CheckJumpLanding(NavGraph g)
        {
            NavEdge e = flyingEdge;
            flyingEdge = null;
            if (e == null || g == null) return;
            int at = CurrentSurface(g);
            if (at == e.To) { jumpFails.Remove(e); return; }
            if (GroundSlope != null) return; // came down on a ramp (the planner doesn't model them): not a failure
            if (at != e.From && at >= 0) return; // landed somewhere else useful: just re-plan from there
            jumpFails.TryGetValue(e, out var f);
            f.fails++;
            if (f.fails >= 2) { f.fails = 0; f.bannedUntil = Time.time + 6f; }
            jumpFails[e] = f;
        }

        private void BanJump(NavEdge e, float seconds)
        {
            if (e == null) return;
            jumpFails[e] = (0, Time.time + seconds);
        }

        private void TrackProgress(Vector2 v)
        {
            float now = Time.time;
            bool tryingToMove = Mathf.Abs(v.x) > 0.1f;
            if (!tryingToMove || Vector2.Distance(progressPos, transform.position) > 0.3f)
            {
                progressPos = transform.position;
                progressTime = now;
                if (tryingToMove) stuckCount = 0;
                return;
            }
            if (now - progressTime > 1f)
            {
                // Stuck: re-plan; if it keeps happening, just walk for a bit.
                path = null;
                stuckCount++;
                if (stuckCount >= 2) { navStuckUntil = now + 1.2f; stuckCount = 0; }
                progressTime = now;
            }
        }

        private void DrawPath(NavGraph g)
        {
            if (!NavDebug.ShowPaths || path == null) return;
            Vector3 prev = transform.position;
            foreach (var e in path)
            {
                var a = new Vector3(e.TakeoffX, g.Surfaces[e.From].y + 0.3f);
                var b = new Vector3(e.LandingX, g.Surfaces[e.To].y + 0.3f);
                Debug.DrawLine(prev, a, Color.white, Time.fixedDeltaTime);
                Debug.DrawLine(a, b, e.Kind == NavEdgeKind.Drop || e.Kind == NavEdgeKind.DropThrough ? Color.cyan : Color.yellow, Time.fixedDeltaTime);
                prev = b;
            }
        }

        /// <summary>Keep about this far from the player (used while waiting for an attack token).</summary>
        protected Vector2 HoldDistance(Vector2 v, float distance, float speed)
        {
            if (!player) return v;
            float dx = player.position.x - transform.position.x;
            if (Mathf.Abs(dx) < distance - 0.5f) v = WalkToward(v, transform.position.x - Mathf.Sign(dx) * 2f, speed * 0.6f);
            else if (Mathf.Abs(dx) > distance + 1.5f) v = WalkToward(v, player.position.x, speed * 0.6f);
            else
            {
                float x = transform.position.x, clear = AvoidRopeTop(x);
                v = clear != x ? WalkToward(v, clear, speed * 0.6f) : new Vector2(Mathf.MoveTowards(v.x, 0f, 40f * Dt) + SeparationPush(), v.y);
            }
            FacePlayer();
            return v;
        }

        private static readonly Collider2D[] ropeHits = new Collider2D[8];

        /// <summary>
        /// Don't stand where a rope comes up onto this surface (through a plank): that's where you climb out, and an
        /// enemy parked over it (tracking your x while you're below) traps you on the rope (Nov 29). Returns
        /// <paramref name="x"/>, or the nearest spot beside the rope on the side the enemy is already on.
        /// </summary>
        protected float AvoidRopeTop(float x)
        {
            if (!IsGrounded || bodyCollider == null) return x;
            return AvoidRopeTop(x, Feet.y, transform.position.x);
        }

        /// <summary><see cref="AvoidRopeTop(float)"/> for a spot on a surface at height <paramref name="feetY"/> (used when
        /// rating spots to stand on). Returns x if there's no rope top there.</summary>
        protected float AvoidRopeTop(float x, float feetY, float fromX)
        {
            if (bodyCollider == null) return x;
            var feet = new Vector2(x, feetY);
            float half = bodyCollider.bounds.extents.x;
            int n = Physics2D.OverlapBoxNonAlloc(new Vector2(x, feet.y), new Vector2(2f * half + 2.4f, 1.2f), 0f, ropeHits);
            for (int i = 0; i < n; i++)
            {
                var c = ropeHits[i];
                if (c == null || !c.GetComponent<Climbable>()) continue;
                Bounds r = c.bounds;
                // a rope that comes up from below and reaches this surface (not one hanging down to it from above)
                if (r.min.y > feet.y - 0.5f || r.max.y < feet.y - 0.6f) continue;
                float keep = r.extents.x + half + 0.7f;
                if (Mathf.Abs(x - r.center.x) >= keep) continue;
                float here = fromX - r.center.x;
                float side = Mathf.Abs(here) > 0.05f ? Mathf.Sign(here) : (x != r.center.x ? Mathf.Sign(x - r.center.x) : facing);
                return r.center.x + side * keep;
            }
            return x;
        }

        // ---------------------------------------------------------------- contact damage

        private void SetContactDamage(bool on)
        {
            if (on == contactDamageOn) return;
            contactDamageOn = on;
            foreach (var hb in contactHitboxes) if (hb) hb.SetActive(on);
        }

        // Solid bodies: touching the enemy anywhere (side or head) hurts unless it's immobilized.
        // Backs up the contact trigger, which a solid body can make hard to overlap.
        private void OnCollisionEnter2D(Collision2D collision) => TryBodyContact(collision);
        private void OnCollisionStay2D(Collision2D collision) => TryBodyContact(collision);

        private void TryBodyContact(Collision2D collision)
        {
            if (IsDead || !contactDamageOn || bodyContactDamage <= 0) return;
            var target = collision.collider.GetComponentInParent<Health>();
            if (target == null || !target.CanBeHurtBy(Team.Enemy)) return;
            target.TakeDamage(new DamageInfo
            {
                Amount = bodyContactDamage,
                SourcePosition = transform.position,
                Knockback = bodyContactKnockback,
                Parryable = false,
                SourceTeam = Team.Enemy,
                Source = gameObject,
            });
        }

        // ---------------------------------------------------------------- damage & death

        private void OnDamaged(DamageInfo info)
        {
            flashUntil = Time.time + 0.08f;
            if (info.SourceTeam == Team.Player)
            {
                if (!IsAlerted) BecomeAlerted(spread: true);
                MakeNoise(transform.position, AlertRadius); // the fight is loud: nearby enemies come to look
            }
            OnHurt(info);
            if (info.Knockback <= 0f) return; // e.g. smoke ticks: damage without push/stun
            float kb = info.Knockback * (1f - hitKnockbackResist);
            if (kb <= 0.01f) return;         // immovable enemies
            ApplyKnockback(info, kb);
        }

        /// <summary>Reaction to any damage (e.g. start chasing). Called before knockback.</summary>
        protected virtual void OnHurt(DamageInfo info) { }

        /// <summary>Default: horizontal push away from the source plus a small hop. Attacks keep their timers (poise).</summary>
        protected virtual void ApplyKnockback(DamageInfo info, float kb)
        {
            float away = Mathf.Sign(transform.position.x - info.SourcePosition.x);
            if (away == 0f) away = -facing;
            rb.linearVelocity = new Vector2(away * kb, Mathf.Max(rb.linearVelocity.y, knockbackLift));
            StartKnockback();
        }

        /// <summary>Call when applying knockback so wall-slam detection resets.</summary>
        /// <summary>
        /// Thrown by the level (a mushroom pad): physics owns the velocity for a moment. Not a hit, so no Wall Slam.
        /// Flyers ignore it.
        /// </summary>
        public void Launch(Vector2 velocity, float hold = 0.3f)
        {
            if (!rb || rb.gravityScale == 0f) return;
            rb.linearVelocity = velocity;
            knockbackUntil = Mathf.Max(knockbackUntil, Time.time + hold);
            slammedThisKnockback = true;
        }

        /// <summary>
        /// Knocked flying by the player (Stampede Horns): physics owns the velocity for the knockback time, and hitting a
        /// wall counts as a slam (Wall Slam). Immovable enemies (knockback resist ≈ 1) barely move.
        /// </summary>
        public void Knock(Vector2 velocity, float hold = 0.4f)
        {
            if (IsDead || !rb) return;
            float scale = 1f - hitKnockbackResist;
            if (scale <= 0.01f) return;
            rb.linearVelocity = velocity * scale;
            StartKnockback();
            knockbackUntil = Mathf.Max(knockbackUntil, Time.time + hold);
        }

        protected void StartKnockback()
        {
            knockbackUntil = Time.time + knockbackStunTime;
            slammedThisKnockback = false;
        }

        private void OnDied(DamageInfo info)
        {
            IsDead = true;
            Sound("enemy_death", 0.6f); // the player's "kill" sound layers on top when it was a slash
            foreach (var hb in GetComponentsInChildren<EnemyHitbox>()) hb.SetActive(false);
            OnDeath(info);
            AttackTokens.Release(this);
            MakeNoise(transform.position, AlertRadius);
            if (RunManager.Instance) RunManager.Instance.AddShinies(shinyDrop);
            Killed?.Invoke(this);
            AnyKilled?.Invoke(this);
            // TODO: death animation / particles before destroying.
            Destroy(gameObject, 0.05f);
        }

        protected virtual void OnDeath(DamageInfo info) { }

        // ---------------------------------------------------------------- visuals

        /// <summary>Body color this frame (telegraphs, stun color). The hit flash is applied on top.</summary>
        protected virtual Color TintColor(float now) => baseColor;

        /// <summary>Blink between the base color and a telegraph color (readable windups).</summary>
        protected Color Blink(float now, Color tell) => Mathf.Repeat(now * 16f, 1f) > 0.35f ? tell : baseColor;

        private void UpdateTint(float now)
        {
            if (body == null) return;
            // Crouch before a navigation jump (readable "about to jump").
            if (navProfile.CanNavigate)
                body.transform.localScale = IsCrouching
                    ? new Vector3(bodyBaseScale.x * 1.12f, bodyBaseScale.y * 0.8f, bodyBaseScale.z)
                    : bodyBaseScale;
            Color c;
            float strength;
            if (now < flashUntil) { c = hitFlashColor; strength = hitFlashStrength; }
            else if (IsGenericStaggered) { c = staggerTint; strength = tintStrength; }
            else { c = TintColor(now); strength = c == baseColor ? 0f : tintStrength; }
            if (IsSlowed && strength == 0f) { c = new Color(0.95f, 0.7f, 0.3f); strength = tintStrength * 0.45f; } // sap amber

            // Flash shader: rgb = color to blend toward, alpha = 1 - amount (see SpriteFlash.shader).
            // Plain sprites (placeholder boxes): just tint.
            body.color = usesFlashShader ? new Color(c.r, c.g, c.b, 1f - strength) : c;
        }
    }
}
