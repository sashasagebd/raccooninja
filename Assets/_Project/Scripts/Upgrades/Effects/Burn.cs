using UnityEngine;

namespace Raccooninja
{
    /// <summary>Burning status on an enemy: deals effect damage on a timer. Re-applying refreshes it.</summary>
    public class Burn : MonoBehaviour
    {
        private EffectContext ctx;
        private Health health;
        private int ticksLeft;
        private float percent, interval, nextTick;
        private int depth;
        private float nextEmber;

        public static void Apply(Health target, EffectContext ctx, int ticks, float percent, float interval, int depth)
        {
            var burn = target.GetComponent<Burn>();
            bool fresh = burn == null;
            if (fresh) burn = target.gameObject.AddComponent<Burn>();
            burn.ctx = ctx;
            burn.health = target;
            burn.ticksLeft = Mathf.Max(burn.ticksLeft, ticks);
            burn.percent = Mathf.Max(burn.percent, percent);
            burn.interval = interval;
            // A refresh from a rippled hit can't ripple, so a burn never keeps re-igniting itself.
            burn.depth = fresh ? depth : Mathf.Max(burn.depth, depth);
            if (fresh) burn.nextTick = Time.time + interval;
            Sfx.Play("ignite", 0.6f);
        }

        private void Update()
        {
            if (health == null || health.IsDead || ctx == null) { Destroy(this); return; }
            if (Time.time >= nextEmber)
            {
                nextEmber = Time.time + 0.12f;
                Vector2 p = (Vector2)transform.position + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.6f));
                FxSprite.Spawn(ProceduralSprites.SoftCircle, p, Vector2.one * 0.25f, Vector2.one * 0.05f,
                    new Color(1f, Random.Range(0.35f, 0.7f), 0.1f, 0.9f), 0.35f);
            }
            if (Time.time < nextTick) return;
            nextTick = Time.time + interval;
            ctx.DealDamage(health, percent, transform.position, 0f, depth);
            if (--ticksLeft <= 0) Destroy(this);
        }
    }
}
