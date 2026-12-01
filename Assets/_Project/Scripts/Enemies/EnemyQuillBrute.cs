using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// QUILL BRUTE (porcupine, Trunk). A tank twice the raccoon's height. Plods after you; when you're on its level it
    /// scrapes the ground (yellow tell) and STAMPEDES: a long charge that skids to a stop past you, turns and charges
    /// again (up to <see cref="chargesPerRush"/> legs), then stands panting (the punish window).
    /// <list type="bullet">
    /// <item>The charge is <b>parryable</b>: a parry stops the rush and staggers it for a long time (×2 damage). That's
    ///   the satisfying way to crack it. Ramming a wall also stuns it.</item>
    /// <item>Hug it or stand on its back and it <b>bristles</b> (red tell) and sprays quills up and around
    ///   (unparryable, slashable). Fight it from the side and keep moving.</item>
    /// <item>Super armor while winding up, charging or bristling; nearly immovable otherwise. Drops down, never jumps.</item>
    /// </list>
    /// </summary>
    public class EnemyQuillBrute : EnemyBase, IParryable
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Floor;
        public override float MinSpawnWidth => 7f;
        public override int ThreatCost => 5;
        public override int MaxPerRoom => 1;

        private enum State { Patrol, Engage, Windup, Charge, Skid, Tired, Stunned, Bristle, Barrage }

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1f;
        [SerializeField] private float plodSpeed = 1.8f;
        [SerializeField] private float detectRange = 13f;

        [Header("Stampede")]
        [Tooltip("Only charges when you're within this height of it.")]
        [SerializeField] private float chargeHeight = 1.8f;
        [SerializeField] private float chargeMinRange = 3f;
        [SerializeField] private float chargeMaxRange = 14f;
        [Tooltip("Ground scrape before the first charge (parryable tell).")]
        [SerializeField] private float windupTime = 0.75f;
        [Tooltip("Shorter scrape before the follow-up charges.")]
        [SerializeField] private float rewindupTime = 0.35f;
        [SerializeField] private float chargeSpeed = 11f;
        [SerializeField] private float chargeDistance = 13f;
        [SerializeField] private int chargesPerRush = 2;
        [SerializeField] private float skidTime = 0.45f;
        [Tooltip("Panting after a rush: the punish window.")]
        [SerializeField] private float tiredTime = 1.4f;
        [SerializeField] private float rushCooldown = 2.2f;
        [SerializeField] private int chargeDamage = 1;
        [SerializeField] private float chargeKnockback = 16f;

        [Header("Stuns")]
        [SerializeField] private float wallStunTime = 1.6f;
        [SerializeField] private float parryStunTime = 2f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Quill bristle (anti-hug)")]
        [Tooltip("Seconds you can spend close to it (or on its back) before it bristles.")]
        [SerializeField] private float crowdTimeToBristle = 0.7f;
        [SerializeField] private float crowdRange = 2.6f;
        [SerializeField] private float bristleWindup = 0.5f;
        [SerializeField] private float bristleRecover = 0.4f;
        [SerializeField] private float bristleCooldown = 3f;
        [SerializeField] private int quillCount = 7;
        [SerializeField] private ProjectileSettings quill = ProjectileSettings.Quill;

        [Header("Quill barrage (Dec 2026: when it can't reach you)")]
        [SerializeField] private bool canBarrage = true;
        [Tooltip("Rears up this long (orange blink) before the first quill of a wave.")]
        [SerializeField] private float barrageWindup = 0.6f;
        [SerializeField] private int barrageShots = 3;
        [Tooltip("Seconds between the quills of one wave.")]
        [SerializeField] private float barrageShotGap = 0.5f;
        [Tooltip("Seconds from the end of one wave to the start of the next.")]
        [SerializeField] private float barrageCooldown = 3.5f;
        [SerializeField] private ProjectileSettings homingQuill = new()
        {
            damage = 1, knockback = 8f, speed = 6.5f, gravity = 0f, lifetime = 3.5f, radius = 0.22f, homing = 70f, health = 1,
            length = 2.2f, color = new Color(0.85f, 0.78f, 0.62f),
        };
        [SerializeField] private Color barrageTell = new(1f, 0.55f, 0.15f);

        [Header("Colors")]
        [SerializeField] private Color chargeTell = new(1f, 0.95f, 0.6f);
        [SerializeField] private Color bristleTell = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color tiredColor = new(0.75f, 0.7f, 0.65f);

        private State state = State.Patrol;
        private float stateUntil, chargeStartX, nextRushAt, nextBristleAt, crowdTime;
        private int chargesLeft;
        private int barrageLeft;
        private float nextBarrageAt, nextBarrageShotAt;
        private EnemyHitbox chargeHitbox;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state != State.Patrol;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == chargeHitbox;
        // While charging, the parryable charge hitbox replaces the (unparryable) body contact.
        protected override bool ContactDamageActive => base.ContactDamageActive && state != State.Charge && state != State.Stunned;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;
        private bool SuperArmor => state == State.Windup || state == State.Charge || state == State.Bristle;

        protected override void Awake()
        {
            base.Awake();
            BuildChargeHitbox();
        }

        private void BuildChargeHitbox()
        {
            var go = new GameObject("ChargeHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            var bodyCol = GetComponent<BoxCollider2D>();
            Vector2 size = bodyCol ? bodyCol.size : new Vector2(2.2f, 2.4f);
            Vector2 offset = bodyCol ? bodyCol.offset : Vector2.zero;
            box.size = size + new Vector2(0.6f, 0.2f);
            box.offset = offset + new Vector2(0.4f, 0f); // reaches forward; flips with the root
            chargeHitbox = go.AddComponent<EnemyHitbox>();
            chargeHitbox.Parryable = true;
            chargeHitbox.Damage = chargeDamage;
            chargeHitbox.Knockback = chargeKnockback;
            chargeHitbox.SetActive(false);
        }

        /// <summary>Uses its own stun state (same as ramming a wall).</summary>
        /// <summary>A stampede is a big attack: it takes two melee slots (AI v3).</summary>
        public override int AttackWeight => 2;

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (state != State.Stunned && state != State.Bristle && ShouldBristle(now)) { Enter(State.Bristle, bristleWindup); v.x = 0f; return v; }

            switch (state)
            {
                case State.Patrol:
                    if (Sees || IsAlerted) { Enter(State.Engage, 0f); FacePlayer(); break; }
                    if (!GroundAhead(1.3f) || WallAhead(1.4f)) Face(-facing);
                    v.x = facing * patrolSpeed;
                    break;

                case State.Engage:
                    // alerted enemies never lose you (AI v3)
                    if (!Sees && !RemembersPlayer && !IsAlerted) { ResetNav(); state = State.Patrol; break; }
                    if (CanBarrage(now))
                    {
                        barrageLeft = barrageShots;
                        FacePlayer();
                        Enter(State.Barrage, barrageWindup * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f));
                        nextBarrageShotAt = stateUntil;
                        v.x = 0f;
                        break;
                    }
                    if (CanRush(now) && TryTakeMeleeToken())
                    {
                        chargesLeft = chargesPerRush;
                        FacePlayer();
                        Enter(State.Windup, windupTime * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f));
                        v.x = 0f;
                        break;
                    }
                    // AI v3: plod to the far end of a flat run on your level, then stampede along it
                    v = MoveToSpot(v, SpotPrefs.Charger(chargeMinRange + 1f, chargeMaxRange), plodSpeed);
                    if (!IsNavBusy && Mathf.Abs(ToPlayer.x) < 1.6f) v.x = 0f; // don't grind into you
                    break;

                case State.Windup:
                    // paw scrape: tiny shuffle in place
                    v.x = Mathf.Sin(now * 40f) * 0.6f;
                    if (now >= stateUntil) StartCharge(now);
                    break;

                case State.Charge:
                    if (WallAhead(1.4f) || HeadBlocked())
                    {
                        CameraShake.Add(0.3f);
                        Sound("bonk", 1f, 0.7f);
                        Stun(wallStunTime, stunDamageMultiplier);
                        v = new Vector2(-facing * 3f, 3f);
                        break;
                    }
                    if (!GroundAhead(1.3f) || now >= stateUntil || Mathf.Abs(transform.position.x - chargeStartX) >= chargeDistance)
                    {
                        StopHitbox();
                        Enter(State.Skid, skidTime);
                        break;
                    }
                    v.x = facing * chargeSpeed;
                    break;

                case State.Skid:
                    v.x = Mathf.MoveTowards(v.x, 0f, chargeSpeed / skidTime * Dt);
                    if (Mathf.Abs(v.x) > 2f && Time.frameCount % 3 == 0)
                        FxSprite.Spawn(ProceduralSprites.SoftCircle, Feet, Vector2.one * 0.3f, Vector2.one * 0.8f,
                                       new Color(0.7f, 0.55f, 0.4f, 0.6f), 0.3f);
                    if (now < stateUntil) break;
                    chargesLeft--;
                    if (chargesLeft > 0 && PlayerAtMyLevel() && Mathf.Abs(ToPlayer.x) > 1.5f)
                    {
                        FacePlayer(); // turns around if you jumped over it
                        Enter(State.Windup, rewindupTime);
                    }
                    else Enter(State.Tired, tiredTime);
                    break;

                case State.Tired:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil) EndRush(now);
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        EndRush(now);
                    }
                    break;

                case State.Barrage:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    if (player && Mathf.Abs(ToPlayer.x) > 0.3f) FacePlayer();
                    if (now >= nextBarrageShotAt)
                    {
                        FireHomingQuill();
                        barrageLeft--;
                        nextBarrageShotAt = now + barrageShotGap;
                        if (barrageLeft <= 0)
                        {
                            nextBarrageAt = now + barrageCooldown;
                            Enter(State.Engage, 0f);
                        }
                    }
                    break;

                case State.Bristle:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    if (now >= stateUntil && stateUntil > 0f)
                    {
                        FireQuills();
                        stateUntil = -(now + bristleRecover); // negative = recovering after the volley
                    }
                    else if (stateUntil < 0f && now >= -stateUntil)
                    {
                        nextBristleAt = now + bristleCooldown;
                        crowdTime = 0f;
                        ReleaseAttackToken();
                        Enter(State.Engage, 0f);
                    }
                    break;
            }
            return v;
        }

        // ---------------------------------------------------------------- stampede

        private bool PlayerAtMyLevel() =>
            player && Mathf.Abs(player.position.y - Feet.y - 0.75f) < chargeHeight && CanSeePlayer();

        /// <summary>You're somewhere it can't walk to (a platform it can't climb): shoot instead (Dec 2026).</summary>
        private bool CanBarrage(float now)
        {
            if (!canBarrage || !player || now < nextBarrageAt || !IsGrounded || IsNavBusy) return false;
            if (PlayerAtMyLevel() || CanReach(PlayerFeet)) return false;
            if (!CanShootPlayer()) return false;
            if (!AttackTokens.TryRanged(this)) { nextBarrageAt = now + 0.3f; return false; }
            return true;
        }

        /// <summary>One homing quill from its back, launched up toward you.</summary>
        private void FireHomingQuill()
        {
            Vector2 from = bodyCollider ? new Vector2(bodyCollider.bounds.center.x, bodyCollider.bounds.max.y - 0.2f)
                                        : (Vector2)transform.position + Vector2.up;
            Vector2 to = PlayerCenter - from;
            Vector2 dir = (to.normalized + Vector2.up * 0.6f).normalized; // starts upward, homes in
            EnemyProjectile.Spawn(from, dir, homingQuill, by: name);
            Sound("shoot", 0.8f, 0.8f);
        }

        private bool CanRush(float now)
        {
            if (now < nextRushAt || !IsGrounded || IsNavBusy || !PlayerAtMyLevel()) return false;
            float d = Mathf.Abs(ToPlayer.x);
            return d >= chargeMinRange && d <= chargeMaxRange;
        }

        private void StartCharge(float now)
        {
            Enter(State.Charge, chargeDistance / chargeSpeed + 0.3f);
            chargeStartX = transform.position.x;
            chargeHitbox.SetActive(true);
            CameraShake.Add(0.08f);
        }

        /// <summary>A low ceiling or platform edge at head height (the center ray passes under it).</summary>
        private bool HeadBlocked()
        {
            var col = bodyCollider as BoxCollider2D;
            if (col == null) return false;
            Bounds b = col.bounds;
            var origin = new Vector2(b.center.x, b.max.y - 0.3f);
            return Physics2D.Raycast(origin, Vector2.right * facing, b.extents.x + 0.3f, groundMask);
        }

        private void Stun(float duration, float multiplier)
        {
            StopHitbox();
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        private void EndRush(float now)
        {
            StopHitbox();
            ReleaseAttackToken();
            nextRushAt = now + rushCooldown;
            ResetNav();
            Enter(State.Engage, 0f);
        }

        private void StopHitbox() { if (chargeHitbox) chargeHitbox.SetActive(false); }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            CameraShake.Add(0.25f);
            Stun(parryStunTime, stunDamageMultiplier);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 4f, 3f);
        }

        // ---------------------------------------------------------------- bristle

        /// <summary>Counts time you spend hugging it or standing on it; true when it's had enough.</summary>
        private bool ShouldBristle(float now)
        {
            if (!player || state == State.Charge || state == State.Windup) return false;
            bool busy = state == State.Skid || state == State.Tired || state == State.Stunned; // counts, but waits
            Vector2 to = ToPlayer;
            bool close = Mathf.Abs(to.x) < crowdRange && to.y > -1.5f && to.y < 3.5f;
            crowdTime = close ? crowdTime + Dt : Mathf.Max(0f, crowdTime - Dt * 0.5f);
            return !busy && crowdTime >= crowdTimeToBristle && now >= nextBristleAt;
        }

        private void FireQuills()
        {
            Sound("shoot", 1f, 0.6f);
            CameraShake.Add(0.1f);
            Vector2 center = (Vector2)transform.position + Vector2.up * 0.6f;
            for (int i = 0; i < quillCount; i++)
            {
                // a fan over its back, from low-front to low-behind (both sides)
                float a = Mathf.Lerp(15f, 165f, quillCount == 1 ? 0.5f : i / (float)(quillCount - 1)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                EnemyProjectile.Spawn(center + dir * 1.1f, dir, quill, by: name);
            }
        }

        // ---------------------------------------------------------------- shared plumbing

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.Windup: PlayAnim("windup", 0f); Sound("telegraph_heavy", 1f, 0.8f); break;
                case State.Charge: PlayAnim("charge"); Sound("charge", 1f, 0.75f); break;
                case State.Bristle: PlayAnim("bristle", 0f); Sound("telegraph", 1f, 0.7f); break;
                case State.Barrage: PlayAnim("bristle", 0f); Sound("telegraph_heavy", 0.9f, 1.1f); break;
                case State.Skid: PlayAnim("idle", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.Windup || state == State.Charge || state == State.Skid) return; // committed
            base.Face(dir);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (SuperArmor) return;
            base.ApplyKnockback(info, kb);
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (player) { lastSeenPos = player.position; lastSeenTime = Time.time; }
            if (state == State.Patrol) Enter(State.Engage, 0f);
        }

        protected override void OnStaggered() // generic stagger (e.g. Wall Slam) is routed to Stun by Stagger()
        {
            StopHitbox();
        }

        protected override void OnAIDisabled()
        {
            StopHitbox();
            ReleaseAttackToken();
            if (state != State.Stunned) state = State.Patrol;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.Windup => Blink(now, chargeTell),
            State.Charge => chargeTell,
            State.Bristle => stateUntil > 0f ? Blink(now, bristleTell) : bristleTell,
            State.Barrage => now < stateUntil ? Blink(now, barrageTell) : barrageTell,
            State.Stunned => staggerTint,
            State.Tired => Mathf.Repeat(now * 2f, 1f) > 0.5f ? tiredColor : baseColor, // slow "panting" pulse
            _ => baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.4f);
            Gizmos.DrawWireCube(transform.position, new Vector3(chargeMaxRange * 2f, chargeHeight * 2f, 0f));
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(crowdRange * 2f, 5f, 0f));
        }
    }
}
