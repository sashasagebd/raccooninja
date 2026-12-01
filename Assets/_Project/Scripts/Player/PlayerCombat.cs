using System;
using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    public enum AttackDirection { Side, Up, Down }

    /// <summary>
    /// Slash (side/up/down + pogo), parry (window → stagger attacker), Ki resource and Focus heal.
    /// Exposes C# events so animation/VFX/SFX can hook in without touching this script.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health), typeof(PlayerInputReader))]
    public class PlayerCombat : MonoBehaviour
    {
        [Serializable]
        public struct HitboxShape
        {
            public Vector2 offset; // offset.x is mirrored by facing
            public Vector2 size;
        }

        [Header("Attack")]
        [Tooltip("Base slash damage. Kept at 10 so percentage bonuses round to whole numbers.")]
        [SerializeField] private int baseDamage = 10;
        [SerializeField] private float attackCooldown = 0.38f;
        [SerializeField] private float attackBuffer = 0.15f;
        [Tooltip("How long the slash hitbox stays live.")]
        [SerializeField] private float attackActiveTime = 0.08f;
        [SerializeField] private HitboxShape sideHitbox = new() { offset = new Vector2(1.2f, 0.1f), size = new Vector2(2.2f, 1.3f) };
        [SerializeField] private HitboxShape upHitbox = new() { offset = new Vector2(0f, 1.4f), size = new Vector2(1.6f, 2.2f) };
        [SerializeField] private HitboxShape downHitbox = new() { offset = new Vector2(0f, -1.4f), size = new Vector2(1.6f, 2.2f) };
        [SerializeField] private LayerMask hitMask;
        [Tooltip("Knockback speed applied to enemies you hit (before their resistance).")]
        [SerializeField] private float enemyKnockback = 16f;
        [SerializeField] private float sideRecoil = 5.5f;
        [SerializeField] private float pogoVelocity = 12.5f;
        [Header("Bamboo Spear (item: side attacks become a charge-up thrust)")]
        [SerializeField] private HitboxShape spearHitbox = new() { offset = new Vector2(2f, 0.1f), size = new Vector2(3.8f, 0.7f) };
        [Tooltip("Hold attack this long for a full charge.")]
        [SerializeField] private float spearChargeTime = 0.6f;
        [Tooltip("Damage multiplier at full charge (a tap does ×1).")]
        [SerializeField] private float spearFullChargeDamage = 2.5f;
        [Tooltip("Full charge lunges you forward at this speed.")]
        [SerializeField] private float spearLungeSpeed = 16f;
        [Header("Tail Whip (item: the air down-slash spins and hits all around)")]
        [SerializeField] private HitboxShape tailWhipHitbox = new() { offset = new Vector2(0f, -0.2f), size = new Vector2(3.4f, 2.8f) };
        [SerializeField] private float hitStopOnHit = 0.04f;
        [SerializeField] private float hitStopOnKill = 0.09f;

        [Header("Upgrade caps")]
        [Tooltip("Attack speed upgrades can't push the cooldown below this (keeps slashes readable).")]
        [SerializeField] private float minAttackCooldown = 0.2f;
        [Tooltip("Parry window upgrades can't push the window above this.")]
        [SerializeField] private float maxParryWindow = 0.36f;

        [Header("Parry")]
        [SerializeField] private float parryWindow = 0.20f;
        [Tooltip("Lockout after a parry that caught nothing. Punishes spamming.")]
        [SerializeField] private float parryWhiffRecovery = 0.3f;
        [SerializeField] private float parryBuffer = 0.08f;
        [SerializeField] private float parryHitStop = 0.12f;
        [SerializeField] private float parryInvulnerability = 0.3f;

        [Header("Ki & Focus")]
        [SerializeField] private float maxKi = 99f;
        [SerializeField] private float kiPerHit = 11f;
        [SerializeField] private float kiPerParry = 20f;
        [Tooltip("Ki per mask healed (Nov 29: doubled from 33, so a full Ki bar is one heal with some to spare).")]
        [SerializeField] private float focusCost = 66f;
        [SerializeField] private float focusDuration = 0.9f;
        [SerializeField] private int focusHeal = 1;

        [Header("Getting Hit")]
        [SerializeField] private float hurtKnockback = 10f;
        [SerializeField] private float hurtControlLock = 0.2f;
        [SerializeField] private float hurtHitStop = 0.1f;

        // Hooks for animation / VFX / SFX
        public event Action<AttackDirection> AttackStarted;
        public event Action<Health> HitLanded;
        /// <summary>A down-slash bounced you. Position = player position at the bounce.</summary>
        public event Action<Vector2> Pogoed;

        /// <summary>
        /// Extra multiplier on slash damage per target (upgrade effects like Exploit Weakness).
        /// Set by PlayerEffects. Different sources multiply together.
        /// </summary>
        public Func<Health, AttackDirection, float> OutgoingDamageModifier;

        /// <summary>Base slash damage after stat upgrades (before per-target modifiers). Effects scale off this.</summary>
        public float SlashDamage => baseDamage * (stats ? stats.Multiplier(StatType.Damage) : 1f) * (IsCursed ? 2f : 1f);
        /// <summary>Cursed Mask: slash damage ×2 (on top of everything else), max masks capped.</summary>
        public bool IsCursed => stats && stats.Get(StatType.CursedMask) > 0f;
        /// <summary>Tail Whip owned: the air down-slash is a spin that hits all around (pogos only off what a down-slash would).</summary>
        public bool HasTailWhip => stats && stats.Get(StatType.TailWhip) > 0f;
        /// <summary>The current swing is a tail whip.</summary>
        public bool IsTailWhip => CurrentAttack == AttackDirection.Down && HasTailWhip;
        public event Action ParryStarted;
        public event Action<DamageInfo> ParrySucceeded;
        public event Action FocusStarted;
        public event Action FocusCompleted;
        public event Action FocusCancelled;

        public float Ki { get; private set; }
        public float MaxKi => maxKi;
        /// <summary>Ki one Focus heal costs (the run log uses it).</summary>
        public float FocusCost => focusCost;
        public bool IsAttacking => Time.time < attackActiveUntil;
        public bool IsParrying => Time.time < parryActiveUntil;
        public bool IsFocusing { get; private set; }
        public float FocusProgress => IsFocusing ? focusTimer / focusDuration : 0f;
        public AttackDirection CurrentAttack { get; private set; }

        // ---- Read-only timing/shape info for visuals (always matches the real hit logic) ----
        /// <summary>World-space center of the current/last slash hitbox.</summary>
        public Vector2 CurrentHitboxCenter => HitboxCenter(CurrentShape(), attackFacing);
        public Vector2 CurrentHitboxSize => CurrentShape().size;
        public int AttackFacing => attackFacing;
        /// <summary>1 at swing start → 0 when the hitbox turns off.</summary>
        public float AttackActiveRemaining01 => Remaining01(attackActiveUntil, attackActiveTime);
        /// <summary>True after the hitbox is off but before you can swing again.</summary>
        public bool IsAttackRecovering => !IsAttacking && Time.time < nextAttackTime && attackStartTime > 0f;
        /// <summary>1 when the hitbox turns off → 0 when the next swing is allowed.</summary>
        public float AttackRecoveryRemaining01 => Remaining01(nextAttackTime, nextAttackTime - attackActiveUntil);
        /// <summary>1 at parry press → 0 when the window closes.</summary>
        public float ParryWindowRemaining01 => Remaining01(parryActiveUntil, currentParryWindow);
        /// <summary>True during the lockout after a parry that caught nothing.</summary>
        public bool IsParryRecovering => !IsParrying && Time.time < parryLockedUntil;
        public float ParryRecoveryRemaining01 => Remaining01(parryLockedUntil, parryWhiffRecovery);

        private static float Remaining01(float endTime, float duration) =>
            duration <= 0f ? 0f : Mathf.Clamp01((endTime - Time.time) / duration);

        private PlayerController controller;
        private PlayerInputReader input;
        private Health health;
        private PlayerStats stats;

        private float nextAttackTime;
        private float attackStartTime;
        private float currentParryWindow;
        private float attackActiveUntil;
        private int attackFacing;
        private bool pogoUsedThisSwing;
        private int enemyPogosUsed;   // pogos off enemies since you last touched the ground
        private bool finisherSwing;   // Heel Drop: this down-slash started with no enemy pogos left
        private float chargeStart = -1f;   // ≥ 0 while charging a spear thrust
        private float attackDamageMult = 1f, attackKnockbackMult = 1f;
        private bool spearSwing;
        private float nextChargeFx;
        private bool recoilUsedThisSwing;
        private readonly HashSet<Health> hitThisSwing = new();
        private readonly HashSet<ISlashable> slashedThisSwing = new(); // level objects (Flip-Leaf) hit this swing
        private readonly List<Collider2D> overlapResults = new();
        private ContactFilter2D hitFilter;
        private ContactFilter2D solidFilter;   // walls/floors (Ground) and solid ramps (Slope); planks are skipped by hand
        private readonly RaycastHit2D[] losHits = new RaycastHit2D[8];
        private Collider2D bodyCol;

        private float parryActiveUntil;
        private float parryLockedUntil;
        private bool parryPending; // true while a window is open and hasn't caught anything yet
        // Dec 2: the parry covers the whole body again (it was one-sided from Nov 29, with Whirlwind Guard for all sides).

        /// <summary>Mirror Shell: blocked projectiles are sent back instead of just popping.</summary>
        public bool ReflectsProjectiles => stats && stats.Get(StatType.ParryProjectiles) > 0f;

        private float focusTimer;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<Health>();
            stats = GetComponent<PlayerStats>();

            if (hitMask.value == 0) hitMask = LayerMask.GetMask("Enemy", "EnemyAttack");
            hitFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = hitMask };
            solidFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = LayerMask.GetMask("Ground", "Slope") };
            bodyCol = GetComponent<Collider2D>();
        }

        private void OnEnable()
        {
            health.DamageInterceptor = TryParry;
            health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            if (health.DamageInterceptor == TryParry) health.DamageInterceptor = null;
            health.Damaged -= OnDamaged;
        }

        private void Update()
        {
            if (health.IsDead || Time.timeScale == 0f) return;

            UpdateCounterStance();
            UpdateParryWindow();
            UpdateFocus();
            if (controller.IsGrounded) enemyPogosUsed = 0;

            if (chargeStart >= 0f) UpdateSpearCharge();
            else if (!IsFocusing && !IsParrying && Time.time >= parryLockedUntil && !controller.IsClimbing
                && Time.time >= nextAttackTime && input.ConsumeAttack(attackBuffer))
            {
                // Bamboo Spear: side attacks charge while you hold the button, and thrust when you let go
                if (HasSpear && AttackDirectionFromInput() == AttackDirection.Side) { chargeStart = Time.time; nextChargeFx = 0f; }
                else StartAttack();
            }

            if (!IsFocusing && !IsAttacking && Time.time >= parryLockedUntil && input.ConsumeParry(parryBuffer))
            {
                StartParry();
            }

            if (IsAttacking) DoHitCheck();
            else controller.FacingLocked = false;
        }

        // ---------------- Attack ----------------

        /// <summary>Pogos off enemies allowed per airtime: 1, plus Springy Tail.</summary>
        public int MaxEnemyPogos => 1 + (stats ? Mathf.RoundToInt(stats.Get(StatType.EnemyPogos)) : 0);
        /// <summary>Enemy pogos left before you land (for UI and effects).</summary>
        public int EnemyPogosLeft => Mathf.Max(0, MaxEnemyPogos - enemyPogosUsed);

        /// <summary>Bamboo Spear owned: side attacks are a charge-up thrust.</summary>
        public bool HasSpear => stats && stats.Get(StatType.SpearMode) > 0f;
        /// <summary>0..1 while charging a spear thrust, otherwise -1 (for UI/animation).</summary>
        public float SpearCharge => chargeStart < 0f ? -1f : Mathf.Clamp01((Time.time - chargeStart) / spearChargeTime);

        private AttackDirection AttackDirectionFromInput()
        {
            float y = input.Move.y;
            return y > 0f ? AttackDirection.Up : (y < 0f && !controller.IsGrounded) ? AttackDirection.Down : AttackDirection.Side;
        }

        /// <summary>Charging: glints while it builds, flashes at full; letting go (or getting interrupted) thrusts.</summary>
        private void UpdateSpearCharge()
        {
            float t = SpearCharge;
            if (Time.time >= nextChargeFx)
            {
                nextChargeFx = Time.time + (t >= 1f ? 0.25f : 0.12f);
                Vector2 tip = (Vector2)transform.position + new Vector2(controller.Facing * 1.2f, 0.1f);
                FxSprite.Ring(tip, 0.3f + 0.5f * t, t >= 1f ? new Color(1f, 0.95f, 0.6f, 0.9f) : new Color(1f, 1f, 1f, 0.5f), 0.1f);
            }
            if (t >= 1f && Time.time - chargeStart - spearChargeTime < Time.deltaTime) Sfx.Play("telegraph", 0.6f, 0f, 1.6f);
            bool interrupted = controller.IsClimbing || IsParrying || IsFocusing;
            if (input.AttackHeld && !interrupted) return;
            chargeStart = -1f;
            if (interrupted) return;
            // tap = a quick jab (×1); full charge = ×2.5 damage, more knockback and a forward lunge
            attackDamageMult = Mathf.Lerp(1f, spearFullChargeDamage, t);
            attackKnockbackMult = Mathf.Lerp(1f, 1.8f, t);
            StartAttack(forceSide: true);
            if (t >= 1f)
            {
                controller.Recoil(controller.Facing * spearLungeSpeed, 0.14f);
                CameraShake.Add(0.12f);
            }
        }

        /// <summary>Extra attack speed from items that change during a fight (Taiko Drum): 0.2 = 20% faster.</summary>
        public float BonusAttackSpeed { get; set; }

        private void StartAttack(bool forceSide = false)
        {
            CurrentAttack = forceSide ? AttackDirection.Side : AttackDirectionFromInput();
            spearSwing = HasSpear && CurrentAttack == AttackDirection.Side;
            if (!forceSide) { attackDamageMult = 1f; attackKnockbackMult = 1f; }

            float speed = (stats ? stats.Multiplier(StatType.AttackSpeed) : 1f) * (1f + BonusAttackSpeed);
            nextAttackTime = Time.time + Mathf.Max(minAttackCooldown, attackCooldown / Mathf.Max(0.1f, speed));
            attackStartTime = Time.time;
            attackActiveUntil = Time.time + attackActiveTime;
            attackFacing = controller.Facing;
            controller.FacingLocked = true;
            hitThisSwing.Clear();
            slashedThisSwing.Clear();
            pogoUsedThisSwing = false;
            recoilUsedThisSwing = false;
            // Heel Drop: decided at the start of the swing, so a bounce earlier in the same swing doesn't make later hits count
            finisherSwing = CurrentAttack == AttackDirection.Down && !controller.IsGrounded && EnemyPogosLeft == 0 &&
                            stats && stats.Get(StatType.FinalPogoDamage) > 0f;
            AttackStarted?.Invoke(CurrentAttack);
            if (IsTailWhip)
            {
                // spin: a ring sweeping out around you
                Vector2 c = HitboxCenter(CurrentShape(), attackFacing);
                FxSprite.Ring(c, CurrentShape().size.x * 0.55f, new Color(0.85f, 0.8f, 0.95f, 0.85f), 0.14f);
                FxSprite.Ring(c, CurrentShape().size.x * 0.35f, new Color(1f, 1f, 1f, 0.6f), 0.1f);
            }
            DoHitCheck(); // hit on the first frame
        }

        private HitboxShape CurrentShape()
        {
            HitboxShape s = CurrentAttack switch
            {
                AttackDirection.Up => upHitbox,
                AttackDirection.Down => HasTailWhip ? tailWhipHitbox : downHitbox,
                _ => spearSwing ? spearHitbox : sideHitbox,
            };
            // Long Claws: longer reach in every direction (the hitbox grows away from you)
            float range = stats ? stats.Multiplier(StatType.AttackRange) : 1f;
            if (range != 1f) { s.size *= range; s.offset *= range; }
            return s;
        }

        private Vector2 HitboxCenter(HitboxShape shape, int facing) =>
            (Vector2)transform.position + new Vector2(shape.offset.x * facing, shape.offset.y);

        private void DoHitCheck()
        {
            HitboxShape shape = CurrentShape();
            Vector2 center = HitboxCenter(shape, attackFacing);
            int count = Physics2D.OverlapBox(center, shape.size, 0f, hitFilter, overlapResults);

            bool landed = false;
            bool pogoFree = false;   // orbs, spikes, bombs, enemy projectiles: always bounce
            bool pogoEnemy = false;  // enemies: limited per airtime (EnemyPogos)
            bool killed = false;
            bool heelDropLanded = false;

            for (int i = 0; i < count; i++)
            {
                Collider2D c = overlapResults[i];
                if (BehindSolid(c, center)) continue; // no hitting (or pogoing) through walls and floors
                var target = c.GetComponentInParent<Health>();

                if (CurrentAttack == AttackDirection.Down)
                {
                    var pogoable = c.GetComponentInParent<Pogoable>();
                    if (pogoable != null) pogoFree = true;
                    else if (target != null)
                    {
                        if (target.GetComponentInParent<EnemyBase>() != null) pogoEnemy = true;
                        else pogoFree = true;
                    }
                    if (pogoable != null && !pogoUsedThisSwing) pogoable.NotifyPogoed();
                }

                // level objects that react to slashes (Flip-Leaf platforms)
                var slashable = c.GetComponentInParent<ISlashable>();
                if (slashable != null && slashedThisSwing.Add(slashable)) slashable.OnSlashed(CurrentAttack, transform.position);

                if (target == null || target == health || !target.CanBeHurtBy(Team.Player) || !hitThisSwing.Add(target))
                    continue;

                float raw = SlashDamage * attackDamageMult * (OutgoingDamageModifier?.Invoke(target, CurrentAttack) ?? 1f);
                bool heelDrop = finisherSwing && target.GetComponentInParent<EnemyBase>() != null;
                if (heelDrop) raw *= stats.Multiplier(StatType.FinalPogoDamage);
                // Round half up (12.5 → 13). Mathf.RoundToInt would round half to even (12.5 → 12).
                int damage = Mathf.Max(1, Mathf.FloorToInt(raw + 0.5f));
                bool applied = target.TakeDamage(new DamageInfo
                {
                    Amount = damage,
                    SourcePosition = transform.position,
                    Knockback = enemyKnockback * attackKnockbackMult * (stats ? stats.Multiplier(StatType.Knockback) : 1f),
                    Parryable = false,
                    SourceTeam = Team.Player,
                    Source = gameObject,
                    IsSlash = true,
                });
                if (!applied) continue;

                landed = true;
                heelDropLanded |= heelDrop;
                killed |= target.IsDead;
                AddKi(kiPerHit);
                HitLanded?.Invoke(target);
            }

            if (landed)
            {
                HitStop.Do(killed || heelDropLanded ? hitStopOnKill : hitStopOnHit);
                CameraShake.Add(killed ? 0.35f : heelDropLanded ? 0.3f : 0.15f);
                if (heelDropLanded)
                    FxSprite.Ring(center, 1.6f, new Color(1f, 0.75f, 0.35f, 0.9f), 0.18f); // the finisher reads as a bigger hit
                if (CurrentAttack == AttackDirection.Side && !spearSwing && !recoilUsedThisSwing) // a spear thrust doesn't push you back
                {
                    recoilUsedThisSwing = true;
                    controller.Recoil(-attackFacing * sideRecoil);
                }
            }

            // Pogo off enemies only MaxEnemyPogos times before you touch the ground again (decided Nov 28: pogo was
            // too strong against enemies). Orbs, spikes and everything else always bounce.
            bool enemyPogoAllowed = pogoEnemy && enemyPogosUsed < MaxEnemyPogos;
            if ((pogoFree || enemyPogoAllowed) && !pogoUsedThisSwing)
            {
                pogoUsedThisSwing = true;
                if (!pogoFree) enemyPogosUsed++;
                // Bounce height grows with velocity², so scale the velocity by √(height bonus).
                controller.Pogo(pogoVelocity * Mathf.Sqrt(stats ? stats.Multiplier(StatType.PogoHeight) : 1f));
                Pogoed?.Invoke(transform.position);
            }
        }

        /// <summary>
        /// True if a wall, floor or solid ramp is between you and every part of <paramref name="target"/> we test:
        /// its point nearest you, its point nearest the slash's center, and its middle (any one clear = a hit, so things
        /// on ledge corners or half in a wall still get hit). Planks and stair ramps you can drop through don't block.
        /// </summary>
        private bool BehindSolid(Collider2D target, Vector2 slashCenter)
        {
            Vector2 from = bodyCol ? (Vector2)bodyCol.bounds.center : (Vector2)transform.position;
            return !ClearLine(from, target.ClosestPoint(from), target) &&
                   !ClearLine(from, target.ClosestPoint(slashCenter), target) &&
                   !ClearLine(from, target.bounds.center, target);
        }

        private bool ClearLine(Vector2 from, Vector2 to, Collider2D target)
        {
            Vector2 d = to - from;
            float dist = d.magnitude;
            if (dist < 0.1f) return true;
            // stop just short: a target flush with a wall (a cracked wall's hit box is its wall's size) still counts
            int n = Physics2D.Raycast(from, d / dist, solidFilter, losHits, dist - 0.08f);
            for (int i = 0; i < n; i++)
            {
                Collider2D h = losHits[i].collider;
                if (h == null || h == target || h.usedByEffector) continue;       // the target itself; planks
                if (h.attachedRigidbody != null && h.attachedRigidbody == target.attachedRigidbody) continue;
                return false;
            }
            return true;
        }

        // ---------------- Parry ----------------

        private void StartParry()
        {
            float window = Mathf.Min(maxParryWindow, parryWindow + (stats ? stats.Get(StatType.ParryWindow) : 0f));
            currentParryWindow = window;
            parryActiveUntil = Time.time + window;
            parryLockedUntil = parryActiveUntil + parryWhiffRecovery;
            parryPending = true;
            controller.Rooted = true;
            ParryStarted?.Invoke();
        }

        [Header("Counter Stance (item)")]
        [Tooltip("Ki per second spent holding the parry open.")]
        [SerializeField] private float stanceKiPerSecond = 30f;

        /// <summary>Counter Stance: holding Parry is an open parry (draining Ki).</summary>
        public bool InCounterStance { get; private set; }

        /// <summary>
        /// Counter Stance: hold Parry and the window stays open while you have Ki; after a successful parry (which
        /// recovers instantly) it opens again as long as you still hold it. Let go: the normal whiff recovery.
        /// </summary>
        private void UpdateCounterStance()
        {
            InCounterStance = false;
            if (!stats || stats.Get(StatType.CounterStance) <= 0f || !input.ParryHeld || Ki <= 0f) return;
            if (!IsParrying)
            {
                // re-open right after a success (no lockout then), not after a whiff
                if (IsFocusing || IsAttacking || Time.time < parryLockedUntil) return;
                StartParry();
            }
            InCounterStance = true;
            Ki = Mathf.Max(0f, Ki - stanceKiPerSecond * Time.deltaTime);
            parryActiveUntil = Mathf.Max(parryActiveUntil, Time.time + 0.05f);
            parryLockedUntil = parryActiveUntil + parryWhiffRecovery;
        }

        private void UpdateParryWindow()
        {
            if (parryPending && !IsParrying)
            {
                // Window closed without catching anything: whiff recovery is already baked into parryLockedUntil.
                parryPending = false;
                controller.Rooted = IsFocusing;
            }
        }

        /// <summary>Health.DamageInterceptor. Returns true if the hit was parried.</summary>
        private bool TryParry(DamageInfo info)
        {
            if (!IsParrying || !info.Parryable) return false;
            ParrySuccess(info);
            return true;
        }

        /// <summary>
        /// Base kit (Dec 2): an enemy projectile touching you during an open parry is blocked (any side), with the usual
        /// parry reward. Called by <see cref="EnemyProjectile"/>, which pops it, or sends it back when
        /// <paramref name="reflect"/> (Mirror Shell, or a shot that's always parried back like the Nest Mother's yellow orbs).
        /// </summary>
        /// <param name="alwaysReflects">The shot flies back when parried, Mirror Shell or not.</param>
        public bool TryParryProjectile(Vector2 from, GameObject projectile, bool alwaysReflects, out bool reflect)
        {
            reflect = false;
            if (!IsParrying) return false;
            reflect = alwaysReflects || ReflectsProjectiles;
            ParrySuccess(new DamageInfo { SourcePosition = from, SourceTeam = Team.Enemy, Source = projectile });
            return true;
        }

        private void ParrySuccess(DamageInfo info)
        {
            parryPending = false;
            parryActiveUntil = 0f;
            parryLockedUntil = 0f;  // successful parry recovers instantly → chain parries
            controller.Rooted = false;

            info.ParryTarget?.OnParried(gameObject);
            AddKi(kiPerParry);
            health.GrantInvulnerability(parryInvulnerability);
            HitStop.Do(parryHitStop);
            CameraShake.Add(0.3f);
            ParrySucceeded?.Invoke(info);
        }

        // ---------------- Ki / Focus ----------------

        /// <summary>Spend Ki (Ki Burst). False if there isn't enough.</summary>
        public bool SpendKi(float amount)
        {
            if (Ki < amount) return false;
            Ki -= amount;
            return true;
        }

        public void AddKi(float amount)
        {
            float mult = stats ? stats.Multiplier(StatType.KiGain) : 1f;
            Ki = Mathf.Min(maxKi, Ki + amount * mult);
        }

        private void UpdateFocus()
        {
            bool canFocus = input.FocusHeld && controller.IsGrounded && !IsAttacking && !IsParrying
                            && Ki >= focusCost && health.Current < health.Max;

            if (!IsFocusing)
            {
                if (canFocus)
                {
                    IsFocusing = true;
                    focusTimer = 0f;
                    controller.Rooted = true;
                    FocusStarted?.Invoke();
                }
                return;
            }

            if (!canFocus)
            {
                CancelFocus();
                return;
            }

            focusTimer += Time.deltaTime;
            if (focusTimer >= focusDuration)
            {
                Ki -= focusCost;
                health.Heal(focusHeal);
                focusTimer = 0f; // keep holding to chain heals
                FocusCompleted?.Invoke();
            }
        }

        private void CancelFocus()
        {
            if (!IsFocusing) return;
            IsFocusing = false;
            focusTimer = 0f;
            controller.Rooted = IsParrying;
            FocusCancelled?.Invoke();
        }

        // ---------------- Getting hit ----------------

        private void OnDamaged(DamageInfo info)
        {
            CancelFocus();
            attackActiveUntil = 0f;
            parryPending = false;
            parryActiveUntil = 0f;
            controller.Rooted = false;
            controller.FacingLocked = false;

            float dir = Mathf.Sign(transform.position.x - info.SourcePosition.x);
            if (dir == 0f) dir = -controller.Facing;
            float kb = info.Knockback > 0f ? info.Knockback : hurtKnockback;
            controller.Knockback(new Vector2(dir * kb, kb * 0.6f), hurtControlLock);
            HitStop.Do(hurtHitStop);
            CameraShake.Add(0.45f);
        }

        private void OnDrawGizmosSelected()
        {
            int facing = Application.isPlaying && controller ? controller.Facing : 1;
            Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
            foreach (var s in new[] { sideHitbox, upHitbox, downHitbox })
                Gizmos.DrawWireCube(HitboxCenter(s, facing), s.size);
        }
    }
}
