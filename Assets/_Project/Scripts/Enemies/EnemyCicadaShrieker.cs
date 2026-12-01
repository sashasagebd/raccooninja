using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CICADA SHRIEKER (Canopy floor 3+, Dec 2026). Job: <b>support: anti-stalling</b>. Between shrieks it creeps toward you along
    /// its own platform. When its shriek is ready and you're out of reach, it <b>dashes</b> along the platform toward you
    /// (Dec 2026: it doesn't wait for you to come close; it never drops off or goes through planks), stopping about
    /// <see cref="dashStopDistance"/> from you sideways or at the edge, then charges. Every
    /// <see cref="shriekInterval"/> s it charges a shriek (<b>red</b>, with a faint ring showing
    /// how far it will reach), then a red ring bursts out to <see cref="shriekRadius"/> (unparryable, through walls).
    /// Hits don't stop it (Dec 2026): kill it (35 HP) or get out of the ring. Alone it's harmless; next
    /// to enemies you'd rather wait out (Shellback Snail, Leaf Mantis) it makes you act, and it punishes Focusing in a lull.
    /// </summary>
    public class EnemyCicadaShrieker : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Platform;
        public override float MinSpawnWidth => 2f;
        public override EnemyRole Role => EnemyRole.Ranged;
        public override int ThreatCost => 2;
        public override int MaxPerRoom => 1;

        private enum State { Idle, Charge, Shriek, Interrupted, DashTell, Dash, Land }

        [Header("Shriek")]
        [SerializeField] private float detectRange = 12f;
        [Tooltip("First shriek this long after it notices you.")]
        [SerializeField] private float firstDelay = 2f;
        [Tooltip("Seconds from the end of one shriek (or an interrupt) to the next charge.")]
        [SerializeField] private float shriekInterval = 4.5f;
        [SerializeField] private float chargeTime = 1.3f;
        [SerializeField] private float shriekRadius = 4.5f;
        [Tooltip("How long the ring takes to grow to full size.")]
        [SerializeField] private float shriekGrowTime = 0.45f;
        [SerializeField] private int shriekDamage = 1;
        [SerializeField] private float shriekKnockback = 12f;
        [Tooltip("Off (Dec 2026, the user's call): hits don't stop the shriek, it keeps charging. On: a hit while charging stops it.")]
        [SerializeField] private bool hitsInterrupt = false;
        [Tooltip("Hit while charging (if hitsInterrupt): it's knocked out of it for this long (×1.5 damage).")]
        [SerializeField] private float interruptTime = 0.8f;
        [SerializeField] private float interruptDamageMultiplier = 1.5f;

        [Header("Dash (Dec 2026)")]
        [Tooltip("Dashes along its surface toward you when its shriek is ready and you're further than this (just inside the ring's reach).")]
        [SerializeField] private float dashTriggerDistance = 3.8f;
        [Tooltip("Stops this far from you sideways.")]
        [SerializeField] private float dashStopDistance = 2.5f;
        [SerializeField] private float dashTell = 0.3f;
        [SerializeField] private float dashSpeed = 11f;
        [SerializeField] private float dashMaxTime = 0.8f;
        [Tooltip("Between shrieks it creeps toward you along its surface at this speed (never off it).")]
        [SerializeField] private float creepSpeed = 1.2f;
        [SerializeField] private Color dashTellColor = new(1f, 0.6f, 0.2f);

        [Header("Look")]
        [SerializeField] private Color chargeColor = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color previewColor = new(1f, 0.2f, 0.2f, 0.35f);

        private State state = State.Idle;
        private float stateUntil, nextShriekAt = -1f;
        private CircleCollider2D shriekCollider;
        private EnemyHitbox shriekHitbox;
        private SpriteRenderer preview;

        protected override float DetectRange => detectRange;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == shriekHitbox;
        public override bool IsStaggered => state == State.Interrupted || base.IsStaggered;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // area attacker: not limited by the melee attack slots

            var go = new GameObject("ShriekHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            shriekCollider = go.AddComponent<CircleCollider2D>();
            shriekCollider.radius = 0.4f;
            shriekHitbox = go.AddComponent<EnemyHitbox>();
            shriekHitbox.Parryable = false;
            shriekHitbox.Damage = shriekDamage;
            shriekHitbox.Knockback = shriekKnockback;
            shriekHitbox.SetActive(false);

            var pv = new GameObject("ShriekPreview");
            pv.transform.SetParent(transform, false);
            preview = pv.AddComponent<SpriteRenderer>();
            preview.sprite = ProceduralSprites.Ring;
            preview.sortingOrder = 4;
            preview.enabled = false;
        }

        protected override void Start()
        {
            base.Start();
            PlayAnim("idle");
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (state != State.Dash) v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt); // planted (except mid-dash)
            switch (state)
            {
                case State.Idle:
                {
                    if (!player || !(IsAlerted || DistanceToPlayer < detectRange)) break;
                    if (nextShriekAt < 0f) nextShriekAt = now + firstDelay;
                    float dx = PlayerCenter.x - transform.position.x;
                    bool far = Mathf.Abs(dx) > dashStopDistance + 0.3f;
                    if (now < nextShriekAt)
                    {
                        // between shrieks: creep toward you along its own surface (never off it)
                        if (far && CanStep(dx)) v.x = Mathf.Sign(dx) * creepSpeed;
                        if (Mathf.Abs(dx) > 0.2f) FacePlayer();
                        break;
                    }
                    if (Vector2.Distance(transform.position, PlayerCenter) > dashTriggerDistance && far && CanStep(dx))
                    {
                        FacePlayer();
                        Enter(State.DashTell, dashTell); // too far: dash in along its surface first
                        break;
                    }
                    if (AttackTokens.TryRanged(this)) Enter(State.Charge, chargeTime);
                    break;
                }

                case State.DashTell:
                    if (now >= stateUntil) { Enter(State.Dash, dashMaxTime); Sound("dash", 0.6f, 1.6f); }
                    break;

                case State.Dash:
                {
                    // Dec 2026: a dash along its own platform (it doesn't fly, drop or go through planks); stops at the
                    // edge, at a wall, or once it's close enough sideways
                    float dx = PlayerCenter.x - transform.position.x;
                    bool stop = now >= stateUntil || Mathf.Abs(dx) <= dashStopDistance || Mathf.Sign(dx) != facing ||
                                !GroundAhead(0.55f, 1.2f) || WallAhead(0.6f);
                    if (stop) { v.x = 0f; Enter(State.Land, 0.12f); break; }
                    v.x = facing * dashSpeed;
                    break;
                }

                case State.Land:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    if (now >= stateUntil)
                    {
                        if (AttackTokens.TryRanged(this)) Enter(State.Charge, chargeTime);
                        else Enter(State.Idle, 0f); // retries next step (nextShriekAt has passed)
                    }
                    break;

                case State.Charge:
                    if (now >= stateUntil)
                    {
                        shriekCollider.radius = 0.4f;
                        shriekHitbox.SetActive(true);
                        FxSprite.Ring(transform.position, shriekRadius, chargeColor, shriekGrowTime + 0.1f);
                        Enter(State.Shriek, shriekGrowTime);
                        Sound("telegraph", 1f, 2.6f);
                    }
                    break;

                case State.Shriek:
                {
                    float t = 1f - Mathf.Clamp01((stateUntil - now) / shriekGrowTime);
                    shriekCollider.radius = Mathf.Lerp(0.4f, shriekRadius, t);
                    if (now >= stateUntil)
                    {
                        shriekHitbox.SetActive(false);
                        nextShriekAt = now + shriekInterval;
                        Enter(State.Idle, 0f);
                    }
                    break;
                }

                case State.Interrupted:
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        Enter(State.Idle, 0f);
                    }
                    break;
            }
            UpdateLook(now);
            return v;
        }

        /// <summary>It can move a step that way: floor ahead (planks count) and no wall.</summary>
        private bool CanStep(float dir)
        {
            int was = facing;
            Face(dir > 0f ? 1 : -1);
            bool ok = GroundAhead(0.55f, 1.2f) && !WallAhead(0.6f);
            Face(was);
            return ok;
        }

        /// <summary>Shakes and swells while charging; a faint ring shows the reach.</summary>
        private void UpdateLook(float now)
        {
            bool charging = state == State.Charge;
            preview.enabled = charging;
            if (charging)
            {
                float t = 1f - Mathf.Clamp01((stateUntil - now) / chargeTime);
                float d = shriekRadius * 2f;
                preview.transform.localScale = new Vector3(d / Mathf.Abs(transform.localScale.x), d / Mathf.Abs(transform.localScale.y), 1f);
                preview.color = new Color(previewColor.r, previewColor.g, previewColor.b,
                                          previewColor.a * (0.4f + 0.6f * t) * (0.75f + 0.25f * Mathf.Sin(now * 30f)));
            }
            if (body)
            {
                float t = charging ? 1f - Mathf.Clamp01((stateUntil - now) / chargeTime) : 0f;
                body.transform.localScale = bodyBaseScale * (1f + 0.12f * t);
            }
        }

        /// <summary>With <see cref="hitsInterrupt"/> on, a hit while it charges stops the shriek.</summary>
        protected override void OnHurt(DamageInfo info)
        {
            if (!hitsInterrupt || state != State.Charge) return;
            nextShriekAt = Time.time + interruptTime + shriekInterval;
            Enter(State.Interrupted, interruptTime);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, interruptDamageMultiplier);
            Sound("bonk", 0.7f, 1.8f);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.Charge: PlayAnim("charge"); Sound("telegraph", 0.8f, 1.9f); break;
                case State.Shriek: PlayAnim("shriek", 0f); break;
                case State.Interrupted: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void OnStaggered() => OnAIDisabled();

        protected override void OnAIDisabled()
        {
            shriekHitbox.SetActive(false);
            if (state == State.DashTell || state == State.Dash || state == State.Land) state = State.Idle;
            if (state == State.Charge || state == State.Shriek)
            {
                nextShriekAt = Time.time + shriekInterval;
                state = State.Idle;
            }
            if (preview) preview.enabled = false;
            if (body) body.transform.localScale = bodyBaseScale;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.Charge => Blink(now, chargeColor),
            State.Shriek => chargeColor,
            State.Interrupted => staggerTint,
            State.DashTell => Blink(now, dashTellColor),
            _ => baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = chargeColor;
            Gizmos.DrawWireSphere(transform.position, shriekRadius);
        }
    }
}
