using UnityEngine;

namespace Raccooninja
{
    /// <summary>One smoke puff left by Smoke Trail. Damages enemies inside on a shared per-enemy cooldown.</summary>
    public class SmokeCloud : MonoBehaviour
    {
        private EffectContext ctx;
        private SmokeTrailEffect.RuntimeState shared;
        private SmokeTrailEffect config;
        private float percent;
        private float age;
        private SpriteRenderer sr;

        public static void Spawn(EffectContext ctx, SmokeTrailEffect.RuntimeState shared, Vector2 position,
                                 float percent, SmokeTrailEffect config)
        {
            var go = new GameObject("SmokeCloud");
            go.transform.position = position;
            var cloud = go.AddComponent<SmokeCloud>();
            cloud.ctx = ctx;
            cloud.shared = shared;
            cloud.config = config;
            cloud.percent = percent;
            cloud.sr = go.AddComponent<SpriteRenderer>();
            cloud.sr.sprite = ProceduralSprites.SoftCircle;
            cloud.sr.sortingOrder = 15;
            cloud.Refresh();
        }

        private void FixedUpdate()
        {
            if (ctx == null || ctx.Host == null) { Destroy(gameObject); return; }
            float now = Time.time;
            foreach (var enemy in ctx.EnemiesInCircle(transform.position, config.radius))
            {
                if (shared.nextHit.TryGetValue(enemy, out float t) && now < t) continue;
                shared.nextHit[enemy] = now + config.tickInterval;
                ctx.DealDamage(enemy, percent, transform.position, knockback: 0f);
            }
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= config.lifetime) { Destroy(gameObject); return; }
            Refresh();
        }

        private void Refresh()
        {
            float t = age / config.lifetime;
            float d = config.radius * 2f * Mathf.Lerp(0.7f, 1.15f, t);
            transform.localScale = new Vector3(d, d, 1f);
            Color c = config.color;
            c.a *= 1f - t * t;
            sr.color = c;
        }
    }
}
