using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// DUSTWING MOTH (Canopy floor 2+, Dec 2026). Job: <b>must pogo</b>. A slow flyer hovering about head height. The
    /// powder on its wings makes <b>side and up slashes glance off</b> (clank); only a <b>down-slash onto its back</b> hurts
    /// it. Pairs with the Burr Hedgehog (anti-pogo): in one fight you have to pick which one to pogo.
    /// <list type="bullet">
    /// <item><b>Dust:</b> when you're right under it, a <b>red</b> tell, then a column of dust falls below it
    ///   (unparryable). Come in from an angle, not from underneath.</item>
    /// <item><b>Swoop:</b> from a few tiles away, a <b>yellow</b> tell, then a slow dive at you (parryable → it's stunned and
    ///   sinks, and any slash hurts it, ×2).</item>
    /// </list>
    /// </summary>
    public class EnemyDustwingMoth : EnemyBase, IParryable
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override int ThreatCost => 2;

        private enum State { Drift, DustTell, Dust, SwoopTell, Swoop, SwoopRecover, Stunned }

        [Header("Flight")]
        [SerializeField] private float flySpeed = 2.4f;
        [SerializeField] private float acceleration = 8f;
        [Tooltip("Height over your feet it hovers at: just over your head, so a jump gets you above it.")]
        [SerializeField] private float hoverHeight = 2.6f;
        [Tooltip("Sideways offset from you it drifts to (on its own side). Small, so it ends up over you a lot.")]
        [SerializeField] private float hoverSide = 0.6f;
        [SerializeField] private float detectRange = 10f;

        [Header("Dust (anti-hide-underneath)")]
        [Tooltip("You count as under it within this many units to either side of its center.")]
        [SerializeField] private float underReach = 1.1f;
        [SerializeField] private float dustTell = 0.45f;
        [SerializeField] private float dustTime = 0.5f;
        [SerializeField] private float dustCooldown = 2.2f;
        [SerializeField] private Vector2 dustSize = new(1.8f, 3.6f);
        [SerializeField] private int dustDamage = 1;
        [SerializeField] private float dustKnockback = 8f;

        [Header("Swoop")]
        [SerializeField] private float swoopRange = 4.5f;
        [SerializeField] private float swoopTell = 0.5f;
        [SerializeField] private float swoopSpeed = 8.5f;
        [SerializeField] private float swoopTime = 0.35f;
        [SerializeField] private float swoopRecover = 0.6f;
        [SerializeField] private float swoopCooldown = 3f;
        [SerializeField] private int swoopDamage = 1;
        [SerializeField] private float swoopKnockback = 10f;
        [SerializeField] private float parryStun = 1.4f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Colors")]
        [SerializeField] private Color dustColor = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color swoopTellColor = new(1f, 0.95f, 0.5f);
        [SerializeField] private Color powderColor = new(0.95f, 0.9f, 0.75f);

        private State state = State.Drift;
        private float stateUntil, nextDustAt, nextSwoopAt, clankUntil, nextPuffAt;
        private Vector2 swoopDir;
        private EnemyHitbox dustHitbox, swoopHitbox;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == dustHitbox || hitbox == swoopHitbox;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f;
            Vector2 size = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size : new Vector2(1f, 0.6f);
            dustHitbox = MakeHitbox("DustHitbox", dustSize, new Vector2(0f, -size.y * 0.5f - dustSize.y * 0.5f + 0.1f),
                                    false, dustDamage, dustKnockback);
            swoopHitbox = MakeHitbox("SwoopHitbox", size + Vector2.one * 0.3f, Vector2.zero, true, swoopDamage, swoopKnockback);
            health.DamageFilters.Add(PowderFilter);
        }

        private EnemyHitbox MakeHitbox(string name, Vector2 size, Vector2 offset, bool parryable, int damage, float knockback)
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

        protected override void Start()
        {
            base.Start();
            PassThroughPlanks();
            PlayAnim("idle");
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        // ---------------------------------------------------------------- powder

        /// <summary>Only down-slashes hurt it (side and up slashes glance off the powder), unless it's stunned.</summary>
        private bool PowderFilter(DamageInfo info)
        {
            if (!info.IsSlash || state == State.Stunned) return false;
            bool downSlash = info.Source && info.Source.TryGetComponent(out PlayerCombat pc) && pc.CurrentAttack == AttackDirection.Down;
            if (downSlash) return false;
            clankUntil = Time.time + 0.1f;
            Sound("bonk", 0.7f, 2.4f);
            FxSprite.Spawn(ProceduralSprites.SoftCircle, transform.position, Vector2.one * 0.5f, Vector2.one * 1.6f,
                           new Color(powderColor.r, powderColor.g, powderColor.b, 0.6f), 0.2f);
            if (info.Source && info.Source.TryGetComponent(out PlayerController pctl))
                pctl.Recoil(Mathf.Sign(info.SourcePosition.x - transform.position.x) * 6f, 0.1f);
            return true;
        }

        private bool PlayerUnder()
        {
            if (!player) return false;
            Vector2 p = PlayerCenter, me = transform.position;
            float dy = me.y - p.y;
            return Mathf.Abs(p.x - me.x) <= underReach && dy >= 0.8f && dy <= dustSize.y + 1.5f;
        }

        // ---------------------------------------------------------------- AI

        protected override Vector2 Think(Vector2 v, float now)
        {
            Vector2 pos = transform.position;
            switch (state)
            {
                case State.Drift:
                    if (!player || !IsAlerted)
                    {
                        v = Vector2.MoveTowards(v, new Vector2(0f, Mathf.Sin(now * 2f) * 0.5f), acceleration * Dt);
                        break;
                    }
                    if (now >= nextDustAt && PlayerUnder() && AttackTokens.TryRanged(this))
                    {
                        Enter(State.DustTell, ReactionDelay(dustTell));
                        break;
                    }
                    float dist = Vector2.Distance(pos, PlayerCenter);
                    if (now >= nextSwoopAt && dist <= swoopRange && dist > 1.2f && !PlayerUnder() &&
                        FlyLineClear(pos, PlayerCenter) && TryTakeAttackToken())
                    {
                        FacePlayer();
                        Enter(State.SwoopTell, ReactionDelay(swoopTell));
                        break;
                    }
                    float side = Mathf.Sign(pos.x - player.position.x);
                    if (side == 0f) side = 1f;
                    Vector2 goal = FreeSpotNear(PlayerFeet + new Vector2(side * hoverSide, hoverHeight + Mathf.Sin(now * 2.5f) * 0.25f));
                    v = FlyTo(v, goal, flySpeed * SlowFactor, acceleration);
                    if (Mathf.Abs(ToPlayer.x) > 0.3f) FacePlayer();
                    break;

                case State.DustTell:
                    v = Vector2.MoveTowards(v, Vector2.zero, 20f * Dt);
                    if (now >= stateUntil)
                    {
                        dustHitbox.SetActive(true);
                        Enter(State.Dust, dustTime);
                        Sound("spore", 0.8f, 0.7f);
                    }
                    break;

                case State.Dust:
                    v = Vector2.MoveTowards(v, Vector2.zero, 20f * Dt);
                    if (now >= nextPuffAt) { nextPuffAt = now + 0.06f; DustPuff(); }
                    if (now >= stateUntil)
                    {
                        dustHitbox.SetActive(false);
                        nextDustAt = now + dustCooldown;
                        Enter(State.Drift, 0f);
                    }
                    break;

                case State.SwoopTell:
                    v = Vector2.MoveTowards(v, new Vector2(0f, 1.2f), 20f * Dt); // rears up a little
                    if (now >= stateUntil)
                    {
                        Vector2 to = PlayerCenter - pos;
                        swoopDir = to.sqrMagnitude > 0.01f ? to.normalized : new Vector2(facing, -0.5f).normalized;
                        swoopHitbox.SetActive(true);
                        Enter(State.Swoop, swoopTime);
                        Sound("slash", 0.7f, 1.3f);
                    }
                    break;

                case State.Swoop:
                    v = swoopDir * swoopSpeed;
                    if (FlyStuck || now >= stateUntil)
                    {
                        swoopHitbox.SetActive(false);
                        Enter(State.SwoopRecover, swoopRecover);
                    }
                    break;

                case State.SwoopRecover:
                    v = Vector2.MoveTowards(v, new Vector2(0f, 1.5f), 14f * Dt);
                    if (now >= stateUntil)
                    {
                        ReleaseAttackToken();
                        nextSwoopAt = now + swoopCooldown;
                        Enter(State.Drift, 0f);
                    }
                    break;

                case State.Stunned:
                    v = Vector2.MoveTowards(v, new Vector2(0f, -1.6f), 10f * Dt); // sinks, wings limp
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        nextSwoopAt = now + swoopCooldown;
                        Enter(State.Drift, 0f);
                    }
                    break;
            }
            return v;
        }

        private void DustPuff()
        {
            Vector2 at = (Vector2)transform.position +
                         new Vector2(Random.Range(-dustSize.x, dustSize.x) * 0.4f, -Random.Range(0.4f, dustSize.y));
            FxSprite.Spawn(ProceduralSprites.SoftCircle, at, Vector2.one * 0.3f, Vector2.one * 0.9f,
                           new Color(powderColor.r, powderColor.g * 0.7f, powderColor.b * 0.6f, 0.55f), 0.35f);
        }

        private void Stun(float duration, float multiplier)
        {
            dustHitbox.SetActive(false);
            swoopHitbox.SetActive(false);
            ReleaseAttackToken();
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, stunDamageMultiplier);
            Vector2 away = ((Vector2)transform.position - (Vector2)parrier.transform.position).normalized;
            rb.linearVelocity = away * 4f + Vector2.up * 1f;
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.DustTell: PlayAnim("tell", 0f); Sound("telegraph", 0.8f, 1.3f); break;
                case State.Dust: PlayAnim("dust"); break;
                case State.SwoopTell: PlayAnim("windup", 0f); Sound("telegraph", 0.7f, 1.1f); break;
                case State.Swoop: PlayAnim("swoop", 0f); break;
                case State.Stunned: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.SwoopTell || state == State.Swoop) return;
            base.Face(dir);
        }

        // Flying: knockback in any direction, drag on both axes (like the Crow Bomber).
        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            Vector2 away = (Vector2)transform.position - info.SourcePosition;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            rb.linearVelocity = away.normalized * kb;
            StartKnockback();
        }

        protected override Vector2 KnockbackDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, knockbackDrag * Dt);
        protected override Vector2 IdleDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, 20f * Dt);

        protected override void OnStaggered()
        {
            dustHitbox.SetActive(false);
            swoopHitbox.SetActive(false);
        }

        protected override void OnAIDisabled()
        {
            dustHitbox.SetActive(false);
            swoopHitbox.SetActive(false);
            ReleaseAttackToken();
            if (state != State.Stunned) state = State.Drift;
        }

        protected override Color TintColor(float now)
        {
            if (now < clankUntil) return Color.white;
            return state switch
            {
                State.DustTell => Blink(now, dustColor),
                State.Dust => dustColor,
                State.SwoopTell => Blink(now, swoopTellColor),
                State.Swoop => swoopTellColor,
                State.Stunned => staggerTint,
                _ => baseColor,
            };
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = dustColor;
            Gizmos.DrawWireCube(transform.position + Vector3.down * (dustSize.y * 0.5f + 0.3f), dustSize);
            Gizmos.color = swoopTellColor;
            Gizmos.DrawWireSphere(transform.position, swoopRange);
        }
    }
}
