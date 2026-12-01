using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// GIANT EARTHWORM (Nov 30, Roots): lives under the floor. A dirt ripple shows where it'll come up (where you stood),
    /// then it surges out in a tall arc and dives back in a few tiles on, its body trailing behind like a breaching whale.
    /// Every part of it hurts on touch (unparryable). While it's out you can hit it anywhere and pogo along its segments;
    /// the head takes ×<see cref="headMultiplier"/>. Underground it can't be hurt.
    /// </summary>
    public class EnemyEarthworm : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Floor;
        public override float MinSpawnWidth => 6f;
        public override int ThreatCost => 3;

        [SerializeField] private float detectRange = 11f;
        [SerializeField] private float rippleTell = 0.9f;
        [Tooltip("How far it travels along the floor in one breach.")]
        [SerializeField] private float span = 7f;
        [SerializeField] private float apexHeight = 4.5f;
        [SerializeField] private float breachTime = 1.3f;
        [SerializeField] private float underTime = 1.4f;
        [SerializeField] private int segments = 5;
        [Tooltip("Arc time between one segment and the next.")]
        [SerializeField] private float segmentLag = 0.09f;
        [SerializeField] private float headMultiplier = 2f;
        [SerializeField] private Color segmentColor = new(0.85f, 0.55f, 0.55f);

        private enum State { Under, Ripple, Breach }
        private State state = State.Under;
        private float stateStart, stateUntil, floorY, x0, x1;
        private int dir = 1;
        private Rect arena;
        private bool hasArena;
        private readonly List<Transform> segs = new();
        private readonly List<Collider2D> segCols = new();
        private readonly List<EnemyHitbox> segHits = new();
        private Renderer[] artRenderers;
        private EnemyHitbox headHit;
        private float nextRippleFxAt;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool ContactDamageActive => false; // its own hitboxes hurt, only while it's out
        public override bool IsImmobilized => base.IsImmobilized || state != State.Breach;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
            if (bodyCollider) bodyCollider.isTrigger = true; // it goes through the floor: no shoving
            hitKnockbackResist = 1f;
        }

        protected override void Start()
        {
            base.Start();
            Physics2D.SyncTransforms();
            var hit = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.5f, Vector2.down, 10f, groundMask);
            floorY = hit ? hit.point.y : transform.position.y - BodyHalf.y;
            hasArena = EnemyProjectile.ArenaAt(transform.position, out arena);
            artRenderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), r => r.enabled); // not the hidden greybox boxes
            BuildSegments();
            headHit = MakeHitbox(transform, BodyHalf.x);
            var sneak = health.HitMultiplier;
            health.HitMultiplier = info => (sneak != null ? sneak(info) : 1f) * HeadScale(info);
            GoUnder(Time.time);
        }

        // ================================================================== body

        private void BuildSegments()
        {
            int enemyLayer = gameObject.layer;
            float r = Mathf.Max(0.35f, BodyHalf.y * 0.85f);
            for (int i = 0; i < segments; i++)
            {
                var go = new GameObject($"Segment{i}") { layer = enemyLayer };
                go.transform.SetParent(transform, false); // a child, so slashes on it find the worm's Health
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = r * (1f - i * 0.06f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.SoftCircle;
                sr.color = Color.Lerp(segmentColor, segmentColor * 0.8f, i % 2);
                sr.sortingOrder = 4;
                go.transform.localScale = Vector3.one * col.radius * 2.2f;
                col.radius /= go.transform.localScale.x; // the collider scales with the sprite
                segs.Add(go.transform);
                segCols.Add(col);
                segHits.Add(MakeHitbox(go.transform, 0.4f));
            }
        }

        private EnemyHitbox MakeHitbox(Transform parent, float radius)
        {
            var go = new GameObject("TouchHurts") { layer = LayerMask.NameToLayer("EnemyAttack") };
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<CircleCollider2D>();
            c.isTrigger = true;
            c.radius = radius;
            if (parent != transform) c.radius /= Mathf.Max(0.01f, parent.localScale.x);
            var hb = go.AddComponent<EnemyHitbox>();
            hb.Parryable = false;
            hb.Damage = 1;
            hb.Knockback = 11f;
            hb.SetActive(false);
            return hb;
        }

        /// <summary>The head (this object) takes ×2; the closest part to where you hit from decides.</summary>
        private float HeadScale(DamageInfo info)
        {
            if (!info.IsSlash) return 1f;
            float head = Vector2.Distance(info.SourcePosition, transform.position);
            foreach (var s in segs)
                if (s && s.gameObject.activeSelf && Vector2.Distance(info.SourcePosition, s.position) < head) return 1f;
            FxSprite.Ring(transform.position, 1f, new Color(1f, 0.9f, 0.4f, 0.9f), 0.2f);
            return headMultiplier;
        }

        // ================================================================== brain

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Under:
                    if (player && IsAlerted && now >= stateUntil) StartRipple(now);
                    return Vector2.zero;

                case State.Ripple:
                    if (now >= nextRippleFxAt)
                    {
                        nextRippleFxAt = now + 0.12f;
                        FxSprite.Spawn(ProceduralSprites.SoftCircle, new Vector2(x0 + Random.Range(-0.8f, 0.8f), floorY + 0.1f),
                                       new Vector2(0.3f, 0.2f), new Vector2(0.9f, 0.5f), new Color(0.45f, 0.32f, 0.22f, 0.85f), 0.35f);
                    }
                    if (now >= stateUntil) StartBreach(now);
                    return Vector2.zero;

                case State.Breach:
                {
                    Face(dir); // first: segments are placed mirrored with its facing
                    float t = (now - stateStart) / breachTime;
                    Vector2 head = Arc(t);
                    SetPart(-1, head, t, head);
                    for (int i = 0; i < segs.Count; i++)
                    {
                        float ti = t - (i + 1) * segmentLag / breachTime;
                        SetPart(i, Arc(ti), ti, head);
                    }
                    if (t >= 1f + (segs.Count + 1) * segmentLag / breachTime) GoUnder(now);
                    return (head - rb.position) / Mathf.Max(0.0001f, Dt);
                }
            }
            return Vector2.zero;
        }

        /// <summary>The breach arc: starts and ends under the floor, peaks <see cref="apexHeight"/> above it.</summary>
        private Vector2 Arc(float t)
        {
            float x = Mathf.LerpUnclamped(x0, x1, t);
            float y = floorY - 1.4f + (apexHeight + 1.4f) * 4f * t * (1f - t);
            return new Vector2(x, y);
        }

        /// <summary>Shows a part (head = -1) only while it's above the floor.</summary>
        /// <param name="head">Where the head (this object) will be after this step: segments are its children, placed
        /// relative to it (mirrored with its facing).</param>
        private void SetPart(int i, Vector2 at, float t, Vector2 head)
        {
            bool above = t > 0f && t < 1f && at.y > floorY - 0.2f;
            if (i < 0)
            {
                foreach (var r in artRenderers) if (r) r.enabled = above;
                if (bodyCollider) bodyCollider.enabled = above;
                headHit.SetActive(above);
                return;
            }
            Vector2 local = at - head;
            segs[i].localPosition = new Vector3(local.x * facing, local.y, 0f);
            segs[i].gameObject.SetActive(above);
            segHits[i].SetActive(above);
        }

        private void StartRipple(float now)
        {
            if (!player) return;
            state = State.Ripple;
            stateUntil = now + rippleTell;
            // it comes up where you're standing, heading toward the roomier side
            float px = PlayerFeet.x;
            float lo = hasArena ? arena.xMin + 1f : px - 20f, hi = hasArena ? arena.xMax - 1f : px + 20f;
            dir = (hi - px) >= (px - lo) ? 1 : -1;
            x0 = Mathf.Clamp(px, lo, hi);
            x1 = Mathf.Clamp(x0 + dir * span, lo, hi);
            if (Mathf.Abs(x1 - x0) < span * 0.5f) { dir = -dir; x1 = Mathf.Clamp(x0 + dir * span, lo, hi); }
            Sound("telegraph", 0.6f, 0.6f);
        }

        private void StartBreach(float now)
        {
            state = State.Breach;
            stateStart = now;
            health.SetInvulnerable(false);
            rb.position = Arc(0f);
            CameraShake.Add(0.2f);
            Sound("boss_slam", 0.5f, 1.2f);
            PlayAnim("breach");
        }

        private void GoUnder(float now)
        {
            state = State.Under;
            stateUntil = now + underTime;
            health.SetInvulnerable(true);
            SetPart(-1, rb ? rb.position : (Vector2)transform.position, -1f, default);
            for (int i = 0; i < segs.Count; i++) { segs[i].gameObject.SetActive(false); segHits[i].SetActive(false); }
            rb.position = new Vector2(rb.position.x, floorY - 1.4f);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb) { } // it's mid-arc

        protected override void OnDeath(DamageInfo info)
        {
            foreach (var s in segs)
            {
                if (!s || !s.gameObject.activeSelf) continue;
                FxSprite.Spawn(ProceduralSprites.SoftCircle, s.position, new Vector2(0.6f, 0.6f), new Vector2(1.2f, 1.2f), segmentColor, 0.35f);
                s.gameObject.SetActive(false);
            }
        }

        protected override Color TintColor(float now) => baseColor;
    }
}
