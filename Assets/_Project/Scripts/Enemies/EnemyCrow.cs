using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CROW BOMBER (Canopy, Trunk outcrops). Flies above the player and drops acorn bombs after a
    /// red-blink telegraph. Bombs explode on the ground or on contact (unparryable): dash out of the
    /// blast. You can also pogo off a bomb to pop it. No gravity, so knockback pushes it in any direction.
    /// <para>Dive (Dec 2026, from the enemy review): after every 2–3 bombs it swoops down at you once (<b>yellow</b> tell,
    /// parryable → stunned and sinking, ×2 damage), then climbs back up. It's in reach for a moment each cycle.</para>
    /// </summary>
    public class EnemyCrow : EnemyBase, IParryable
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override EnemyRole Role => EnemyRole.Ranged;

        private enum State { Patrol, Track, Windup, DiveTell, Dive, Climb, Stunned }

        [Header("Flight")]
        [SerializeField] private float flySpeed = 5f;
        [SerializeField] private float acceleration = 14f;
        [Tooltip("Height above the player it tries to hover at.")]
        [SerializeField] private float hoverHeight = 4.5f;
        [Tooltip("Stays at least this far below any ceiling above the player.")]
        [SerializeField] private float ceilingMargin = 1.2f;
        [SerializeField] private float patrolRange = 4f;
        [SerializeField] private float patrolHeight = 3.5f;
        [SerializeField] private float detectRange = 12f;

        [Header("Bombing")]
        [SerializeField] private float dropInterval = 1.8f;
        [SerializeField] private float windupTime = 0.45f;
        [Tooltip("Drops once it's within this horizontal distance of the player.")]
        [SerializeField] private float dropAlignTolerance = 0.8f;
        [SerializeField] private ProjectileSettings bomb = ProjectileSettings.AcornBomb;

        [Header("Dive (Dec 2026)")]
        [Tooltip("Dives after this many bombs (random in the range, rolled again after each dive).")]
        [SerializeField] private Vector2Int bombsBeforeDive = new(2, 3);
        [SerializeField] private float diveTell = 0.45f;
        [SerializeField] private float diveSpeed = 12f;
        [SerializeField] private float diveMaxTime = 0.6f;
        [Tooltip("Flies on this far past where you were, so a dodge is a dodge.")]
        [SerializeField] private float diveOvershoot = 1.5f;
        [SerializeField] private float climbTime = 0.8f;
        [SerializeField] private int diveDamage = 1;
        [SerializeField] private float diveKnockback = 10f;
        [SerializeField] private float parryStun = 1.3f;
        [SerializeField] private Color diveTellColor = new(1f, 0.95f, 0.5f);

        [Header("Colors")]
        [SerializeField] private Color dropTell = new(1f, 0.15f, 0.15f);

        private State state = State.Patrol;
        private float stateUntil;
        private float nextDrop;
        private Vector2 home;
        private int patrolDir = 1;
        private Vector2 hoverSpot;
        private float hoverRepickAt;
        private bool hasHoverSpot;
        private int bombsLeftBeforeDive = -1;
        private Vector2 diveFrom, diveDir;
        private float diveLength;
        private EnemyHitbox diveHitbox;

        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == diveHitbox;
        // while diving the (parryable) dive hitbox replaces the unparryable body contact
        protected override bool ContactDamageActive => base.ContactDamageActive && state != State.Dive;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // projectile attacker: not limited by the melee attack slots (the dive takes one)
            rb.gravityScale = 0f;
            var go = new GameObject("DiveHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            Vector2 size = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size : new Vector2(0.9f, 0.6f);
            go.AddComponent<BoxCollider2D>().size = size + Vector2.one * 0.3f;
            diveHitbox = go.AddComponent<EnemyHitbox>();
            diveHitbox.Parryable = true;
            diveHitbox.Damage = diveDamage;
            diveHitbox.Knockback = diveKnockback;
            diveHitbox.SetActive(false);
        }

        private void RollBombsBeforeDive() =>
            bombsLeftBeforeDive = Random.Range(bombsBeforeDive.x, Mathf.Max(bombsBeforeDive.x, bombsBeforeDive.y) + 1);

        protected override void Start()
        {
            base.Start();
            home = transform.position;
            PassThroughPlanks();
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            Vector2 pos = transform.position;
            Vector2 goal;
            bool sees = player && (DistanceToPlayer < detectRange || IsAlerted);

            switch (state)
            {
                case State.Patrol:
                    if (sees) { state = State.Track; goto case State.Track; }
                    float px = home.x + patrolDir * patrolRange;
                    if (Mathf.Abs(pos.x - px) < 0.3f || WallAhead(1f)) patrolDir = -patrolDir;
                    goal = FreeSpotNear(new Vector2(home.x + patrolDir * patrolRange, home.y + patrolHeight));
                    break;

                case State.Track:
                    if (!player || (!IsAlerted && DistanceToPlayer > detectRange * 1.5f)) { state = State.Patrol; goal = pos; break; }
                    if (bombsLeftBeforeDive < 0) RollBombsBeforeDive();
                    if (bombsLeftBeforeDive == 0 && now >= nextDrop && FlyLineClear(pos, PlayerCenter) && TryTakeAttackToken())
                    {
                        state = State.DiveTell;
                        stateUntil = now + diveTell * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f);
                        Sound("telegraph", 0.8f, 1.3f);
                        goal = pos;
                        break;
                    }
                    goal = HoverSpot(now);
                    if (now >= nextDrop && Mathf.Abs(player.position.x - pos.x) < dropAlignTolerance && DropClear(pos) &&
                        AttackTokens.TryRanged(this))
                    {
                        state = State.Windup;
                        stateUntil = now + windupTime;
                        Sound("telegraph");
                    }
                    break;

                case State.Windup:
                    goal = pos; // hover in place while telegraphing
                    if (now >= stateUntil)
                    {
                        DropBomb(v);
                        nextDrop = now + dropInterval;
                        state = State.Track;
                        if (bombsLeftBeforeDive > 0) bombsLeftBeforeDive--;
                    }
                    break;

                case State.DiveTell:
                    goal = pos + Vector2.up * 0.6f; // rears up
                    if (player) FaceDir(PlayerCenter.x - pos.x);
                    if (now >= stateUntil)
                    {
                        Vector2 to = PlayerCenter - pos;
                        diveDir = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.down;
                        diveFrom = pos;
                        diveLength = to.magnitude + diveOvershoot;
                        diveHitbox.SetActive(true);
                        state = State.Dive;
                        stateUntil = now + diveMaxTime;
                        Sound("dash", 0.8f, 1.2f);
                    }
                    break;

                case State.Dive:
                {
                    // straight line at the spot you were in; stops at a solid, when it's gone far enough, or timed out
                    bool done = now >= stateUntil || Vector2.Distance(diveFrom, pos) >= diveLength || SolidAhead(pos, diveDir, 0.6f);
                    if (done) { EndDive(now); goal = pos; v = Vector2.zero; break; }
                    PlayAnim("drop");
                    if (Mathf.Abs(diveDir.x) > 0.05f) Face(diveDir.x > 0 ? 1 : -1);
                    return diveDir * diveSpeed;
                }

                case State.Climb:
                    goal = player ? HoverSpot(now) : pos;
                    if (now >= stateUntil) state = State.Track;
                    break;

                case State.Stunned:
                    PlayAnim("idle");
                    if (now >= stateUntil) { health.IncomingDamageMultiplier = 1f; state = State.Climb; stateUntil = now + climbTime; }
                    return Vector2.MoveTowards(v, new Vector2(0f, -1.5f), 10f * Dt); // sinks: in reach

                default:
                    goal = pos;
                    break;
            }

            PlayAnim(state == State.Windup ? "drop" : "idle"); // legs open, bomb ready
            v = FlyTo(v, goal, flySpeed, acceleration);
            if (Mathf.Abs(v.x) > 0.2f) Face(v.x > 0 ? 1 : -1);
            return v;
        }

        /// <summary>A bomb dropped from here would reach you (no platform in between).</summary>
        private bool DropClear(Vector2 from) =>
            player && ShotClear(from + Vector2.down * 0.5f, new Vector2(from.x, player.position.y + 0.6f));

        /// <summary>
        /// Nov 30: the best spot to bomb from, re-picked twice a second (or when stuck): above you with a clear drop to you,
        /// the body fitting there, reachable, preferring right overhead at hover height and close to where it already is.
        /// </summary>
        private Vector2 HoverSpot(float now)
        {
            if (hasHoverSpot && now < hoverRepickAt && !FlyStuck) return hoverSpot;
            hoverRepickAt = now + 0.5f;
            FlyGrid g = FlyNav;
            if (g == null) { hasHoverSpot = true; return hoverSpot = HoverPoint(); }
            Vector2 pos = transform.position, p = player.position;
            int[] field = g.CostField(pos.x, pos.y);
            float best = float.MaxValue;
            Vector2 pick = default;
            for (float h = hoverHeight; h >= 2f; h -= 0.75f)
            for (int i = 0; i < 7; i++)
            {
                float dx = i == 0 ? 0f : ((i + 1) / 2) * 0.75f * (i % 2 == 0 ? -1f : 1f);
                var c = new Vector2(p.x + dx, p.y + h);
                if (!g.IsFree(c.x, c.y) || !DropClear(c)) continue;
                int cost = g.CostAt(field, c.x, c.y);
                if (cost < 0) continue;
                float score = Mathf.Abs(dx) * 1.2f + (hoverHeight - h) * 0.6f + cost * 0.01f;
                if (hasHoverSpot && Vector2.Distance(c, hoverSpot) < 1f) score -= 0.8f; // keep its spot (no jitter)
                if (score < best) { best = score; pick = c; }
            }
            hasHoverSpot = true;
            // nowhere above you is clear (you're under a platform): wait beside it, as close as it can get
            hoverSpot = best < float.MaxValue ? pick : FreeSpotNear(HoverPoint());
            return hoverSpot;
        }

        /// <summary>Above the player, clamped under the ceiling.</summary>
        private Vector2 HoverPoint()
        {
            Vector2 p = player.position;
            float y = p.y + hoverHeight;
            RaycastHit2D ceiling = Physics2D.Raycast(p, Vector2.up, hoverHeight + ceilingMargin + 1f, groundMask);
            if (ceiling) y = Mathf.Min(y, ceiling.point.y - ceilingMargin);
            return new Vector2(p.x, Mathf.Max(y, p.y + 2f));
        }

        /// <summary>A wall, floor or platform within <paramref name="dist"/> (jump-through planks don't count: it flies through them).</summary>
        private bool SolidAhead(Vector2 from, Vector2 dir, float dist)
        {
            foreach (var h in Physics2D.RaycastAll(from, dir, dist, groundMask))
                if (h.collider && !h.collider.usedByEffector) return true;
            return false;
        }

        private void FaceDir(float x) { if (Mathf.Abs(x) > 0.05f) Face(x > 0 ? 1 : -1); }

        private void EndDive(float now)
        {
            diveHitbox.SetActive(false);
            ReleaseAttackToken();
            RollBombsBeforeDive();
            nextDrop = Mathf.Max(nextDrop, now + dropInterval);
            state = State.Climb;
            stateUntil = now + climbTime;
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            diveHitbox.SetActive(false);
            ReleaseAttackToken();
            RollBombsBeforeDive();
            state = State.Stunned;
            stateUntil = Time.time + parryStun;
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, 2f);
            Vector2 away = ((Vector2)transform.position - (Vector2)parrier.transform.position).normalized;
            rb.linearVelocity = away * 4f;
        }

        private void DropBomb(Vector2 v)
        {
            Vector2 spawn = (Vector2)transform.position + Vector2.down * 0.5f;
            var dir = new Vector2(v.x * 0.15f, -1f);
            EnemyProjectile.Spawn(spawn, dir, bomb, by: name);
            Sound("bomb_drop");
        }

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

        protected override void OnAIDisabled() => CancelAttacks();

        protected override void OnStaggered() => CancelAttacks(); // cancel the drop or the dive

        private void CancelAttacks()
        {
            if (state == State.Windup) state = State.Track;
            if (state == State.DiveTell || state == State.Dive)
            {
                diveHitbox.SetActive(false);
                ReleaseAttackToken();
                RollBombsBeforeDive();
                state = State.Track;
            }
        }

        protected override Color TintColor(float now) => state switch
        {
            State.Windup => Blink(now, dropTell),
            State.DiveTell => Blink(now, diveTellColor),
            State.Dive => diveTellColor,
            State.Stunned => staggerTint,
            _ => baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectRange);
        }
    }
}
