using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// HEARTWOOD BORER (Trunk, Dec 2). A beetle larva with a spear-like mandible that lives inside the wood.
    /// <list type="bullet">
    /// <item><b>Tunnel</b>: unseen and untouchable, it bores toward you; a trail of dust shows where it is.</item>
    /// <item><b>Crack</b>: a red crack opens in the floor next to you (0.6 s), then it <b>pops out</b> (harmless) and
    ///   stands there as a normal enemy.</item>
    /// <item><b>Spear lunge</b>: yellow tell (0.5 s), then a fast lunge with a long reach (about 3). <b>Parryable</b>:
    ///   a parry stuns it (×2 damage). After about 2 lunges it burrows again (you can hit it while it digs in) and
    ///   pops out somewhere else near you.</item>
    /// </list>
    /// </summary>
    public class EnemyHeartwoodBorer : EnemyBase, IParryable
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Floor;
        public override float MinSpawnWidth => 3f;
        public override int ThreatCost => 2;
        public override int MaxPerRoom => 2;

        private enum State { Lurk, Tunnel, Crack, Emerge, Stalk, LungeTell, Lunge, LungeRecover, Burrow, Stunned }

        [Header("Tunnelling")]
        [SerializeField] private float tunnelSpeed = 7f;
        [SerializeField] private float maxTunnelTime = 3f;
        [Tooltip("Pops out about this far from you (tries a few distances).")]
        [SerializeField] private float emergeDistance = 3.2f;
        [SerializeField] private float crackTime = 0.6f;
        [SerializeField] private float emergeTime = 0.35f;
        [SerializeField] private float burrowTime = 0.45f;

        [Header("Above ground")]
        [SerializeField] private float walkSpeed = 2.6f;
        [SerializeField] private float detectRange = 10f;
        [Tooltip("Burrows again if it can't get a lunge off for this long (or you get far away).")]
        [SerializeField] private float maxStalkTime = 3.5f;

        [Header("Spear lunge")]
        [SerializeField] private int lungesPerSurface = 2;
        [SerializeField] private float lungeRange = 3f;
        [SerializeField] private float lungeTell = 0.5f;
        [SerializeField] private float lungeTime = 0.18f;
        [SerializeField] private float lungeSpeed = 9f;
        [SerializeField] private float lungeRecover = 0.5f;
        [SerializeField] private int lungeDamage = 1;
        [SerializeField] private float lungeKnockback = 11f;
        [SerializeField] private float parryStun = 1.2f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Colors")]
        [SerializeField] private Color lungeTellColor = new(1f, 0.95f, 0.5f);
        [SerializeField] private Color crackColor = new(1f, 0.2f, 0.15f);
        [SerializeField] private Color dustColor = new(0.55f, 0.4f, 0.25f, 0.8f);

        private State state = State.Lurk;
        private float stateUntil, stalkSince, nextDustAt, tunnelGiveUpAt;
        private int lungesDone;
        private Vector2 surfacePoint;   // where it'll pop out: a point on a floor's surface
        private float feetOffset = 0.5f; // pivot height above its feet
        private float gravity;
        private bool hidden;
        private EnemyHitbox spearHitbox;
        private SpriteRenderer[] renderers;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state != State.Lurk;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == spearHitbox;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;
        protected override bool ContactDamageActive => !hidden && state != State.Emerge && base.ContactDamageActive;

        protected override void Awake()
        {
            base.Awake();
            var go = new GameObject("SpearHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            float halfW = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size.x * 0.5f : 0.5f;
            box.size = new Vector2(1.9f, 0.45f);
            box.offset = new Vector2(halfW + 0.85f, 0.05f); // a long thin spear in front; flips with the root
            spearHitbox = go.AddComponent<EnemyHitbox>();
            spearHitbox.Parryable = true;
            spearHitbox.Damage = lungeDamage;
            spearHitbox.Knockback = lungeKnockback;
            spearHitbox.SetActive(false);
            renderers = System.Array.FindAll(GetComponentsInChildren<SpriteRenderer>(true), r => r.enabled && r.GetComponent<EnemyHitbox>() == null); // the art (placeholder boxes are off)
            gravity = rb.gravityScale;
        }

        protected override void Start()
        {
            base.Start();
            if (bodyCollider) feetOffset = transform.position.y - bodyCollider.bounds.min.y;
            surfacePoint = (Vector2)transform.position - Vector2.up * feetOffset;
            Hide(true); // starts inside the wood, under its spawn point
            transform.position = surfacePoint - Vector2.up * 0.6f;
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f || hidden) return;
            Stun(duration, damageMultiplier);
        }

        // ---------------------------------------------------------------- hiding in the wood

        private void Hide(bool on)
        {
            hidden = on;
            foreach (var r in renderers) if (r) r.enabled = !on;
            Transform aura = transform.Find("EliteAura"); // an elite's glow hides with it
            if (aura != null) aura.gameObject.SetActive(!on);
            if (bodyCollider) bodyCollider.enabled = !on;
            rb.gravityScale = on ? 0f : gravity;
            health.SetInvulnerable(on);
            if (on) { rb.linearVelocity = Vector2.zero; spearHitbox.SetActive(false); }
        }

        /// <summary>Pops out at <see cref="surfacePoint"/>: visible, solid, a little hop.</summary>
        private void Surface()
        {
            transform.position = surfacePoint + Vector2.up * (feetOffset + 0.05f);
            Hide(false);
            rb.linearVelocity = new Vector2(0f, 6f);
            Sound("break", 0.8f, 0.8f);
            for (int i = 0; i < 6; i++)
            {
                Vector2 p = surfacePoint + new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(0f, 0.3f));
                FxSprite.Spawn(ProceduralSprites.Square, p, Vector2.one * 0.25f, new Vector2(0.08f, 0.08f), dustColor, 0.35f,
                               Random.Range(0f, 90f));
            }
            FxSprite.Ring(surfacePoint, 1f, dustColor, 0.2f);
        }

        /// <summary>
        /// A floor spot near you to pop out of: a few distances on either side (its own side first), with room to stand,
        /// inside the room. Falls back to right under you.
        /// </summary>
        private Vector2 PickSurfacePoint()
        {
            Vector2 target = player ? (Vector2)player.position : (Vector2)transform.position;
            float mySide = Mathf.Sign(transform.position.x - target.x);
            if (mySide == 0f) mySide = 1f;
            Vector2 size = bodyCollider ? (Vector2)bodyCollider.bounds.size : new Vector2(1f, 0.8f);
            if (size.sqrMagnitude < 0.01f) size = new Vector2(1f, 0.8f); // bounds are empty while the collider is off
            float[] dists = { emergeDistance, emergeDistance + 0.8f, emergeDistance - 0.8f, emergeDistance + 2f, 1.2f };
            foreach (float d in dists)
            foreach (float side in new[] { mySide, -mySide })
            {
                float x = target.x + side * d;
                if (TryFloorAt(x, target.y, size, out Vector2 p)) return p;
            }
            if (TryFloorAt(target.x, target.y, size, out Vector2 under)) return under;
            return surfacePoint;
        }

        private bool TryFloorAt(float x, float fromY, Vector2 size, out Vector2 point)
        {
            point = default;
            Vector2 origin = new(x, fromY + 1.5f);
            if (room != null && !room.Contains(origin)) return false;
            if (Physics2D.OverlapPoint(origin, groundMask)) return false;
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 7f, groundMask);
            if (!hit || hit.normal.y < 0.7f) return false;
            Vector2 standCenter = hit.point + Vector2.up * (size.y * 0.5f + 0.1f);
            if (Physics2D.OverlapBox(standCenter, size * 0.9f, 0f, groundMask)) return false; // no room to stand
            if (room != null && !room.Contains(standCenter)) return false;
            point = hit.point;
            return true;
        }

        private void StartTunnel(float now)
        {
            if (!hidden) Hide(true);
            ReleaseAttackToken();
            surfacePoint = PickSurfacePoint();
            tunnelGiveUpAt = now + maxTunnelTime;
            state = State.Tunnel;
        }

        private void Dust(float now)
        {
            if (now < nextDustAt) return;
            nextDustAt = now + 0.09f;
            Vector2 p = transform.position;
            if (!Physics2D.OverlapCircle(p, 0.7f, groundMask)) return; // only where it's in (or right by) the wood
            FxSprite.Spawn(ProceduralSprites.SoftCircle, p + Random.insideUnitCircle * 0.25f, Vector2.one * 0.5f, Vector2.one * 0.9f,
                           dustColor, 0.4f);
            if (Random.value < 0.35f) Sound("land", 0.25f, 0.6f);
        }

        // ---------------------------------------------------------------- AI

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Lurk:
                    v = Vector2.zero;
                    if (Random.value < 0.02f) Dust(now); // a little dust now and then gives it away
                    if (player && (IsAlerted || DistanceToPlayer < detectRange * 0.6f)) StartTunnel(now);
                    break;

                case State.Tunnel:
                {
                    Dust(now);
                    Vector2 goal = surfacePoint - Vector2.up * 0.6f;
                    Vector2 to = goal - (Vector2)transform.position;
                    if (to.magnitude < 0.25f || now >= tunnelGiveUpAt)
                    {
                        transform.position = goal;
                        v = Vector2.zero;
                        state = State.Crack;
                        stateUntil = now + crackTime;
                        Sound("telegraph", 0.7f, 0.6f);
                        break;
                    }
                    v = to.normalized * tunnelSpeed;
                    break;
                }

                case State.Crack:
                    v = Vector2.zero;
                    if (Mathf.Repeat(now * 14f, 1f) < 0.25f)
                        FxSprite.Spawn(ProceduralSprites.Square, surfacePoint + Vector2.up * 0.05f, new Vector2(1.2f, 0.12f),
                                       new Vector2(1.4f, 0.06f), crackColor, 0.08f, Random.Range(-8f, 8f));
                    if (now >= stateUntil)
                    {
                        Surface();
                        FacePlayer();
                        Enter(State.Emerge, emergeTime);
                        v = rb.linearVelocity;
                    }
                    break;

                case State.Emerge:
                    v.x = 0f;
                    if (now >= stateUntil) { lungesDone = 0; stalkSince = now; Enter(State.Stalk, 0f); }
                    break;

                case State.Stalk:
                {
                    if (!player) { v.x = 0f; break; }
                    FacePlayer();
                    Vector2 to = ToPlayer;
                    bool far = Mathf.Abs(to.x) > detectRange || Mathf.Abs(to.y) > 4f;
                    if (far || now - stalkSince > maxStalkTime) { Enter(State.Burrow, burrowTime); v.x = 0f; break; }
                    if (Mathf.Abs(to.x) <= lungeRange && Mathf.Abs(to.y) < 1.5f && IsGrounded)
                    {
                        v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                        if (TryTakeAttackToken()) Enter(State.LungeTell, ReactionDelay(lungeTell));
                        break;
                    }
                    v = WalkToward(v, player.position.x, walkSpeed * persona.speed);
                    break;
                }

                case State.LungeTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil)
                    {
                        spearHitbox.SetActive(true);
                        Enter(State.Lunge, lungeTime);
                        Sound("slash", 0.9f, 1.5f);
                    }
                    break;

                case State.Lunge:
                    v.x = facing * lungeSpeed;
                    if (WallAhead(0.6f) || !GroundAhead(0.6f)) v.x = 0f;
                    if (now >= stateUntil) { spearHitbox.SetActive(false); lungesDone++; Enter(State.LungeRecover, lungeRecover); }
                    break;

                case State.LungeRecover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now < stateUntil) break;
                    ReleaseAttackToken();
                    if (lungesDone >= lungesPerSurface) { Enter(State.Burrow, burrowTime); break; }
                    FacePlayer();
                    stalkSince = now;
                    Vector2 d = ToPlayer;
                    if (Mathf.Abs(d.x) <= lungeRange && Mathf.Abs(d.y) < 1.5f && TryTakeAttackToken())
                        Enter(State.LungeTell, ReactionDelay(lungeTell));
                    else Enter(State.Stalk, 0f);
                    break;

                case State.Burrow:
                    v.x = 0f;
                    if (now >= stateUntil) StartTunnel(now);
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        ReleaseAttackToken();
                        stalkSince = now;
                        Enter(lungesDone >= lungesPerSurface ? State.Burrow : State.Stalk, lungesDone >= lungesPerSurface ? burrowTime : 0f);
                    }
                    break;
            }
            return v;
        }

        private void Stun(float duration, float multiplier)
        {
            spearHitbox.SetActive(false);
            ReleaseAttackToken();
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead || hidden) return;
            Stun(parryStun, stunDamageMultiplier);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 5f, 3f);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.LungeTell: PlayAnim("windup", 0f); Sound("telegraph", 0.9f, 1.4f); break;
                case State.Lunge: PlayAnim("lunge", 0f); break;
                case State.Emerge: PlayAnim("emerge", 0f); break;
                case State.Burrow: PlayAnim("burrow", 0f); Sound("land", 0.6f, 0.7f); break;
                case State.Stunned: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.LungeTell || state == State.Lunge) return;
            base.Face(dir);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (hidden || state == State.Lunge) return; // a committed lunge isn't pushed back
            base.ApplyKnockback(info, kb);
        }

        protected override void OnStaggered() { spearHitbox.SetActive(false); }

        /// <summary>Training dummy (dev sandbox): out of the wood, standing still.</summary>
        protected override void OnAIDisabled()
        {
            spearHitbox.SetActive(false);
            ReleaseAttackToken();
            if (hidden) Surface();
            if (state != State.Stunned) state = State.Stalk;
        }

        protected override void OnDeath(DamageInfo info) => health.SetInvulnerable(false);

        protected override Color TintColor(float now) => state switch
        {
            State.LungeTell => Blink(now, lungeTellColor),
            State.Lunge => lungeTellColor,
            State.Burrow => Color.Lerp(baseColor, dustColor, 0.5f),
            State.Stunned => staggerTint,
            _ => baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = lungeTellColor;
            Gizmos.DrawWireSphere(transform.position, lungeRange);
        }
    }
}
