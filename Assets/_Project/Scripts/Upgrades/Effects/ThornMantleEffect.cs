using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// THORN MANTLE (Uncommon, bridge: getting hit → stagger). When you take damage, thorns burst out:
    /// 150% slash in radius 2.5, and enemies hit are staggered 0.4 s.
    /// Each extra copy: +50% damage, +0.2 s stagger.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Thorn Mantle", fileName = "Effect_ThornMantle")]
    public class ThornMantleEffect : UpgradeEffect
    {
        public float damageFirst = 1.5f;
        public float damagePerExtra = 0.5f;
        public float staggerFirst = 0.4f;
        public float staggerPerExtra = 0.2f;
        public float radius = 2.5f;
        public Color color = new(0.55f, 0.85f, 0.35f, 0.95f);

        public override void OnPlayerDamaged(EffectContext ctx, int stacks, DamageInfo info)
        {
            if (ctx.Health && ctx.Health.IsDead) return;
            Vector2 center = ctx.Position;
            float stagger = Stacking.Value(staggerFirst, staggerPerExtra, stacks);
            var hit = ctx.EnemiesInCircle(center, radius);
            foreach (var h in hit)
            {
                ctx.DealDamage(h, Stacking.Value(damageFirst, damagePerExtra, stacks), center, 6f);
                var enemy = h ? h.GetComponent<EnemyBase>() : null;
                if (enemy && !enemy.IsDead) enemy.Stagger(stagger);
            }
            FxSprite.Ring(center, radius, color, 0.25f);
            FxSprite.Ring(center, radius * 0.6f, color, 0.18f);
            Sfx.Play("thorns");
        }

        public override string Describe(int stacks) =>
            $"When hit: {Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash burst, {Stacking.Value(staggerFirst, staggerPerExtra, stacks):0.0} s stagger";

        public override string Status(EffectContext ctx, int stacks) => "Thorn Mantle: " + Describe(stacks);
    }
}
