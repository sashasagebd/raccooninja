using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Ground shooter ("Termite Soldier"): a moving turret. Patrols; when it sees you it keeps a preferred distance
    /// (backs off if you're close, closes in if you're far, follows you DOWN but can't climb), and fires a straight,
    /// unparryable bolt every <see cref="fireInterval"/> seconds after a short red telegraph. Bolts fly LEVEL in the
    /// direction it faces (no tracking), so it only shoots when you're roughly at its height.
    /// Bolts can be slashed out of the air. Shots aren't limited by the melee attacker slots.
    ///
    /// Charge: so it can't just camp under a platform plinking you, it sometimes lowers its head and rams a long way
    /// toward you. How often uses a rising chance (pseudo-random distribution): every roll that fails makes the next
    /// one likelier, a charge resets it. Same average as a flat chance, without long droughts or back-to-back charges.
    /// The charge is parryable (yellow tell, like the Ronin Rat) and takes a melee attack slot. Ramming a wall stuns it.
    ///
    /// Mortar (Dec 2026, anti-air): when you're above its level shots (on a platform over it), it plants its feet,
    /// blinks <b>orange</b> and lobs a shell on a high arc that comes down where you are. Standing above it isn't safe.
    /// </summary>
    public class EnemyShooter : EnemyBase, IParryable
    {
        public override int ThreatCost => 3;
        public override EnemyRole Role => EnemyRole.Ranged;

        private enum State { Patrol, Notice, Engage }
        private enum Charge { None, Windup, Charging, Recover }

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1.5f;
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float detectRange = 11f;
        [Tooltip("Backs away if you're closer than this.")]
        [SerializeField] private float preferredMin = 4f;
        [Tooltip("Walks closer if you're farther than this.")]
        [SerializeField] private float preferredMax = 8f;

        [Header("Shooting")]
        [Tooltip("Seconds between shots.")]
        [SerializeField] private float fireInterval = 1.5f;
        [Tooltip("Off: bolts fly level in the facing direction. On: bolts aim straight at you.")]
        [SerializeField] private bool aimAtPlayer;
        [Tooltip("With level shots, only fire when you're within this height of the muzzle (otherwise it would miss).")]
        [SerializeField] private float levelShotHeight = 2f;
        [Tooltip("Telegraph before each shot (part of the interval).")]
        [SerializeField] private float windupTime = 0.3f;
        [SerializeField] private Vector2 muzzleOffset = new(0.7f, 0.25f);
        [SerializeField] private ProjectileSettings shot = ProjectileSettings.Bolt;

        [Header("Mortar (anti-air, Dec 2026)")]
        [SerializeField] private bool canMortar = true;
        [Tooltip("Lobs when you're further than levelShotHeight above it and within this distance sideways.")]
        [SerializeField] private float mortarRange = 10f;
        [SerializeField] private float mortarWindup = 0.55f;
        [Tooltip("Seconds between lobs (instead of fireInterval).")]
        [SerializeField] private float mortarInterval = 2.4f;
        [Tooltip("Flight time per unit sideways (clamped to 0.7–1.3 s): the time you have to step aside.")]
        [SerializeField] private float mortarTimePerUnit = 0.16f;
        [SerializeField] private ProjectileSettings mortar = new()
        {
            damage = 1, knockback = 8f, speed = 8f, gravity = 16f, lifetime = 3f, radius = 0.32f, health = 1,
            color = new Color(0.75f, 0.45f, 0.2f),
        };
        [SerializeField] private Color mortarTell = new(1f, 0.55f, 0.15f);

        [Header("Charge")]
        [SerializeField] private bool canCharge = true;
        [Tooltip("Seconds between charge rolls while it can see you at its height.")]
        [SerializeField] private float chargeRollInterval = 0.5f;
        [Tooltip("Chance added each roll (rising chance; resets after a charge). 0.06 ≈ one charge per ~2.5 s of eligible time on average (never more than 8.5 s), on top of the cooldown.")]
        [SerializeField, Range(0.01f, 1f)] private float chargeChanceStep = 0.06f;
        [Tooltip("No rolls for this long after a charge ends.")]
        [SerializeField] private float chargeCooldown = 3f;
        [SerializeField] private float chargeMinRange = 2.5f;
        [SerializeField] private float chargeMaxRange = 12f;
        [Tooltip("Only charges when you're within this height of it (it runs along the ground).")]
        [SerializeField] private float chargeHeight = 1.4f;
        [Tooltip("Head-down telegraph before the charge.")]
        [SerializeField] private float chargeWindup = 0.45f;
        [SerializeField] private float chargeSpeed = 12f;
        [SerializeField] private float chargeDistance = 9f;
        [SerializeField] private float chargeRecover = 0.5f;
        [SerializeField] private int chargeDamage = 1;
        [SerializeField] private float chargeKnockback = 12f;
        [Tooltip("Stun after ramming a wall.")]
        [SerializeField] private float wallBonkStun = 0.8f;
        [SerializeField] private float parryStagger = 1.2f;
        [SerializeField] private float parryStaggerDamageMultiplier = 2f;

        [Header("Colors")]
        [SerializeField] private Color shotTell = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color chargeTell = new(1f, 0.95f, 0.6f);

        private State state = State.Patrol;
        private float stateUntil;
        private float windupUntil;      // > 0 while telegraphing a shot
        private bool windupIsMortar;    // the shot being telegraphed is a mortar lob
        private float nextWindupAt;

        private Charge charge;
        private float chargeUntil, chargeStartX, chargeChance, nextChargeRollAt;
        private EnemyHitbox chargeHitbox;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state != State.Patrol;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == chargeHitbox;
        // While ramming, the (parryable) charge hitbox replaces the unparryable body contact.
        protected override bool ContactDamageActive => base.ContactDamageActive && charge != Charge.Charging;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // shots aren't limited by the melee attack slots (the charge is: TryTakeMeleeToken)
            BuildChargeHitbox();
        }

        /// <summary>Made at runtime so the prefab needs no changes: the body box, a bit taller and reaching forward.</summary>
        private void BuildChargeHitbox()
        {
            var go = new GameObject("ChargeHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            var bodyCol = GetComponent<BoxCollider2D>();
            Vector2 size = bodyCol ? bodyCol.size : Vector2.one;
            Vector2 offset = bodyCol ? bodyCol.offset : Vector2.zero;
            box.size = size + new Vector2(0.5f, 0.3f);
            box.offset = offset + new Vector2(0.35f, 0f); // flips with the root's scale
            chargeHitbox = go.AddComponent<EnemyHitbox>();
            chargeHitbox.Parryable = true;
            chargeHitbox.Damage = chargeDamage;
            chargeHitbox.Knockback = chargeKnockback;
            chargeHitbox.SetActive(false);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Patrol:
                    if (!GroundAhead() || WallAhead()) Face(-facing);
                    v.x = facing * patrolSpeed;
                    if (Sees || IsAlerted)
                    {
                        state = State.Notice;
                        stateUntil = now + ReactionDelay(0.3f);
                        FacePlayer();
                    }
                    break;

                case State.Notice:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    FacePlayer();
                    if (now >= stateUntil)
                    {
                        state = State.Engage;
                        nextWindupAt = now; // first shot right after noticing (still telegraphed)
                    }
                    break;

                case State.Engage:
                    v = Engage(v, now);
                    break;
            }
            return v;
        }

        private Vector2 Engage(Vector2 v, float now)
        {
            if (charge != Charge.None) return UpdateCharge(v, now);
            // alerted enemies never lose you (AI v3); only an unalerted one forgets and goes back to patrolling
            if (!Sees && !RemembersPlayer && !IsAlerted) { state = State.Patrol; ResetNav(); windupUntil = 0f; return v; }

            // ---- telegraphing a shot: plant feet, then fire
            if (windupUntil > 0f)
            {
                v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                if (now >= windupUntil)
                {
                    if (windupIsMortar)
                    {
                        Lob();
                        nextWindupAt = now + mortarInterval;
                    }
                    else
                    {
                        Fire();
                        nextWindupAt = now + Mathf.Max(0.05f, fireInterval - windupTime); // shots are fireInterval apart
                    }
                    windupUntil = 0f;
                    windupIsMortar = false;
                }
                return v;
            }

            // ---- reposition to keep a comfortable range
            bool grounded = IsGrounded && !IsNavBusy;
            // AI v3: a firing spot on your level, 4–8 away, with a clear shot, spaced from the others
            var prefs = SpotPrefs.Gunner(preferredMin, preferredMax);
            if (Sees && player)
            {
                float dx = player.position.x - transform.position.x;
                float dist = Mathf.Abs(dx);
                v = MoveToSpot(v, prefs, moveSpeed);
                if (!IsNavBusy) FacePlayer();

                if (grounded && RollForCharge(dist, now))
                {
                    StartChargeWindup(now);
                    return v;
                }

                float dy = player.position.y - transform.position.y;
                bool inLine = aimAtPlayer || Mathf.Abs(dy) < levelShotHeight;
                bool above = MortarTarget(dist);
                if (grounded && (inLine || above) && now >= nextWindupAt && CanShootPlayer())
                {
                    if (!AttackTokens.TryRanged(this)) { nextWindupAt = now + 0.2f; return v; } // too many shots in the air
                    FacePlayer();
                    windupIsMortar = !inLine;
                    windupUntil = now + (windupIsMortar ? mortarWindup : windupTime);
                    v.x = 0f;
                    Sound(windupIsMortar ? "telegraph_heavy" : "telegraph");
                }
            }
            else
            {
                // lost sight: head for a spot with a clear shot (it still knows where you are once alerted)
                v = MoveToSpot(v, prefs, moveSpeed);
                // the mortar goes over cover: a plank or ledge between you doesn't stop it (Dec 2026 fix)
                if (player && IsAlerted && grounded && MortarTarget(Mathf.Abs(player.position.x - transform.position.x)) &&
                    now >= nextWindupAt)
                {
                    if (!AttackTokens.TryRanged(this)) { nextWindupAt = now + 0.2f; return v; }
                    FacePlayer();
                    windupIsMortar = true;
                    windupUntil = now + mortarWindup;
                    v.x = 0f;
                    Sound("telegraph_heavy");
                }
            }
            return v;
        }

        // ---------------------------------------------------------------- charge

        /// <summary>Rising-chance roll. True = charge now (and it got a melee slot).</summary>
        private bool RollForCharge(float dist, float now)
        {
            if (!canCharge || now < nextChargeRollAt) return false;
            if (dist < chargeMinRange || dist > chargeMaxRange) return false;
            if (Mathf.Abs(player.position.y - transform.position.y) > chargeHeight) return false;
            nextChargeRollAt = now + chargeRollInterval;
            chargeChance = Mathf.Min(1f, chargeChance + chargeChanceStep);
            if (Random.value >= chargeChance) return false;
            return TryTakeMeleeToken(); // slots full: keep the built-up chance and try again next roll
        }

        private void StartChargeWindup(float now)
        {
            FacePlayer();
            charge = Charge.Windup;
            chargeUntil = now + chargeWindup * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f);
            chargeChance = 0f;
            PlayAnim("charge", 0f); // hold the head-down pose as the telegraph
            Sound("telegraph_heavy");
        }

        private Vector2 UpdateCharge(Vector2 v, float now)
        {
            switch (charge)
            {
                case Charge.Windup:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    if (now >= chargeUntil)
                    {
                        charge = Charge.Charging;
                        chargeStartX = transform.position.x;
                        chargeUntil = now + chargeDistance / chargeSpeed + 0.25f; // safety cap if it's blocked
                        chargeHitbox.SetActive(true);
                        PlayAnim("charge");
                        Sound("charge");
                    }
                    break;

                case Charge.Charging:
                    if (WallAhead(0.7f))
                    {
                        // rammed a wall: bonk, short stun (a free opening)
                        EndCharge(now);
                        v = new Vector2(-facing * 3f, 4f);
                        Stagger(wallBonkStun, 1f);
                        Sound("bonk");
                        CameraShake.Add(0.15f);
                        break;
                    }
                    if (!GroundAhead() || now >= chargeUntil ||
                        Mathf.Abs(transform.position.x - chargeStartX) >= chargeDistance)
                    {
                        EndCharge(now, recover: true);
                        break;
                    }
                    v.x = facing * chargeSpeed;
                    break;

                case Charge.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 50f * Dt);
                    if (now >= chargeUntil) { charge = Charge.None; ReleaseAttackToken(); }
                    break;
            }
            return v;
        }

        /// <summary>Stop the charge. recover: skid to a stop (keeps the melee slot until done); otherwise it's over.</summary>
        private void EndCharge(float now, bool recover = false)
        {
            if (chargeHitbox) chargeHitbox.SetActive(false);
            PlayAnim("idle");
            nextChargeRollAt = now + chargeCooldown;
            nextWindupAt = Mathf.Max(nextWindupAt, now + 0.4f);
            if (recover) { charge = Charge.Recover; chargeUntil = now + chargeRecover; }
            else { charge = Charge.None; ReleaseAttackToken(); }
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stagger(parryStagger, parryStaggerDamageMultiplier); // OnStaggered ends the charge
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 6f, 3f);
        }

        protected override void Face(int dir)
        {
            if (charge == Charge.Windup || charge == Charge.Charging) return; // committed
            base.Face(dir);
        }

        private void Fire()
        {
            if (!player) return;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(muzzleOffset.x * facing, muzzleOffset.y);
            Vector2 dir = aimAtPlayer ? (Vector2)player.position - muzzle : new Vector2(facing, 0f);
            EnemyProjectile.Spawn(muzzle, dir, shot, by: name);
            Sound("shoot");
        }

        /// <summary>You're standing (not mid-jump) above its level shots, within mortar range.</summary>
        private bool MortarTarget(float dist) =>
            canMortar && !aimAtPlayer && player && player.position.y - transform.position.y >= levelShotHeight &&
            dist <= mortarRange && (!playerController || playerController.IsGrounded);

        /// <summary>Mortar: a shell on a high arc that comes down on where you are now.</summary>
        private void Lob()
        {
            if (!player) return;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(muzzleOffset.x * facing, muzzleOffset.y + 0.2f);
            Vector2 d = PlayerCenter - muzzle;
            float t = Mathf.Clamp(Mathf.Abs(d.x) * mortarTimePerUnit + 0.55f, 0.7f, 1.3f);
            float g = Mathf.Max(1f, mortar.gravity);
            var vel = new Vector2(d.x / t, (d.y + 0.5f * g * t * t) / t);
            var s = mortar;
            s.speed = vel.magnitude;
            EnemyProjectile.Spawn(muzzle, vel.normalized, s, by: name);
            Sound("shoot", 0.9f, 0.7f);
        }

        protected override void OnStaggered()   // stagger cancels the shot and the charge
        {
            windupUntil = 0f;
            if (charge != Charge.None) EndCharge(Time.time);
        }

        protected override void OnAIDisabled()
        {
            windupUntil = 0f;
            if (charge != Charge.None) EndCharge(Time.time);
            ResetNav();
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (player) { lastSeenPos = player.position; lastSeenTime = Time.time; }
            if (state == State.Patrol) { state = State.Engage; nextWindupAt = Time.time + 0.4f; }
        }

        protected override Color TintColor(float now) => charge switch
        {
            Charge.Windup => Blink(now, chargeTell),
            Charge.Charging => chargeTell,
            _ => windupUntil > 0f ? Blink(now, windupIsMortar ? mortarTell : shotTell) : baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectRange);
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, preferredMin);
            Gizmos.DrawWireSphere(transform.position, preferredMax);
        }
    }
}
