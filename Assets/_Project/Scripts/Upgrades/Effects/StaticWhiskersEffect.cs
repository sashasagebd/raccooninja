using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// STATIC WHISKERS (Uncommon, chainer). 20% chance on hit: lightning arcs from the target to the nearest other
    /// enemies within 4 units, hopping from one to the next, each taking 40% slash.
    /// First copy: 2 targets. Each extra copy: +1 target.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Static Whiskers", fileName = "Effect_StaticWhiskers")]
    public class StaticWhiskersEffect : UpgradeEffect
    {
        public float chance = 0.2f;
        public int targetsFirst = 2;
        public int targetsPerExtra = 1;
        public float damage = 0.4f;
        public float range = 4f;
        public Color color = new(0.65f, 0.9f, 1f, 1f);

        public override void OnProcHit(EffectContext ctx, int stacks, ProcHit hit)
        {
            if (hit.Target == null || !ctx.Roll(chance, hit.Coefficient)) return;
            int targets = Mathf.RoundToInt(Stacking.Value(targetsFirst, targetsPerExtra, stacks));
            var done = new HashSet<Health> { hit.Target };
            Vector2 from = hit.Target.transform.position;
            for (int i = 0; i < targets; i++)
            {
                Health next = null;
                float best = float.MaxValue;
                foreach (var h in ctx.EnemiesInCircle(from, range))
                {
                    if (done.Contains(h)) continue;
                    float d = ((Vector2)h.transform.position - from).sqrMagnitude;
                    if (d < best) { best = d; next = h; }
                }
                if (next == null) break;
                done.Add(next);
                Vector2 to = next.transform.position;
                Zap.Draw(from, to, color);
                ctx.DealDamage(next, damage, from, 0f, hit.Depth);
                from = to;
            }
            if (done.Count > 1) Sfx.Play("zap", 0.8f);
        }

        public override string Describe(int stacks) =>
            $"{chance:P0} on hit: chains to {Mathf.RoundToInt(Stacking.Value(targetsFirst, targetsPerExtra, stacks))} enemies for {damage:P0}";

        public override string Status(EffectContext ctx, int stacks) =>
            $"Static Whiskers: {ctx.EffectiveChance(chance):P0} → {Mathf.RoundToInt(Stacking.Value(targetsFirst, targetsPerExtra, stacks))} targets";
    }

    /// <summary>A quick jagged lightning line (placeholder visual).</summary>
    public static class Zap
    {
        public static void Draw(Vector2 a, Vector2 b, Color color, float duration = 0.12f)
        {
            var go = new GameObject("Zap");
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.widthMultiplier = 0.12f;
            lr.sortingOrder = 20;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = lr.endColor = color;
            const int segments = 6;
            lr.positionCount = segments + 1;
            Vector2 perp = Vector2.Perpendicular((b - a).normalized);
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float jitter = i == 0 || i == segments ? 0f : Random.Range(-0.3f, 0.3f);
                lr.SetPosition(i, Vector2.Lerp(a, b, t) + perp * jitter);
            }
            Object.Destroy(go, duration);
        }
    }
}
