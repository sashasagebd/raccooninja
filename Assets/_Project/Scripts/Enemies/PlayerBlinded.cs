using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// "Dirt in the eyes" (Old Brock, phase 2): for a few seconds everything outside a small circle around the raccoon
    /// goes dark, so you read his moves from up close. Added to the player the first time it happens, reused after that.
    /// Drawn as a screen overlay (a radial hole texture plus black around it).
    /// </summary>
    public class PlayerBlinded : MonoBehaviour
    {
        /// <summary>World-space radius you can still see.</summary>
        public const float SightRadius = 4.5f;
        private const float FadeTime = 0.35f;

        private float until, startedAt;
        private static Texture2D hole;

        public bool Active => Time.time < until;

        public static void Apply(GameObject target, float seconds)
        {
            var pc = target.GetComponentInParent<PlayerController>();
            if (pc == null) return;
            if (!pc.TryGetComponent(out PlayerBlinded b)) b = pc.gameObject.AddComponent<PlayerBlinded>();
            if (!b.Active) b.startedAt = Time.time;
            b.until = Mathf.Max(b.until, Time.time + seconds);
            Sfx.Play("projectile_pop", 0.8f, 0.1f, 0.5f);
        }

        /// <summary>Clears it at once (the boss died).</summary>
        public static void ClearAll()
        {
            foreach (var b in FindObjectsByType<PlayerBlinded>(FindObjectsSortMode.None)) b.until = 0f;
        }

        private static Texture2D Hole()
        {
            if (hole) return hole;
            const int n = 128;
            hole = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f).magnitude / (n * 0.5f); // 0 center, 1 edge
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, d));
                    px[y * n + x] = new Color32(4, 3, 8, (byte)(a * 255));
                }
            hole.SetPixels32(px);
            hole.Apply();
            return hole;
        }

        private void OnGUI()
        {
            GUI.depth = 10; // under boss bars and menus (set every event)
            if (Event.current.type != EventType.Repaint) return;
            float now = Time.time;
            if (now >= until + FadeTime) return;
            var cam = Camera.main;
            if (cam == null) return;
            float fadeIn = Mathf.Clamp01((now - startedAt) / FadeTime);
            float fadeOut = Mathf.Clamp01((until + FadeTime - now) / FadeTime);
            float alpha = Mathf.Min(fadeIn, fadeOut);

            Vector3 c = cam.WorldToScreenPoint(transform.position + Vector3.up * 0.6f);
            float r = (cam.WorldToScreenPoint(transform.position + Vector3.right * SightRadius) - cam.WorldToScreenPoint(transform.position)).magnitude;
            r = Mathf.Max(r, 40f);
            var rect = new Rect(c.x - r, Screen.height - c.y - r, 2f * r, 2f * r);

            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, Hole());
            var black = new Color(4f / 255f, 3f / 255f, 8f / 255f, alpha);
            Fill(new Rect(0, 0, Screen.width, rect.yMin), black);
            Fill(new Rect(0, rect.yMax, Screen.width, Screen.height - rect.yMax), black);
            Fill(new Rect(0, rect.yMin, rect.xMin, rect.height), black);
            Fill(new Rect(rect.xMax, rect.yMin, Screen.width - rect.xMax, rect.height), black);
            GUI.color = old;
        }

        private static void Fill(Rect r, Color col)
        {
            if (r.width <= 0f || r.height <= 0f) return;
            GUI.color = col;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
        }
    }
}
