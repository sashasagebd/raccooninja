using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// <b>Boss 1: The Nest Mother</b> (decided Nov 30). A huge bird whose eggs you came to steal. She drops into a plain 2×2
    /// arena and rotates three moves, never the same one twice in a row, walking toward a good distance from you between them:
    /// <list type="bullet">
    /// <item><b>Feather Spray</b>: hops to the side away from you, then fires walls of feathers across the room. A low wall
    /// (jump it) or a high wall (stay on the ground under it); each wall hangs still and blinks for a moment first. Phase 2
    /// adds an aimed fan (move into a gap). Unparryable. She pants afterwards (opening).</item>
    /// <item><b>Pounce</b>: crouches (red blink) and leaps at where you are, with a shadow showing where she'll land. The landing
    /// shockwave hits the floor out to <see cref="shockRange"/> either side (unparryable): be in the air, or far away.
    /// Her beak sticks in the floor afterwards: the big opening (no contact damage). Phase 2 pounces twice.</item>
    /// <item><b>Tracking Bombs</b> (Dec 1: 3 yellow, both phases): screeches and launches 3 slow homing orbs. Parry one
    /// (white rim) and it flies back at her for 3× your slash and staggers her, and <b>the others break</b> (the rest of the
    /// volley isn't fired). Red orbs (pogo or jump off them) are built but unused for now (<see cref="redOrbs"/>).</item>
    /// <item><b>Dash Slash</b> (Dec 1): a quick white glint and blink (0.38 s, parryable yellow-white), then she slashes
    /// across the screen at <see cref="dashSpeed"/>, through you and well past. Built to catch you the first time and be
    /// learnable after: the glint and its sound are always the same. Parry it and she reels (long stagger); she passes
    /// through your body (no shove, no contact damage) so only the slash itself can hit. Phase 2 dashes back again.</item>
    /// </list>
    /// Below half health she rages (phase 2): faster tells, shorter openings, chained moves, more orbs. Immovable; only a
    /// reflected orb staggers her (items that stagger have a cooldown on her).
    /// </summary>
    public class EnemyNestMother : EnemyBase, IParryable
    {
        public override bool IsBoss => true;
        [Header("Boss")]
        [SerializeField] private string bossName = "The Nest Mother";
        [SerializeField] private float walkSpeed = 4f;
        [Tooltip("Speed multiplier for tells and gaps in phase 2 (below half health).")]
        [SerializeField] private float phase2Speed = 1.25f;

        [Header("Feather Spray")]
        [SerializeField] private float sprayTell = 0.55f;
        [SerializeField] private float volleyGap = 1.05f;
        [Tooltip("How long each feather wall hangs still (blinking) before it flies.")]
        [SerializeField] private float wallWarning = 0.45f;
        [SerializeField] private float pantTime = 1.1f;
        [SerializeField] private ProjectileSettings feather = ProjectileSettings.Feather;

        [Header("Pounce")]
        [SerializeField] private float pounceTell = 0.7f;
        [SerializeField] private float pounceApex = 6f;
        [Tooltip("The landing shockwave reaches this far either side of her, along the floor.")]
        [SerializeField] private float shockRange = 4.5f;
        [SerializeField] private float shockKnockback = 13f;
        [SerializeField] private float stuckTime = 1.25f;

        [Header("Tracking Orbs")]
        [SerializeField] private float orbTell = 0.5f;
        [SerializeField] private float orbInterval = 0.4f;
        [SerializeField] private ProjectileSettings yellowOrb = ProjectileSettings.YellowOrb;
        [SerializeField] private ProjectileSettings redOrb = ProjectileSettings.RedOrb;
        [SerializeField] private float reflectStagger = 1.4f;
        [Tooltip("Red orbs per volley (phase 1, phase 2). 0 = all yellow (Dec 1).")]
        [SerializeField] private Vector2Int redOrbs = Vector2Int.zero;
        [Tooltip("Orbs per volley (phase 1, phase 2).")]
        [SerializeField] private Vector2Int orbCount = new(3, 3);

        [Header("Dash Slash")]
        [Tooltip("The glint before the dash. Short on purpose: it catches you the first time.")]
        [SerializeField] private float dashTell = 0.38f;
        [SerializeField] private float dashSpeed = 30f;
        [Tooltip("How far past you she ends up.")]
        [SerializeField] private float dashOvershoot = 8f;
        [SerializeField] private float dashSkid = 0.6f;
        [SerializeField] private float dashParryStagger = 1.8f;

        private enum State { Intro, Reposition, SprayHop, SprayTell, Spray, Pant, PounceTell, PounceAir, Stuck, OrbTell, Orbs, Rage,
                             DashTell, Dash, DashSkid }
        private enum Move { None, Spray, Pounce, Orbs, Dash }

        private State state = State.Intro;
        private float stateStart, stateEnd;
        private Move lastMove = Move.None;
        private bool phase2, rageQueued, introLanded;
        private int volleysLeft, volleyIndex, pouncesLeft, orbsLeft, dashesLeft;
        private float dashTargetX, dashStartX, nextTrailAt;
        private int dashDir;
        private EnemyHitbox dashHitbox;
        private bool passThrough;
        private float nextShotAt, pounceTargetX, staggerImmuneUntil, nameCardUntil;
        private readonly List<ProjectileSettings> orbQueue = new();
        private readonly List<EnemyProjectile> shots = new();
        private float floorY, minX, maxX;
        private GameObject shadowGo;

        public override bool IsImmobilized => base.IsImmobilized || state == State.Stuck || state == State.Intro;
        protected override bool ContactDamageActive => !IsImmobilized && state != State.Rage && state != State.Dash;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox && hitbox.name == "DashHitbox";
        public override int ThreatCost => 0;
        public override int MaxPerRoom => 1;
        public override EnemyRole Role => EnemyRole.Melee;
        private float Pace => phase2 ? phase2Speed : 1f;
        private float Gravity => -Physics2D.gravity.y * rb.gravityScale;

        protected override void Awake()
        {
            base.Awake();
            hitKnockbackResist = 1f; // immovable
        }

        protected override void Start()
        {
            base.Start();
            AlertNow(); // a boss always knows you're there (no sneak attack)
            Physics2D.SyncTransforms();
            var hit = Physics2D.Raycast(transform.position, Vector2.down, 20f, groundMask);
            floorY = hit ? hit.point.y : transform.position.y - 1.2f;
            Rect r = room ? room.Bounds : new Rect(transform.position.x - 20f, floorY, 40f, 20f);
            minX = r.xMin + 2.6f;
            maxX = r.xMax - 2.6f;
            // she drops in from above
            float top = r.yMax - 3f;
            rb.position = new Vector2(Mathf.Clamp(transform.position.x, minX, maxX), Mathf.Min(top, floorY + 14f));
            health.SetInvulnerable(true);
            CreateDashHitbox();
            Enter(State.Intro, 99f);
            PlayAnim("air");
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (shadowGo) Destroy(shadowGo);
            SetPassThrough(false);
        }

        // ================================================================== brain

        private void Enter(State s, float duration)
        {
            state = s;
            stateStart = Time.time;
            stateEnd = Time.time + duration;
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            shots.RemoveAll(p => p == null);
            BreakOrbsIfOneWasParried();
            bool timeUp = now >= stateEnd;

            if (rageQueued && IsGrounded && state is State.Reposition or State.Pant or State.Stuck)
            {
                rageQueued = false;
                StartRage();
                return new Vector2(0f, v.y);
            }

            switch (state)
            {
                case State.Intro:
                    v.x = 0f;
                    if (!introLanded && IsGrounded && now - stateStart > 0.2f)
                    {
                        introLanded = true;
                        Slam(hurt: false);
                        Sound("boss_screech", 1f);
                        nameCardUntil = Time.time + 2.6f;
                        PlayAnim("screech");
                        stateEnd = now + 1.6f;
                    }
                    if (introLanded && timeUp)
                    {
                        health.SetInvulnerable(false);
                        StartReposition();
                    }
                    return v;

                case State.Reposition:
                {
                    if (!player) return new Vector2(0f, v.y);
                    // a good distance from you, inside the arena
                    float px = player.position.x;
                    float side = transform.position.x >= px ? 1f : -1f;
                    float want = Mathf.Clamp(px + side * 6.5f, minX, maxX);
                    if (Mathf.Abs(want - px) < 4f) want = Mathf.Clamp(px - side * 6.5f, minX, maxX); // cornered: go round
                    v = WalkToward(v, want, walkSpeed * Pace, stopAtLedge: false, avoidRopes: false, separate: false);
                    if (Mathf.Abs(v.x) > 0.1f) PlayAnim("idle", 1.8f); else PlayAnim("idle");
                    // phase 1 waits for her orbs to clear before the next move (one threat at a time)
                    bool orbsOut = !phase2 && shots.Exists(p => p && !p.Reflected && p.name == "Orb");
                    if (timeUp && IsGrounded && (!orbsOut || now - stateStart > 4f))
                    {
                        FacePlayer();
                        StartMove(PickMove());
                    }
                    return v;
                }

                // ---------------- Feather Spray
                case State.SprayHop:
                    if (IsGrounded && now - stateStart > 0.15f && v.y <= 0.05f || timeUp)
                    {
                        FacePlayer();
                        Enter(State.SprayTell, sprayTell / Pace);
                        PlayAnim("spray");
                        Sound("telegraph", 0.9f, 0.7f);
                        return new Vector2(0f, v.y);
                    }
                    return v;
                case State.SprayTell:
                    v.x = 0f;
                    FacePlayer();
                    if (timeUp)
                    {
                        Enter(State.Spray, 99f);
                        volleysLeft = phase2 ? 4 : 3;
                        volleyIndex = Random.value < 0.5f ? 0 : 1; // start low or high, then alternate
                        nextShotAt = now;
                    }
                    return v;
                case State.Spray:
                    v.x = 0f;
                    if (now >= nextShotAt && volleysLeft > 0)
                    {
                        FacePlayer();
                        FireVolley(volleyIndex, phase2 && volleysLeft == 2);
                        volleyIndex++;
                        volleysLeft--;
                        nextShotAt = now + volleyGap / Pace;
                    }
                    if (volleysLeft == 0 && now >= nextShotAt - 0.3f)
                    {
                        Enter(State.Pant, pantTime / Pace);
                        PlayAnim("idle", 2.5f);
                    }
                    return v;
                case State.Pant:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (timeUp) AfterMove();
                    return v;

                // ---------------- Pounce
                case State.PounceTell:
                    v.x = 0f;
                    FacePlayer();
                    if (timeUp) return Leap(v);
                    return v;
                case State.PounceAir:
                    UpdateShadow(now);
                    if (IsGrounded && now - stateStart > 0.2f && v.y <= 0.05f || now - stateStart > 3f)
                    {
                        Slam(hurt: true);
                        ClearShadow();
                        if (--pouncesLeft > 0)
                        {
                            Enter(State.PounceTell, 0.4f);
                            PlayAnim("crouch");
                            Sound("telegraph_heavy", 0.9f);
                        }
                        else
                        {
                            Enter(State.Stuck, stuckTime / Pace);
                            PlayAnim("stuck");
                        }
                        return new Vector2(0f, v.y);
                    }
                    return v;
                case State.Stuck:
                    v.x = 0f;
                    if (timeUp) AfterMove();
                    return v;

                // ---------------- Tracking Orbs
                case State.OrbTell:
                    v.x = 0f;
                    if (timeUp)
                    {
                        Enter(State.Orbs, 99f);
                        nextShotAt = now;
                    }
                    return v;
                case State.Orbs:
                    v.x = 0f;
                    if (now >= nextShotAt && orbsLeft > 0)
                    {
                        FacePlayer();
                        FireOrb(orbQueue[orbQueue.Count - orbsLeft]);
                        orbsLeft--;
                        nextShotAt = now + orbInterval;
                    }
                    if (orbsLeft == 0 && now >= nextShotAt + 0.3f) AfterMove();
                    return v;

                // ---------------- Dash Slash
                case State.DashTell:
                    v.x = 0f;
                    if (timeUp) StartDash();
                    return v;
                case State.Dash:
                {
                    v = new Vector2(dashDir * dashSpeed, 0f);
                    if (now >= nextTrailAt)
                    {
                        nextTrailAt = now + 0.025f;
                        Vector2 c = bodyCollider ? (Vector2)bodyCollider.bounds.center : (Vector2)transform.position;
                        FxSprite.Spawn(ProceduralSprites.SoftCircle, c, new Vector2(2.6f, 1.6f), new Vector2(1.2f, 0.6f),
                                       new Color(1f, 0.95f, 0.75f, 0.45f), 0.18f);
                    }
                    bool arrived = (transform.position.x - dashTargetX) * dashDir >= 0f;
                    bool blocked = now - stateStart > 0.1f && Mathf.Abs(rb.linearVelocity.x) < 1f; // hit a wall
                    if (arrived || blocked || now - stateStart > 1.5f) EndDash();
                    return v;
                }
                case State.DashSkid:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    if (timeUp)
                    {
                        if (dashesLeft > 0) { FacePlayer(); BeginDashTell(0.3f); }
                        else AfterMove();
                    }
                    return v;

                case State.Rage:
                    v.x = 0f;
                    if (timeUp)
                    {
                        health.SetInvulnerable(false);
                        StartReposition();
                    }
                    return v;
            }
            return v;
        }

        private void StartReposition()
        {
            Enter(State.Reposition, Random.Range(0.6f, 0.9f) / Pace);
            PlayAnim("idle");
        }

        private void AfterMove() => StartReposition();

        private Move PickMove()
        {
            float d = DistanceToPlayer;
            float spray = lastMove == Move.Spray ? 0f : 1f;
            float pounce = lastMove == Move.Pounce ? 0f : d < 10f ? 1.3f : 0.8f;
            float orbs = lastMove == Move.Orbs || shots.Exists(p => p && p.name == "Orb") ? 0f : 0.9f;
            float dash = lastMove == Move.Dash ? 0f : d > 6f ? 1f : 0.6f;
            float roll = Random.value * (spray + pounce + orbs + dash);
            Move m = roll < spray ? Move.Spray : roll < spray + pounce ? Move.Pounce : roll < spray + pounce + orbs ? Move.Orbs : Move.Dash;
            lastMove = m;
            return m;
        }

        private void StartMove(Move m)
        {
            switch (m)
            {
                case Move.Spray:
                {
                    // back off to about 11 units from you (the camera shows ~30, so she stays on screen), toward the roomier
                    // side; cornered, she goes past you to the other side
                    float px = player ? player.position.x : transform.position.x;
                    float mid = (minX + maxX) * 0.5f;
                    float away = px > mid ? -1f : 1f;
                    float x = Mathf.Clamp(px + away * 11f, minX, maxX);
                    if (Mathf.Abs(x - px) < 7f) x = Mathf.Clamp(px - away * 11f, minX, maxX);
                    if (Mathf.Abs(x - transform.position.x) < 2.5f)
                    {
                        Enter(State.SprayHop, 0f); // already there
                        return;
                    }
                    Face(x > transform.position.x ? 1 : -1);
                    rb.linearVelocity = HopVelocity(x, 3.5f);
                    Enter(State.SprayHop, 2.5f);
                    PlayAnim("air");
                    Sound("jump", 0.8f, 0.6f);
                    break;
                }
                case Move.Dash:
                    dashesLeft = phase2 ? 2 : 1;
                    BeginDashTell(dashTell / Pace);
                    break;
                case Move.Pounce:
                    pouncesLeft = phase2 ? 2 : 1;
                    Enter(State.PounceTell, pounceTell / Pace);
                    PlayAnim("crouch");
                    Sound("telegraph_heavy", 1f);
                    break;
                case Move.Orbs:
                {
                    orbQueue.Clear();
                    int n = Mathf.Max(1, phase2 ? orbCount.y : orbCount.x);
                    int reds = Mathf.Clamp(phase2 ? redOrbs.y : redOrbs.x, 0, n);
                    for (int i = 0; i < n; i++) orbQueue.Add(i < reds ? redOrb : yellowOrb);
                    for (int i = orbQueue.Count - 1; i > 0; i--)
                    {
                        int j = Random.Range(0, i + 1);
                        (orbQueue[i], orbQueue[j]) = (orbQueue[j], orbQueue[i]);
                    }
                    orbsLeft = n;
                    Enter(State.OrbTell, orbTell / Pace);
                    PlayAnim("screech");
                    Sound("boss_screech", 0.8f, 1.15f);
                    FxSprite.Ring(HeadPoint, 2.2f, new Color(1f, 0.9f, 0.6f, 0.8f), 0.35f);
                    break;
                }
            }
        }

        // ================================================================== moves

        private Vector2 HeadPoint => (Vector2)transform.position + new Vector2(facing * 0.9f, 1.4f);

        /// <summary>A feather wall across the room: 0, 2… low (jump it), 1, 3… high (stay under it); or an aimed fan.</summary>
        private void FireVolley(int index, bool fan)
        {
            Sound("wave", 1f, 0.8f);
            float playerH = playerController && playerController.TryGetComponent(out Collider2D pc) ? pc.bounds.size.y : 1.4f;
            Vector2 dir = new Vector2(facing, 0f);
            float x = transform.position.x + facing * (BodyHalf.x + 0.6f);
            var s = feather;
            s.delay = wallWarning / Pace;
            if (fan && player)
            {
                // aimed fan with gaps: step sideways (or dash) into one
                Vector2 from = HeadPoint;
                Vector2 aim = (PlayerCenter - from).normalized;
                s.delay *= 0.7f;
                for (int i = -2; i <= 2; i++)
                    Shoot(from, (Vector2)(Quaternion.Euler(0f, 0f, i * 13f) * aim), s);
                return;
            }
            bool low = index % 2 == 0;
            float y0 = low ? floorY + 0.3f : floorY + playerH + 0.8f;
            float y1 = low ? floorY + playerH + 0.35f : floorY + 7.5f;
            for (float y = y0; y <= y1 + 0.01f; y += 0.5f) Shoot(new Vector2(x, y), dir, s);
        }

        private void FireOrb(ProjectileSettings s)
        {
            Vector2 from = HeadPoint;
            // up and toward you, then they curve in
            Vector2 dir = new Vector2(facing * 0.6f, 1f).normalized;
            var p = Shoot(from, dir, s);
            if (p) p.name = "Orb";
            Sound("spore", 0.9f, 1.2f);
        }

        /// <summary>Parrying one of her orbs breaks the rest of the volley (Dec 1), including ones not fired yet.</summary>
        private void BreakOrbsIfOneWasParried()
        {
            if (!shots.Exists(p => p && p.name == "Orb" && p.Reflected)) return;
            bool broke = false;
            foreach (var p in shots)
            {
                if (!p || p.name != "Orb" || p.Reflected) continue;
                p.Pop();
                broke = true;
            }
            if (state == State.Orbs && orbsLeft > 0) { orbsLeft = 0; broke = true; }
            if (broke) Sound("break", 0.6f, 1.3f);
            foreach (var p in shots) if (p && p.Reflected) p.name = "Orb (parried)"; // handled
        }

        private EnemyProjectile Shoot(Vector2 at, Vector2 dir, ProjectileSettings s)
        {
            var p = EnemyProjectile.Spawn(at, dir, s, gameObject);
            if (p) shots.Add(p);
            return p;
        }

        private Vector2 Leap(Vector2 v)
        {
            float px = player ? player.position.x : transform.position.x;
            pounceTargetX = Mathf.Clamp(px, minX, maxX);
            float apex = Mathf.Abs(pounceTargetX - transform.position.x) < 3f ? pounceApex * 0.8f : pounceApex;
            Enter(State.PounceAir, 3f);
            PlayAnim("air");
            Sound("charge", 1f, 1.3f);
            ShowShadow();
            Face(pounceTargetX >= transform.position.x ? 1 : -1);
            return HopVelocity(pounceTargetX, apex);
        }

        /// <summary>Ballistic hop to land at <paramref name="x"/> (same floor) with this apex height.</summary>
        private Vector2 HopVelocity(float x, float apex)
        {
            float g = Gravity;
            float vy = Mathf.Sqrt(2f * g * apex);
            float t = 2f * vy / g;
            return new Vector2((x - transform.position.x) / t, vy);
        }

        /// <summary>Landing: shockwave along the floor (it only hurts on a pounce), dust, shake.</summary>
        private void Slam(bool hurt)
        {
            Vector2 at = new Vector2(transform.position.x, floorY);
            CameraShake.Add(hurt ? 0.5f : 0.7f);
            Sound("boss_slam", 1f);
            for (int side = -1; side <= 1; side += 2)
            {
                FxSprite.Spawn(ProceduralSprites.SoftCircle, at + new Vector2(side * 0.8f, 0.3f), new Vector2(1f, 0.5f),
                               new Vector2(shockRange * 1.1f, 0.9f), new Color(0.9f, 0.8f, 0.6f, 0.7f), 0.3f);
                FxSprite.Spawn(ProceduralSprites.SoftCircle, at + new Vector2(side * shockRange * 0.6f, 0.2f), new Vector2(0.5f, 0.4f),
                               new Vector2(2.2f, 1.2f), new Color(0.75f, 0.65f, 0.5f, 0.6f), 0.4f);
            }
            if (!hurt || !player) return;
            Vector2 feet = PlayerFeet;
            bool grounded = feet.y < floorY + 0.6f;
            if (!grounded || Mathf.Abs(feet.x - transform.position.x) > shockRange + BodyHalf.x * 0.5f) return;
            var target = player.GetComponent<Health>();
            if (target == null || !target.CanBeHurtBy(Team.Enemy)) return;
            target.TakeDamage(new DamageInfo
            {
                Amount = 1, SourcePosition = at, Knockback = shockKnockback, Parryable = false,
                SourceTeam = Team.Enemy, Source = gameObject,
            });
        }

        private void ShowShadow()
        {
            ClearShadow();
            shadowGo = new GameObject("PounceShadow");
            shadowGo.transform.position = new Vector3(pounceTargetX, floorY + 0.08f, 0f);
            var sr = shadowGo.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = new Color(0.05f, 0.02f, 0.02f, 0.55f);
            sr.sortingOrder = 4;
            shadowGo.transform.localScale = new Vector3(1f, 0.35f, 1f);
        }

        private void UpdateShadow(float now)
        {
            if (!shadowGo) return;
            float t = Mathf.Clamp01((now - stateStart) / 1.1f);
            shadowGo.transform.localScale = new Vector3(Mathf.Lerp(1f, BodyHalf.x * 2.6f, t), Mathf.Lerp(0.35f, 0.6f, t), 1f);
            var sr = shadowGo.GetComponent<SpriteRenderer>();
            if (sr) sr.color = new Color(0.35f * t, 0.02f, 0.02f, Mathf.Lerp(0.35f, 0.7f, t));
        }

        private void ClearShadow()
        {
            if (shadowGo) Destroy(shadowGo);
            shadowGo = null;
        }

        // ---------------- Dash Slash

        private void CreateDashHitbox()
        {
            var go = new GameObject("DashHitbox") { layer = LayerMask.NameToLayer("EnemyAttack") };
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            Vector2 size = bodyCollider is BoxCollider2D b ? b.size : new Vector2(2.8f, 2.6f);
            box.size = new Vector2(size.x + 1.4f, size.y + 0.4f);
            box.offset = new Vector2(0.5f, 0f); // reaches ahead of her beak (flips with her)
            box.isTrigger = true;
            dashHitbox = go.AddComponent<EnemyHitbox>();
            dashHitbox.Parryable = true;
            dashHitbox.Damage = 1;
            dashHitbox.Knockback = 15f;
            dashHitbox.SetActive(false);
        }

        private void BeginDashTell(float tell)
        {
            Enter(State.DashTell, tell);
            PlayAnim("dash");
            // the glint: always the same look and sound, so it's learnable
            Sound("telegraph", 1f, 1.7f);
            Sound("parry_start", 0.8f, 0.8f);
            Vector2 eye = HeadPoint + new Vector2(facing * 0.3f, 0.1f);
            FxSprite.Spawn(ProceduralSprites.SoftCircle, eye, new Vector2(0.2f, 0.2f), new Vector2(1.6f, 1.6f), new Color(1f, 1f, 0.85f, 0.95f), 0.22f);
            FxSprite.Spawn(ProceduralSprites.Square, eye, new Vector2(0.1f, 0.1f), new Vector2(2.2f, 0.12f), Color.white, 0.25f, 45f);
            FxSprite.Spawn(ProceduralSprites.Square, eye, new Vector2(0.1f, 0.1f), new Vector2(2.2f, 0.12f), Color.white, 0.25f, -45f);
        }

        private void StartDash()
        {
            float px = player ? player.position.x : transform.position.x + facing * 5f;
            dashDir = px >= transform.position.x ? 1 : -1;
            Face(dashDir);
            dashStartX = transform.position.x;
            dashTargetX = Mathf.Clamp(px + dashDir * dashOvershoot, minX, maxX);
            if ((dashTargetX - transform.position.x) * dashDir < 2f) dashTargetX = transform.position.x + dashDir * 2f;
            Enter(State.Dash, 1.5f);
            nextTrailAt = 0f;
            dashHitbox.SetActive(true);
            SetPassThrough(true);
            Sound("slash", 1f, 0.7f);
            Sound("dash", 1f, 0.8f);
        }

        private void EndDash()
        {
            dashHitbox.SetActive(false);
            SetPassThrough(false);
            dashesLeft--;
            // the slash line across the screen, where she went
            float from = dashStartX, to = transform.position.x;
            float y = bodyCollider ? bodyCollider.bounds.center.y : transform.position.y;
            FxSprite.Spawn(ProceduralSprites.Square, new Vector2((from + to) * 0.5f, y), new Vector2(Mathf.Abs(to - from), 0.35f),
                           new Vector2(Mathf.Abs(to - from), 0.02f), new Color(1f, 1f, 0.9f, 0.9f), 0.3f);
            CameraShake.Add(0.25f);
            Enter(State.DashSkid, dashesLeft > 0 ? 0.25f : dashSkid / Pace);
            PlayAnim("idle", 2.5f);
        }

        /// <summary>While dashing she passes through your body (no shove), so only the parryable slash can hit you.</summary>
        private void SetPassThrough(bool on)
        {
            if (passThrough == on || !bodyCollider || !playerController) return;
            passThrough = on;
            foreach (var c in playerController.GetComponents<Collider2D>())
                if (c) Physics2D.IgnoreCollision(bodyCollider, c, on);
        }

        /// <summary>Parried mid-dash: she reels (a long stagger: the reward for learning the glint).</summary>
        public void OnParried(GameObject parrier)
        {
            if (state != State.Dash) return;
            dashHitbox.SetActive(false);
            SetPassThrough(false);
            dashesLeft = 0;
            rb.linearVelocity = new Vector2(-dashDir * 6f, 4f);
            FxSprite.Ring(bodyCollider ? (Vector2)bodyCollider.bounds.center : (Vector2)transform.position, 2.5f,
                          new Color(1f, 1f, 0.8f, 0.95f), 0.3f);
            staggerImmuneUntil = 0f;
            Stagger(dashParryStagger, 1.5f);
        }

        // ================================================================== phases, stagger, death

        private void StartRage()
        {
            phase2 = true;
            health.SetInvulnerable(true);
            Enter(State.Rage, 1.3f);
            PlayAnim("screech");
            Sound("boss_screech", 1f, 0.85f);
            CameraShake.Add(0.6f);
            FxSprite.Ring(HeadPoint, 4f, new Color(1f, 0.35f, 0.25f, 0.85f), 0.45f);
            FxSprite.Ring(HeadPoint, 7f, new Color(1f, 0.5f, 0.3f, 0.6f), 0.7f);
            DebugHUD.Message($"{bossName} is enraged!", 2f);
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (!phase2 && !rageQueued && health.Current > 0 && health.Current <= health.Max / 2) rageQueued = true;
            // her own yellow orb, parried back: she reels
            if (info.Source && info.Source.TryGetComponent(out EnemyProjectile p) && p.Reflected)
            {
                staggerImmuneUntil = 0f;
                Stagger(reflectStagger, 1.5f);
            }
        }

        /// <summary>Item staggers have a cooldown on a boss (or she'd be stun-locked); reflected orbs always work.</summary>
        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (state == State.Intro || state == State.Rage || Time.time < staggerImmuneUntil) return;
            duration = Mathf.Min(duration, 2f);
            staggerImmuneUntil = Time.time + duration + 3f;
            base.Stagger(duration, damageMultiplier);
        }

        protected override void OnStaggered()
        {
            ClearShadow();
            if (dashHitbox) dashHitbox.SetActive(false);
            SetPassThrough(false);
            dashesLeft = 0;
            PlayAnim("stuck");
            Sound("bonk", 1f, 0.7f);
            volleysLeft = orbsLeft = pouncesLeft = 0;
            Enter(State.Reposition, 0.3f); // back on her feet when it ends
        }

        protected override void OnAIDisabled()
        {
            ClearShadow();
            if (dashHitbox) dashHitbox.SetActive(false);
            SetPassThrough(false);
        }

        protected override void OnDeath(DamageInfo info)
        {
            ClearShadow();
            foreach (var p in shots) if (p) Destroy(p.gameObject);
            Vector2 c = bodyCollider ? (Vector2)bodyCollider.bounds.center : (Vector2)transform.position;
            CameraShake.Add(0.9f);
            HitStop.Do(0.15f);
            Sound("boss_screech", 1f, 0.6f);
            for (int i = 0; i < 10; i++)
            {
                Vector2 d = Random.insideUnitCircle * 2.2f;
                FxSprite.Spawn(ProceduralSprites.SoftCircle, c + d * 0.3f, new Vector2(0.5f, 0.2f), new Vector2(1.4f, 0.4f),
                               new Color(0.82f, 0.74f, 0.62f, 0.9f), 0.6f, Random.Range(0f, 360f));
            }
            FxSprite.Ring(c, 4f, new Color(1f, 0.9f, 0.6f, 0.9f), 0.5f);
            DebugHUD.Message($"{bossName} falls!", 3f);
        }

        // ================================================================== look

        protected override Color TintColor(float now) => state switch
        {
            State.PounceTell => Blink(now, new Color(1f, 0.15f, 0.15f)),        // red: unparryable
            State.SprayTell => Blink(now, new Color(1f, 0.6f, 0.3f)),
            State.OrbTell => Blink(now, new Color(1f, 0.95f, 0.6f)),
            State.Rage => Blink(now, new Color(1f, 0.25f, 0.2f)),
            State.DashTell => Blink(now, new Color(1f, 1f, 0.8f)),                // white-yellow: parry it
            State.Stuck or State.Pant or State.DashSkid => new Color(0.75f, 0.8f, 1f),             // tired: hit her now
            _ => phase2 ? Color.Lerp(baseColor, new Color(1f, 0.6f, 0.55f), 0.25f) : baseColor,
        };

        // ================================================================== health bar

        private GUIStyle nameStyle, cardStyle;

        private void OnGUI()
        {
            if (IsDead || !introLanded && state == State.Intro || GameMenus.IsOpen) return;
            nameStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.LowerCenter, richText = true };
            cardStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 40, alignment = TextAnchor.MiddleCenter, richText = true };

            float w = Mathf.Min(640f, Screen.width * 0.6f), h = 14f;
            var bar = new Rect((Screen.width - w) * 0.5f, Screen.height - 46f, w, h);
            GUI.Label(new Rect(bar.x, bar.y - 30f, w, 28f), $"<b>{bossName}</b>", nameStyle);
            Fill(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), new Color(0f, 0f, 0f, 0.75f));
            float frac = health.Max > 0 ? Mathf.Clamp01(health.Current / (float)health.Max) : 0f;
            Fill(new Rect(bar.x, bar.y, bar.width * frac, bar.height), phase2 ? new Color(0.9f, 0.3f, 0.25f) : new Color(0.9f, 0.7f, 0.25f));
            Fill(new Rect(bar.x + bar.width * 0.5f - 1f, bar.y, 2f, bar.height), new Color(1f, 1f, 1f, 0.5f)); // the rage line

            if (Time.time < nameCardUntil)
            {
                float a = Mathf.Clamp01((nameCardUntil - Time.time) / 0.6f);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 50f), $"<b>{bossName.ToUpperInvariant()}</b>", cardStyle);
                GUI.Label(new Rect(0, Screen.height * 0.3f + 44f, Screen.width, 30f), "<i>guardian of the canopy nest</i>", nameStyle);
                GUI.color = Color.white;
            }
        }

        private static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
