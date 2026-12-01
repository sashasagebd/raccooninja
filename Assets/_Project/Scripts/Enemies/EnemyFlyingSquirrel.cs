using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// FLYING SQUIRREL (Canopy floor 3+, Nov 29). Runs to the nearest wall and scampers up it to about
    /// <see cref="clingHeight"/> above you, clings there watching you, then flashes YELLOW (parryable) and glides down at
    /// you in a straight diagonal swoop. It lands, shakes off, and heads for a wall again.
    /// <para>Parry the swoop: 1.2 s stun, ×2 damage. A hit knocks it off its wall. No wall nearby: it just chases you.</para>
    /// <para>Dec 2026: the glide <b>passes through walls</b> (it doesn't need to see you to launch): it ignores solids until
    /// it has flown past where you were, then stops at the next surface (never outside its room; if it ends inside a
    /// wall it backs out along its path). The whole glide blinks yellow and is parryable.</para>
    /// </summary>
    public class EnemyFlyingSquirrel : EnemyBase, IParryable
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Floor;
        public override EnemyRole Role => EnemyRole.Melee;
        public override int ThreatCost => 3;
        public override float MinSpawnWidth => 2f;

        private enum State { Run, Climb, Cling, Windup, Swoop, Recover }

        [SerializeField] private float runSpeed = 5f;
        [SerializeField] private float climbSpeed = 6f;
        [Tooltip("Climbs to about this high above you before clinging.")]
        [SerializeField] private float clingHeight = 4f;
        [SerializeField] private Vector2 clingTime = new(0.7f, 1.3f);
        [SerializeField] private float windupTime = 0.45f;
        [SerializeField] private float swoopSpeed = 13f;
        [SerializeField] private float maxSwoopTime = 1.2f;
        [SerializeField] private float recoverTime = 0.7f;
        [SerializeField] private float wallSearchRange = 14f;
        [SerializeField] private float gravity = 3f;
        [SerializeField] private int swoopDamage = 1;
        [SerializeField] private float swoopKnockback = 10f;
        [SerializeField] private float parryStagger = 1.2f;
        [SerializeField] private Color swoopTell = new(1f, 0.95f, 0.6f); // parryable (yellow), like the Ronin Rat

        private State state = State.Run;
        private float stateUntil;
        private int wallSide;           // the wall it's heading to / on: -1 left, 1 right, 0 none
        private Vector2 swoopDir, swoopStart;
        private float swoopReach;       // distance to where you were at launch: solids are ignored until it's past this
        private EnemyHitbox swoopHitbox;
        private readonly Collider2D[] wallHits = new Collider2D[4];

        protected override void Awake()
        {
            base.Awake();
            var go = new GameObject("SwoopHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            var body = GetComponent<BoxCollider2D>();
            box.size = (body ? body.size : new Vector2(1f, 0.7f)) + new Vector2(0.5f, 0.4f);
            box.offset = body ? body.offset : Vector2.zero;
            swoopHitbox = go.AddComponent<EnemyHitbox>();
            swoopHitbox.Parryable = true;
            swoopHitbox.Damage = swoopDamage;
            swoopHitbox.Knockback = swoopKnockback;
            swoopHitbox.SetActive(false);
        }

        // during the swoop the (parryable) swoop hitbox does the hurting, not plain contact
        protected override bool ContactDamageActive => base.ContactDamageActive && state != State.Swoop;

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Run:
                    SetFlying(false);
                    if (wallSide == 0) wallSide = NearestWall();
                    if (wallSide == 0)
                    {
                        // nowhere to climb: chase on foot
                        if (player) v = WalkToward(v, player.position.x, runSpeed * 0.8f);
                        PlayAnim("run");
                        break;
                    }
                    Face(wallSide);
                    PlayAnim("run");
                    if (TouchingWall(wallSide) && TallWall(wallSide)) { state = State.Climb; break; }
                    v.x = IsGrounded || Mathf.Abs(v.y) < 0.1f ? wallSide * runSpeed : v.x;
                    break;

                case State.Climb:
                {
                    SetFlying(true);
                    Face(wallSide);
                    PlayAnim("climb");
                    bool wallLeft = TouchingWall(wallSide);
                    bool ceiling = Physics2D.Raycast(transform.position, Vector2.up, 1f, groundMask);
                    float targetY = player ? player.position.y + clingHeight : transform.position.y + 3f;
                    if (!wallLeft || ceiling || transform.position.y >= targetY)
                    {
                        state = State.Cling;
                        stateUntil = now + Random.Range(clingTime.x, clingTime.y);
                        v = Vector2.zero;
                        break;
                    }
                    v = new Vector2(wallSide * 1.5f, climbSpeed); // pressed into the wall, going up
                    break;
                }

                case State.Cling:
                    SetFlying(true);
                    v = new Vector2(TouchingWall(wallSide) ? wallSide * 0.5f : 0f, 0f);
                    if (player) FacePlayer();
                    PlayAnim("cling");
                    if (now >= stateUntil && player && IsAlerted && DistanceToPlayer < 14f) // walls don't stop the glide
                    {
                        state = State.Windup;
                        stateUntil = now + windupTime * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f);
                        Sound("telegraph");
                    }
                    break;

                case State.Windup:
                    SetFlying(true);
                    v = Vector2.zero;
                    if (player) FacePlayer();
                    PlayAnim("windup");
                    if (now >= stateUntil)
                    {
                        Vector2 to = player ? (Vector2)player.position + Vector2.up * 0.4f - (Vector2)transform.position : new Vector2(facing, -1f);
                        if (to.y > -0.5f) to.y = -0.5f; // always a downward glide
                        swoopDir = to.normalized;
                        swoopStart = transform.position;
                        swoopReach = to.magnitude;
                        state = State.Swoop;
                        stateUntil = now + maxSwoopTime;
                        swoopHitbox.SetActive(true);
                        SetGhost(true);
                        Sound("dash", 0.8f, 1.3f);
                    }
                    break;

                case State.Swoop:
                    SetFlying(true);
                    v = swoopDir * swoopSpeed;
                    Face(swoopDir.x >= 0f ? 1 : -1);
                    PlayAnim("glide");
                    {
                        Vector2 pos = transform.position;
                        bool past = Vector2.Dot(pos - swoopStart, swoopDir) >= swoopReach;
                        bool inside = InsideSolid();
                        // after passing you, it stops at the first surface it meets in open air
                        bool hitSurface = past && !inside &&
                                          Physics2D.OverlapCircle(pos + swoopDir * 0.6f, 0.25f, SolidMask);
                        bool leavingRoom = room && !room.Bounds.Contains(pos + swoopDir * 1.2f);
                        bool timeUp = now >= stateUntil && !inside;
                        if (hitSurface || leavingRoom || timeUp || now >= stateUntil + 0.8f)
                        {
                            EndGlide();
                            state = State.Recover;
                            stateUntil = now + recoverTime;
                            v *= 0.2f;
                        }
                    }
                    break;

                case State.Recover:
                    SetFlying(false);
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    PlayAnim("idle");
                    if (now >= stateUntil) { wallSide = 0; state = State.Run; }
                    break;
            }
            return v;
        }

        private void SetFlying(bool flying) => rb.gravityScale = flying ? 0f : gravity;

        private int SolidMask => standMask & ~LayerMask.GetMask("Enemy"); // walls, floors and solid ramps

        /// <summary>Glide through walls: kinematic (no collisions with the level) while gliding.</summary>
        private void SetGhost(bool on)
        {
            rb.bodyType = on ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
            if (!on) rb.gravityScale = 0f; // SetFlying decides next
        }

        private bool InsideSolid()
        {
            if (bodyCollider == null) return false;
            Bounds b = bodyCollider.bounds;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = SolidMask, useTriggers = false };
            int n = Physics2D.OverlapBox(b.center, b.size * 0.9f, 0f, filter, wallHits);
            for (int i = 0; i < n; i++) if (wallHits[i] && !wallHits[i].usedByEffector) return true;
            return false;
        }

        /// <summary>Stop gliding; if it's inside a wall, back out along the glide (it came through open air at the start).</summary>
        private void EndGlide()
        {
            swoopHitbox.SetActive(false);
            if (rb.bodyType != RigidbodyType2D.Kinematic) return;
            Vector2 pos = transform.position;
            for (int i = 0; i < 40 && InsideSolid() && Vector2.Dot(pos - swoopStart, swoopDir) > 0f; i++)
            {
                pos -= swoopDir * 0.25f;
                transform.position = pos;
                rb.position = pos;
                Physics2D.SyncTransforms();
            }
            if (InsideSolid()) { transform.position = swoopStart; rb.position = swoopStart; }
            SetGhost(false);
        }

        /// <summary>The side with the closest climbable wall (not a jump-through plank), or 0.</summary>
        private int NearestWall()
        {
            float best = wallSearchRange;
            int side = 0;
            foreach (int dir in new[] { -1, 1 })
            {
                var hit = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.2f, Vector2.right * dir, wallSearchRange, groundMask);
                if (!hit || hit.collider.usedByEffector) continue;
                // a wall worth climbing: solid at least 2 tiles up
                if (!Physics2D.Raycast(hit.point - Vector2.right * dir * 0.2f + Vector2.up * 2f, Vector2.right * dir, 0.6f, groundMask)) continue;
                if (hit.distance < best) { best = hit.distance; side = dir; }
            }
            return side;
        }

        /// <summary>The wall beside it goes at least 2 tiles up (not a stump on the way).</summary>
        private bool TallWall(int dir) =>
            Physics2D.Raycast((Vector2)transform.position + Vector2.up * 2f, Vector2.right * dir, (bodyCollider ? bodyCollider.bounds.extents.x : 0.5f) + 0.4f, groundMask);

        private bool TouchingWall(int dir)
        {
            if (dir == 0 || bodyCollider == null) return false;
            Bounds b = bodyCollider.bounds;
            var center = new Vector2(b.center.x + dir * (b.extents.x + 0.08f), b.center.y);
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false };
            int n = Physics2D.OverlapBox(center, new Vector2(0.12f, b.size.y * 0.7f), 0f, filter, wallHits);
            for (int i = 0; i < n; i++) if (wallHits[i] && !wallHits[i].usedByEffector) return true;
            return false;
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            EndGlide();
            state = State.Recover;
            stateUntil = Time.time + parryStagger;
            SetFlying(false);
            Stagger(parryStagger, 2f);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 5f, 3f);
        }

        // a hit knocks it off its wall
        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            EndGlide();
            SetFlying(false);
            if (state != State.Recover) { state = State.Recover; stateUntil = Time.time + 0.4f; }
            base.ApplyKnockback(info, kb);
        }

        protected override void OnStaggered()
        {
            EndGlide();
            SetFlying(false);
        }

        protected override void OnAIDisabled()
        {
            EndGlide();
            SetFlying(false);
            state = State.Run;
            wallSide = 0;
        }

        // the wind-up and the whole glide blink yellow: all of it is parryable
        protected override Color TintColor(float now) => state is State.Windup or State.Swoop ? Blink(now, swoopTell) : baseColor;
    }
}
