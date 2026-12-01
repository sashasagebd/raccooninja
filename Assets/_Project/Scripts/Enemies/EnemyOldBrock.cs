using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// <b>Boss 3: Old Brock, the badger sensei</b> (Roots, picked Dec 2). A duel: no minions, no hazards, just an old
    /// master testing everything you've learned. He sits meditating in the middle of the arena, rises, and rotates his
    /// moves (never the same one twice), stepping to a dueling distance between them:
    /// <list type="bullet">
    /// <item><b>Claw Combo</b>: walks in, then 2–3 swipes (3–4 in phase 2), each with a yellow tell: parryable. A parried
    /// swipe clashes (he's pushed back, the combo goes on); parry the <b>last</b> swipe and he staggers. Sometimes the last
    /// swipe is a <b>feint</b>: the blinking stops and he holds the windup (steady yellow) before he strikes, so an early
    /// parry misses. Afterwards he recovers (opening).</item>
    /// <item><b>Counter Stance</b> (steady green, arms crossed, eyes shut): slash him and he blocks it and strikes back at
    /// once (unparryable). Wait it out (he's left open) or <b>pogo his head</b> to break the stance (long stagger). Item
    /// effects still hit him. He picks it more when you've been swinging at him.</item>
    /// <item><b>Dig and Burst</b>: dives into the floor (can't be hurt), a dirt ripple follows you along the floor, stops
    /// and turns red, then he bursts up there with an uppercut (unparryable). He lands dazed (opening). Phase 2: twice.</item>
    /// <item><b>Dirt in the Eyes</b> (phase 2 only): scoops dirt (orange blink) and flings 3 clods. A hit doesn't hurt but
    /// darkens your view to a small circle for 3 s (<see cref="PlayerBlinded"/>); the parry blocks a clod.</item>
    /// </list>
    /// Below half health he gets serious (phase 2): faster tells and gaps, longer combos with more feints, and after a
    /// combo he may dive straight into a dig. Immovable. Item staggers have a cooldown on him.
    /// </summary>
    public class EnemyOldBrock : EnemyBase, IParryable
    {
        public override bool IsBoss => true;
        public override int ThreatCost => 0;
        public override int MaxPerRoom => 1;
        public override EnemyRole Role => EnemyRole.Melee;

        [Header("Boss")]
        [SerializeField] private string bossName = "Old Brock";
        [SerializeField] private string bossTitle = "badger sensei of the deep roots";
        [SerializeField] private float walkSpeed = 4.5f;
        [Tooltip("Speed multiplier for tells and gaps in phase 2 (below half health).")]
        [SerializeField] private float phase2Speed = 1.25f;
        [Tooltip("The distance he keeps between moves.")]
        [SerializeField] private float duelDistance = 4.5f;

        [Header("Claw Combo")]
        [Tooltip("Swipes per combo (phase 1: x to y; phase 2 adds 1).")]
        [SerializeField] private Vector2Int comboSwipes = new(2, 3);
        [SerializeField] private float comboRange = 2.6f;
        [SerializeField] private float firstSwipeTell = 0.45f;
        [SerializeField] private float swipeTell = 0.3f;
        [Tooltip("A feint holds the windup this much longer, steady instead of blinking.")]
        [SerializeField] private float feintHold = 0.35f;
        [Tooltip("Chance the last swipe is a feint (phase 1, phase 2).")]
        [SerializeField] private Vector2 feintChance = new(0.3f, 0.5f);
        [SerializeField] private float swipeActive = 0.14f;
        [SerializeField] private float swipeLunge = 10f;
        [SerializeField] private float swipeGap = 0.12f;
        [SerializeField] private float swipeKnockback = 11f;
        [SerializeField] private float comboRecover = 0.75f;
        [SerializeField] private float lastSwipeParryStagger = 1.4f;
        [Tooltip("Phase 2: chance he dives into a dig right after a combo instead of recovering.")]
        [SerializeField, Range(0f, 1f)] private float comboIntoDig = 0.5f;

        [Header("Counter Stance")]
        [SerializeField] private float guardTime = 1.5f;
        [SerializeField] private float openTime = 0.9f;
        [SerializeField] private float counterReach = 3.4f;
        [SerializeField] private float counterKnockback = 14f;
        [SerializeField] private float pogoBreakStagger = 1.6f;
        [SerializeField] private Color guardColor = new(0.45f, 1f, 0.5f);

        [Header("Dig and Burst")]
        [SerializeField] private float diveTime = 0.45f;
        [Tooltip("How long the ripple follows you (phase 1, phase 2).")]
        [SerializeField] private Vector2 trackTime = new(1.1f, 0.9f);
        [SerializeField] private float trackSpeed = 9f;
        [Tooltip("The ripple stops and turns red for this long before he bursts up.")]
        [SerializeField] private float lockTime = 0.4f;
        [SerializeField] private float burstApex = 3.4f;
        [SerializeField] private float uppercutKnockback = 14f;
        [SerializeField] private float dazedTime = 0.9f;

        [Header("Dirt in the Eyes (phase 2)")]
        [SerializeField] private float flingTell = 0.5f;
        [SerializeField] private int clods = 3;
        [SerializeField] private float clodSpread = 11f;
        [SerializeField] private ProjectileSettings dirt = ProjectileSettings.DirtClod;

        private enum State { Intro, Reposition, Approach, ComboTell, ComboStrike, ComboGap, ComboRecover, Guard, Counter, Open,
                             DigDive, DigUnder, DigLock, Uppercut, Dazed, FlingTell, Fling, Rage }
        private enum Move { None, Combo, Guard, Dig, Fling }

        private State state = State.Intro;
        private float stateStart, stateEnd;
        private Move lastMove = Move.None;
        private bool phase2, rageQueued, introCard, hidden, feint, hitboxesBuilt;
        private int swipesLeft, burstsLeft;
        private float floorY, minX, maxX, nameCardUntil, staggerImmuneUntil, lastSwingNear = -99f, nextFxAt, gravityScale;
        private EnemyHitbox swipeHitbox, uppercutHitbox;
        private PlayerCombat combat;
        private Renderer[] artRenderers = System.Array.Empty<Renderer>();
        private readonly List<EnemyProjectile> shots = new();

        private float Pace => phase2 ? phase2Speed : 1f;
        private float Gravity => -Physics2D.gravity.y * gravityScale;
        private bool Guarding => state == State.Guard;
        public override bool IsImmobilized => base.IsImmobilized || hidden ||
                                              state is State.Intro or State.Dazed or State.Open or State.Rage;
        protected override bool ContactDamageActive => !IsImmobilized && state is not State.Counter and not State.DigDive;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) =>
            hitbox && (hitbox.name == "SwipeHitbox" || hitbox.name == "UppercutHitbox");

        protected override void Awake()
        {
            base.Awake();
            hitKnockbackResist = 1f; // immovable
            gravityScale = rb.gravityScale;
            BuildHitboxes();
            health.DamageFilters.Add(GuardFilter);
        }

        protected override void Start()
        {
            base.Start();
            AlertNow(); // a boss always knows you're there
            if (player) combat = player.GetComponent<PlayerCombat>();
            Physics2D.SyncTransforms();
            var hit = Physics2D.Raycast(transform.position, Vector2.down, 20f, groundMask);
            floorY = hit ? hit.point.y : transform.position.y - 1.2f;
            Rect r = room ? room.Bounds : new Rect(transform.position.x - 20f, floorY, 40f, 20f);
            minX = r.xMin + 2f;
            maxX = r.xMax - 2f;
            artRenderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), x => x.enabled); // not the hidden greybox boxes
            health.SetInvulnerable(true);
            Enter(State.Intro, 2.6f);
            PlayAnim("sit");
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (hidden) Surface();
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
            if (combat && combat.IsAttacking && DistanceToPlayer < comboRange + 2.5f) lastSwingNear = now;
            bool timeUp = now >= stateEnd;

            if (rageQueued && IsGrounded && !hidden && state is State.Reposition or State.Open or State.Dazed or State.ComboRecover)
            {
                rageQueued = false;
                StartRage();
                return new Vector2(0f, v.y);
            }

            switch (state)
            {
                case State.Intro:
                    v.x = 0f;
                    if (!introCard && now - stateStart > 0.8f)
                    {
                        introCard = true;
                        nameCardUntil = now + 2.6f;
                        Sound("telegraph_heavy", 0.9f, 0.6f);
                        FxSprite.Ring(Center, 2.5f, new Color(1f, 0.9f, 0.7f, 0.7f), 0.5f);
                    }
                    if (timeUp)
                    {
                        health.SetInvulnerable(false);
                        Sound("jump", 0.8f, 0.6f);
                        StartReposition();
                    }
                    return v;

                case State.Reposition:
                {
                    if (!player) return new Vector2(0f, v.y);
                    float px = player.position.x;
                    float side = transform.position.x >= px ? 1f : -1f;
                    float want = Mathf.Clamp(px + side * duelDistance, minX, maxX);
                    if (Mathf.Abs(want - px) < duelDistance * 0.6f) want = Mathf.Clamp(px - side * duelDistance, minX, maxX); // cornered
                    v = WalkToward(v, want, walkSpeed * 0.8f * Pace, stopAtLedge: false, avoidRopes: false, separate: false);
                    FacePlayer();
                    PlayAnim(Mathf.Abs(v.x) > 0.3f ? "walk" : "idle");
                    if (timeUp && IsGrounded) StartMove(PickMove());
                    return v;
                }

                // ---------------- Claw Combo
                case State.Approach:
                {
                    if (!player) return new Vector2(0f, v.y);
                    float dx = player.position.x - transform.position.x;
                    FacePlayer();
                    if (Mathf.Abs(dx) <= comboRange)
                    {
                        BeginSwipeTell(first: true);
                        return new Vector2(0f, v.y);
                    }
                    if (timeUp) { StartMove(Move.Dig); return new Vector2(0f, v.y); } // you kept away: come up under you
                    v = WalkToward(v, player.position.x, walkSpeed * Pace, stopAtLedge: false, avoidRopes: false, separate: false);
                    PlayAnim("walk", 1.4f);
                    return v;
                }
                case State.ComboTell:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    if (timeUp) StartSwipe();
                    return v;
                case State.ComboStrike:
                    v.x = facing * swipeLunge;
                    if (WallAhead(BodyHalf.x + 0.3f) || transform.position.x * facing > (facing > 0 ? maxX : -minX)) v.x = 0f;
                    if (timeUp)
                    {
                        swipeHitbox.SetActive(false);
                        if (--swipesLeft > 0) Enter(State.ComboGap, swipeGap / Pace);
                        else EndCombo();
                    }
                    return v;
                case State.ComboGap:
                    v.x = Mathf.MoveTowards(v.x, 0f, 50f * Dt);
                    if (timeUp)
                    {
                        if (swipesLeft > 0) BeginSwipeTell(first: false);
                        else EndCombo();
                    }
                    return v;
                case State.ComboRecover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (timeUp) StartReposition();
                    return v;

                // ---------------- Counter Stance
                case State.Guard:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    FacePlayer();
                    if (timeUp)
                    {
                        Enter(State.Open, openTime / Pace);
                        PlayAnim("idle", 0.4f);
                        Sound("bonk", 0.5f, 0.6f);
                    }
                    return v;
                case State.Counter:
                    v.x = Mathf.MoveTowards(v.x, 0f, 50f * Dt);
                    if (timeUp) StartReposition();
                    return v;
                case State.Open:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (timeUp) StartReposition();
                    return v;

                // ---------------- Dig and Burst
                case State.DigDive:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (now >= nextFxAt) { nextFxAt = now + 0.06f; DirtPuff(transform.position.x, 0.6f, false); }
                    if (timeUp)
                    {
                        Hide();
                        Enter(State.DigUnder, (phase2 ? trackTime.y : trackTime.x));
                    }
                    return v;
                case State.DigUnder:
                {
                    float px = player ? Mathf.Clamp(player.position.x, minX, maxX) : transform.position.x;
                    float x = Mathf.MoveTowards(transform.position.x, px, trackSpeed * Pace * Dt);
                    if (now >= nextFxAt) { nextFxAt = now + 0.1f; DirtPuff(x, 0.5f, false); }
                    if (timeUp)
                    {
                        Enter(State.DigLock, lockTime / Pace);
                        Sound("telegraph_heavy", 1f, 0.8f);
                    }
                    return new Vector2((x - transform.position.x) / Dt, 0f);
                }
                case State.DigLock:
                    if (now >= nextFxAt) { nextFxAt = now + 0.05f; DirtPuff(transform.position.x, 0.9f, true); }
                    if (timeUp) return Burst();
                    return Vector2.zero;
                case State.Uppercut:
                    if (v.y <= 0f) uppercutHitbox.SetActive(false);
                    if (IsGrounded && now - stateStart > 0.25f && v.y <= 0.05f || now - stateStart > 3f)
                    {
                        uppercutHitbox.SetActive(false);
                        Land();
                        if (--burstsLeft > 0) BeginDive(0.25f);
                        else
                        {
                            Enter(State.Dazed, dazedTime / Pace);
                            PlayAnim("dazed");
                        }
                        return new Vector2(0f, v.y);
                    }
                    return new Vector2(0f, v.y);
                case State.Dazed:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
                    if (timeUp) StartReposition();
                    return v;

                // ---------------- Dirt in the Eyes
                case State.FlingTell:
                    v.x = 0f;
                    FacePlayer();
                    if (timeUp)
                    {
                        FlingDirt();
                        Enter(State.Fling, 0.5f / Pace);
                    }
                    return v;
                case State.Fling:
                    v.x = 0f;
                    if (timeUp) StartReposition();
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
            Enter(State.Reposition, Random.Range(0.5f, 0.8f) / Pace);
            PlayAnim("idle");
        }

        private Move PickMove()
        {
            float d = DistanceToPlayer;
            bool swinging = Time.time - lastSwingNear < 1.5f;
            float combo = lastMove == Move.Combo ? 0f : d < 7f ? 1.4f : 0.8f;
            float guard = lastMove == Move.Guard || d > 6f ? 0f : swinging ? 1.4f : 0.6f;
            float dig = lastMove == Move.Dig ? 0f : d > 6f ? 1.2f : 0.7f;
            float fling = !phase2 || lastMove == Move.Fling ? 0f : d > 4f ? 1.1f : 0.4f;
            float roll = Random.value * (combo + guard + dig + fling);
            Move m = roll < combo ? Move.Combo : roll < combo + guard ? Move.Guard : roll < combo + guard + dig ? Move.Dig : Move.Fling;
            return m;
        }

        private void StartMove(Move m)
        {
            lastMove = m;
            switch (m)
            {
                case Move.Combo:
                    swipesLeft = Random.Range(comboSwipes.x, comboSwipes.y + 1) + (phase2 ? 1 : 0);
                    Enter(State.Approach, 2.5f);
                    break;
                case Move.Guard:
                    Enter(State.Guard, guardTime / Mathf.Sqrt(Pace));
                    PlayAnim("guard");
                    Sound("telegraph", 0.7f, 1.5f);
                    FxSprite.Ring(Center, 1.6f, guardColor, 0.25f);
                    break;
                case Move.Dig:
                    burstsLeft = phase2 ? 2 : 1;
                    BeginDive(diveTime / Pace);
                    break;
                case Move.Fling:
                    Enter(State.FlingTell, flingTell / Pace);
                    PlayAnim("fling");
                    Sound("telegraph", 0.9f, 0.8f);
                    break;
            }
        }

        // ================================================================== moves

        private Vector2 Center => bodyCollider ? (Vector2)bodyCollider.bounds.center : (Vector2)transform.position;

        private void BuildHitboxes()
        {
            if (hitboxesBuilt) return;
            hitboxesBuilt = true;
            Vector2 size = bodyCollider is BoxCollider2D b ? b.size : new Vector2(1.8f, 2.5f);
            Vector2 off = bodyCollider is BoxCollider2D b2 ? b2.offset : Vector2.zero;
            swipeHitbox = MakeHitbox("SwipeHitbox", new Vector2(2.4f, size.y + 0.4f), new Vector2(size.x * 0.5f + 1f, off.y + 0.2f),
                                     parryable: true, swipeKnockback);
            uppercutHitbox = MakeHitbox("UppercutHitbox", new Vector2(size.x + 0.8f, size.y + 1.6f), new Vector2(0.3f, off.y + 0.8f),
                                        parryable: false, uppercutKnockback);
        }

        private EnemyHitbox MakeHitbox(string name, Vector2 size, Vector2 offset, bool parryable, float knockback)
        {
            var go = new GameObject(name) { layer = LayerMask.NameToLayer("EnemyAttack") };
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.offset = offset; // flips with him
            box.isTrigger = true;
            var hb = go.AddComponent<EnemyHitbox>();
            hb.Parryable = parryable;
            hb.Damage = 1;
            hb.Knockback = knockback;
            hb.SetActive(false);
            return hb;
        }

        // ---------------- Claw Combo

        private void BeginSwipeTell(bool first)
        {
            FacePlayer();
            float tell = (first ? firstSwipeTell : swipeTell) / Pace;
            feint = swipesLeft == 1 && Random.value < (phase2 ? feintChance.y : feintChance.x);
            Enter(State.ComboTell, tell + (feint ? feintHold : 0f));
            feintFrom = Time.time + tell;
            PlayAnim("windup");
            Sound("telegraph", 0.9f, first ? 1.1f : 1.3f);
        }

        private float feintFrom;

        private void StartSwipe()
        {
            Enter(State.ComboStrike, swipeActive);
            swipeHitbox.SetActive(true);
            PlayAnim("swipe");
            Sound("slash", 1f, swipesLeft == 1 ? 0.75f : 0.95f);
            Vector2 tip = Center + new Vector2(facing * (BodyHalf.x + 1.2f), 0.2f);
            FxSprite.Spawn(ProceduralSprites.Square, tip, new Vector2(0.15f, 2.2f), new Vector2(0.05f, 2.6f), new Color(1f, 1f, 0.9f, 0.8f), 0.12f, facing * -20f);
        }

        private void EndCombo()
        {
            swipeHitbox.SetActive(false);
            if (phase2 && Random.value < comboIntoDig)
            {
                lastMove = Move.Dig;
                burstsLeft = 1;
                BeginDive(0.3f);
                return;
            }
            Enter(State.ComboRecover, comboRecover / Pace);
            PlayAnim("idle", 0.5f);
        }

        /// <summary>A parried swipe clashes (he's pushed back, the combo goes on); the last one staggers him.</summary>
        public void OnParried(GameObject parrier)
        {
            if (state != State.ComboStrike) return;
            swipeHitbox.SetActive(false);
            float away = parrier ? Mathf.Sign(transform.position.x - parrier.transform.position.x) : -facing;
            rb.linearVelocity = new Vector2(away * 6f, 0f);
            FxSprite.Ring(Center + new Vector2(facing * BodyHalf.x, 0.2f), 1.4f, new Color(1f, 1f, 0.8f, 0.95f), 0.2f);
            if (--swipesLeft > 0)
            {
                Enter(State.ComboGap, 0.3f / Pace);
                PlayAnim("idle");
                return;
            }
            staggerImmuneUntil = 0f;
            Stagger(lastSwipeParryStagger, 1.5f);
        }

        // ---------------- Counter Stance

        /// <summary>Blocks your slashes while he's in the stance and strikes back; a pogo on his head breaks it.</summary>
        private bool GuardFilter(DamageInfo info)
        {
            if (!Guarding || !info.IsSlash) return false;
            bool downSlash = info.Source && info.Source.TryGetComponent(out PlayerCombat pc) && pc.CurrentAttack == AttackDirection.Down;
            if (downSlash)
            {
                Sound("break", 0.9f, 1.2f);
                FxSprite.Ring(Center + Vector2.up * 1f, 1.4f, guardColor, 0.2f);
                staggerImmuneUntil = 0f;
                Stagger(pogoBreakStagger, 1.5f);
                return true; // spent breaking the stance (you still bounce)
            }
            Counter();
            return true;
        }

        private void Counter()
        {
            FacePlayer();
            Enter(State.Counter, 0.45f / Pace);
            PlayAnim("counter");
            Sound("bonk", 0.9f, 1.5f);
            Sound("slash", 1f, 1.2f);
            if (player && DistanceToPlayer <= counterReach && player.TryGetComponent(out Health ph))
                ph.TakeDamage(new DamageInfo
                {
                    Amount = 1, SourcePosition = transform.position, Knockback = counterKnockback,
                    Parryable = false, SourceTeam = Team.Enemy, Source = gameObject,
                });
            Vector2 tip = Center + new Vector2(facing * (BodyHalf.x + 1.4f), 0.4f);
            FxSprite.Spawn(ProceduralSprites.Square, tip, new Vector2(2f, 0.2f), new Vector2(2.6f, 0.05f), new Color(1f, 0.25f, 0.2f), 0.15f);
            FxSprite.Ring(tip, 1f, new Color(1f, 0.4f, 0.3f, 0.9f), 0.15f);
        }

        // ---------------- Dig and Burst

        private void BeginDive(float duration)
        {
            Enter(State.DigDive, duration);
            PlayAnim("dig");
            Sound("dash", 0.8f, 0.6f);
            nextFxAt = 0f;
        }

        /// <summary>Under the floor: invisible, can't be hurt, nothing to bump into.</summary>
        private void Hide()
        {
            hidden = true;
            health.SetInvulnerable(true);
            foreach (var r in artRenderers) if (r) r.enabled = false;
            if (bodyCollider) bodyCollider.enabled = false;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.position = new Vector2(rb.position.x, floorY + (transform.position.y - Feet.y)); // feet on the floor line
            CameraShake.Add(0.2f);
        }

        private void Surface()
        {
            hidden = false;
            health.SetInvulnerable(false);
            foreach (var r in artRenderers) if (r) r.enabled = true;
            if (bodyCollider) bodyCollider.enabled = true;
            rb.gravityScale = gravityScale;
        }

        private Vector2 Burst()
        {
            Surface();
            Physics2D.SyncTransforms();
            Enter(State.Uppercut, 3f);
            PlayAnim("uppercut");
            uppercutHitbox.SetActive(true);
            Sound("boss_slam", 1f, 1.2f);
            Sound("slash", 0.9f, 0.6f);
            CameraShake.Add(0.4f);
            for (int i = 0; i < 8; i++) DirtPuff(transform.position.x + Random.Range(-1.2f, 1.2f), 1.4f, false);
            if (player) Face(player.position.x >= transform.position.x ? 1 : -1);
            return new Vector2(0f, Mathf.Sqrt(2f * Gravity * burstApex));
        }

        private void Land()
        {
            CameraShake.Add(0.3f);
            Sound("boss_slam", 0.7f, 0.9f);
            for (int side = -1; side <= 1; side += 2)
                FxSprite.Spawn(ProceduralSprites.SoftCircle, new Vector2(transform.position.x + side * 0.7f, floorY + 0.3f), new Vector2(0.8f, 0.4f),
                               new Vector2(2.4f, 0.8f), new Color(0.5f, 0.38f, 0.28f, 0.7f), 0.3f);
        }

        private void DirtPuff(float x, float size, bool red)
        {
            Color c = red ? new Color(0.85f, 0.25f, 0.18f, 0.9f) : new Color(0.45f, 0.32f, 0.22f, 0.85f);
            FxSprite.Spawn(ProceduralSprites.SoftCircle, new Vector2(x + Random.Range(-0.7f, 0.7f), floorY + 0.1f),
                           new Vector2(0.3f, 0.2f) * size, new Vector2(1.1f, 0.6f) * size, c, 0.35f);
        }

        // ---------------- Dirt in the Eyes

        private void FlingDirt()
        {
            PlayAnim("swipe");
            Sound("wave", 1f, 0.6f);
            Vector2 from = Center + new Vector2(facing * 0.8f, 0.4f);
            Vector2 to = player ? PlayerCenter : from + new Vector2(facing * 6f, 0f);
            // aim a little above you so the lob comes down on you
            Vector2 aim = (to + Vector2.up * Mathf.Clamp(Mathf.Abs(to.x - from.x) * 0.25f, 0.5f, 3f) - from).normalized;
            int n = Mathf.Max(1, clods);
            for (int i = 0; i < n; i++)
            {
                float a = (i - (n - 1) * 0.5f) * clodSpread;
                var p = EnemyProjectile.Spawn(from, Quaternion.Euler(0f, 0f, a) * aim, dirt, gameObject);
                if (p) shots.Add(p);
            }
        }

        // ================================================================== phases, stagger, death

        private void StartRage()
        {
            phase2 = true;
            health.SetInvulnerable(true);
            Enter(State.Rage, 1.3f);
            PlayAnim("guard");
            Sound("telegraph_heavy", 1f, 0.5f);
            CameraShake.Add(0.6f);
            FxSprite.Ring(Center, 4f, new Color(1f, 0.35f, 0.25f, 0.85f), 0.45f);
            FxSprite.Ring(Center, 7f, new Color(1f, 0.5f, 0.3f, 0.6f), 0.7f);
            DebugHUD.Message($"{bossName} gets serious!", 2f);
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (!phase2 && !rageQueued && health.Current > 0 && health.Current <= health.Max / 2) rageQueued = true;
        }

        /// <summary>Item staggers have a cooldown on a boss; parries and pogo breaks always work. Not while he's underground.</summary>
        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (hidden || state is State.Intro or State.Rage or State.DigDive || Time.time < staggerImmuneUntil) return;
            duration = Mathf.Min(duration, 2f);
            staggerImmuneUntil = Time.time + duration + 3f;
            base.Stagger(duration, damageMultiplier);
        }

        protected override void OnStaggered()
        {
            swipeHitbox.SetActive(false);
            uppercutHitbox.SetActive(false);
            swipesLeft = burstsLeft = 0;
            PlayAnim("dazed");
            Sound("bonk", 1f, 0.7f);
            Enter(State.Reposition, 0.3f); // back on his feet when it ends
        }

        protected override void OnAIDisabled()
        {
            if (swipeHitbox) swipeHitbox.SetActive(false);
            if (uppercutHitbox) uppercutHitbox.SetActive(false);
            if (hidden) Surface();
        }

        protected override void OnDeath(DamageInfo info)
        {
            if (hidden) Surface();
            PlayerBlinded.ClearAll();
            foreach (var p in shots) if (p) Destroy(p.gameObject);
            CameraShake.Add(0.9f);
            HitStop.Do(0.15f);
            Sound("boss_slam", 1f, 0.6f);
            FxSprite.Ring(Center, 4f, new Color(1f, 0.9f, 0.6f, 0.9f), 0.5f);
            DebugHUD.Message($"{bossName} bows. \"Well fought.\"", 3f);
        }

        // ================================================================== look

        protected override Color TintColor(float now) => state switch
        {
            State.ComboTell => feint && now >= feintFrom ? new Color(1f, 0.95f, 0.6f) : Blink(now, new Color(1f, 0.95f, 0.6f)), // yellow: parry
            State.ComboStrike => new Color(1f, 0.95f, 0.6f),
            State.Guard => guardColor,
            State.Counter => new Color(1f, 0.25f, 0.2f),
            State.DigDive => Blink(now, new Color(1f, 0.15f, 0.15f)),                                  // red: unparryable
            State.FlingTell => Blink(now, new Color(1f, 0.6f, 0.3f)),
            State.Rage => Blink(now, new Color(1f, 0.25f, 0.2f)),
            State.Dazed or State.Open or State.ComboRecover => new Color(0.75f, 0.8f, 1f),              // tired: hit him now
            _ => phase2 ? Color.Lerp(baseColor, new Color(1f, 0.6f, 0.55f), 0.25f) : baseColor,
        };

        // ================================================================== health bar

        private GUIStyle nameStyle, cardStyle;

        private void OnGUI()
        {
            if (IsDead || !introCard || GameMenus.IsOpen) return;
            nameStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.LowerCenter, richText = true };
            cardStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 40, alignment = TextAnchor.MiddleCenter, richText = true };

            float w = Mathf.Min(640f, Screen.width * 0.6f), h = 14f;
            var bar = new Rect((Screen.width - w) * 0.5f, Screen.height - 46f, w, h);
            GUI.Label(new Rect(bar.x, bar.y - 30f, w, 28f), $"<b>{bossName}</b>", nameStyle);
            Fill(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), new Color(0f, 0f, 0f, 0.75f));
            float frac = health.Max > 0 ? Mathf.Clamp01(health.Current / (float)health.Max) : 0f;
            Fill(new Rect(bar.x, bar.y, bar.width * frac, bar.height), phase2 ? new Color(0.9f, 0.3f, 0.25f) : new Color(0.9f, 0.7f, 0.25f));
            Fill(new Rect(bar.x + bar.width * 0.5f - 1f, bar.y, 2f, bar.height), new Color(1f, 1f, 1f, 0.5f)); // the phase line

            if (Time.time < nameCardUntil)
            {
                float a = Mathf.Clamp01((nameCardUntil - Time.time) / 0.6f);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 50f), $"<b>{bossName.ToUpperInvariant()}</b>", cardStyle);
                GUI.Label(new Rect(0, Screen.height * 0.3f + 44f, Screen.width, 30f), $"<i>{bossTitle}</i>", nameStyle);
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
