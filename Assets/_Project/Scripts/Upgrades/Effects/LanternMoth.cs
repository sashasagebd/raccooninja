using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Raccooninja
{
    /// <summary>
    /// The Lantern Moth companion: a pale moth with a glowing abdomen and flapping wings that trails behind your
    /// shoulder on a lazy figure-eight, carrying a warm point light. It zaps enemies (a dotted spark line) and points out
    /// secret walls (flies to hover over them while they glow).
    /// </summary>
    public class LanternMoth : MonoBehaviour
    {
        private static readonly Color Glow = new(1f, 0.85f, 0.45f);

        private EffectContext ctx;
        private LanternMothEffect effect;
        private Transform wingL, wingR;
        private SpriteRenderer body;
        private Light2D lamp;
        private Vector2 velocity;
        private float nextZap, zapFlashUntil;

        public static LanternMoth Spawn(EffectContext ctx, LanternMothEffect effect)
        {
            var go = new GameObject("LanternMoth");
            go.transform.position = ctx.Position + new Vector2(-1f, 1.5f);
            var m = go.AddComponent<LanternMoth>();
            m.ctx = ctx;
            m.effect = effect;
            m.body = Part(go.transform, "Body", ProceduralSprites.SoftCircle, Vector2.zero, new Vector2(0.35f, 0.45f), Glow, 13);
            Part(go.transform, "Head", ProceduralSprites.SoftCircle, new Vector2(0f, 0.22f), Vector2.one * 0.2f, new Color(0.95f, 0.9f, 0.8f), 14);
            m.wingL = Part(go.transform, "WingL", ProceduralSprites.SoftCircle, new Vector2(-0.22f, 0.08f), new Vector2(0.45f, 0.3f), new Color(0.95f, 0.92f, 0.85f, 0.85f), 12).transform;
            m.wingR = Part(go.transform, "WingR", ProceduralSprites.SoftCircle, new Vector2(0.22f, 0.08f), new Vector2(0.45f, 0.3f), new Color(0.95f, 0.92f, 0.85f, 0.85f), 12).transform;
            m.lamp = go.AddComponent<Light2D>();
            m.lamp.lightType = Light2D.LightType.Point;
            m.lamp.color = Glow;
            m.lamp.intensity = 0.7f;
            m.lamp.pointLightOuterRadius = 4f;
            m.lamp.pointLightInnerRadius = 0.5f;
            return m;
        }

        private static SpriteRenderer Part(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private void Update()
        {
            if (ctx == null || ctx.Controller == null) { Destroy(gameObject); return; }
            float now = Time.time, dt = Time.deltaTime;
            Vector2 player = ctx.Position;

            // secret walls nearby glow; the moth goes to point at the nearest
            BreakableWall nearest = null;
            float best = effect.revealRange;
            foreach (var w in BreakableWall.All)
            {
                if (!w) continue;
                float d = Vector2.Distance(player, w.Center);
                if (d > effect.revealRange) continue;
                w.Reveal();
                if (d < best) { best = d; nearest = w; }
            }

            // follow: behind your shoulder on a figure-eight, or hovering over a secret wall
            int facing = ctx.Controller.Facing;
            Vector2 home = nearest ? nearest.Center + new Vector2(0f, 1.4f)
                                   : player + new Vector2(-facing * 1.1f, 1.6f);
            home += new Vector2(Mathf.Sin(now * 1.7f) * 0.5f, Mathf.Sin(now * 3.4f) * 0.25f);
            Vector2 pos = transform.position;
            velocity = Vector2.Lerp(velocity, (home - pos) * 4f, dt * 6f);
            transform.position = pos + velocity * dt;

            // wings flap (scale on x), faster when moving
            float flap = Mathf.Abs(Mathf.Sin(now * (14f + velocity.magnitude * 2f)));
            wingL.localScale = new Vector3(0.45f * (0.3f + 0.7f * flap), 0.3f, 1f);
            wingR.localScale = wingL.localScale;

            // lantern: soft flicker, flares on a zap
            bool flare = now < zapFlashUntil;
            lamp.intensity = (flare ? 1.4f : 0.7f) + 0.08f * Mathf.Sin(now * 9f);
            body.color = flare ? Color.white : Glow;

            if (now >= nextZap) TryZap(now);
        }

        private void TryZap(float now)
        {
            Health target = null;
            float best = effect.zapRange;
            foreach (var h in ctx.EnemiesInCircle(transform.position, effect.zapRange))
            {
                float d = Vector2.Distance(transform.position, h.transform.position);
                if (d < best) { best = d; target = h; }
            }
            if (target == null) { nextZap = now + 0.25f; return; }
            nextZap = now + effect.zapInterval;
            zapFlashUntil = now + 0.15f;
            Vector2 from = transform.position, to = target.transform.position;
            ctx.DealDamage(target, effect.zapPercent, from);
            // a dotted spark line from the moth to the target, and a pop on it
            int dots = Mathf.Max(3, Mathf.RoundToInt(Vector2.Distance(from, to) * 2f));
            for (int i = 0; i <= dots; i++)
            {
                Vector2 p = Vector2.Lerp(from, to, i / (float)dots) + Random.insideUnitCircle * 0.12f;
                FxSprite.Spawn(ProceduralSprites.SoftCircle, p, Vector2.one * 0.22f, Vector2.one * 0.05f, Glow, 0.15f + i * 0.01f);
            }
            FxSprite.Ring(to, 0.6f, Glow, 0.15f);
            Sfx.Play("zap", 0.5f, 0.08f, 1.3f);
        }
    }
}
