using UnityEngine;

namespace Raccooninja
{
    /// <summary>An acorn dropped by Acorn Stash: falls, and bursts on the first enemy or floor it touches.</summary>
    public class AcornBomb : MonoBehaviour
    {
        private EffectContext ctx;
        private AcornStashEffect effect;
        private Vector2 velocity = new(0f, -2f);
        private float bornAt;
        private int ground, enemies;

        public static void Drop(EffectContext ctx, Vector2 at, AcornStashEffect effect)
        {
            var go = new GameObject("AcornBomb");
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = new Color(0.72f, 0.48f, 0.22f);
            sr.sortingOrder = 11;
            go.transform.localScale = new Vector3(0.45f, 0.55f, 1f);
            var b = go.AddComponent<AcornBomb>();
            b.ctx = ctx;
            b.effect = effect;
            b.bornAt = Time.time;
            b.ground = LayerMask.GetMask("Ground");
            b.enemies = LayerMask.GetMask("Enemy");
        }

        private void Update()
        {
            velocity.y = Mathf.Max(velocity.y - 30f * Time.deltaTime, -18f);
            Vector2 p = (Vector2)transform.position + velocity * Time.deltaTime;
            transform.position = p;
            if (Physics2D.OverlapCircle(p, 0.3f, enemies) || Physics2D.OverlapCircle(p, 0.2f, ground) || Time.time - bornAt > 2f)
                Burst(p);
        }

        private void Burst(Vector2 p)
        {
            if (ctx != null && effect) ctx.DamageCircle(p, effect.radius, effect.damage, effect.knockback);
            FxSprite.Ring(p, effect ? effect.radius : 1.5f, new Color(1f, 0.7f, 0.35f, 0.9f), 0.2f);
            FxSprite.Spawn(ProceduralSprites.SoftCircle, p, Vector2.one * 0.6f, Vector2.one * 1.8f, new Color(0.8f, 0.55f, 0.3f, 0.6f), 0.2f);
            Sfx.Play("explode", 0.5f, 0.08f, 1.3f);
            Destroy(gameObject);
        }
    }
}
