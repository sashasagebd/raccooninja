using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// LUCKY BOTTLE CAP (Legendary, proc amplifier). Every chance-based item rolls one extra time and keeps the
    /// best result. Each extra copy: +1 roll. (20% becomes 36%, then 49%, …)
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Lucky Bottle Cap", fileName = "Effect_LuckyBottleCap")]
    public class LuckyBottleCapEffect : UpgradeEffect
    {
        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks) => ctx.ExtraRolls = newStacks;

        public override string Describe(int stacks) =>
            $"Chance items roll {stacks + 1}× (20% → {1f - Mathf.Pow(0.8f, stacks + 1):P0})";

        public override string Status(EffectContext ctx, int stacks) => $"Lucky Bottle Cap: {stacks} extra roll(s)";
    }
}
