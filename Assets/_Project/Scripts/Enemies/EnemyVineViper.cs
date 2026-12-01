using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// VINE VIPER (Canopy floor 1+, Dec 2026). Job: <b>spacing / anti-air</b> (bait and punish). Hangs coiled under a
    /// ceiling or plank and never moves from there. Come within <see cref="triggerRange"/> (below or beside it, with a
    /// clear line) and it strikes: a <b>yellow</b> tell, then its head shoots out along a line at you.
    /// <list type="bullet">
    /// <item><b>Parry</b> the strike → it hangs stunned at full stretch (×2 damage).</item>
    /// <item><b>Whiff</b> it (step back out of range) → it stays stretched for <see cref="stretchTime"/>: hit the head.</item>
    /// </list>
    /// Then it pulls back and coils. A static piece of the room: guards a jump, a ledge, a doorway.
    /// </summary>
    public class EnemyVineViper : EnemyBase, IParryable
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override bool HangsFromCeiling => true;
        public override int ThreatCost => 2;
        public override int MaxPerRoom => 3;

        private enum State { Coiled, Tell, Strike, Stretched, Retract, Stunned }

        [Header("Strike")]
        [Tooltip("Strikes when your body is this close to its head (with a clear line).")]
        [SerializeField] private float triggerRange = 3.4f;
        [Tooltip("How far the head shoots out (it aims at you, up to this far).")]
        [SerializeField] private float strikeRange = 3.8f;
        [Tooltip("Only strikes at you below this height over its head (it hangs: no striking straight up).")]
        [SerializeField] private float maxAbove = 0.5f;
        [SerializeField] private float tellTime = 0.4f;
        [SerializeField] private float strikeSpeed = 32f;
        [Tooltip("After a whiff it hangs at full stretch this long: the punish window.")]
        [SerializeField] private float stretchTime = 0.8f;
        [SerializeField] private float retractSpeed = 7f;
        [SerializeField] private float coilCooldown = 0.6f;
        [SerializeField] private int strikeDamage = 1;
        [SerializeField] private float strikeKnockback = 11f;
        [SerializeField] private float parryStun = 1.3f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Look")]
        [SerializeField] private Color tellColor = new(1f, 0.95f, 0.5f);
        [SerializeField] private Color neckColor = new(0.3f, 0.5f, 0.22f);
        [SerializeField] private float neckWidth = 0.28f;
        [Tooltip("Hangs this far below the ceiling (its coils fill the gap in the art).")]
        [SerializeField] private float hangDrop = 0.85f;

        private State state = State.Coiled;
        private float stateUntil, nextStrikeAt;
        private Vector2 anchor, strikePoint, ceilingPoint; // ceilingPoint: where it hangs from (the neck starts there)
        private EnemyHitbox fangHitbox;
        private SpriteRenderer neck;

        protected override float DetectRange => triggerRange + 3f;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == fangHitbox;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic; // it hangs there; the head moves along its own line
            Vector2 size = GetComponent<BoxCollider2D>() is BoxCollider2D b ? b.size : new Vector2(0.8f, 0.8f);
            var go = new GameObject("FangHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            go.AddComponent<BoxCollider2D>().size = size + Vector2.one * 0.3f;
            fangHitbox = go.AddComponent<EnemyHitbox>();
            fangHitbox.Parryable = true;
            fangHitbox.Damage = strikeDamage;
            fangHitbox.Knockback = strikeKnockback;
            fangHitbox.SetActive(false);
        }

        protected override void Start()
        {
            base.Start();
            // snap up so its top touches the ceiling above it (like the Bat Roost)
            var col = bodyCollider as BoxCollider2D;
            float top = col ? col.offset.y + col.size.y * 0.5f + col.edgeRadius : 0.4f;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.up, 6f, groundMask);
            if (hit) transform.position = new Vector3(transform.position.x, hit.point.y - top - hangDrop, transform.position.z);
            anchor = transform.position;
            ceilingPoint = new Vector2(anchor.x, hit ? hit.point.y : anchor.y + top + hangDrop);
            rb.position = anchor;

            var n = new GameObject("ViperNeck");
            n.transform.SetParent(transform.parent, false);
            neck = n.AddComponent<SpriteRenderer>();
            neck.sprite = ProceduralSprites.Square;
            neck.color = neckColor;
            neck.sortingOrder = 4; // behind the head
            neck.enabled = false;
            PlayAnim("idle");
        }

        private void OnDestroy()
        {
            if (neck) Destroy(neck.gameObject);
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        // ---------------------------------------------------------------- AI

        private bool InStrikeZone()
        {
            if (!player) return false;
            Vector2 p = PlayerCenter;
            if (p.y > anchor.y + maxAbove) return false;
            if (Vector2.Distance(anchor, p) > triggerRange) return false;
            return !Physics2D.Linecast(anchor, p, groundMask);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            Vector2 pos = rb.position;
            Vector2 target = pos;
            switch (state)
            {
                case State.Coiled:
                    target = anchor;
                    if (player && Mathf.Abs(ToPlayer.x) > 0.2f) FacePlayer();
                    if (now >= nextStrikeAt && InStrikeZone())
                    {
                        FacePlayer();
                        Enter(State.Tell, ReactionDelay(tellTime));
                    }
                    break;

                case State.Tell:
                    target = anchor;
                    if (now >= stateUntil)
                    {
                        strikePoint = AimPoint();
                        fangHitbox.SetActive(true);
                        Enter(State.Strike, 1f); // ends when the head arrives
                        Sound("slash", 0.8f, 1.5f);
                    }
                    break;

                case State.Strike:
                    target = strikePoint;
                    if (Vector2.Distance(pos, strikePoint) < 0.05f || now >= stateUntil)
                    {
                        fangHitbox.SetActive(false);
                        Enter(State.Stretched, stretchTime);
                    }
                    break;

                case State.Stretched:
                    target = strikePoint;
                    if (now >= stateUntil) Enter(State.Retract, 0f);
                    break;

                case State.Retract:
                    target = anchor;
                    if (Vector2.Distance(pos, anchor) < 0.05f)
                    {
                        nextStrikeAt = now + coilCooldown;
                        Enter(State.Coiled, 0f);
                    }
                    break;

                case State.Stunned:
                    target = pos;
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        Enter(State.Retract, 0f);
                    }
                    break;
            }

            float speed = state == State.Strike ? strikeSpeed : retractSpeed;
            Vector2 step = Vector2.MoveTowards(pos, target, speed * Dt);
            return (step - pos) / Dt;
        }

        /// <summary>Where the head goes: at you, up to strikeRange, stopping short of walls and floors.</summary>
        private Vector2 AimPoint()
        {
            Vector2 to = PlayerCenter - anchor;
            if (to.sqrMagnitude < 0.01f) to = Vector2.down;
            Vector2 dir = to.normalized;
            float len = Mathf.Min(strikeRange, Mathf.Max(to.magnitude, 1.5f)); // to where you were (the fang box reaches a bit past)
            float r = Mathf.Max(BodyHalf.x, BodyHalf.y);
            RaycastHit2D hit = Physics2D.CircleCast(anchor, r * 0.8f, dir, len, groundMask);
            if (hit) len = Mathf.Max(0f, hit.distance - 0.05f);
            return anchor + dir * len;
        }

        private void LateUpdate()
        {
            if (!neck) return;
            // the head-only frames (strike, stretched, pulling back, stunned): a neck from the ceiling down to the head;
            // coiled, the art draws the coils itself
            Vector2 head = transform.position;
            neck.enabled = HeadOnly && !IsDead;
            if (!neck.enabled) return;
            Vector2 d = head - ceilingPoint;
            float len = d.magnitude;
            neck.transform.position = (Vector3)((ceilingPoint + head) * 0.5f) + Vector3.forward * 0.01f;
            neck.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            neck.transform.localScale = new Vector3(len, neckWidth, 1f);
            neck.color = state == State.Stunned ? staggerTint * neckColor : neckColor;
        }

        /// <summary>The art shows only the head (its strike/stunned frames), so the game draws the neck.</summary>
        private bool HeadOnly => state == State.Strike || state == State.Stretched || state == State.Retract || state == State.Stunned;

        private void Stun(float duration, float multiplier)
        {
            fangHitbox.SetActive(false);
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStun, stunDamageMultiplier);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.Tell: PlayAnim("tell", 0f); Sound("telegraph", 0.8f, 1.6f); break;
                case State.Strike: PlayAnim("strike", 0f); break;
                case State.Stretched: PlayAnim("strike", 0f); break;
                case State.Retract: PlayAnim("strike", 0f); break; // head only until it's coiled again
                case State.Stunned: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state != State.Coiled && state != State.Tell) return;
            base.Face(dir);
        }

        // It hangs on: hits don't push it, and when stunned or switched off it stays where it is.
        protected override void ApplyKnockback(DamageInfo info, float kb) { }
        protected override Vector2 KnockbackDecel(Vector2 v) => Vector2.zero;
        protected override Vector2 IdleDecel(Vector2 v) => Vector2.zero;

        protected override void OnStaggered() => fangHitbox.SetActive(false);

        protected override void OnAIDisabled()
        {
            fangHitbox.SetActive(false);
            if (state != State.Stunned && state != State.Coiled) state = State.Retract;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.Tell => Blink(now, tellColor),
            State.Strike => tellColor,
            State.Stunned => staggerTint,
            _ => baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = tellColor;
            Vector3 a = Application.isPlaying ? (Vector3)anchor : transform.position;
            Gizmos.DrawWireSphere(a, triggerRange);
        }
    }
}
