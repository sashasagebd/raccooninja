using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SHOCKWAVE (Pogo). Every pogo bounce releases a burst around your feet.
    /// First copy: 50% slash, radius 2. Each extra copy: +25% damage, +0.5 radius.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Shockwave", fileName = "Effect_Shockwave")]
    public class ShockwaveEffect : UpgradeEffect
    {
        [Header("Stacking")]
        public float damageFirst = 0.5f;
        public float damagePerExtra = 0.25f;
        public float radiusFirst = 2f;
        public float radiusPerExtra = 0.5f;

        public float knockback = 8f;
        public float feetOffset = 0.75f;
        public Color color = new(0.55f, 0.9f, 1f, 0.9f);

        public override void OnPogo(EffectContext ctx, int stacks, Vector2 position)
        {
            float radius = Stacking.Value(radiusFirst, radiusPerExtra, stacks);
            Vector2 center = position + Vector2.down * feetOffset;
            ctx.DamageCircle(center, radius, Stacking.Value(damageFirst, damagePerExtra, stacks), knockback);
            FxSprite.Ring(center, radius, color, 0.25f);
        }

        public override string Describe(int stacks) => $"{Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash, radius {Stacking.Value(radiusFirst, radiusPerExtra, stacks):0.0}";

        public override string Status(EffectContext ctx, int stacks) =>
            $"Shockwave: {Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash, radius {Stacking.Value(radiusFirst, radiusPerExtra, stacks):0.0}";
    }
}
