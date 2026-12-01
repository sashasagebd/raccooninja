using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// <b>Boss 2: The Termite Queen</b> (decided Nov 30). A huge, rooted queen in the middle of a plain 2×2 arena. She never
    /// moves; she rotates four moves (never the same one twice in a row):
    /// <list type="bullet">
    /// <item><b>Call the Colony</b> (orange): the tunnels low in both side walls each send a column of workers crawling
    /// toward her (the middle). They rejoin her if they get there.</item>
    /// <item><b>Brood Burst</b> (yellow): workers hatch around her and march outward to the walls, where they burrow away.</item>
    /// <item><b>Acid Spit</b> (orange): lobs acid globs at and around you; each leaves a slowing puddle.</item>
    /// <item><b>Royal Pulse</b> (red, unparryable): a shockwave all around her out to <see cref="pulseRadius"/>, so standing
    /// next to her is risky. Picked more when you've been close. She rests afterwards (blue: the opening).</item>
    /// </list>
    /// <b>Pogo her head:</b> down-slashes on her deal ×<see cref="headMultiplier"/>. Below half health she rages (phase 2):
    /// faster, longer columns, bigger broods, more globs, and a second pulse.
    /// Workers are <see cref="EnemyTermiteWorker"/> (contact damage, one hit, pogo off them).
    /// </summary>
    public class EnemyTermiteQueen : EnemyBase
    {
        public override bool IsBoss => true;
        public override int ThreatCost => 0;
        public override int MaxPerRoom => 1;
        public override EnemyRole Role => EnemyRole.Melee;

        [Header("Boss")]
        [SerializeField] private string bossName = "The Termite Queen";
        [SerializeField] private float phase2Speed = 1.25f;
        [Tooltip("Gap between moves (seconds, before phase speed-up).")]
        [SerializeField] private float moveGap = 1.1f;
        [Tooltip("Down-slashes (pogos) on her deal this much more.")]
        [SerializeField] private float headMultiplier = 2f;

        [Header("Workers")]
        [SerializeField] private EnemyTermiteWorker workerPrefab;
        [Tooltip("Most workers alive at once (phase 1, phase 2).")]
        [SerializeField] private Vector2Int maxWorkers = new(8, 12);

        [Header("Call the Colony (wall tunnels)")]
        [SerializeField] private float colonyTell = 0.8f;
        [Tooltip("Workers per tunnel (phase 1, phase 2).")]
        [SerializeField] private Vector2Int colonyCount = new(3, 4);
        [SerializeField] private float colonyInterval = 0.55f;

        [Header("Brood Burst")]
        [SerializeField] private float broodTell = 0.7f;
        [Tooltip("Workers hatched around her (phase 1, phase 2), split between both sides.")]
        [SerializeField] private Vector2Int broodCount = new(4, 6);
        [SerializeField] private float broodInterval = 0.25f;

        [Header("Acid Spit")]
        [SerializeField] private float spitTell = 0.55f;
        [Tooltip("Globs per spit (phase 1, phase 2).")]
        [SerializeField] private Vector2Int globCount = new(3, 5);
        [SerializeField] private float globSpread = 2.5f;
        [SerializeField] private ProjectileSettings acid = ProjectileSettings.SapGlob;

        [Header("Royal Pulse")]
        [SerializeField] private float pulseTell = 0.85f;
        [SerializeField] private float pulseRadius = 4.5f;
        [SerializeField] private float pulseKnockback = 14f;
        [SerializeField] private float restTime = 1.3f;
        [Tooltip("You've been this close for this long: she prefers the pulse.")]
        [SerializeField] private Vector2 crowdedRangeTime = new(5f, 1.5f);

        private enum State { Intro, Idle, ColonyTell, Colony, BroodTell, Brood, SpitTell, PulseTell, Rest, Rage }
        private enum Move { None, Colony, Brood, Spit, Pulse }

        private State state = State.Intro;
        private float stateStart, stateEnd, nextSpawnAt, crowdedSince = -1f, nameCardUntil;
        private Move lastMove = Move.None;
        private bool phase2, rageQueued, pulsedTwice;
        private int spawnsLeft, broodIndex;
        private float floorY, leftTunnelX, rightTunnelX;
        private readonly List<EnemyTermiteWorker> workers = new();
        private readonly List<GameObject> props = new();
        private GameObject pulsePreview;

        private float Pace => phase2 ? phase2Speed : 1f;
        private int P(Vector2Int v) => phase2 ? v.y : v.x;
        public override bool IsImmobilized => base.IsImmobilized || state == State.Intro;
        protected override bool ContactDamageActive => state != State.Intro && state != State.Rage && base.ContactDamageActive;
        private Vector2 Center => bodyCollider ? (Vector2)bodyCollider.bounds.center : (Vector2)transform.position;

        protected override void Awake()
        {
            base.Awake();
            hitKnockbackResist = 1f; // rooted
            acid.color = new Color(0.55f, 0.85f, 0.25f);
        }

        protected override void Start()
        {
            base.Start();
            AlertNow();
            var sneak = health.HitMultiplier;
            health.HitMultiplier = info => (sneak != null ? sneak(info) : 1f) * HeadScale(info);
            // sit on the floor under where she was placed (the arena's reward marker, which is on the floor)
            Physics2D.SyncTransforms();
            var hit = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 6f, Vector2.down, 26f, groundMask);
            floorY = hit ? hit.point.y : transform.position.y;
            float feet = bodyCollider ? bodyCollider.bounds.min.y - transform.position.y : -BodyHalf.y;
            transform.position = new Vector3(transform.position.x, floorY - feet + 0.02f, transform.position.z);
            rb.position = transform.position;
            Physics2D.SyncTransforms();
            Rect r = room ? room.Bounds : new Rect(transform.position.x - 24f, floorY, 48f, 32f);
            leftTunnelX = r.xMin + 1.6f;
            rightTunnelX = r.xMax - 1.6f;
            MakeTunnel(leftTunnelX, 1);
            MakeTunnel(rightTunnelX, -1);
            health.SetInvulnerable(true);
            nameCardUntil = Time.time + 2.6f;
            Sound("boss_screech", 1f, 0.7f);
            PlayAnim("screech");
            CameraShake.Add(0.6f);
            Enter(State.Intro, 1.8f);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            ClearPreview();
            foreach (var p in props) if (p) Destroy(p);
            props.Clear();
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateStart = Time.time;
            stateEnd = Time.time + duration;
        }

        /// <summary>Down-slashes (pogos) on her: ×<see cref="headMultiplier"/>.</summary>
        private float HeadScale(DamageInfo info)
        {
            if (!info.IsSlash || !info.Source || !info.Source.TryGetComponent(out PlayerCombat pc)) return 1f;
            if (pc.CurrentAttack != AttackDirection.Down) return 1f;
            FxSprite.Ring(Center + Vector2.up * BodyHalf.y * 0.7f, 1.3f, new Color(1f, 0.9f, 0.4f, 0.9f), 0.25f);
            return headMultiplier;
        }

        // ================================================================== brain

        protected override Vector2 Think(Vector2 v, float now)
        {
            workers.RemoveAll(w => w == null || w.IsDead);
            if (player) FacePlayer();
            TrackCrowding(now);
            bool timeUp = now >= stateEnd;

            if (rageQueued && state is State.Idle or State.Rest)
            {
                rageQueued = false;
                StartRage();
                return new Vector2(0f, v.y);
            }

            switch (state)
            {
                case State.Intro:
                    if (timeUp) { health.SetInvulnerable(false); Idle(); }
                    break;

                case State.Idle:
                    PlayAnim("idle");
                    if (timeUp) StartMove(PickMove());
                    break;

                case State.ColonyTell:
                    if (timeUp)
                    {
                        Enter(State.Colony, 99f);
                        spawnsLeft = P(colonyCount);
                        nextSpawnAt = now;
                    }
                    break;

                case State.Colony:
                    if (now >= nextSpawnAt)
                    {
                        if (spawnsLeft <= 0) { Idle(); break; }
                        spawnsLeft--;
                        nextSpawnAt = now + colonyInterval / Pace;
                        float stop = BodyHalf.x + 0.4f;
                        SpawnWorker(new Vector2(leftTunnelX, floorY + 0.4f), Center.x - stop);
                        SpawnWorker(new Vector2(rightTunnelX, floorY + 0.4f), Center.x + stop);
                        Sound("bomb_drop", 0.5f, 0.8f);
                    }
                    break;

                case State.BroodTell:
                    if (timeUp)
                    {
                        Enter(State.Brood, 99f);
                        spawnsLeft = P(broodCount);
                        broodIndex = 0;
                        nextSpawnAt = now;
                        CameraShake.Add(0.25f);
                    }
                    break;

                case State.Brood:
                    if (now >= nextSpawnAt)
                    {
                        if (spawnsLeft <= 0) { Idle(); break; }
                        spawnsLeft--;
                        nextSpawnAt = now + broodInterval / Pace;
                        int side = broodIndex++ % 2 == 0 ? 1 : -1;
                        Vector2 at = new Vector2(Center.x + side * (BodyHalf.x + 0.5f), floorY + 0.4f);
                        SpawnWorker(at, side > 0 ? rightTunnelX : leftTunnelX);
                        FxSprite.Spawn(ProceduralSprites.SoftCircle, at, new Vector2(0.4f, 0.4f), new Vector2(1.4f, 0.8f),
                                       new Color(0.95f, 0.9f, 0.7f, 0.8f), 0.3f);
                        Sound("spore", 0.6f, 1.4f);
                    }
                    break;

                case State.SpitTell:
                    if (timeUp) { Spit(); Idle(); }
                    break;

                case State.PulseTell:
                    UpdatePreview(now);
                    if (timeUp)
                    {
                        Pulse();
                        if (phase2 && !pulsedTwice) { pulsedTwice = true; Enter(State.PulseTell, pulseTell * 0.6f / Pace); ShowPreview(); }
                        else { pulsedTwice = false; ClearPreview(); Enter(State.Rest, restTime / Pace); PlayAnim("rest"); }
                    }
                    break;

                case State.Rest:
                    if (timeUp) Idle();
                    break;

                case State.Rage:
                    if (timeUp) { health.SetInvulnerable(false); Idle(); }
                    break;
            }
            return new Vector2(0f, v.y); // rooted
        }

        private void Idle() => Enter(State.Idle, moveGap / Pace);

        /// <summary>How long you've stood within <see cref="crowdedRangeTime"/>.x of her.</summary>
        private void TrackCrowding(float now)
        {
            bool close = player && Mathf.Abs(PlayerCenter.x - Center.x) < crowdedRangeTime.x;
            if (!close) crowdedSince = -1f;
            else if (crowdedSince < 0f) crowdedSince = now;
        }

        private Move PickMove()
        {
            bool crowded = crowdedSince >= 0f && Time.time - crowdedSince > crowdedRangeTime.y;
            if (crowded && lastMove != Move.Pulse) return Move.Pulse;
            var options = new List<Move> { Move.Colony, Move.Brood, Move.Spit, Move.Pulse };
            options.Remove(lastMove);
            if (workers.Count >= P(maxWorkers) - 1) { options.Remove(Move.Colony); options.Remove(Move.Brood); }
            if (options.Count == 0) options.Add(Move.Spit);
            return options[Random.Range(0, options.Count)];
        }

        private void StartMove(Move m)
        {
            lastMove = m;
            switch (m)
            {
                case Move.Colony:
                    Enter(State.ColonyTell, colonyTell / Pace);
                    PlayAnim("screech");
                    Sound("boss_screech", 0.8f, 1.3f);
                    foreach (float x in new[] { leftTunnelX, rightTunnelX })
                        FxSprite.Ring(new Vector2(x, floorY + 0.9f), 1.4f, new Color(1f, 0.6f, 0.25f, 0.9f), colonyTell / Pace);
                    break;
                case Move.Brood:
                    Enter(State.BroodTell, broodTell / Pace);
                    PlayAnim("brood");
                    Sound("telegraph", 0.8f, 0.9f);
                    break;
                case Move.Spit:
                    Enter(State.SpitTell, spitTell / Pace);
                    PlayAnim("spit");
                    Sound("telegraph", 0.8f, 1.2f);
                    break;
                case Move.Pulse:
                    crowdedSince = -1f;
                    Enter(State.PulseTell, pulseTell / Pace);
                    PlayAnim("pulse");
                    Sound("telegraph", 1f, 0.6f);
                    ShowPreview();
                    break;
            }
        }

        // ================================================================== moves

        private void SpawnWorker(Vector2 at, float targetX)
        {
            if (!workerPrefab || workers.Count >= P(maxWorkers)) return;
            Transform parent = room ? room.transform : transform.parent;
            EnemyTermiteWorker w = Instantiate(workerPrefab, at, Quaternion.identity, parent);
            w.March(targetX, phase2 ? 1.15f : 1f);
            workers.Add(w);
            if (room) room.AddToFight(w.gameObject);
        }

        private void Spit()
        {
            if (!player) return;
            Vector2 mouth = Center + new Vector2(facing * BodyHalf.x * 0.6f, BodyHalf.y * 0.8f);
            int n = P(globCount);
            for (int i = 0; i < n; i++)
            {
                float off = n == 1 ? 0f : Mathf.Lerp(-globSpread, globSpread, i / (float)(n - 1));
                Lob(mouth, new Vector2(PlayerCenter.x + off, floorY + 0.3f));
            }
            Sound("shoot", 0.9f, 0.7f);
            Sound("spore", 0.7f, 0.6f);
        }

        /// <summary>A glob on a ballistic arc that lands on <paramref name="target"/>.</summary>
        private void Lob(Vector2 from, Vector2 target)
        {
            Vector2 d = target - from;
            float t = Mathf.Clamp(Mathf.Abs(d.x) / 7f, 0.6f, 1.3f);
            float g = acid.gravity;
            var vel = new Vector2(d.x / t, (d.y + 0.5f * g * t * t) / t);
            var s = acid;
            s.speed = vel.magnitude;
            EnemyProjectile.Spawn(from, vel.normalized, s, gameObject);
        }

        /// <summary>The shockwave all around her (in the air too: get out of range).</summary>
        private void Pulse()
        {
            Vector2 c = Center;
            CameraShake.Add(0.45f);
            Sound("boss_slam", 1f, 0.9f);
            FxSprite.Ring(c, pulseRadius, new Color(1f, 0.35f, 0.25f, 0.9f), 0.35f);
            FxSprite.Ring(c, pulseRadius * 0.6f, new Color(1f, 0.6f, 0.3f, 0.7f), 0.25f);
            if (!player) return;
            if (Vector2.Distance(PlayerCenter, c) > pulseRadius + 0.3f) return;
            var target = player.GetComponent<Health>();
            if (target == null || !target.CanBeHurtBy(Team.Enemy)) return;
            target.TakeDamage(new DamageInfo
            {
                Amount = 1, SourcePosition = c, Knockback = pulseKnockback, Parryable = false,
                SourceTeam = Team.Enemy, Source = gameObject,
            });
        }

        /// <summary>A faint red disc showing the pulse's reach, filling in as it charges.</summary>
        private void ShowPreview()
        {
            ClearPreview();
            pulsePreview = new GameObject("PulsePreview");
            pulsePreview.transform.position = Center;
            var sr = pulsePreview.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.sortingOrder = 3;
            UpdatePreview(Time.time);
        }

        private void UpdatePreview(float now)
        {
            if (!pulsePreview) return;
            float t = Mathf.Clamp01((now - stateStart) / Mathf.Max(0.05f, stateEnd - stateStart));
            float d = pulseRadius * 2f * Mathf.Lerp(0.3f, 1f, t);
            pulsePreview.transform.localScale = new Vector3(d, d, 1f);
            var sr = pulsePreview.GetComponent<SpriteRenderer>();
            if (sr) sr.color = new Color(1f, 0.15f, 0.1f, Mathf.Lerp(0.12f, 0.35f, t));
        }

        private void ClearPreview()
        {
            if (pulsePreview) Destroy(pulsePreview);
            pulsePreview = null;
        }

        /// <summary>A dark hole low in the wall where the colony's workers come out.</summary>
        private void MakeTunnel(float x, int inward)
        {
            var go = new GameObject("ColonyTunnel");
            go.transform.position = new Vector3(x - inward * 0.6f, floorY + 0.9f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = new Color(0.08f, 0.04f, 0.02f, 0.95f);
            sr.sortingOrder = 2;
            go.transform.localScale = new Vector3(1.6f, 1.8f, 1f);
            if (room) go.transform.SetParent(room.transform, true);
            props.Add(go);
        }

        // ================================================================== phases, death

        private void StartRage()
        {
            phase2 = true;
            health.SetInvulnerable(true);
            Enter(State.Rage, 1.3f);
            PlayAnim("screech");
            Sound("boss_screech", 1f, 0.6f);
            CameraShake.Add(0.6f);
            FxSprite.Ring(Center, 4f, new Color(1f, 0.35f, 0.25f, 0.85f), 0.45f);
            FxSprite.Ring(Center, 7f, new Color(1f, 0.5f, 0.3f, 0.6f), 0.7f);
            DebugHUD.Message($"{bossName} is enraged!", 2f);
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (!phase2 && !rageQueued && health.Current > 0 && health.Current <= health.Max / 2) rageQueued = true;
        }

        /// <summary>Item staggers are capped on a boss (or she'd be stun-locked).</summary>
        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (state == State.Intro || state == State.Rage) return;
            base.Stagger(Mathf.Min(duration, 1.5f), damageMultiplier);
        }

        protected override void OnStaggered()
        {
            ClearPreview();
            spawnsLeft = 0;
            Enter(State.Idle, 0.3f);
        }

        protected override void OnDeath(DamageInfo info)
        {
            ClearPreview();
            foreach (var w in workers) if (w) w.Scatter();
            workers.Clear();
            Vector2 c = Center;
            CameraShake.Add(0.9f);
            HitStop.Do(0.15f);
            Sound("boss_screech", 1f, 0.5f);
            FxSprite.Ring(c, 4f, new Color(1f, 0.9f, 0.6f, 0.9f), 0.5f);
            DebugHUD.Message($"{bossName} falls!", 3f);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb) { } // rooted

        protected override Color TintColor(float now) => state switch
        {
            State.PulseTell => Blink(now, new Color(1f, 0.15f, 0.15f)),         // red: unparryable, get away
            State.ColonyTell or State.SpitTell => Blink(now, new Color(1f, 0.6f, 0.3f)),
            State.BroodTell => Blink(now, new Color(1f, 0.95f, 0.6f)),
            State.Rage => Blink(now, new Color(1f, 0.25f, 0.2f)),
            State.Rest => new Color(0.75f, 0.8f, 1f),                           // tired: hit her now
            _ => phase2 ? Color.Lerp(baseColor, new Color(1f, 0.6f, 0.55f), 0.25f) : baseColor,
        };

        // ================================================================== health bar

        private GUIStyle nameStyle, cardStyle;

        private void OnGUI()
        {
            if (IsDead || GameMenus.IsOpen) return;
            nameStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.LowerCenter, richText = true };
            cardStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 40, alignment = TextAnchor.MiddleCenter, richText = true };

            float w = Mathf.Min(640f, Screen.width * 0.6f), h = 14f;
            var bar = new Rect((Screen.width - w) * 0.5f, Screen.height - 46f, w, h);
            GUI.Label(new Rect(bar.x, bar.y - 30f, w, 28f), $"<b>{bossName}</b>", nameStyle);
            Fill(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), new Color(0f, 0f, 0f, 0.75f));
            float frac = health.Max > 0 ? Mathf.Clamp01(health.Current / (float)health.Max) : 0f;
            Fill(new Rect(bar.x, bar.y, bar.width * frac, bar.height), phase2 ? new Color(0.9f, 0.3f, 0.25f) : new Color(0.9f, 0.7f, 0.25f));
            Fill(new Rect(bar.x + bar.width * 0.5f - 1f, bar.y, 2f, bar.height), new Color(1f, 1f, 1f, 0.5f));

            if (Time.time < nameCardUntil)
            {
                float a = Mathf.Clamp01((nameCardUntil - Time.time) / 0.6f);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 50f), $"<b>{bossName.ToUpperInvariant()}</b>", cardStyle);
                GUI.Label(new Rect(0, Screen.height * 0.3f + 44f, Screen.width, 30f), "<i>mother of the heartwood colony</i>", nameStyle);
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
