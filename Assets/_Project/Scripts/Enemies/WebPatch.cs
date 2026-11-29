using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Sticky web left on a floor by a Weaver Spider web that missed. Slows you like sap while you stand in it,
    /// fades after a few seconds, and one slash clears it. At most <see cref="MaxPatches"/> exist at once (oldest go first).
    /// </summary>
    public class WebPatch : MonoBehaviour
    {
        public const int MaxPatches = 4;
        private const float Width = 2.4f, Lifetime = 6f;
        private static readonly List<WebPatch> live = new();

        private float bornAt;
        private SpriteRenderer sr;

        /// <summary>Called by a web projectile hitting the ground: lays a patch if it landed on a floor (not a wall).</summary>
        public static void TrySpawn(Vector2 at, Vector2 velocity)
        {
            int ground = LayerMask.GetMask("Ground");
            RaycastHit2D hit = Physics2D.Raycast(at + Vector2.up * 0.3f, Vector2.down, 1.2f, ground);
            if (!hit || hit.normal.y < 0.7f) return;

            live.RemoveAll(p => p == null);
            if (live.Count >= MaxPatches) { Destroy(live[0].gameObject); live.RemoveAt(0); }

            var go = new GameObject("WebPatch");
            int layer = LayerMask.NameToLayer("EnemyAttack"); // touches the player, and the slash hits it
            if (layer >= 0) go.layer = layer;
            go.transform.position = hit.point + Vector2.up * 0.25f;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(Width, 0.5f);
            go.AddComponent<SapSurface>(); // same slow as sap (its defaults: 0.45 speed, 0.75 jump)

            var vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = new Vector3(Width, 0.45f, 1f);
            var patch = go.AddComponent<WebPatch>();
            patch.sr = vis.AddComponent<SpriteRenderer>();
            patch.sr.sprite = ProceduralSprites.SoftCircle;
            patch.sr.sortingOrder = 4;
            patch.bornAt = Time.time;

            var h = go.AddComponent<Health>(); // team Enemy by default: one slash clears it
            h.SetMax(1, fill: true);
            h.Died += _ => patch.Clear();
            live.Add(patch);
        }

        private void Update()
        {
            float age = Time.time - bornAt;
            if (age >= Lifetime) { Destroy(gameObject); return; }
            float fade = Mathf.Clamp01((Lifetime - age) / 1f);
            sr.color = new Color(0.92f, 0.92f, 1f, 0.55f * fade);
        }

        private void Clear()
        {
            FxSprite.Spawn(ProceduralSprites.SoftCircle, transform.position, new Vector2(Width, 0.4f), new Vector2(Width * 1.3f, 0.1f),
                           new Color(1f, 1f, 1f, 0.6f), 0.2f);
            Destroy(gameObject);
        }

        private void OnDestroy() => live.Remove(this);
    }
}
