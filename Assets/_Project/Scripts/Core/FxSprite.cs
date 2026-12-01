using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Fire-and-forget placeholder effect: a sprite that scales from A to B and fades out, then
    /// destroys itself. Uses scaled time, so it freezes during hit-stop (which reads as impact),
    /// unless <see cref="Unscaled"/> is called (e.g. hit sparks that should play through hit-stop).
    /// </summary>
    public class FxSprite : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Vector3 fromScale, toScale;
        private Color color;
        private float duration, elapsed;
        private bool unscaled;

        /// <summary>Animate in unscaled time, so the effect plays through hit-stop.</summary>
        public FxSprite Unscaled() { unscaled = true; return this; }

        public static FxSprite Spawn(Sprite sprite, Vector2 position, Vector2 fromSize, Vector2 toSize,
                                     Color color, float duration, float rotation = 0f, int sortingOrder = 25)
        {
            var go = new GameObject("Fx");
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, rotation));
            var fx = go.AddComponent<FxSprite>();
            fx.sr = go.AddComponent<SpriteRenderer>();
            fx.sr.sprite = sprite;
            fx.sr.sortingOrder = sortingOrder;
            fx.fromScale = new Vector3(fromSize.x, fromSize.y, 1f);
            fx.toScale = new Vector3(toSize.x, toSize.y, 1f);
            fx.color = color;
            fx.duration = Mathf.Max(0.01f, duration);
            fx.Apply(0f);
            return fx;
        }

        /// <summary>Expanding ring, e.g. a shockwave. Diameter = 2 × radius.</summary>
        public static void Ring(Vector2 position, float radius, Color color, float duration = 0.25f) =>
            Spawn(ProceduralSprites.Ring, position, Vector2.one * 0.4f, Vector2.one * radius * 2f, color, duration);

        private void Update()
        {
            elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = elapsed / duration;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            Apply(t);
        }

        private void Apply(float t)
        {
            float ease = 1f - (1f - t) * (1f - t);
            transform.localScale = Vector3.Lerp(fromScale, toScale, ease);
            Color c = color;
            c.a *= 1f - t;
            sr.color = c;
        }
    }
}
