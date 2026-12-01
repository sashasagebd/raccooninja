using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SHELLBACK SNAIL (Trunk, Dec 2). A slow snail with a heavy shell. The shell <b>blocks every slash from behind and
    /// from above</b> (clank, and you get pushed back a little); pogoing it still bounces you (always, like an orb), but does
    /// no damage. Its <b>face is the weak spot</b>. It turns around every few seconds, and turns to face you a moment after
    /// you get behind it, so the face is never easy to reach. It crawls leaving a slime trail that slows you.
    /// When you're in front of it and close, it jabs with its head (yellow tell, <b>parryable</b>). A parried jab stuns it
    /// and the shell stops blocking: ×2 damage from any side. Item effects (Claw Wave, lightning…) aren't blocked.
    /// <para>Hunting (Dec 2026 enemy review): alerted, it creeps toward you along its own ledge even when you're above or
    /// below it, and waits at the ledge's edge (or a wall) instead of turning back when you're past it.</para>
    /// </summary>
    public class EnemyShellbackSnail : EnemyBase, IParryable
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Floor;
        public override float MinSpawnWidth => 4f;
        public override int ThreatCost => 2;

        private enum State { Crawl, Turn, JabTell, Jab, JabRecover, Stunned }

        [Header("Movement")]
        [SerializeField] private float crawlSpeed = 1.0f;
        [SerializeField] private float detectRange = 9f;
        [Tooltip("Random turn-arounds happen every this many seconds (min, max).")]
        [SerializeField] private Vector2 turnInterval = new(3f, 5f);
        [Tooltip("Seconds after you get behind it before it turns to face you.")]
        [SerializeField] private float behindTurnDelay = 0.6f;
        [SerializeField] private float turnTime = 0.3f;

        [Header("Slime trail")]
        [SerializeField] private float trailSpacing = 0.9f;
        [SerializeField] private float trailWidth = 1.2f;
        [SerializeField] private float trailLifetime = 4f;

        [Header("Shell")]
        [SerializeField] private float clankRecoil = 7f;

        [Header("Head jab")]
        [SerializeField] private float jabRange = 2.5f;
        [SerializeField] private float jabTell = 0.45f;
        [SerializeField] private float jabActive = 0.15f;
        [SerializeField] private float jabRecover = 0.6f;
        [SerializeField] private float jabCooldown = 0.8f;
        [SerializeField] private int jabDamage = 1;
        [SerializeField] private float jabKnockback = 10f;
        [SerializeField] private float parryStun = 1.5f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Colors")]
        [SerializeField] private Color jabTellColor = new(1f, 0.95f, 0.5f);
        [SerializeField] private Color shellFlash = new(0.85f, 0.8f, 0.7f);

        private State state = State.Crawl;
        private float stateUntil, nextTurnAt, behindSince = -1f, nextJabAt, shellFlashUntil;
        private float lastTrailX;
        private EnemyHitbox jabHitbox;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == jabHitbox;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;
        /// <summary>The shell is down while it's stunned (a parried jab, or any stagger).</summary>
        private bool ShellOpen => state == State.Stunned || IsGenericStaggered;

        protected override void Awake()
        {
            base.Awake();
            var go = new GameObject("JabHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            Vector2 half = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size * 0.5f : new Vector2(0.8f, 0.45f);
            box.size = new Vector2(jabRange - half.x + 0.2f, 0.7f);
            box.offset = new Vector2(half.x + box.size.x * 0.5f - 0.2f, 0f); // in front; flips with the root
            jabHitbox = go.AddComponent<EnemyHitbox>();
            jabHitbox.Parryable = true;
            jabHitbox.Damage = jabDamage;
            jabHitbox.Knockback = jabKnockback;
            jabHitbox.SetActive(false);
            health.DamageFilters.Add(ShellFilter);
            // pogoing the shell always bounces you (a stepping stone), like an orb: it doesn't use up your enemy pogos
            gameObject.AddComponent<Pogoable>();
        }

        protected override void Start()
        {
            base.Start();
            lastTrailX = transform.position.x;
            nextTurnAt = Time.time + Random.Range(turnInterval.x, turnInterval.y);
            if (Random.value < 0.5f) Face(-facing);
            PlayAnim("idle");
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        // ---------------------------------------------------------------- shell

        /// <summary>True = blocked: slashes from behind, from above, and every down-slash (unless the shell is open).</summary>
        private bool ShellFilter(DamageInfo info)
        {
            if (!info.IsSlash || ShellOpen) return false;
            bool downSlash = info.Source && info.Source.TryGetComponent(out PlayerCombat pc) && pc.CurrentAttack == AttackDirection.Down;
            float dx = info.SourcePosition.x - transform.position.x;
            bool behind = Mathf.Abs(dx) > 0.05f && Mathf.Sign(dx) != facing;
            bool above = bodyCollider && info.SourcePosition.y > bodyCollider.bounds.max.y && Mathf.Abs(dx) < BodyHalf.x + 0.3f;
            if (!downSlash && !behind && !above) return false; // the face: hits
            Clank(info, push: !downSlash);
            return true;
        }

        private void Clank(DamageInfo info, bool push)
        {
            shellFlashUntil = Time.time + 0.1f;
            Sound("bonk", 0.9f, 2f);
            Vector2 at = (Vector2)transform.position + new Vector2(-facing * BodyHalf.x * 0.3f, BodyHalf.y * 0.5f);
            FxSprite.Ring(at, 0.55f, shellFlash, 0.08f);
            if (push && info.Source && info.Source.TryGetComponent(out PlayerController pc))
                pc.Recoil(Mathf.Sign(info.SourcePosition.x - transform.position.x) * clankRecoil, 0.12f);
        }

        // ---------------------------------------------------------------- AI

        protected override Vector2 Think(Vector2 v, float now)
        {
            LayTrail();
            switch (state)
            {
                case State.Crawl:
                {
                    bool hunting = player && IsAlerted;
                    bool blocked = !GroundAhead() || WallAhead();
                    // hunting and you're past the edge: wait there facing you (turning back would just pace)
                    bool waitAtEdge = blocked && hunting && Mathf.Sign(ToPlayer.x) == facing;
                    if (blocked && !waitAtEdge) Face(-facing);
                    v.x = waitAtEdge ? 0f : facing * crawlSpeed;
                    if (hunting)
                    {
                        Vector2 to = ToPlayer;
                        bool level = Mathf.Abs(to.y) < 2.5f;
                        bool inFront = Mathf.Sign(to.x) == facing;
                        // you got behind it: it turns to face you a moment later. On another level too (Dec 2026), as long
                        // as you're clearly to one side (not just pogoing its shell)
                        bool behind = !inFront && (level ? Mathf.Abs(to.x) < 7f
                                                         : Mathf.Abs(to.x) > 1.2f && Mathf.Abs(to.x) < 10f && Mathf.Abs(to.y) < 8f);
                        if (behind)
                        {
                            if (behindSince < 0f) behindSince = now;
                            if (now - behindSince >= ReactionDelay(behindTurnDelay)) { StartTurn(now); break; }
                        }
                        else behindSince = -1f;
                        // in front and close: jab
                        if (level && inFront && Mathf.Abs(to.x) <= jabRange && Mathf.Abs(to.y) < 1.4f && now >= nextJabAt && IsGrounded
                            && TryTakeAttackToken())
                        {
                            Enter(State.JabTell, ReactionDelay(jabTell));
                            break;
                        }
                        if (level && inFront && Mathf.Abs(to.x) < jabRange * 0.7f) v.x = 0f; // holds its ground in your face
                    }
                    if (now >= nextTurnAt) StartTurn(now);
                    break;
                }

                case State.Turn:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil) { Face(-facing); behindSince = -1f; Enter(State.Crawl, 0f); }
                    break;

                case State.JabTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil) { jabHitbox.SetActive(true); Enter(State.Jab, jabActive); Sound("slash", 0.8f, 0.8f); }
                    break;

                case State.Jab:
                    v.x = facing * 2f;
                    if (now >= stateUntil) { jabHitbox.SetActive(false); Enter(State.JabRecover, jabRecover); }
                    break;

                case State.JabRecover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil) { ReleaseAttackToken(); nextJabAt = now + jabCooldown; Enter(State.Crawl, 0f); }
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil) { health.IncomingDamageMultiplier = 1f; ReleaseAttackToken(); Enter(State.Crawl, 0f); }
                    break;
            }
            return v;
        }

        private void StartTurn(float now)
        {
            nextTurnAt = now + Random.Range(turnInterval.x, turnInterval.y);
            Enter(State.Turn, turnTime);
        }

        private void LayTrail()
        {
            if (!IsGrounded || Mathf.Abs(transform.position.x - lastTrailX) < trailSpacing) return;
            lastTrailX = transform.position.x;
            GooPatch.Lay(Feet, trailWidth, trailLifetime, GooPatch.Slime);
        }

        private void Stun(float duration, float multiplier)
        {
            jabHitbox.SetActive(false);
            ReleaseAttackToken();
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, stunDamageMultiplier);
            Sound("break", 0.7f, 1.3f);
            FxSprite.Ring(transform.position, 1f, shellFlash, 0.15f);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 3f, 2f);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.JabTell: PlayAnim("windup", 0f); Sound("telegraph", 0.8f, 1.3f); break;
                case State.Jab: PlayAnim("jab", 0f); break;
                case State.Turn: PlayAnim("tuck", 0f); break;
                case State.Stunned: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.JabTell || state == State.Jab) return;
            base.Face(dir);
        }

        protected override void OnStaggered() { jabHitbox.SetActive(false); }

        protected override void OnAIDisabled()
        {
            jabHitbox.SetActive(false);
            ReleaseAttackToken();
            if (state != State.Stunned) state = State.Crawl;
        }

        protected override Color TintColor(float now)
        {
            if (now < shellFlashUntil) return shellFlash;
            return state switch
            {
                State.JabTell => Blink(now, jabTellColor),
                State.Jab => jabTellColor,
                State.Stunned => staggerTint,
                _ => baseColor,
            };
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = jabTellColor;
            Gizmos.DrawWireSphere(transform.position, jabRange);
        }
    }
}
