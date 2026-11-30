using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// WEAVER SPIDER (Canopy and Trunk). As tall as the raccoon and twice as long. An agile mid-range hunter:
    /// <list type="bullet">
    /// <item><b>Web shot</b> (red tell, abdomen up): an aimed glob that doesn't hurt but <b>webs</b> you, halving your run
    ///   speed and lowering your jump for 1.6 s. <b>Dash to tear free.</b> Webs can be slashed out of the air, and a web
    ///   that hits a floor leaves a sticky patch (one slash clears it).</item>
    /// <item><b>Pounce</b> (yellow tell, crouch): leaps on an arc to where you're going and bites. <b>Parryable</b>: a
    ///   parry flips it onto its back (long stun, ×2 damage). Missing leaves it open for a moment. How often uses a rising
    ///   chance, and it <b>always</b> pounces on a webbed player, so web → pounce is its combo.</item>
    /// <item>Keeps 4–8 units away and jumps between platforms freely (high jump, long gaps), so it follows you anywhere.</item>
    /// </list>
    /// </summary>
    public class EnemyWeaverSpider : EnemyBase, IParryable
    {
        public override int ThreatCost => 3;
        public override EnemyRole Role => EnemyRole.Ranged;
        public override float MinSpawnWidth => 3.5f;

        private enum State { Patrol, Notice, Engage, ShotWindup, PounceWindup, Airborne, Recover, Stunned }

        [Header("Movement")]
        [SerializeField] private float patrolSpeed = 1.6f;
        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float detectRange = 11f;
        [SerializeField] private float preferredMin = 4f;
        [SerializeField] private float preferredMax = 8f;

        [Header("Web shot")]
        [SerializeField] private float shotInterval = 2.4f;
        [SerializeField] private float shotWindup = 0.4f;
        [SerializeField] private Vector2 spinneretOffset = new(-0.6f, 0.4f);
        [SerializeField] private ProjectileSettings web = ProjectileSettings.Web;

        [Header("Pounce")]
        [SerializeField] private float pounceMinRange = 2.5f;
        [SerializeField] private float pounceMaxRange = 7.5f;
        [SerializeField] private float pounceMaxHeight = 4f;
        [SerializeField] private float pounceRollInterval = 0.4f;
        [Tooltip("Rising chance per roll (resets after a pounce). A webbed player is always pounced on.")]
        [SerializeField, Range(0.01f, 1f)] private float pounceChanceStep = 0.12f;
        [SerializeField] private float pounceCooldown = 2.5f;
        [SerializeField] private float pounceWindup = 0.4f;
        [Tooltip("Aims this far ahead along your movement (seconds).")]
        [SerializeField] private float pounceLead = 0.2f;
        [SerializeField] private float pounceApex = 1.3f;
        [SerializeField] private float maxPounceSpeedX = 14f;
        [SerializeField] private float landRecover = 0.55f;
        [SerializeField] private int biteDamage = 1;
        [SerializeField] private float biteKnockback = 11f;

        [Header("Parried")]
        [SerializeField] private float parryStunTime = 1.6f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Colors")]
        [SerializeField] private Color shotTell = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color pounceTell = new(1f, 0.95f, 0.6f);

        private State state = State.Patrol;
        private float stateUntil, nextShotAt, nextPounceRollAt, pounceChance, pounceLaunchedAt;
        private EnemyHitbox biteHitbox;
        private Rigidbody2D playerRb;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state != State.Patrol;
        protected override bool IsAttackHitbox(EnemyHitbox hitbox) => hitbox == biteHitbox;
        protected override bool ContactDamageActive => base.ContactDamageActive && state != State.Airborne && state != State.Stunned;
        public override bool IsImmobilized => state == State.Stunned || base.IsImmobilized;
        public override bool IsStaggered => state == State.Stunned || base.IsStaggered;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true; // webs aren't limited by melee slots; the pounce is (TryTakeMeleeToken)
            var go = new GameObject("BiteHitbox");
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            var bodyCol = GetComponent<BoxCollider2D>();
            Vector2 size = bodyCol ? bodyCol.size : new Vector2(2.4f, 1.1f);
            box.size = size + new Vector2(0.4f, 0.3f);
            box.offset = (bodyCol ? bodyCol.offset : Vector2.zero) + new Vector2(0.3f, 0f);
            biteHitbox = go.AddComponent<EnemyHitbox>();
            biteHitbox.Parryable = true;
            biteHitbox.Damage = biteDamage;
            biteHitbox.Knockback = biteKnockback;
            biteHitbox.SetActive(false);
        }

        protected override void Start()
        {
            base.Start();
            if (player) playerRb = player.GetComponent<Rigidbody2D>();
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Stun(duration, damageMultiplier);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Patrol:
                    if (!GroundAhead(1.4f) || WallAhead(1.5f)) Face(-facing);
                    v.x = facing * patrolSpeed;
                    if (Sees) { FacePlayer(); Enter(State.Notice, 0.3f * AIDifficulty.ReactionScale); }
                    break;

                case State.Notice:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    FacePlayer();
                    if (now >= stateUntil) { Enter(State.Engage, 0f); nextShotAt = now + 0.3f; }
                    break;

                case State.Engage:
                    v = Engage(v, now);
                    break;

                case State.ShotWindup:
                    v.x = Mathf.MoveTowards(v.x, 0f, 60f * Dt);
                    FacePlayer();
                    if (now >= stateUntil)
                    {
                        ShootWeb();
                        nextShotAt = now + shotInterval;
                        Enter(State.Engage, 0f);
                    }
                    break;

                case State.PounceWindup:
                    v.x = 0f;
                    if (now >= stateUntil) v = Pounce(now);
                    break;

                case State.Airborne:
                    bool landed = IsGrounded && now - pounceLaunchedAt > 0.12f && v.y <= 0.05f;
                    if (landed || now - pounceLaunchedAt > 2f)
                    {
                        biteHitbox.SetActive(false);
                        v.x = 0f;
                        Enter(State.Recover, landRecover);
                    }
                    break; // otherwise keep the ballistic arc

                case State.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 50f * Dt);
                    if (now >= stateUntil) EndPounce(now);
                    break;

                case State.Stunned:
                    v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt);
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        EndPounce(now);
                    }
                    break;
            }
            return v;
        }

        private Vector2 Engage(Vector2 v, float now)
        {
            if (!Sees && !RemembersPlayer) { ResetNav(); Enter(State.Patrol, 0f); return v; }
            if (!Sees || !player) return NavigateTo(v, lastSeenPos, moveSpeed);

            Vector2 to = ToPlayer;
            float dist = Mathf.Abs(to.x);
            bool grounded = IsGrounded && !IsNavBusy;

            if (grounded && RollForPounce(dist, Mathf.Abs(to.y), now))
            {
                FacePlayer();
                pounceChance = 0f;
                Enter(State.PounceWindup, pounceWindup * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f));
                v.x = 0f;
                return v;
            }
            if (grounded && now >= nextShotAt && CanSeePlayer())
            {
                Enter(State.ShotWindup, shotWindup);
                v.x = 0f;
                return v;
            }

            // keep a comfortable range; follows you up and down platforms (agile jumper)
            bool sameLevel = Mathf.Abs(to.y) < 1.5f;
            if (sameLevel && dist < preferredMin) v = WalkToward(v, transform.position.x - Mathf.Sign(to.x) * 2f, moveSpeed);
            else if (!sameLevel || dist > preferredMax) v = NavigateTo(v, player.position, moveSpeed);
            else v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt);
            if (!IsNavBusy && sameLevel) FacePlayer();
            return v;
        }

        // ---------------------------------------------------------------- pounce

        private bool RollForPounce(float dist, float height, float now)
        {
            if (now < nextPounceRollAt || dist < pounceMinRange || dist > pounceMaxRange || height > pounceMaxHeight) return false;
            if (!CanSeePlayer()) return false;
            nextPounceRollAt = now + pounceRollInterval;
            bool webbed = PlayerWebbed.IsWebbed(player);
            if (!webbed)
            {
                pounceChance = Mathf.Min(1f, pounceChance + pounceChanceStep);
                if (Random.value >= pounceChance) return false;
            }
            return TryTakeMeleeToken(); // slots full: keep the built-up chance for the next roll
        }

        /// <summary>Leap on an arc (solved from real gravity) to where the player is heading.</summary>
        private Vector2 Pounce(float now)
        {
            float g = -Physics2D.gravity.y * rb.gravityScale;
            Vector2 from = transform.position;
            Vector2 target = player ? (Vector2)player.position : from + Vector2.right * facing * 4f;
            if (playerRb) target.x += playerRb.linearVelocity.x * pounceLead;
            float feetOffset = from.y - Feet.y;
            var to = new Vector2(target.x, target.y - 0.75f + feetOffset); // land with its feet at the player's feet
            float apex = Mathf.Max(from.y, to.y) + pounceApex;
            float vy = Mathf.Sqrt(2f * g * (apex - from.y));
            float t = vy / g + Mathf.Sqrt(2f * Mathf.Max(0.01f, apex - to.y) / g);
            float vx = Mathf.Clamp((to.x - from.x) / Mathf.Max(0.1f, t), -maxPounceSpeedX, maxPounceSpeedX);
            Face(vx >= 0f ? 1 : -1);
            pounceLaunchedAt = now;
            biteHitbox.SetActive(true);
            state = State.Airborne; // set directly so Face() above wasn't blocked
            PlayAnim("leap");
            Sound("charge", 0.8f, 1.4f);
            return new Vector2(vx, vy);
        }

        private void EndPounce(float now)
        {
            biteHitbox.SetActive(false);
            ReleaseAttackToken();
            nextPounceRollAt = now + pounceCooldown;
            nextShotAt = Mathf.Max(nextShotAt, now + 0.6f);
            ResetNav();
            Enter(State.Engage, 0f);
        }

        private void Stun(float duration, float multiplier)
        {
            biteHitbox.SetActive(false);
            Enter(State.Stunned, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, multiplier);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead) return;
            Stun(parryStunTime, stunDamageMultiplier);
            float away = Mathf.Sign(transform.position.x - parrier.transform.position.x);
            rb.linearVelocity = new Vector2(away * 5f, 5f); // knocked out of the air, lands on its back
            CameraShake.Add(0.15f);
        }

        // ---------------------------------------------------------------- web shot

        private void ShootWeb()
        {
            if (!player) return;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(spinneretOffset.x * facing, spinneretOffset.y);
            Vector2 to = (Vector2)player.position - muzzle;
            // aim a little high to make up for the web's slight drop
            float t = to.magnitude / Mathf.Max(0.1f, web.speed);
            to.y += 0.5f * web.gravity * t * t;
            EnemyProjectile.Spawn(muzzle, to, web);
            Sound("shoot", 0.8f, 1.3f);
        }

        // ---------------------------------------------------------------- shared plumbing

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.ShotWindup: PlayAnim("shoot", 0f); Sound("telegraph", 0.8f, 1.2f); break;
                case State.PounceWindup: PlayAnim("windup", 0f); Sound("telegraph_heavy", 0.8f, 1.3f); break;
                case State.Stunned: PlayAnim("stunned", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.PounceWindup || state == State.Airborne) return; // committed
            base.Face(dir);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (state == State.Airborne) return; // a mid-air hit doesn't stop the pounce: parry it instead
            base.ApplyKnockback(info, kb);
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (player) { lastSeenPos = player.position; lastSeenTime = Time.time; }
            if (state == State.Patrol || state == State.Notice) { Enter(State.Engage, 0f); nextShotAt = Time.time + 0.5f; }
        }

        protected override void OnStaggered() => biteHitbox.SetActive(false);

        protected override void OnAIDisabled()
        {
            biteHitbox.SetActive(false);
            ReleaseAttackToken();
            if (state != State.Stunned) state = State.Patrol;
        }

        protected override Color TintColor(float now) => state switch
        {
            State.ShotWindup => Blink(now, shotTell),
            State.PounceWindup => Blink(now, pounceTell),
            State.Airborne => pounceTell,
            State.Stunned => staggerTint,
            _ => baseColor,
        };

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectRange);
            Gizmos.color = new Color(1f, 0.95f, 0.6f);
            Gizmos.DrawWireCube(transform.position, new Vector3(pounceMaxRange * 2f, pounceMaxHeight * 2f, 0f));
        }
    }
}
