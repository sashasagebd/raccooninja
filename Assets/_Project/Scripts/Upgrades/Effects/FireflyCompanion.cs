using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Raccooninja
{
    /// <summary>Firefly Jar's little firefly: drifts after you with a slow blink and a small light.</summary>
    public class FireflyCompanion : MonoBehaviour
    {
        private Transform owner;
        private SpriteRenderer glow, core;
        private Light2D lamp;
        private Vector3 velocity;

        public static FireflyCompanion Spawn(Transform owner)
        {
            var go = new GameObject("Firefly (Firefly Jar)");
            go.transform.position = owner.position + new Vector3(-0.8f, 1.8f, 0f);
            var f = go.AddComponent<FireflyCompanion>();
            f.owner = owner;
            f.glow = Make(go.transform, new Color(1f, 0.95f, 0.5f, 0.35f), 1.1f, 8);
            f.core = Make(go.transform, new Color(1f, 1f, 0.75f, 1f), 0.28f, 9);
            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(go.transform, false);
            f.lamp = lightGo.AddComponent<Light2D>();
            f.lamp.lightType = Light2D.LightType.Point;
            f.lamp.color = new Color(1f, 0.95f, 0.55f);
            f.lamp.pointLightInnerRadius = 0.3f;
            f.lamp.pointLightOuterRadius = 3.5f;
            return f;
        }

        private static SpriteRenderer Make(Transform parent, Color c, float size, int order)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = c;
            sr.sortingOrder = order;
            return sr;
        }

        private void Update()
        {
            if (owner == null) { Destroy(gameObject); return; }
            float t = Time.time;
            int facing = owner.TryGetComponent(out PlayerController pc) ? pc.Facing : 1;
            Vector3 home = owner.position + new Vector3(-facing * 0.9f + Mathf.Sin(t * 1.3f) * 0.3f, 1.8f + Mathf.Sin(t * 2.1f) * 0.25f, 0f);
            transform.position = Vector3.SmoothDamp(transform.position, home, ref velocity, 0.25f);
            float blink = 0.6f + 0.4f * Mathf.Sin(t * 2.7f);
            glow.color = new Color(1f, 0.95f, 0.5f, 0.2f + 0.25f * blink);
            lamp.intensity = 0.4f + 0.6f * blink;
        }
    }
}
