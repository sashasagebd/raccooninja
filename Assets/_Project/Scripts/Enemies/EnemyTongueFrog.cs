using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// TONGUE FROG (Canopy floor 2+, Nov 29). Sits on planks and ledges and hops to keep its distance. When you're in
    /// reach (any angle since the Dec 2026 enemy review: above, below or level) its throat swells and flashes RED (unparryable), then its tongue shoots out in a
    /// straight line. Caught: it reels you in and bites (1 mask). Dodge the lash (step out of line, jump, dash with
    /// invulnerability); while you're being reeled in, hitting the frog makes it let go. A grab from below or above
    /// reels you to its mouth just the same, so a platform over it isn't a safe spot.
    /// Idea, not built: slashing the tongue mid-lash cuts it short.
    /// </summary>
    public class EnemyTongueFrog : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Anywhere;
        public override EnemyRole Role => EnemyRole.Ranged;
        public override int ThreatCost => 3;
        public override float MinSpawnWidth => 2.5f;

        private enum State { Idle, Windup, Lash, Retract, Pull }

        [Header("Tongue")]
        [SerializeField] private float tongueRange = 6.5f;
        [SerializeField] private float windupTime = 0.6f;
        [SerializeField] private float lashSpeed = 26f;
        [SerializeField] private float retractSpeed = 30f;
        [SerializeField] private float pullSpeed = 13f;
        [SerializeField] private float cooldown = 1.8f;
        [SerializeField] private int biteDamage = 1;
        [SerializeField] private float biteKnockback = 11f;
        [SerializeField] private Vector2 mouthOffset = new(0.45f, 0.15f);
        [SerializeField] private Color tongueColor = new(0.92f, 0.45f, 0.55f);
        [SerializeField] private Color windupTell = new(1f, 0.15f, 0.15f);

        [Header("Hops")]
        [SerializeField] private Vector2 preferredRange = new(3f, 6f);
        [SerializeField] private Vector2 hopVelocity = new(3.5f, 7f);
        [SerializeField] private float hopInterval = 1.3f;

        private State state = State.Idle;
        private float stateUntil, nextLashAt, nextHopAt;
        private Vector2 tongueDir;
        private float tongueLen;
        private SpriteRenderer tongue, tip;
        private PlayerController grabbed;
        private int playerMask;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // a ranged grab, paced by its own cooldown
            playerMask = LayerMask.GetMask("Player");
            tongue = MakePart("Tongue", 13);
            tip = MakePart("TongueTip", 14);
            tip.sprite = ProceduralSprites.SoftCircle;
        }

        private SpriteRenderer MakePart(string n, int order)
        {
            var go = new GameObject(n); // not parented: the frog flips with its facing, these are laid out in world space
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.Square;
            sr.color = tongueColor;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        private void OnDestroy()
        {
            if (tongue) Destroy(tongue.gameObject);
            if (tip) Destroy(tip.gameObject);
        }

        private Vector2 Mouth => (Vector2)transform.position + new Vector2(mouthOffset.x * facing, mouthOffset.y);
        private Vector2 Tip => Mouth + tongueDir * tongueLen;

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Idle:
                {
                    v.x = IsGrounded ? Mathf.MoveTowards(v.x, 0f, 30f * Dt) : v.x;
                    if (!player || !(Sees || IsAlerted)) break;
                    FacePlayer();
                    Vector2 to = (Vector2)player.position + Vector2.up * 0.5f - Mouth;
                    bool inReach = to.sqrMagnitude <= tongueRange * tongueRange; // any angle (Dec 2026; was ±2.2 high)
                    if (IsGrounded && inReach && now >= nextLashAt && CanShootPlayer() && AttackTokens.TryRanged(this))
                    {
                        state = State.Windup;
                        stateUntil = now + windupTime * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f);
                        PlayAnim("windup");
                        Sound("telegraph");
                        v.x = 0f;
                        break;
                    }
                    // hop to keep a comfortable range
                    float dist = Mathf.Abs(to.x);
                    if (IsGrounded && now >= nextHopAt && (dist < preferredRange.x || dist > preferredRange.y))
                    {
                        nextHopAt = now + hopInterval;
                        int dir = dist < preferredRange.x ? -facing : facing;
                        if (GroundAheadIn(dir)) { v = new Vector2(dir * hopVelocity.x, hopVelocity.y); PlayAnim("hop"); }
                    }
                    break;
                }

                case State.Windup:
                    v.x = 0f;
                    if (player) FacePlayer();
                    if (now >= stateUntil)
                    {
                        tongueDir = player ? ((Vector2)player.position + Vector2.up * 0.5f - Mouth).normalized : new Vector2(facing, 0f);
                        tongueLen = 0f;
                        state = State.Lash;
                        PlayAnim("lash");
                        Sound("dash", 0.7f, 1.6f);
                    }
                    break;

                case State.Lash:
                {
                    v.x = 0f;
                    float step = lashSpeed * Dt;
                    // Nov 30: the tongue passes through solids like shots do; only the room's outer walls stop it
                    bool wall;
                    if (EnemyProjectile.PassThroughSolids && EnemyProjectile.ArenaAt(transform.position, out Rect arena))
                    {
                        wall = !arena.Contains(Tip + tongueDir * step);
                        if (!wall) tongueLen += step;
                    }
                    else
                    {
                        var hit = Physics2D.Raycast(Tip, tongueDir, step, groundMask);
                        wall = hit;
                        tongueLen += hit ? hit.distance : step;
                    }
                    if (TryGrab()) { state = State.Pull; break; }
                    if (wall || tongueLen >= tongueRange) state = State.Retract;
                    break;
                }

                case State.Retract:
                    v.x = 0f;
                    tongueLen -= retractSpeed * Dt;
                    if (tongueLen <= 0f) EndAttack(now);
                    break;

                case State.Pull:
                {
                    v.x = 0f;
                    if (grabbed == null || !grabbed.isActiveAndEnabled) { state = State.Retract; break; }
                    tongueLen = Mathf.Max(0f, tongueLen - pullSpeed * Dt);
                    // drag you along with the tip
                    Vector2 body = grabbed.BodyCollider ? (Vector2)grabbed.BodyCollider.bounds.center : (Vector2)grabbed.transform.position;
                    Vector2 want = (Tip - body) / Dt;
                    grabbed.Yank(Vector2.ClampMagnitude(want, 30f), 0.12f);
                    if (tongueLen <= 0.9f) Bite(now);
                    break;
                }
            }
            DrawTongue();
            return v;
        }

        private bool GroundAheadIn(int dir)
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(dir * 1.6f, 0f);
            return Physics2D.Raycast(origin, Vector2.down, 2.5f, groundMask);
        }

        /// <summary>The tip touches you (and you're not invulnerable): caught.</summary>
        private bool TryGrab()
        {
            var c = Physics2D.OverlapCircle(Tip, 0.45f, playerMask);
            if (c == null) return false;
            var pc = c.GetComponentInParent<PlayerController>();
            var h = c.GetComponentInParent<Health>();
            if (pc == null || (h && (h.IsInvulnerable || h.IsDead))) return false;
            grabbed = pc;
            Sound("hurt", 0.6f, 1.8f);
            return true;
        }

        private void Bite(float now)
        {
            if (grabbed && grabbed.TryGetComponent(out Health h))
                h.TakeDamage(new DamageInfo
                {
                    Amount = biteDamage, SourcePosition = transform.position, Knockback = biteKnockback,
                    Parryable = false, SourceTeam = Team.Enemy, Source = gameObject,
                });
            PlayAnim("idle");
            EndAttack(now);
        }

        private void EndAttack(float now)
        {
            grabbed = null;
            tongueLen = 0f;
            state = State.Idle;
            nextLashAt = now + cooldown;
            PlayAnim("idle");
        }

        private void DrawTongue()
        {
            bool show = (state == State.Lash || state == State.Retract || state == State.Pull) && tongueLen > 0.05f;
            tongue.enabled = tip.enabled = show;
            if (!show) return;
            Vector2 from = Mouth, to = Tip;
            tongue.transform.position = (from + to) * 0.5f;
            tongue.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tongueDir.y, tongueDir.x) * Mathf.Rad2Deg);
            tongue.transform.localScale = new Vector3(tongueLen, 0.16f, 1f);
            tip.transform.position = to;
            tip.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
        }

        // hit while it's reeling you in: it lets go
        protected override void OnHurt(DamageInfo info)
        {
            if (state == State.Pull) { grabbed = null; state = State.Retract; }
        }

        protected override void OnStaggered()
        {
            if (state != State.Idle) { grabbed = null; state = State.Retract; }
        }

        protected override void OnAIDisabled()
        {
            grabbed = null;
            if (state != State.Idle) state = State.Retract;
        }

        protected override Color TintColor(float now) => state == State.Windup ? Blink(now, windupTell) : baseColor;
    }
}
