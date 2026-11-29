using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Nine Tails' shadow clone: a purple, see-through copy of the raccoon left where a dash started. When you attack it
    /// strikes too (same hitbox from its own spot) and briefly copies your pose; after its attacks or its time it fades.
    /// </summary>
    public class ShadowClone : MonoBehaviour
    {
        private static readonly Color Tint = new(0.62f, 0.45f, 1f, 0.7f);

        private SpriteRenderer sr, source;
        private EffectContext ctx;
        private NineTailsEffect effect;
        private Vector2 basePos;
        private int charges;
        private float until, mimicUntil, fadeStart = -1f, nextWisp;

        public bool Spent => fadeStart >= 0f;

        public static ShadowClone Spawn(EffectContext ctx, NineTailsEffect effect)
        {
            var anim = ctx.Host.GetComponent<PlayerAnimator>();
            SpriteRenderer src = anim && anim.Animator ? anim.Animator.GetComponent<SpriteRenderer>() : null;
            var go = new GameObject("ShadowClone");
            go.transform.position = src ? src.transform.position : (Vector3)ctx.Position;
            var c = go.AddComponent<ShadowClone>();
            c.sr = go.AddComponent<SpriteRenderer>();
            c.sr.sortingOrder = 9; // just behind the raccoon
            c.source = src;
            if (src)
            {
                c.sr.sprite = src.sprite;
                go.transform.localScale = src.transform.lossyScale; // keeps the facing at the moment of the dash
            }
            else
            {
                c.sr.sprite = ProceduralSprites.Square;
                go.transform.localScale = new Vector3(0.8f, 1.5f, 1f);
            }
            c.sr.color = Tint;
            c.ctx = ctx;
            c.effect = effect;
            c.basePos = ctx.Position;
            c.charges = effect ? effect.attacksPerClone : 2;
            c.until = Time.time + (effect ? effect.cloneSeconds : 3f);
            FxSprite.Spawn(ProceduralSprites.SoftCircle, ctx.Position + Vector2.up * 0.7f, Vector2.one * 1.6f, Vector2.one * 0.4f,
                           new Color(0.5f, 0.35f, 0.9f, 0.6f), 0.2f);
            return c;
        }

        /// <summary>Strike with the same hitbox (offset from the raccoon's center) from here.</summary>
        public void Mirror(Vector2 offset, Vector2 size, AttackDirection dir)
        {
            if (Spent || ctx == null) return;
            Vector2 center = basePos + offset;
            foreach (var h in ctx.EnemiesInBox(center, size).ToArray())
                ctx.DealDamage(h, effect ? effect.damagePercent : 0.7f, basePos, effect ? effect.knockback : 10f);
            float rot = dir switch { AttackDirection.Up => 90f, AttackDirection.Down => -90f, _ => offset.x < 0f ? 180f : 0f };
            FxSprite.Spawn(ProceduralSprites.Crescent, center, size * 0.5f, size, new Color(0.7f, 0.5f, 1f, 0.85f), 0.12f, rot);
            mimicUntil = Time.time + 0.2f;
            if (--charges <= 0) fadeStart = Time.time + 0.15f; // let the last swing show, then fade
        }

        public void Vanish() { if (!Spent) fadeStart = Time.time; }

        private void Update()
        {
            float now = Time.time;
            if (now < mimicUntil && source)
            {
                // copy the raccoon's attack pose (and which way it faces) while striking
                sr.sprite = source.sprite;
                transform.localScale = source.transform.lossyScale;
            }
            if (!Spent && now >= until) fadeStart = now;
            float a = Tint.a * (0.8f + 0.2f * Mathf.Sin(now * 14f)); // shimmer
            if (Spent && now >= fadeStart) a *= Mathf.Clamp01(1f - (now - fadeStart) / 0.3f);
            sr.color = new Color(Tint.r, Tint.g, Tint.b, a);
            if (now >= nextWisp)
            {
                nextWisp = now + 0.12f;
                FxSprite.Spawn(ProceduralSprites.SoftCircle, basePos + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0f, 1.2f)),
                               Vector2.one * 0.3f, Vector2.one * 0.05f, new Color(0.45f, 0.3f, 0.8f, 0.6f * a), 0.4f);
            }
            if (Spent && now >= fadeStart + 0.3f) Destroy(gameObject);
        }
    }
}
