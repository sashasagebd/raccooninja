using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// The Claw Wave projectile: flies straight, hits each enemy once, stops at walls. With Rubber Band it bounces off
    /// walls instead (a few times, harder each time, and it can hit everyone again).
    /// </summary>
    public class ClawWave : MonoBehaviour
    {
        private EffectContext ctx;
        private Vector2 dir;
        private float speed, travelLeft, radius, percent;
        private int bouncesLeft;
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
            w.bouncesLeft = RubberBandEffect.Bounces;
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
            RaycastHit2D wall = Physics2D.CircleCast(pos, radius * 0.5f, dir, step, groundMask);
            if (wall)
            {
                if (bouncesLeft <= 0) { Fade(); return; }
                Bounce(wall);
                return;
            }
            pos += dir * step;
            transform.position = pos;
            travelLeft -= step;

            foreach (var h in ctx.EnemiesInCircle(pos, radius))
                if (hit.Add(h)) ctx.DealDamage(h, percent, pos, 3f);

            float a = Mathf.Clamp01(travelLeft / 1.5f); // fade out over the last 1.5 units
            sr.color = new Color(color.r, color.g, color.b, color.a * a);
            if (travelLeft <= 0f) Destroy(gameObject);
        }

        private void Bounce(RaycastHit2D wall)
        {
            bouncesLeft--;
            Vector2 n = wall.normal.sqrMagnitude > 0.01f ? wall.normal : -dir;
            dir = Vector2.Reflect(dir, n).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = n;
            transform.position = wall.centroid + n * 0.05f;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            percent *= 1f + RubberBandEffect.DamagePerBounce;
            travelLeft = Mathf.Max(travelLeft, RubberBandEffect.RangeAfterBounce);
            hit.Clear(); // a fresh pass: it can hit everyone again
            FxSprite.Ring(wall.point, 0.45f, color, 0.1f);
            Sfx.Play("bonk", 0.35f, 0.1f, 1.6f);
        }

        private void Fade()
        {
            FxSprite.Spawn(ProceduralSprites.SoftCircle, transform.position, Vector2.one * 0.3f, Vector2.one * 0.8f,
                           new Color(color.r, color.g, color.b, 0.6f), 0.15f);
            Destroy(gameObject);
        }
    }
}
