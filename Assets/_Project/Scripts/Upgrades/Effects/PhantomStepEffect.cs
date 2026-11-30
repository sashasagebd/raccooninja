using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// PHANTOM STEP (Shadow). Your dash passes THROUGH enemies (bodies are normally solid) and hits
    /// each one you pass. First copy: 100% slash. Each extra copy: +50%.
    /// Collision is ignored only between you and the enemies in your dash path, only during the dash.
    /// Only their CONTACT damage is ignored (Nov 29): attacks (charges, lunges, swoops) still hit, so time it, or pair it
    /// with Shadow Dash (invulnerable dash) for the safe version. Flagged for balance: may feel weak.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Phantom Step", fileName = "Effect_PhantomStep")]
    public class PhantomStepEffect : UpgradeEffect
    {
        [Header("Stacking (fraction of slash damage)")]
        public float damageFirst = 1.0f;
        public float damagePerExtra = 0.5f;
        public float knockback = 6f;
        [Tooltip("After the dash ends, keep ignoring contact damage from passed enemies this long (you may still overlap them).")]
        public float contactGrace = 0.15f;
        public Color hitColor = new(0.6f, 0.5f, 1f, 0.9f);

        private class RuntimeState
        {
            public readonly HashSet<Health> hitThisDash = new();
            /// <summary>Enemies whose bodies we're passing through this dash (contact damage ignored).</summary>
            public readonly HashSet<Health> passing = new();
            public readonly List<Collider2D> ignored = new();
            public float graceUntil;
            public System.Func<DamageInfo, bool> filter;
        }

        public override void OnDashStarted(EffectContext ctx, int stacks, int direction)
        {
            var st = ctx.State<RuntimeState>(this);
            st.hitThisDash.Clear();
            st.passing.Clear();
            st.graceUntil = float.PositiveInfinity; // until the dash ends (+ grace)
        }

        public override void OnDashTick(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            Collider2D body = ctx.Controller.BodyCollider;
            Bounds b = body.bounds;
            int dir = ctx.Controller.DashDirection;

            // Look ahead by ~2 physics steps of dash travel so we stop colliding before we touch.
            float ahead = Mathf.Abs(ctx.Controller.Velocity.x) * Time.fixedDeltaTime * 2f + 0.3f;
            var center = new Vector2(b.center.x + dir * ahead * 0.5f, b.center.y);
            var size = new Vector2(b.size.x + ahead, b.size.y * 0.95f);

            foreach (var c in ctx.EnemyCollidersInBox(center, size))
            {
                if (c == null || st.ignored.Contains(c)) continue;
                Physics2D.IgnoreCollision(body, c, true);
                st.ignored.Add(c);
                var h = c.GetComponentInParent<Health>();
                if (h) st.passing.Add(h);
            }

            float percent = Stacking.Value(damageFirst, damagePerExtra, stacks);
            foreach (var enemy in ctx.EnemiesInBox(b.center, b.size * 1.1f))
            {
                if (!st.hitThisDash.Add(enemy)) continue;
                if (ctx.DealDamage(enemy, percent, ctx.Position, knockback))
                    FxSprite.Spawn(ProceduralSprites.Crescent, enemy.transform.position,
                        new Vector2(1.2f * dir, 0.9f), new Vector2(1.8f * dir, 1.2f), hitColor, 0.18f);
            }
        }

        public override void OnDashEnded(EffectContext ctx, int stacks)
        {
            ctx.State<RuntimeState>(this).graceUntil = Time.time + contactGrace;
            Restore(ctx);
        }

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (oldStacks == 0 && newStacks > 0)
            {
                // Ignore only CONTACT damage (touching the body) from enemies we're dashing through. Attacks still hit.
                st.filter = info =>
                {
                    if (Time.time > st.graceUntil || info.Source == null) return false;
                    var e = info.Source.GetComponentInParent<EnemyBase>();
                    return e != null && e.IsContactSource(info.Source) && e.TryGetComponent(out Health h) && st.passing.Contains(h);
                };
                ctx.Health.DamageFilters.Add(st.filter);
            }
            else if (newStacks == 0)
            {
                Restore(ctx);
                if (st.filter != null && ctx.Health) ctx.Health.DamageFilters.Remove(st.filter);
                st.filter = null;
            }
        }

        private void Restore(EffectContext ctx)
        {
            var st = ctx.State<RuntimeState>(this);
            Collider2D body = ctx.Controller ? ctx.Controller.BodyCollider : null;
            foreach (var c in st.ignored)
                if (c && body) Physics2D.IgnoreCollision(body, c, false);
            st.ignored.Clear();
        }

        public override string Describe(int stacks) => $"{Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash per enemy passed";

        public override string Status(EffectContext ctx, int stacks) =>
            $"Phantom Step: dash-through hit {Stacking.Value(damageFirst, damagePerExtra, stacks):P0}";
    }
}
