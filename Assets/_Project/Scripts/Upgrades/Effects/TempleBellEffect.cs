using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// TEMPLE BELL (Uncommon, Riposte). A successful parry rings out: 120% slash to every enemy within 3 units.
    /// Each extra copy: +40% damage, +0.5 radius. The parried attacker is already staggered, so it takes ×2.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Temple Bell", fileName = "Effect_TempleBell")]
    public class TempleBellEffect : UpgradeEffect
    {
        public float damageFirst = 1.2f;
        public float damagePerExtra = 0.4f;
        public float radiusFirst = 3f;
        public float radiusPerExtra = 0.5f;
        public float knockback = 10f;
        public Color color = new(1f, 0.85f, 0.4f, 0.95f);

        public override void OnParry(EffectContext ctx, int stacks, DamageInfo parried)
        {
            float radius = Stacking.Value(radiusFirst, radiusPerExtra, stacks);
            ctx.DamageCircle(ctx.Position, radius, Stacking.Value(damageFirst, damagePerExtra, stacks), knockback);
            FxSprite.Ring(ctx.Position, radius, color, 0.3f);
            FxSprite.Ring(ctx.Position, radius * 0.65f, color, 0.22f);
            CameraShake.Add(0.2f);
            Sfx.Play("bell", 1f, 0.03f);
        }

        public override string Describe(int stacks) =>
            $"Parry burst: {Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash, radius {Stacking.Value(radiusFirst, radiusPerExtra, stacks):0.0}";

        public override string Status(EffectContext ctx, int stacks) => "Temple Bell: " + Describe(stacks);
    }
}
