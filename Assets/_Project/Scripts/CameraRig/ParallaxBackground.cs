using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Draws a <see cref="BiomeBackground"/> around the camera. Each layer is a Tiled SpriteRenderer a bit bigger than the
    /// view; it is moved by (camera × parallax) modulo one tile, so the pattern scrolls at its own speed forever without
    /// gaps. Positions snap to the pixel grid so layers don't shimmer. Runs after <see cref="RoomCamera"/>.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class ParallaxBackground : MonoBehaviour
    {
        private const float PixelsPerUnit = 16f;

        private class Live
        {
            public BiomeBackground.Layer Def;
            public SpriteRenderer Renderer;
            public Vector2 Tile;
        }

        private readonly List<Live> live = new();
        private Camera cam;
        private BiomeBackground current;
        private Vector2 lastView;

        public BiomeBackground Current => current;

        /// <summary>Find or create the background for this camera.</summary>
        public static ParallaxBackground For(Camera camera)
        {
            var bg = FindAnyObjectByType<ParallaxBackground>();
            if (!bg) bg = new GameObject("Parallax Background").AddComponent<ParallaxBackground>();
            bg.cam = camera;
            return bg;
        }

        /// <summary>Swap to a biome's layers (null clears them). Same biome = no rebuild, so floors of a level flow on.</summary>
        public void Show(BiomeBackground biome)
        {
            if (biome && cam) cam.backgroundColor = biome.clearColor;
            if (biome == current && live.Count > 0) return;
            foreach (var l in live) if (l.Renderer) Destroy(l.Renderer.gameObject);
            live.Clear();
            current = biome;
            if (!biome) return;

            foreach (var def in biome.layers)
            {
                if (def == null || !def.sprite) continue;
                var go = new GameObject($"BG {def.name}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = def.sprite;
                if (biome.material) sr.sharedMaterial = biome.material;
                sr.sortingOrder = def.sortingOrder;
                sr.color = def.tint;
                sr.drawMode = def.fitToView ? SpriteDrawMode.Simple : SpriteDrawMode.Tiled;
                live.Add(new Live { Def = def, Renderer = sr, Tile = def.sprite.bounds.size });
            }
            lastView = Vector2.zero;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (!cam) cam = Camera.main;
            if (!cam || live.Count == 0) return;

            Vector2 view = new(cam.orthographicSize * 2f * cam.aspect, cam.orthographicSize * 2f);
            bool resized = view != lastView;
            lastView = view;
            Vector2 c = cam.transform.position;
            float t = Time.time;

            foreach (var l in live)
            {
                var def = l.Def;
                var sr = l.Renderer;
                if (def.pulse > 0f)
                {
                    Color col = def.tint;
                    col.a *= 1f - def.pulse * (0.5f + 0.5f * Mathf.Sin(t * def.pulseSpeed * Mathf.PI * 2f));
                    sr.color = col;
                }

                if (def.fitToView)
                {
                    if (resized) sr.transform.localScale = new Vector3(view.x / l.Tile.x, view.y / l.Tile.y, 1f);
                    sr.transform.position = new Vector3(c.x, c.y, 0f);
                    continue;
                }

                if (resized)
                    sr.size = new Vector2(def.tileX ? view.x + l.Tile.x * 2f : l.Tile.x,
                                          def.tileY ? view.y + l.Tile.y * 2f : l.Tile.y);

                // The pattern's world origin is camera × (1 − parallax) + offset + drift. On a tiling axis that's wrapped
                // to within one tile of the camera (shifting a repeating pattern by a whole tile looks identical).
                Vector2 scroll = c * def.parallax - def.offset - def.drift * t;
                float x = c.x - (def.tileX ? Mathf.Repeat(scroll.x, l.Tile.x) : scroll.x);
                float y = c.y - (def.tileY ? Mathf.Repeat(scroll.y, l.Tile.y) : scroll.y);
                sr.transform.position = new Vector3(Snap(x), Snap(y), 0f);
            }
        }

        private static float Snap(float v) => Mathf.Round(v * PixelsPerUnit) / PixelsPerUnit;
    }
}
