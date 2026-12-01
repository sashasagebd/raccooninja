using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// BAT ROOST (Canopy floor 2+, Nov 29). A cluster of sleeping bats hanging under a ceiling. Harmless while asleep;
    /// get close (or hit it) and it bursts into <see cref="batCount"/> bats that flutter at you (see <see cref="EnemyBat"/>).
    /// Swarm filler that makes crowd-control items (Tail Whip, Whirlwind, Shockwave) shine.
    /// </summary>
    public class EnemyBatRoost : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override EnemyRole Role => EnemyRole.Filler;
        public override int ThreatCost => 3;
        public override int MaxPerRoom => 2;
        public override bool HangsFromCeiling => true;

        [SerializeField] private EnemyBat batPrefab;
        [SerializeField] private int batCount = 4;
        [Tooltip("Wakes when you come this close (with a clear line).")]
        [SerializeField] private float wakeRange = 5.5f;
        [SerializeField] private float wakeTell = 0.35f;

        private float wakeAt = -1f;
        private bool burst;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic; // it hangs there
        }

        protected override void Start()
        {
            base.Start();
            // snap up so the roost's top touches the ceiling above it
            var col = bodyCollider as BoxCollider2D;
            float top = col ? col.offset.y + col.size.y * 0.5f + col.edgeRadius : 0.4f;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.up, 6f, groundMask);
            if (hit) transform.position = new Vector3(transform.position.x, hit.point.y - top, transform.position.z);
        }

        // asleep: touching it doesn't hurt
        protected override bool ContactDamageActive => false;
        // asleep: it doesn't notice you from afar; it wakes up close (wakeRange) or when the room is alerted
        protected override bool CanNotice => false;

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (burst) return Vector2.zero;
            // Dec 2026: any enemy in the room noticing you (or the fight's wake-up timer) wakes the swarm too
            if (wakeAt < 0f && (IsAlerted || player && DistanceToPlayer < wakeRange && CanSeePlayer())) Wake(now);
            if (wakeAt >= 0f && now >= wakeAt) Burst();
            return Vector2.zero;
        }

        private void Wake(float now)
        {
            if (wakeAt >= 0f) return;
            wakeAt = now + wakeTell;
            BecomeAlerted(spread: true); // woken up close: the rest of the room notices too
            PlayAnim("wake");
            Sound("telegraph", 0.6f, 2.2f); // squeak
        }

        protected override void OnHurt(DamageInfo info) => Wake(Time.time);
        protected override void ApplyKnockback(DamageInfo info, float kb) { } // it hangs on

        private void Burst()
        {
            if (burst) return;
            burst = true;
            Transform parent = room ? room.transform : transform.parent;
            for (int i = 0; i < batCount && batPrefab; i++)
            {
                float a = (i + 0.5f) / batCount * Mathf.PI; // fan out downward
                Vector2 at = (Vector2)transform.position + new Vector2(Mathf.Cos(a) * 0.6f, -0.3f - Mathf.Sin(a) * 0.3f);
                EnemyBat bat = Instantiate(batPrefab, at, Quaternion.identity, parent);
                bat.Scatter(new Vector2(Mathf.Cos(a) * 4f, -2f - Mathf.Sin(a) * 2f));
                if (IsElite) bat.MakeElite();
                if (room) room.AddToFight(bat.gameObject);
            }
            FxSprite.Spawn(ProceduralSprites.SoftCircle, transform.position, Vector2.one * 0.8f, Vector2.one * 2.2f,
                           new Color(0.3f, 0.25f, 0.35f, 0.6f), 0.25f);
            Sound("spawn", 0.7f, 1.5f);
            if (room) room.LeaveFight(gameObject); // the bats carry on the fight
            Destroy(gameObject);
        }
    }
}
