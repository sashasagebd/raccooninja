using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// STAMPEDE HORNS (Uncommon, uses the sprint). Sprinting into an enemy knocks it flying: 80% slash, a 0.6 s stagger,
    /// and you keep running (a moment of invulnerability so its body doesn't hurt you). Each enemy once per sprint.
    /// A launched enemy that hits a wall triggers Wall Slam; one that flies into another enemy hits it too (80%, stagger).
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Stampede Horns", fileName = "Effect_StampedeHorns")]
    public class StampedeHornsEffect : UpgradeEffect
    {
        public float damage = 0.8f;
        public float stagger = 0.6f;
        public Vector2 launch = new(17f, 7f);
        public float launchTime = 0.6f;
        public Color color = new(1f, 0.8f, 0.5f, 0.95f);

        private class Launched { public EnemyBase enemy; public float until; public readonly HashSet<Health> hit = new(); }
        private class RuntimeState
        {
            public readonly HashSet<Health> hitThisSprint = new();
            public readonly List<Launched> flying = new();
            public Collider2D body;
        }

        public override void OnUpdate(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            UpdateFlying(ctx, st);
            if (!ctx.Controller.IsSprinting) { st.hitThisSprint.Clear(); return; }
            if (!st.body) st.body = ctx.Controller.GetComponent<Collider2D>();
            if (!st.body) return;

            int f = ctx.Controller.Facing;
            Bounds b = st.body.bounds;
            Vector2 center = (Vector2)b.center + new Vector2(f * (b.extents.x + 0.3f), 0f);
            foreach (var h in ctx.EnemiesInBox(center, new Vector2(0.9f, b.size.y * 0.9f)))
            {
                if (!st.hitThisSprint.Add(h)) continue;
                Ram(ctx, st, h, f, b.center);
            }
        }

        private void Ram(EffectContext ctx, RuntimeState st, Health h, int dir, Vector2 from)
        {
            ctx.Health.GrantInvulnerability(0.25f); // its body doesn't hurt you as you plow through
            ctx.DealDamage(h, damage, from);
            FxSprite.Ring(h.transform.position, 1.1f, color, 0.18f);
            Sfx.Play("bonk", 0.9f, 0.08f, 0.8f);
            CameraShake.Add(0.2f);
            HitStop.Do(0.04f);
            if (h.IsDead || !h.TryGetComponent(out EnemyBase enemy)) return;
            enemy.Stagger(stagger);
            enemy.Knock(new Vector2(dir * launch.x, launch.y), launchTime);
            var l = new Launched { enemy = enemy, until = Time.time + launchTime };
            l.hit.Add(h);
            st.flying.Add(l);
        }

        /// <summary>A launched enemy bowls over the enemies it flies into.</summary>
        private void UpdateFlying(EffectContext ctx, RuntimeState st)
        {
            for (int i = st.flying.Count - 1; i >= 0; i--)
            {
                var l = st.flying[i];
                if (l.enemy == null || l.enemy.IsDead || Time.time > l.until) { st.flying.RemoveAt(i); continue; }
                var col = l.enemy.GetComponent<Collider2D>();
                if (!col) continue;
                foreach (var other in ctx.EnemiesInBox(col.bounds.center, col.bounds.size + Vector3.one * 0.2f))
                {
                    if (!l.hit.Add(other)) continue;
                    ctx.DealDamage(other, damage, l.enemy.transform.position, 10f);
                    if (!other.IsDead && other.TryGetComponent(out EnemyBase e)) e.Stagger(stagger);
                    FxSprite.Ring(other.transform.position, 0.9f, color, 0.15f);
                    Sfx.Play("bonk", 0.7f, 0.1f, 1f);
                }
            }
        }

        public override string Describe(int stacks) =>
            $"Sprinting into an enemy launches it: {damage:P0} slash and a {stagger:0.#} s stagger";
    }
}
