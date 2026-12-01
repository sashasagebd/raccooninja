using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// MOLE CRICKET DRUMMER (Roots floor 2+, Dec 2026). Fights to a beat you can hear: every move lands on a drum beat, so
    /// you can learn to dodge it by ear. One bar = 8 beats:
    /// <list type="bullet">
    /// <item>beats 1–3 <b>drum</b> (a thump each beat; it pulses);</item>
    /// <item>beat 3 blinks <b>red</b>, beat 4 sends a <b>ground wave</b> rolling along the floor both ways (jump it);</item>
    /// <item>beats 5–6 drum;</item>
    /// <item>beat 7 it <b>burrows</b> (can't be hurt) and a ripple follows you; beat 8 it <b>bursts up</b> under the ripple
    /// with its claws (yellow, parryable → stunned);</item>
    /// <item>it lands <b>dazed</b> for the first 2 beats of the next bar: the opening.</item>
    /// </list>
    /// Below half health the tempo speeds up and the wave doubles. Three hits while it drums break the rhythm (stagger).
    /// </summary>
    public class EnemyMoleCricket : EnemyBase, IParryable
    {
        public override int ThreatCost => 5;
        public override int MaxPerRoom => 1;
        public override float MinSpawnWidth => 6f;

        private enum Phase { Drum, Dazed, Burrowed, Stunned }

        [Header("Rhythm")]
        [SerializeField] private float beat = 0.6f;
        [SerializeField] private float fastBeat = 0.45f;
        [SerializeField] private float detectRange = 12f;
        [Tooltip("Hits while it drums that break its rhythm (a stagger).")]
        [SerializeField] private int hitsToBreak = 3;
        [SerializeField] private float breakStun = 1.4f;

        [Header("Ground wave")]
        [SerializeField] private ProjectileSettings wave = new()
        {
            damage = 1, knockback = 9f, speed = 7f, gravity = 0f, lifetime = 2.4f, radius = 0.4f, unblockable = true,
            length = 1.6f, color = new Color(0.55f, 0.4f, 0.28f),
        };

        [Header("Burrow lunge")]
        [SerializeField] private float burstSpeed = 14f;
        [SerializeField] private float rippleSpeed = 6f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockback = 12f;
        [SerializeField] private float parryStun = 1.6f;

        [Header("Colors")]
        [SerializeField] private Color parryTell = new(1f, 0.95f, 0.55f);
        [SerializeField] private Color redTell = new(1f, 0.15f, 0.15f);

        private Phase phase = Phase.Drum;
        private int beatIndex;           // 0..7 in the bar
        private float nextBeatAt = -1f, stunUntil, pulseUntil;
        private int drumHits;
        private float rippleX;
        private bool bursting;
        private EnemyHitbox clawBox;
        private SpriteRenderer ripple;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool IsAttackHitbox(EnemyHitbox h) => h == clawBox;
        public override bool IsImmobilized => phase == Phase.Stunned || phase == Phase.Dazed || base.IsImmobilized;
        public override bool IsStaggered => phase == Phase.Stunned || base.IsStaggered;
        protected override bool ContactDamageActive => base.ContactDamageActive && phase != Phase.Burrowed;
        private float Beat => health.Current < health.Max * 0.5f ? fastBeat : beat;
        private bool Phase2 => health.Current < health.Max * 0.5f;

        protected override void Awake()
        {
            base.Awake();
            Vector2 size = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size : new Vector2(1.3f, 0.9f);
            clawBox = NewAttackHitbox("ClawHitbox", size + new Vector2(0.4f, 0.8f), new Vector2(0f, 0.3f), true, damage, knockback);
            health.DamageFilters.Add(_ => phase == Phase.Burrowed); // can't be hurt underground

            var r = new GameObject("BurrowRipple");
            ripple = r.AddComponent<SpriteRenderer>();
            ripple.sprite = ProceduralSprites.SoftCircle;
            ripple.color = new Color(0.5f, 0.38f, 0.25f, 0.8f);
            ripple.sortingOrder = 6;
            ripple.enabled = false;
        }

        private void OnDestroy()
        {
            if (ripple) Destroy(ripple.gameObject);
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f || phase == Phase.Burrowed) return;
            Stun(duration, damageMultiplier);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
            if (phase == Phase.Stunned)
            {
                if (now >= stunUntil) { health.IncomingDamageMultiplier = 1f; phase = Phase.Drum; beatIndex = 0; nextBeatAt = now + Beat; }
                return v;
            }
            if (bursting)
            {
                // flying up out of the ground; the claws are out until it comes back down
                if (rb.linearVelocity.y <= 0f && IsGrounded) { bursting = false; clawBox.SetActive(false); }
                return rb.linearVelocity;
            }
            if (!player || !IsAlerted) return v;
            if (nextBeatAt < 0f) { nextBeatAt = now + Beat; beatIndex = 0; }

            if (phase == Phase.Burrowed && ripple)
            {
                // the ripple slides along the floor after you
                rippleX = Mathf.MoveTowards(rippleX, player.position.x, rippleSpeed * Dt);
                ripple.transform.position = new Vector3(rippleX, Feet.y + 0.1f, 0f);
                ripple.transform.localScale = new Vector3(1.4f, 0.35f + 0.1f * Mathf.Sin(now * 30f), 1f);
            }

            if (now < nextBeatAt) return v;
            nextBeatAt = now + Beat;
            OnBeat(beatIndex, now);
            beatIndex = (beatIndex + 1) % 8;
            return v;
        }

        private void OnBeat(int i, float now)
        {
            switch (i)
            {
                case 0: case 1:
                    if (phase == Phase.Dazed && i == 1) { phase = Phase.Drum; break; } // the opening ends after 2 beats
                    if (phase == Phase.Dazed) break;
                    Drum(now);
                    break;
                case 2:
                    phase = Phase.Drum;
                    Drum(now); // this beat blinks red: the wave comes next
                    break;
                case 3:
                    Waves();
                    break;
                case 4: case 5:
                    Drum(now);
                    break;
                case 6:
                    Burrow();
                    break;
                case 7:
                    Burst();
                    break;
            }
        }

        private void Drum(float now)
        {
            pulseUntil = now + 0.12f;
            FacePlayer();
            Sound("land", 0.9f, 0.55f);
            CameraShake.Add(0.03f);
        }

        private void Waves()
        {
            drumHits = 0;
            Vector2 from = new(transform.position.x, Feet.y + wave.radius + 0.05f);
            foreach (int side in new[] { -1, 1 })
            {
                EnemyProjectile.Spawn(from + new Vector2(side * (BodyHalf.x + 0.3f), 0f), new Vector2(side, 0f), wave, by: name);
                if (Phase2) // a second wave right behind, a little faster
                {
                    var fast = wave;
                    fast.speed *= 1.35f;
                    EnemyProjectile.Spawn(from + new Vector2(side * (BodyHalf.x + 0.3f), 0f), new Vector2(side, 0f), fast, by: name);
                }
            }
            Sound("boss_slam", 0.7f, 1.3f);
            CameraShake.Add(0.12f);
        }

        private void Burrow()
        {
            phase = Phase.Burrowed;
            drumHits = 0;
            if (body) body.enabled = false;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
            if (bodyCollider) bodyCollider.enabled = false;
            rippleX = transform.position.x;
            if (ripple) ripple.enabled = true;
            FxSprite.Spawn(ProceduralSprites.SoftCircle, Feet, Vector2.one * 0.5f, new Vector2(2.2f, 0.8f), new Color(0.5f, 0.38f, 0.25f, 0.7f), 0.3f);
            Sound("dash", 0.7f, 0.6f);
        }

        private void Burst()
        {
            if (phase != Phase.Burrowed) return;
            if (ripple) ripple.enabled = false;
            Vector2 at = new(rippleX, Feet.y);
            // stand on the floor under the ripple
            var floor = Physics2D.Raycast(new Vector2(rippleX, Feet.y + 1.5f), Vector2.down, 4f, groundMask);
            if (floor) at.y = floor.point.y;
            Vector2 center = at + Vector2.up * (BodyHalf.y + 0.05f);
            rb.position = center;
            transform.position = center;
            rb.bodyType = RigidbodyType2D.Dynamic;
            if (bodyCollider) bodyCollider.enabled = true;
            if (body) body.enabled = true;
            phase = Phase.Dazed; // lands dazed for the first beats of the next bar
            rb.linearVelocity = new Vector2(0f, burstSpeed);
            bursting = true;
            clawBox.SetActive(true);
            FacePlayer();
            Sound("boss_slam", 0.8f, 1.1f);
            FxSprite.Spawn(ProceduralSprites.SoftCircle, at, Vector2.one * 0.6f, new Vector2(2.6f, 1.2f), new Color(0.5f, 0.38f, 0.25f, 0.8f), 0.3f);
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (phase != Phase.Drum) return;
            drumHits++;
            if (drumHits >= hitsToBreak) Stun(breakStun, 1.5f); // you broke its rhythm
        }

        private void Stun(float duration, float multiplier)
        {
            clawBox.SetActive(false);
            bursting = false;
            if (phase == Phase.Burrowed)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                if (bodyCollider) bodyCollider.enabled = true;
                if (body) body.enabled = true;
                if (ripple) ripple.enabled = false;
            }
            phase = Phase.Stunned;
            stunUntil = Time.time + duration;
            drumHits = 0;
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
            Sound("bonk", 0.8f, 0.8f);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, 2f);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (bursting || phase == Phase.Burrowed) return;
            base.ApplyKnockback(info, kb);
        }

        private void Update()
        {
            if (!body) return;
            // the drum pulse: a quick squash on every beat
            float t = Time.time < pulseUntil ? (pulseUntil - Time.time) / 0.12f : 0f;
            body.transform.localScale = new Vector3(bodyBaseScale.x * (1f + 0.12f * t), bodyBaseScale.y * (1f - 0.12f * t), bodyBaseScale.z);
            PlayAnim(phase switch { Phase.Burrowed => "burrow", Phase.Dazed or Phase.Stunned => "dazed", _ => bursting ? "lunge" : "idle" }, // idle = the drum loop
                     phase == Phase.Drum && !bursting ? 1f : 0f);
        }

        protected override void OnAIDisabled()
        {
            clawBox.SetActive(false);
            if (phase == Phase.Burrowed) Stun(0.1f, 1f);
        }

        protected override Color TintColor(float now)
        {
            if (phase == Phase.Stunned || phase == Phase.Dazed) return staggerTint;
            if (bursting) return parryTell;
            if (phase == Phase.Drum && beatIndex == 3) return Blink(now, redTell);     // the beat before the wave
            if (phase == Phase.Burrowed) return parryTell;
            return baseColor;
        }
    }
}
