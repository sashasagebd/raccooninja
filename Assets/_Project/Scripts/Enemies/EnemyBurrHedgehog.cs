using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// BURR HEDGEHOG (Canopy, Dec 2026). Job: <b>anti-pogo</b>. A small walker that's a fair fight from the side, but
    /// when you're <b>above it</b> it bristles: a short <b>red</b> tell, then its spikes stand straight up for a moment
    /// (an unparryable hitbox over its back). Pogoing it then hurts you, and down-slashes don't damage it. Fight it on its
    /// level; it lies flat (open) for a beat after bristling.
    /// On its level and close it does a short <b>headbutt</b> (yellow tell, parryable → stunned, ×2 damage).
    /// </summary>
    public class EnemyBurrHedgehog : EnemyBase, IParryable
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Anywhere;
        public override float MinSpawnWidth => 3f;
        public override int ThreatCost => 2;

        private enum State { Walk, BristleTell, Bristled, Flat, ButtTell, Butt, ButtRecover, Stunned }

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1.2f;
        [SerializeField] private float chaseSpeed = 2.6f;
        [SerializeField] private float detectRange = 9f;

        [Header("Bristle (anti-pogo)")]
        [Tooltip("You count as above it within this many units to either side of its body.")]
        [SerializeField] private float aboveSideReach = 1.2f;
        [Tooltip("... and between these heights over its back.")]
        [SerializeField] private Vector2 aboveHeight = new(0.3f, 5f);
        [SerializeField] private float bristleTell = 0.25f;
        [SerializeField] private float bristleTime = 1.0f;
        [Tooltip("Lies flat after bristling: the punish window.")]
        [SerializeField] private float flatTime = 0.5f;
        [SerializeField] private float bristleCooldown = 0.4f;
        [SerializeField] private float spikeHeight = 1.8f;
        [SerializeField] private int spikeDamage = 1;
        [SerializeField] private float spikeKnockback = 12f;

        [Header("Headbutt")]
        [SerializeField] private float buttRange = 2.2f;
        [SerializeField] private float buttTell = 0.4f;
        [SerializeField] private float buttActive = 0.18f;
        [SerializeField] private float buttSpeed = 8f;
        [SerializeField] private float buttRecover = 0.5f;
        [SerializeField] private float buttCooldown = 1.2f;
        [SerializeField] private int buttDamage = 1;
        [SerializeField] private float buttKnockback = 10f;
        [SerializeField] private float parryStun = 1.2f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Colors")]
        [SerializeField] private Color bristleColor = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color buttTellColor = new(1f, 0.95f, 0.5f);
        [SerializeField] private Color flatColor = new(0.8f, 0.75f, 0.7f);

        private State state = State.Walk;
        private float stateUntil, nextBristleAt, nextButtAt, clankUntil;
        private EnemyHitbox spikeHitbox, buttHitbox;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == spikeHitbox || hitbox == buttHitbox;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;
        private bool SpikesUp => state == State.Bristled;

        protected override void Awake()
        {
            base.Awake();
            Vector2 size = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size : new Vector2(1.1f, 0.8f);
            Vector2 offset = GetComponent<BoxCollider2D>() is BoxCollider2D b2 ? b2.offset : Vector2.zero;
            spikeHitbox = MakeHitbox("SpikeHitbox", new Vector2(size.x + 0.6f, spikeHeight),
                                     new Vector2(offset.x, offset.y + size.y * 0.5f + spikeHeight * 0.5f - 0.2f),
                                     false, spikeDamage, spikeKnockback);
            buttHitbox = MakeHitbox("ButtHitbox", new Vector2(0.7f, size.y * 0.8f),
                                    new Vector2(offset.x + size.x * 0.5f + 0.25f, offset.y), true, buttDamage, buttKnockback);
            health.DamageFilters.Add(SpikeFilter);
        }

        private EnemyHitbox MakeHitbox(string name, Vector2 size, Vector2 offset, bool parryable, int damage, float knockback)
        {
            var go = new GameObject(name);
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.offset = offset; // flips with the root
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
            if (Random.value < 0.5f) Face(-facing);
            PlayAnim("idle");
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        // ---------------------------------------------------------------- spikes

        /// <summary>Spikes up: down-slashes (pogos) clank off. Side slashes still land.</summary>
        private bool SpikeFilter(DamageInfo info)
        {
            if (!info.IsSlash || !SpikesUp) return false;
            bool downSlash = info.Source && info.Source.TryGetComponent(out PlayerCombat pc) && pc.CurrentAttack == AttackDirection.Down;
            if (!downSlash) return false;
            clankUntil = Time.time + 0.1f;
            Sound("bonk", 0.8f, 2.2f);
            return true;
        }

        private bool PlayerAbove()
        {
            if (!player || !bodyCollider) return false;
            Bounds b = bodyCollider.bounds;
            Vector2 p = player.position;
            float dy = p.y - b.max.y;
            return dy >= aboveHeight.x && dy <= aboveHeight.y && Mathf.Abs(p.x - b.center.x) <= b.extents.x + aboveSideReach;
        }

        // ---------------------------------------------------------------- AI

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Walk:
                    if (player && IsAlerted)
                    {
                        if (now >= nextBristleAt && PlayerAbove())
                        {
                            v.x = 0f;
                            Enter(State.BristleTell, ReactionDelay(bristleTell));
                            break;
                        }
                        Vector2 to = ToPlayer;
                        bool level = Mathf.Abs(to.y) < 1.2f;
                        if (level && Mathf.Abs(to.x) <= buttRange && now >= nextButtAt && IsGrounded && TryTakeAttackToken())
                        {
                            FacePlayer();
                            v.x = 0f;
                            Enter(State.ButtTell, ReactionDelay(buttTell));
                            break;
                        }
                        v = level && Mathf.Abs(to.x) < 0.8f ? new Vector2(0f, v.y) : NavigateTo(v, player.position, chaseSpeed);
                    }
                    else
                    {
                        if (!GroundAhead() || WallAhead()) Face(-facing);
                        v.x = facing * patrolSpeed;
                    }
                    break;

                case State.BristleTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil)
                    {
                        spikeHitbox.SetActive(true);
                        Enter(State.Bristled, bristleTime);
                        Sound("slash", 0.7f, 1.6f);
                    }
                    break;

                case State.Bristled:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil) { spikeHitbox.SetActive(false); Enter(State.Flat, flatTime); }
                    break;

                case State.Flat:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil) { nextBristleAt = now + bristleCooldown; Enter(State.Walk, 0f); }
                    break;

                case State.ButtTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil) { buttHitbox.SetActive(true); Enter(State.Butt, buttActive); Sound("slash", 0.8f, 1.1f); }
                    break;

                case State.Butt:
                    v.x = GroundAhead() ? facing * buttSpeed : 0f;
                    if (now >= stateUntil) { buttHitbox.SetActive(false); Enter(State.ButtRecover, buttRecover); }
                    break;

                case State.ButtRecover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil) { ReleaseAttackToken(); nextButtAt = now + buttCooldown; Enter(State.Walk, 0f); }
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil) { health.IncomingDamageMultiplier = 1f; Enter(State.Walk, 0f); }
                    break;
            }
            return v;
        }

        private void Stun(float duration, float multiplier)
        {
            spikeHitbox.SetActive(false);
            buttHitbox.SetActive(false);
            ReleaseAttackToken();
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, stunDamageMultiplier);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 4f, 3f);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.BristleTell: PlayAnim("tell", 0f); Sound("telegraph", 0.9f, 1.5f); break;
                case State.Bristled: PlayAnim("bristle", 0f); break;
                case State.Flat: PlayAnim("flat", 0f); break;
                case State.ButtTell: PlayAnim("windup", 0f); Sound("telegraph", 0.8f, 1.2f); break;
                case State.Butt: PlayAnim("butt", 0f); break;
                case State.Stunned: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.ButtTell || state == State.Butt) return;
            base.Face(dir);
        }

        protected override void OnStaggered()
        {
            spikeHitbox.SetActive(false);
            buttHitbox.SetActive(false);
        }

        protected override void OnAIDisabled()
        {
            spikeHitbox.SetActive(false);
            buttHitbox.SetActive(false);
            ReleaseAttackToken();
            if (state != State.Stunned) state = State.Walk;
        }

        protected override Color TintColor(float now)
        {
            if (now < clankUntil) return Color.white;
            return state switch
            {
                State.BristleTell => Blink(now, bristleColor),
                State.Bristled => bristleColor,
                State.Flat => flatColor,
                State.ButtTell => Blink(now, buttTellColor),
                State.Butt => buttTellColor,
                State.Stunned => staggerTint,
                _ => baseColor,
            };
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = bristleColor;
            var c = GetComponent<Collider2D>();
            if (!c) return;
            Bounds b = c.bounds;
            float w = b.size.x + 2f * aboveSideReach;
            Gizmos.DrawWireCube(new Vector3(b.center.x, b.max.y + (aboveHeight.x + aboveHeight.y) * 0.5f),
                                new Vector3(w, aboveHeight.y - aboveHeight.x));
        }
    }
}
