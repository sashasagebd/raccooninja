using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// RIPPLE CHARM (Legendary, guardrail breaker). Effect damage (smoke, shockwaves, burns, chains…) can trigger
    /// on-hit items at half chance (proc coefficient 0.5). Each extra copy: +0.25 (max 1.0).
    /// Depth limit: hits caused by a ripple can't ripple again.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Ripple Charm", fileName = "Effect_RippleCharm")]
    public class RippleCharmEffect : UpgradeEffect
    {
        public float coefficientFirst = 0.5f;
        public float coefficientPerExtra = 0.25f;

        public float Coefficient(int stacks) => stacks <= 0 ? 0f : Mathf.Min(1f, Stacking.Value(coefficientFirst, coefficientPerExtra, stacks));

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks) =>
            ctx.RippleCoefficient = Coefficient(newStacks);

        public override string Describe(int stacks) => $"Effect hits trigger on-hit items at {Coefficient(stacks):P0} chance";

        public override string Status(EffectContext ctx, int stacks) => $"Ripple Charm: effect procs at {Coefficient(stacks):P0}";
    }
}
