using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SNIPER CROW (Canopy floor 2+, Nov 29). A crow that doesn't bomb: it flies to a high perch that can see you, lands,
    /// and lines up a shot. A thin red AIM LINE runs from its beak and follows you (slower than you move); then it
    /// LOCKS (the line stops and flashes white, with a click) and fires a very fast bolt along it. Step off the line or
    /// dash. After a couple of shots it moves to another perch.
    /// <para>Counterplay: hitting it while it aims cancels the shot and knocks it off its perch; cover blocks the line (it
    /// won't fire without a clear one); Mirror Shell sends the bolt straight back. Only one sniper aims at a time.</para>
    /// </summary>
    public class EnemySniperCrow : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override EnemyRole Role => EnemyRole.Ranged;
        public override int ThreatCost => 3;
        public override int MaxPerRoom => 1;

        private enum State { Seek, Aim, Lock, Recover }

        [Header("Flight")]
        [SerializeField] private float flySpeed = 6f;
        [SerializeField] private float acceleration = 16f;
        [SerializeField] private float detectRange = 15f;
        [Tooltip("Perches between these distances from you, at least this much higher than you.")]
        [SerializeField] private Vector2 perchDistance = new(5f, 13f);
        [SerializeField] private float perchMinHeight = 1.5f;

        [Header("Shot")]
        [SerializeField] private float aimTime = 1.0f;
        [Tooltip("How fast the aim line turns to follow you (degrees per second).")]
        [SerializeField] private float aimTurnSpeed = 65f;
        [Tooltip("Locked line before the bolt (Dec 2026 enemy review: 0.35 → 0.6, a longer lock flash).")]
        [SerializeField] private float lockTime = 0.6f;
        [Tooltip("Pause after each shot before it aims again (Dec 2026: 0.6 → 1.4, more time between shots).")]
        [SerializeField] private float recoverTime = 1.4f;
        [SerializeField] private int shotsPerPerch = 2;
        [SerializeField] private ProjectileSettings shot = new()
        {
            damage = 2, knockback = 12f, speed = 32f, gravity = 0f, lifetime = 1.2f, radius = 0.18f,
            color = new Color(1f, 0.95f, 0.85f),
        };
        [SerializeField] private Vector2 beakOffset = new(0.55f, 0.05f);
        [SerializeField] private Color aimColor = new(1f, 0.2f, 0.2f, 0.55f);
        [SerializeField] private Color lockColor = new(1f, 1f, 1f, 0.95f);

        private static EnemySniperCrow aimer; // only one sniper aims at a time

        private State state = State.Seek;
        private float stateUntil, lostSightAt = -1f;
        private Vector2 perch, aimDir = Vector2.left;
        private bool hasPerch;
        private int shots;
        private SpriteRenderer line;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // paced by its own aim (and one sniper at a time)
            rb.gravityScale = 0f;
            var go = new GameObject("AimLine");
            line = go.AddComponent<SpriteRenderer>();
            line.sprite = ProceduralSprites.Square;
            line.sortingOrder = 14;
            line.enabled = false;
        }

        protected override void Start()
        {
            base.Start();
            PassThroughPlanks();
        }

        private void OnDestroy()
        {
            if (aimer == this) aimer = null;
            if (line) Destroy(line.gameObject);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            Vector2 pos = transform.position;
            Vector2 goal = pos;
            bool sees = player && (DistanceToPlayer < detectRange || IsAlerted);

            switch (state)
            {
                case State.Seek:
                    if (!sees) { goal = pos; break; }
                    if (FlyStuck) hasPerch = false; // can't get there: pick another perch
                    if (!hasPerch) { hasPerch = FindPerch(out perch); shots = 0; }
                    goal = hasPerch ? perch : HoverPoint();
                    if (Vector2.Distance(pos, goal) < (hasPerch ? 0.35f : 1.2f) && (aimer == null || aimer == this) && CanShootPlayer() &&
                        AttackTokens.TryRanged(this))
                    {
                        aimer = this;
                        aimDir = ((Vector2)player.position - Beak).normalized;
                        state = State.Aim;
                        stateUntil = now + aimTime * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f);
                        lostSightAt = -1f;
                        PlayAnim("aim");
                    }
                    break;

                case State.Aim:
                {
                    goal = pos;
                    // the line follows you, slower than you can move
                    Vector2 want = player ? ((Vector2)player.position + Vector2.up * 0.5f - Beak).normalized : aimDir;
                    aimDir = Vector3.RotateTowards(aimDir, want, aimTurnSpeed * Mathf.Deg2Rad * Dt, 0f);
                    FaceDir(aimDir.x);
                    // cover: lose sight for a moment and it gives up on this perch
                    if (!CanShootPlayer()) { if (lostSightAt < 0f) lostSightAt = now; }
                    else lostSightAt = -1f;
                    if (lostSightAt > 0f && now - lostSightAt > 0.5f) { Relocate(); break; }
                    if (now >= stateUntil)
                    {
                        state = State.Lock;
                        stateUntil = now + lockTime;
                        Sound("telegraph", 0.8f, 1.8f); // the click
                    }
                    break;
                }

                case State.Lock:
                    goal = pos;
                    if (now >= stateUntil)
                    {
                        // fire only along a clear line (cover protects you)
                        var block = Physics2D.Raycast(Beak, aimDir, 1.5f, groundMask);
                        if (!block) Fire();
                        shots++;
                        state = State.Recover;
                        stateUntil = now + recoverTime;
                        if (aimer == this) aimer = null;
                        PlayAnim("idle");
                    }
                    break;

                case State.Recover:
                    goal = pos;
                    if (now >= stateUntil)
                    {
                        if (shots >= shotsPerPerch || !CanShootPlayer()) hasPerch = false; // move on
                        state = State.Seek;
                    }
                    break;
            }

            DrawLine(now);
            v = FlyTo(v, goal, flySpeed, acceleration);
            if (state == State.Seek && Mathf.Abs(v.x) > 0.2f) Face(v.x > 0 ? 1 : -1);
            return v;
        }

        private Vector2 Beak => (Vector2)transform.position + new Vector2(beakOffset.x * facing, beakOffset.y);

        private void FaceDir(float x) { if (Mathf.Abs(x) > 0.05f) Face(x > 0 ? 1 : -1); }

        /// <summary>A spot just above a surface (a ledge or platform top) that sees you, higher than you, in range.</summary>
        private bool FindPerch(out Vector2 spot)
        {
            spot = default;
            NavGraph g = navArea ? navArea.Graph : null;
            if (g == null || !player) return false;
            Vector2 p = (Vector2)player.position + Vector2.up * 0.5f;
            float best = float.MaxValue;
            FlyGrid fly = FlyNav;
            Vector2 me = transform.position;
            int[] field = fly != null ? fly.CostField(me.x, me.y) : null;
            foreach (var s in g.Surfaces)
            {
                for (int k = 0; k < 3; k++)
                {
                    float x = Mathf.Lerp(s.xMin + 0.5f, s.xMax - 0.5f, k / 2f);
                    var c = new Vector2(x, s.y + 0.45f);
                    float d = Vector2.Distance(c, p);
                    if (c.y < p.y + perchMinHeight || d < perchDistance.x || d > perchDistance.y) continue;
                    if (!ShotClear(c, p)) continue;                               // must be able to hit you from there
                    if (Physics2D.OverlapCircle(c + Vector2.up * 0.3f, 0.35f, groundMask)) continue; // room to sit
                    if (fly != null)
                    {
                        // it has to be able to fly there (the nearest spot its body fits, right by the perch)
                        Vector2 f = FreeSpotNear(c);
                        if (Vector2.Distance(f, c) > 0.75f || fly.CostAt(field, f.x, f.y) < 0) continue;
                        if (!ShotClear(f, p)) continue; // and still hit you from where it can sit
                        c = f;
                    }
                    float score = Mathf.Abs(d - 8f) + Random.value * 2f;         // ~8 away, a bit random
                    if (score < best) { best = score; spot = c; }
                }
            }
            return best < float.MaxValue;
        }

        /// <summary>No perch: hover high and to the side.</summary>
        private Vector2 HoverPoint()
        {
            Vector2 p = player.position;
            float side = transform.position.x >= p.x ? 1f : -1f;
            Vector2 want = p + new Vector2(side * 6f, 4.5f);
            RaycastHit2D ceiling = Physics2D.Raycast(p, Vector2.up, 6f, groundMask);
            if (ceiling) want.y = Mathf.Min(want.y, ceiling.point.y - 1.2f);
            return FreeSpotNear(want);
        }

        private void Relocate()
        {
            if (aimer == this) aimer = null;
            hasPerch = false;
            state = State.Seek;
            PlayAnim("idle");
        }

        private void Fire()
        {
            EnemyProjectile.Spawn(Beak + aimDir * 0.3f, aimDir, shot, by: name);
            Sound("shoot", 1f, 1.4f);
            FxSprite.Ring(Beak, 0.5f, lockColor, 0.12f);
            rb.linearVelocity = -aimDir * 2.5f; // recoil
        }

        /// <summary>How far the aim line reaches: to the room's outer wall (shots pass through solids), else the ground.</summary>
        private float AimLength(Vector2 from)
        {
            if (EnemyProjectile.PassThroughSolids && EnemyProjectile.ArenaAt(from, out Rect r))
            {
                float t = 24f;
                if (aimDir.x > 0.001f) t = Mathf.Min(t, (r.xMax - from.x) / aimDir.x);
                if (aimDir.x < -0.001f) t = Mathf.Min(t, (r.xMin - from.x) / aimDir.x);
                if (aimDir.y > 0.001f) t = Mathf.Min(t, (r.yMax - from.y) / aimDir.y);
                if (aimDir.y < -0.001f) t = Mathf.Min(t, (r.yMin - from.y) / aimDir.y);
                return Mathf.Max(0f, t);
            }
            var hit = Physics2D.Raycast(from, aimDir, 24f, groundMask);
            return hit ? hit.distance : 24f;
        }

        private void DrawLine(float now)
        {
            bool show = state == State.Aim || state == State.Lock;
            line.enabled = show;
            if (!show) return;
            Vector2 from = Beak;
            float len = AimLength(from);
            bool locked = state == State.Lock;
            bool blink = locked && Mathf.Repeat(now * 14f, 1f) > 0.4f;
            line.color = locked ? (blink ? lockColor : aimColor) : aimColor;
            line.transform.position = from + aimDir * (len * 0.5f);
            line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg);
            line.transform.localScale = new Vector3(len, locked ? 0.12f : 0.06f, 1f);
        }

        // hit while aiming: the shot is cancelled and it's knocked off its perch
        protected override void OnHurt(DamageInfo info)
        {
            if (state == State.Aim || state == State.Lock) Relocate();
        }

        protected override void OnStaggered() => Relocate();
        protected override void OnAIDisabled() => Relocate();

        // Flying: knockback in any direction, and drag on both axes.
        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            Vector2 away = (Vector2)transform.position - info.SourcePosition;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            rb.linearVelocity = away.normalized * kb + Vector2.up * 1.5f;
            StartKnockback();
        }

        protected override Vector2 KnockbackDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, knockbackDrag * Dt);
        protected override Vector2 IdleDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, 20f * Dt);

        protected override Color TintColor(float now) =>
            state == State.Lock ? Blink(now, new Color(1f, 0.3f, 0.3f)) : baseColor;
    }
}
