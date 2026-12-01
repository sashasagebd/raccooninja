using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// WASP NEST (Canopy and Trunk). Hangs from a ceiling and releases a wasp every few seconds (louder buzz + red tell
    /// first), up to <see cref="maxWasps"/> at once. Kill the nest to stop the swarm; the wasps already out turn frenzied.
    /// It paces its wasps' darts so they come one at a time. Wasps join the room's fight (it clears when they're dead too)
    /// but cost no budget and drop no shinies, so a nest can't be farmed.
    /// </summary>
    public class EnemyWaspNest : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Air;
        public override EnemyRole Role => EnemyRole.Ranged;
        public override int ThreatCost => 3;
        public override int MaxPerRoom => 1;
        public override bool HangsFromCeiling => true;

        [SerializeField] private EnemyWasp waspPrefab;
        [SerializeField] private float spawnInterval = 3f;
        [SerializeField] private float buzzTell = 0.5f;
        [SerializeField] private int maxWasps = 3;
        [SerializeField] private float wakeRange = 13f;
        [Tooltip("Seconds between darts across all its wasps (one at a time).")]
        [SerializeField] private float dartSpacing = 0.7f;

        [Header("Colors")]
        [SerializeField] private Color buzzColor = new(1f, 0.15f, 0.15f);

        private readonly List<EnemyWasp> wasps = new();
        private float nextSpawnAt, buzzUntil, nextDartAt;
        private bool awake;

        protected override float DetectRange => wakeRange;
        protected override bool IsHunting => awake;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic; // hangs still
            ignoresAttackLimit = true;
        }

        protected override void Start()
        {
            base.Start();
            HangFromCeiling();
        }

        /// <summary>Snap up so the nest's top touches the ceiling above where it spawned.</summary>
        private void HangFromCeiling()
        {
            var col = bodyCollider as BoxCollider2D;
            float top = col ? col.offset.y + col.size.y * 0.5f + col.edgeRadius : 0.5f;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.up, 12f, groundMask);
            if (hit) transform.position = new Vector3(transform.position.x, hit.point.y - top, transform.position.z);
        }

        /// <summary>Asked by a wasp before it darts: true = go (the nest keeps darts one at a time).</summary>
        public bool TryDart()
        {
            if (Time.time < nextDartAt) return false;
            nextDartAt = Time.time + dartSpacing;
            return true;
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            wasps.RemoveAll(w => w == null || w.IsDead);
            if (!awake)
            {
                if (player && DistanceToPlayer < wakeRange) { awake = true; nextSpawnAt = now + 0.6f; }
                return Vector2.zero;
            }
            if (buzzUntil > 0f)
            {
                if (now >= buzzUntil) { buzzUntil = 0f; Release(); nextSpawnAt = now + spawnInterval; }
            }
            else if (now >= nextSpawnAt && wasps.Count < maxWasps && waspPrefab)
            {
                buzzUntil = now + buzzTell;
                Sound("telegraph", 0.7f, 1.8f);
                PlayAnim("buzz", 0f);
            }
            return Vector2.zero;
        }

        private void Release()
        {
            PlayAnim("idle");
            var col = bodyCollider;
            Vector2 at = col ? new Vector2(col.bounds.center.x, col.bounds.min.y - 0.4f) : (Vector2)transform.position + Vector2.down;
            Transform parent = room ? room.transform : transform.parent;
            EnemyWasp w = Instantiate(waspPrefab, at, Quaternion.identity, parent);
            w.SetNest(this);
            if (IsElite) w.transform.localScale *= 1.1f;
            wasps.Add(w);
            if (room) room.AddToFight(w.gameObject);
            Sound("bomb_drop", 0.5f, 1.6f);
        }

        protected override void OnDeath(DamageInfo info)
        {
            foreach (var w in wasps) if (w && !w.IsDead) w.Frenzy();
            FxSprite.Ring(transform.position, 1.2f, new Color(0.9f, 0.75f, 0.35f, 0.9f), 0.25f);
        }

        protected override void ApplyKnockback(DamageInfo info, float kb) { } // hangs still

        protected override Color TintColor(float now) => buzzUntil > 0f ? Blink(now, buzzColor) : baseColor;
    }
}
