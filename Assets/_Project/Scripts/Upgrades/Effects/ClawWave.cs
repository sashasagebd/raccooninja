using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>The Claw Wave projectile: flies straight, hits each enemy once, stops at walls.</summary>
    public class ClawWave : MonoBehaviour
    {
        private EffectContext ctx;
        private Vector2 dir;
        private float speed, travelLeft, radius, percent;
        private readonly HashSet<Health> hit = new();
        private SpriteRenderer sr;
        private Color color;
        private static int groundMask = -1;

        public static void Fire(EffectContext ctx, Vector2 from, Vector2 dir, float speed, float range, float radius,
                                float percent, Color color)
        {
            if (groundMask < 0) groundMask = LayerMask.GetMask("Ground");
            var go = new GameObject("ClawWave");
            go.transform.position = from;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(0.9f, 1.3f, 1f);
            var w = go.AddComponent<ClawWave>();
            w.ctx = ctx;
            w.dir = dir;
            w.speed = speed;
            w.travelLeft = range;
            w.radius = radius;
            w.percent = percent;
            w.color = color;
            w.sr = go.AddComponent<SpriteRenderer>();
            w.sr.sprite = ProceduralSprites.Crescent;
            w.sr.color = color;
            w.sr.sortingOrder = 14;
        }

        private void Update()
        {
            if (ctx == null) { Destroy(gameObject); return; }
            float step = speed * Time.deltaTime;
            Vector2 pos = transform.position;
            if (Physics2D.CircleCast(pos, radius * 0.5f, dir, step, groundMask)) { Fade(); return; }
            pos += dir * step;
            transform.position = pos;
            travelLeft -= step;

            foreach (var h in ctx.EnemiesInCircle(pos, radius))
                if (hit.Add(h)) ctx.DealDamage(h, percent, pos, 3f);

            float a = Mathf.Clamp01(travelLeft / 1.5f); // fade out over the last 1.5 units
            sr.color = new Color(color.r, color.g, color.b, color.a * a);
            if (travelLeft <= 0f) Destroy(gameObject);
        }

        private void Fade()
        {
            FxSprite.Spawn(ProceduralSprites.SoftCircle, transform.position, Vector2.one * 0.3f, Vector2.one * 0.8f,
                           new Color(color.r, color.g, color.b, 0.6f), 0.15f);
            Destroy(gameObject);
        }
    }
}
