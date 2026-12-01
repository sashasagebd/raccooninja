using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// WOODPECKER SENTINEL (Canopy floor 2+, Dec 2026). A fight on its own that works the room: it clings to walls and
    /// changes the arena as it fights.
    /// <list type="bullet">
    /// <item><b>Splinter burst</b> (red): hammers its wall and sprays a fan of splinters at you (can't be parried).</item>
    /// <item><b>Swoop</b> (yellow): lets go and swoops through where you are to the far side. Parryable → stunned, falls.</item>
    /// <item><b>Drill-down</b> (red): you're below it: it flies over you and drills straight down, through planks, smashing
    /// Crumbling Bark and flipping Flip-Leaves on the way. Its beak sticks in the floor afterwards: the big opening.</item>
    /// </list>
    /// Clinging to a wall it's open to hits and pogos. It never stands: between moves it flies to the nearest wall.
    /// </summary>
    public class EnemyWoodpecker : EnemyBase, IParryable
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override int ThreatCost => 4;
        public override int MaxPerRoom => 1;

        private enum State { FlyToWall, Cling, HammerTell, SwoopTell, Swoop, Hover, DrillTell, Drill, Stuck, Stunned }

        [Header("Flight")]
        [SerializeField] private float flySpeed = 7f;
        [SerializeField] private float detectRange = 13f;
        [Tooltip("Clings this long between moves (random in the range): the window to hit or pogo it.")]
        [SerializeField] private Vector2 clingTime = new(0.9f, 1.4f);

        [Header("Splinter burst")]
        [SerializeField] private float hammerTell = 0.6f;
        [SerializeField] private int splinters = 5;
        [SerializeField] private float splinterSpread = 50f;
        [SerializeField] private ProjectileSettings splinter = new()
        {
            damage = 1, knockback = 7f, speed = 8.5f, gravity = 0f, lifetime = 2.6f, radius = 0.18f, length = 2.2f,
            unblockable = true, color = new Color(0.78f, 0.6f, 0.38f),
        };

        [Header("Swoop")]
        [SerializeField] private float swoopTell = 0.45f;
        [SerializeField] private float swoopSpeed = 13f;
        [SerializeField] private float swoopMaxTime = 1.4f;
        [SerializeField, Range(0f, 1f)] private float swoopChance = 0.45f;

        [Header("Drill-down")]
        [SerializeField] private float hoverHeight = 4.5f;
        [SerializeField] private float drillTell = 0.5f;
        [SerializeField] private float drillSpeed = 13f;
        [SerializeField] private float stuckTime = 1.2f;
        [SerializeField] private float drillCooldown = 4f;

        [Header("Hits")]
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockback = 11f;
        [SerializeField] private float parryStun = 1.4f;

        [Header("Colors")]
        [SerializeField] private Color parryTell = new(1f, 0.95f, 0.55f);
        [SerializeField] private Color redTell = new(1f, 0.15f, 0.15f);

        private State state = State.FlyToWall;
        private float stateUntil, nextDrillAt;
        private Vector2 wallSpot, dir;
        private int wallSide; // which side the wall is on (-1 left, 1 right); 0 = none found
        private EnemyHitbox swoopBox, drillBox;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool IsAttackHitbox(EnemyHitbox h) => h == swoopBox || h == drillBox;
        public override bool IsImmobilized => state == State.Stunned || state == State.Stuck || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;
        protected override bool ContactDamageActive => base.ContactDamageActive && state != State.Swoop && state != State.Drill;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f;
            Vector2 size = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size : new Vector2(0.8f, 1f);
            swoopBox = NewAttackHitbox("SwoopHitbox", size + Vector2.one * 0.3f, Vector2.zero, true, damage, knockback);
            drillBox = NewAttackHitbox("DrillHitbox", new Vector2(size.x + 0.2f, size.y + 0.6f), new Vector2(0f, -0.3f), false, damage, knockback);
        }

        protected override void Start()
        {
            base.Start();
            PassThroughPlanks();
            PickWall();
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            Vector2 pos = transform.position;
            switch (state)
            {
                case State.FlyToWall:
                    if (wallSide == 0) { PickWall(); if (wallSide == 0) { v = FlyTo(v, pos, flySpeed, 30f); break; } }
                    v = FlyTo(v, wallSpot, flySpeed, 30f);
                    if (Vector2.Distance(pos, wallSpot) < 0.25f || FlyStuck)
                    {
                        Face(-wallSide); // back to the wall, facing the room
                        Enter(State.Cling, Random.Range(clingTime.x, clingTime.y));
                    }
                    break;

                case State.Cling:
                    v = Vector2.zero;
                    if (!player || !IsAlerted) { stateUntil = now + 0.5f; break; }
                    if (now < stateUntil) break;
                    if (!AttackTokens.TryRanged(this)) { stateUntil = now + 0.3f; break; }
                    if (now >= nextDrillAt && PlayerBelowOpen(pos))
                        Enter(State.Hover, 1.2f);
                    else if (Random.value < swoopChance && DistanceToPlayer < 11f)
                        Enter(State.SwoopTell, ReactionDelay(swoopTell));
                    else
                        Enter(State.HammerTell, ReactionDelay(hammerTell));
                    break;

                case State.HammerTell:
                    v = Vector2.zero;
                    if (body) body.transform.localPosition = new Vector3(Mathf.Sin(now * 60f) * 0.04f, 0f, 0f);
                    if (now >= stateUntil)
                    {
                        if (body) body.transform.localPosition = Vector3.zero;
                        Splinters();
                        Enter(State.Cling, Random.Range(clingTime.x, clingTime.y));
                    }
                    break;

                case State.SwoopTell:
                    v = Vector2.zero;
                    if (now >= stateUntil)
                    {
                        Vector2 to = player ? PlayerCenter - pos : new Vector2(-wallSide, 0f);
                        dir = to.sqrMagnitude > 0.01f ? to.normalized : new Vector2(-wallSide, 0f);
                        if (Mathf.Abs(dir.x) > 0.05f) Face(dir.x > 0 ? 1 : -1);
                        swoopBox.SetActive(true);
                        Enter(State.Swoop, swoopMaxTime);
                        Sound("dash", 0.8f, 1.1f);
                    }
                    break;

                case State.Swoop:
                    v = dir * swoopSpeed;
                    if (now >= stateUntil || SolidAhead(pos, dir, BodyHalf.x + 0.3f))
                    {
                        swoopBox.SetActive(false);
                        PickWall();
                        Enter(State.FlyToWall, 0f);
                    }
                    break;

                case State.Hover:
                {
                    Vector2 above = player ? FreeSpotNear(new Vector2(player.position.x, PlayerCenter.y + hoverHeight)) : pos;
                    v = FlyTo(v, above, flySpeed * 1.2f, 40f);
                    if (Vector2.Distance(pos, above) < 0.4f || now >= stateUntil)
                        Enter(State.DrillTell, ReactionDelay(drillTell));
                    break;
                }

                case State.DrillTell:
                    v = Vector2.zero;
                    if (body) body.transform.localPosition = new Vector3(0f, Mathf.Sin(now * 50f) * 0.05f, 0f);
                    if (now >= stateUntil)
                    {
                        if (body) body.transform.localPosition = Vector3.zero;
                        drillBox.SetActive(true);
                        Enter(State.Drill, 2f);
                        Sound("charge", 0.8f, 1.4f);
                    }
                    break;

                case State.Drill:
                    v = Vector2.down * drillSpeed;
                    SmashBlocks();
                    if (now >= stateUntil || SolidAhead(pos, Vector2.down, BodyHalf.y + 0.15f))
                    {
                        drillBox.SetActive(false);
                        v = Vector2.zero;
                        nextDrillAt = now + drillCooldown;
                        CameraShake.Add(0.15f);
                        Sound("bonk", 1f, 0.6f);
                        Enter(State.Stuck, stuckTime); // beak in the floor: the opening
                    }
                    break;

                case State.Stuck:
                    v = Vector2.zero;
                    if (now >= stateUntil) { ReleaseAttackToken(); PickWall(); Enter(State.FlyToWall, 0f); }
                    break;

                case State.Stunned:
                    v = Vector2.MoveTowards(v, new Vector2(0f, -3f), 12f * Dt); // drops, wings limp
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        PickWall();
                        Enter(State.FlyToWall, 0f);
                    }
                    break;
            }
            return v;
        }

        /// <summary>You're below it (on anything) with nothing solid between: a drill can reach you.</summary>
        private bool PlayerBelowOpen(Vector2 pos)
        {
            if (!player) return false;
            Vector2 p = PlayerCenter;
            if (p.y > pos.y - 1.5f || Mathf.Abs(p.x - pos.x) > 9f) return false;
            // the column over you must be clear of solids (planks are fine) so it can get above you
            Vector2 top = new(p.x, p.y + hoverHeight);
            return !SolidBetween(p, top);
        }

        private bool SolidBetween(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            foreach (var h in Physics2D.RaycastAll(a, d.normalized, d.magnitude, groundMask))
                if (h.collider && !h.collider.usedByEffector) return true;
            return false;
        }

        private bool SolidAhead(Vector2 from, Vector2 d, float dist)
        {
            foreach (var h in Physics2D.RaycastAll(from, d, dist, groundMask))
                if (h.collider && !h.collider.usedByEffector && !h.collider.GetComponent<FlipLeaf>() &&
                    !(h.collider.GetComponent<CrumbleBlock>() && state == State.Drill)) return true;
            return false;
        }

        /// <summary>The drill smashes Crumbling Bark and flips Flip-Leaves it passes through.</summary>
        private void SmashBlocks()
        {
            if (!bodyCollider) return;
            Bounds b = bodyCollider.bounds;
            foreach (var c in Physics2D.OverlapBoxAll(b.center + Vector3.down * 0.4f, b.size, 0f, groundMask))
            {
                if (!c) continue;
                if (c.TryGetComponent(out CrumbleBlock cb)) cb.Smash();
                else if (c.TryGetComponent(out FlipLeaf fl)) fl.Flip();
            }
        }

        /// <summary>The nearest wall left or right at its height (planks don't count).</summary>
        private void PickWall()
        {
            wallSide = 0;
            Vector2 pos = transform.position;
            float best = float.MaxValue;
            foreach (int side in new[] { -1, 1 })
                foreach (var h in Physics2D.RaycastAll(pos, new Vector2(side, 0f), 16f, groundMask))
                {
                    if (!h.collider || h.collider.usedByEffector || h.collider == bodyCollider) continue;
                    if (h.distance < best)
                    {
                        best = h.distance;
                        wallSide = side;
                        wallSpot = FreeSpotNear(h.point + h.normal * (BodyHalf.x + 0.05f));
                    }
                    break;
                }
        }

        private void Splinters()
        {
            if (!player) return;
            Vector2 from = (Vector2)transform.position + new Vector2(facing * 0.4f, 0.1f);
            Vector2 aim = (PlayerCenter - from).normalized;
            for (int i = 0; i < splinters; i++)
            {
                float t = splinters == 1 ? 0.5f : i / (float)(splinters - 1);
                Vector2 d = Quaternion.Euler(0, 0, Mathf.Lerp(-splinterSpread, splinterSpread, t) * 0.5f) * aim;
                EnemyProjectile.Spawn(from, d, splinter, by: name);
            }
            Sound("bonk", 0.9f, 1.4f);
            CameraShake.Add(0.06f);
        }

        private void Stun(float duration, float multiplier)
        {
            swoopBox.SetActive(false);
            drillBox.SetActive(false);
            ReleaseAttackToken();
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, 2f);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.Cling: PlayAnim("cling"); break;
                case State.HammerTell: PlayAnim("hammer"); Sound("telegraph", 0.8f, 0.9f); break;
                case State.SwoopTell: PlayAnim("cling", 0f); Sound("telegraph", 0.8f, 1.3f); break;
                case State.DrillTell: PlayAnim("drill", 0f); Sound("telegraph_heavy", 0.8f, 1.2f); break;
                case State.Drill: PlayAnim("drill", 0f); break;
                case State.Stuck: case State.Stunned: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break; // flying (loops)
            }
        }

        // flying: knockback in any direction (not while it's committed to a dive or stuck in the floor)
        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (state is State.Cling or State.Stuck or State.Drill or State.Swoop or State.HammerTell) return; // braced
            Vector2 away = (Vector2)transform.position - info.SourcePosition;
            rb.linearVelocity = (away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up) * kb;
            StartKnockback();
        }

        protected override Vector2 KnockbackDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, knockbackDrag * Dt);
        protected override Vector2 IdleDecel(Vector2 v) => Vector2.MoveTowards(v, Vector2.zero, 20f * Dt);

        protected override void OnAIDisabled()
        {
            swoopBox.SetActive(false);
            drillBox.SetActive(false);
            ReleaseAttackToken();
        }

        protected override Color TintColor(float now) => state switch
        {
            State.SwoopTell => Blink(now, parryTell),
            State.Swoop => parryTell,
            State.HammerTell or State.DrillTell => Blink(now, redTell),
            State.Drill => redTell,
            State.Stunned => staggerTint,
            _ => baseColor,
        };
    }
}
