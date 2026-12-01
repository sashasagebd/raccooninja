using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A Toad Shaman's bark shield on another enemy (Dec 2026): blocks the next hit from the player completely (no damage,
    /// no knockback), then breaks. A ring around the enemy and a line back to the shaman show it; it drops when the
    /// shaman dies. Added at runtime by <see cref="EnemyToadShaman"/>.
    /// </summary>
    public class BarkShield : MonoBehaviour
    {
        private static readonly Color RingColor = new(0.95f, 0.75f, 0.3f, 0.85f);
        private static readonly Color LinkColor = new(0.95f, 0.8f, 0.4f, 0.45f);

        private EnemyToadShaman caster;
        private EnemyBase owner;
        private Health health;
        private SpriteRenderer ring, link;
        private bool removed;

        public bool Intact => !removed;

        public static BarkShield Apply(EnemyBase target, EnemyToadShaman caster)
        {
            var old = target.GetComponent<BarkShield>();
            if (old) old.Remove(broken: false);
            var s = target.gameObject.AddComponent<BarkShield>();
            s.Init(target, caster);
            return s;
        }

        private void Init(EnemyBase target, EnemyToadShaman by)
        {
            owner = target;
            caster = by;
            health = target.GetComponent<Health>();
            if (health) health.DamageFilters.Insert(0, Block); // before the enemy's own guards: the shield takes the hit

            var b = target.GetComponent<Collider2D>() ? target.GetComponent<Collider2D>().bounds : new Bounds(target.transform.position, Vector3.one);
            float d = Mathf.Max(b.size.x, b.size.y) * 1.6f + 0.4f;
            ring = MakeSprite("BarkShieldRing", ProceduralSprites.Ring, RingColor, 7);
            ring.transform.localScale = Vector3.one * d;
            link = MakeSprite("BarkShieldLink", ProceduralSprites.Square, LinkColor, 4);
            Sfx.Play("parry_start", 0.5f, 0.05f, 0.7f);
            FxSprite.Ring(b.center, d * 0.5f, RingColor, 0.2f);
        }

        private static SpriteRenderer MakeSprite(string name, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name); // not parented to the enemy: it flips and rotates
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private bool Block(DamageInfo info)
        {
            if (removed || info.SourceTeam != Team.Player) return false;
            if (ring) FxSprite.Ring(ring.transform.position, ring.transform.localScale.x * 0.6f, RingColor, 0.25f);
            Sfx.Play("bonk", 0.9f, 0.05f, 0.8f);
            Remove(broken: true);
            return true;
        }

        /// <summary>Take the shield off (broken by a hit, replaced, or its shaman died).</summary>
        public void Remove(bool broken)
        {
            if (removed) return;
            removed = true;
            if (health) health.DamageFilters.Remove(Block);
            if (ring) Destroy(ring.gameObject);
            if (link) Destroy(link.gameObject);
            if (caster) caster.ShieldGone(this, broken);
            Destroy(this);
        }

        private void LateUpdate()
        {
            if (removed) return;
            if (!caster || caster.IsDead || !owner || owner.IsDead) { Remove(broken: false); return; }
            var col = owner.GetComponent<Collider2D>();
            Vector2 at = col ? (Vector2)col.bounds.center : (Vector2)owner.transform.position;
            float pulse = 1f + 0.05f * Mathf.Sin(Time.time * 6f);
            ring.transform.position = at;
            ring.transform.localRotation = Quaternion.identity;
            ring.color = new Color(RingColor.r, RingColor.g, RingColor.b, RingColor.a * pulse);

            Vector2 from = caster.transform.position;
            Vector2 d = at - from;
            link.transform.position = (from + at) * 0.5f;
            link.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            link.transform.localScale = new Vector3(d.magnitude, 0.08f, 1f);
        }

        private void OnDestroy()
        {
            if (!removed && health) health.DamageFilters.Remove(Block);
            if (ring) Destroy(ring.gameObject);
            if (link) Destroy(link.gameObject);
        }
    }
}
