using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A short-lived sticky patch on a floor (Trunk, Dec 2): the Amber Slug's sap trail and sap puddles, the Shellback
    /// Snail's slime trail. Slows you like sap (<see cref="SapSurface"/>) while you stand in it, then fades. Not slashable
    /// (unlike a <see cref="WebPatch"/>). At most <see cref="MaxPatches"/> exist at once (oldest go first).
    /// </summary>
    public class GooPatch : MonoBehaviour
    {
        public const int MaxPatches = 48;
        private static readonly List<GooPatch> live = new();

        public static readonly Color Sap = new(0.95f, 0.62f, 0.18f, 0.7f);
        public static readonly Color Slime = new(0.75f, 0.85f, 0.7f, 0.55f);

        private float bornAt, lifetime;
        private Color color;
        private SpriteRenderer sr;

        /// <summary>Lays a patch on the floor just under <paramref name="at"/> (nothing if there's no floor there).</summary>
        public static GooPatch Lay(Vector2 at, float width, float lifetime, Color color)
        {
            int ground = LayerMask.GetMask("Ground");
            RaycastHit2D hit = Physics2D.Raycast(at + Vector2.up * 0.3f, Vector2.down, 1.4f, ground);
            if (!hit || hit.normal.y < 0.7f || hit.distance < 0.01f) return null;

            live.RemoveAll(p => p == null);
            if (live.Count >= MaxPatches) { Destroy(live[0].gameObject); live.RemoveAt(0); }

            var go = new GameObject("GooPatch");
            int layer = LayerMask.NameToLayer("EnemyAttack"); // touches the player
            if (layer >= 0) go.layer = layer;
            go.transform.position = hit.point + Vector2.up * 0.2f;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(width, 0.4f);
            go.AddComponent<SapSurface>(); // same slow as sap

            var vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            vis.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            vis.transform.localScale = new Vector3(width, 0.3f, 1f);
            var patch = go.AddComponent<GooPatch>();
            patch.sr = vis.AddComponent<SpriteRenderer>();
            patch.sr.sprite = ProceduralSprites.SoftCircle;
            patch.sr.sortingOrder = 4;
            patch.bornAt = Time.time;
            patch.lifetime = lifetime;
            patch.color = color;
            live.Add(patch);
            return patch;
        }

        private void Update()
        {
            float age = Time.time - bornAt;
            if (age >= lifetime) { Destroy(gameObject); return; }
            float fade = Mathf.Clamp01((lifetime - age) / 1f);
            sr.color = new Color(color.r, color.g, color.b, color.a * fade);
        }

        private void OnDestroy() => live.Remove(this);
    }
}
