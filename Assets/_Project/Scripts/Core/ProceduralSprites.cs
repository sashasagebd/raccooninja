using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Placeholder sprites generated in code (no art assets needed). All are 1×1 world unit with a
    /// centered pivot, white, so tint them via SpriteRenderer.color and size them via scale.
    /// </summary>
    public static class ProceduralSprites
    {
        private static Sprite square, softCircle, ring, crescent, exclaim, banner;

        public static Sprite Square => square ? square : square = Make(4, (u, v) => 1f);

        /// <summary>An exclamation mark (an enemy noticed you), 1 unit tall.</summary>
        public static Sprite Exclaim => exclaim ? exclaim : exclaim = Make(32, (u, v) =>
            Mathf.Abs(u - 0.5f) < 0.11f && ((v > 0.36f && v < 0.96f) || (v > 0.06f && v < 0.24f)) ? 1f : 0f);

        /// <summary>Filled circle with a soft edge (smoke, glows).</summary>
        public static Sprite SoftCircle => softCircle ? softCircle : softCircle = Make(64, (u, v) =>
        {
            float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return Mathf.Clamp01((1f - r) * 3f);
        });

        /// <summary>Thin ring touching the edge (shockwaves, parry rings).</summary>
        public static Sprite Ring => ring ? ring : ring = Make(128, (u, v) =>
        {
            float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return Mathf.Clamp01(1f - Mathf.Abs(r - 0.9f) / 0.08f);
        });

        /// <summary>Slash crescent bulging toward +X, filling the unit box.</summary>
        public static Sprite Crescent => crescent ? crescent : crescent = Make(96, (u, v) =>
        {
            float outer = Ellipse(u, v, 0f, 0.5f, 1f, 0.5f);
            float inner = Ellipse(u, v, -0.2f, 0.5f, 0.92f, 0.36f);
            float a = Mathf.Clamp01((1f - outer) * 12f) * Mathf.Clamp01((inner - 1f) * 12f);
            return a * Mathf.Lerp(0.6f, 1f, u);
        });

        /// <summary>A hanging cloth banner with a swallow-tail notch at the bottom and a darker band near the top.</summary>
        public static Sprite Banner => banner ? banner : banner = Make(32, (u, v) =>
        {
            if (u < 0.08f || u > 0.92f) return 0f;
            float notch = 0.32f * (1f - Mathf.Abs(u - 0.5f) * 2f);
            return v > notch ? 1f : 0f;
        });

        private static float Ellipse(float u, float v, float cx, float cy, float rx, float ry)
        {
            float dx = (u - cx) / rx, dy = (v - cy) / ry;
            return dx * dx + dy * dy;
        }

        private static Sprite Make(int res, Func<float, float, float> alpha)
        {
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[res * res];
            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float a = Mathf.Clamp01(alpha((x + 0.5f) / res, (y + 0.5f) / res));
                px[y * res + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), res);
        }
    }
}
