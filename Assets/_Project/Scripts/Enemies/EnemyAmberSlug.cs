using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// AMBER SLUG (Trunk, Dec 2). A big slow slug full of tree sap. It crawls toward you leaving a sap trail that slows
    /// you (each patch lasts a few seconds). Every few seconds it rears up (orange tell) and lobs 2 sap globs in arcs, one
    /// at you and one past you: a direct hit costs a mask, and each glob leaves a sap puddle where it lands. Globs can be
    /// slashed apart. Its back is a good pogo target: fight it from above, off its floor.
    /// </summary>
    public class EnemyAmberSlug : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Floor;
        public override float MinSpawnWidth => 4f;
        public override int ThreatCost => 2;
        public override EnemyRole Role => EnemyRole.Ranged;

        private enum State { Crawl, RearUp, Spit, Recover }

        [Header("Movement")]
        [SerializeField] private float crawlSpeed = 1.2f;
        [SerializeField] private float detectRange = 12f;
        [Tooltip("Keeps this far from you while crawling (it's a spitter, not a brawler).")]
        [SerializeField] private float keepDistance = 3f;

        [Header("Sap trail")]
        [SerializeField] private float trailSpacing = 0.9f;
        [SerializeField] private float trailWidth = 1.3f;
        [SerializeField] private float trailLifetime = 4f;

        [Header("Spit")]
        [SerializeField] private float spitInterval = 3.5f;
        [SerializeField] private float rearUpTime = 0.55f;
        [SerializeField] private float spitHold = 0.35f;
        [SerializeField] private float recoverTime = 0.4f;
        [Tooltip("The second glob lands this far past you, so standing still and stepping back both get hit.")]
        [SerializeField] private float secondGlobOffset = 2.2f;
        [SerializeField] private ProjectileSettings glob = ProjectileSettings.SapGlob;

        [Header("Colors")]
        [SerializeField] private Color spitTell = new(1f, 0.55f, 0.1f);

        private State state = State.Crawl;
        private float stateUntil, nextSpitAt;
        private float lastTrailX;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state != State.Crawl || IsAlerted;

        protected override void Start()
        {
            base.Start();
            lastTrailX = transform.position.x;
            nextSpitAt = Time.time + Random.Range(1.2f, 2.4f); // a staggered first spit so two slugs don't sync
            PlayAnim("idle");
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            LayTrail();
            switch (state)
            {
                case State.Crawl:
                    if (player && (IsAlerted || Sees))
                    {
                        FacePlayer();
                        float dx = ToPlayer.x;
                        v = Mathf.Abs(dx) > keepDistance
                            ? WalkToward(v, player.position.x, crawlSpeed * persona.speed)
                            : new Vector2(Mathf.MoveTowards(v.x, 0f, 20f * Dt), v.y);
                        if (now >= nextSpitAt && Sees && IsGrounded && DistanceToPlayer < detectRange)
                        {
                            Enter(State.RearUp, ReactionDelay(rearUpTime));
                            v.x = 0f;
                        }
                    }
                    else
                    {
                        if (!GroundAhead() || WallAhead()) Face(-facing);
                        v.x = facing * crawlSpeed * 0.6f;
                    }
                    break;

                case State.RearUp:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    FacePlayer();
                    if (now >= stateUntil) { Spit(); Enter(State.Spit, spitHold); }
                    break;

                case State.Spit:
                    v.x = 0f;
                    if (now >= stateUntil) Enter(State.Recover, recoverTime);
                    break;

                case State.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * Dt);
                    if (now >= stateUntil)
                    {
                        nextSpitAt = now + spitInterval * Random.Range(0.85f, 1.15f);
                        Enter(State.Crawl, 0f);
                    }
                    break;
            }
            return v;
        }

        /// <summary>A sap patch every so often as it crawls (on the floor under its middle).</summary>
        private void LayTrail()
        {
            if (!IsGrounded || Mathf.Abs(transform.position.x - lastTrailX) < trailSpacing) return;
            lastTrailX = transform.position.x;
            GooPatch.Lay(Feet, trailWidth, trailLifetime, GooPatch.Sap);
        }

        private void Spit()
        {
            if (!player) return;
            Vector2 mouth = (Vector2)transform.position + new Vector2(facing * BodyHalf.x * 0.8f, BodyHalf.y * 0.7f);
            Vector2 at = PlayerCenter;
            float side = Mathf.Sign(at.x - mouth.x);
            if (side == 0f) side = facing;
            Lob(mouth, at);
            Lob(mouth, at + new Vector2(side * secondGlobOffset, 0f));
            Sound("shoot", 0.8f, 0.6f);
            Sound("spore", 0.6f, 0.7f);
        }

        /// <summary>Lob a glob on a ballistic arc that lands on <paramref name="target"/>.</summary>
        private void Lob(Vector2 from, Vector2 target)
        {
            Vector2 d = target - from;
            float t = Mathf.Clamp(Mathf.Abs(d.x) / 7f, 0.55f, 1.15f); // flight time grows with distance
            float g = glob.gravity;
            var vel = new Vector2(d.x / t, (d.y + 0.5f * g * t * t) / t);
            var s = glob;
            s.speed = vel.magnitude;
            EnemyProjectile.Spawn(from, vel.normalized, s, gameObject);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.RearUp: PlayAnim("rear", 0f); Sound("telegraph", 0.8f, 0.8f); break;
                case State.Spit: PlayAnim("spit", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void OnStaggered() { if (state != State.Crawl) Enter(State.Recover, 0.1f); }

        protected override void OnAIDisabled() { state = State.Crawl; }

        protected override Color TintColor(float now) => state switch
        {
            State.RearUp => Blink(now, spitTell),
            State.Spit => spitTell,
            _ => baseColor,
        };
    }
}
