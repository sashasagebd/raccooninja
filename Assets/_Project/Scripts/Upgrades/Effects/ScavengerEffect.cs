using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SCAVENGER (Uncommon, Riposte/Ki). Kills have a 30% chance to drop a Ki orb (+8 Ki, boosted by Inner Ki)
    /// that flies to you. Each extra copy: +10% chance.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Scavenger", fileName = "Effect_Scavenger")]
    public class ScavengerEffect : UpgradeEffect
    {
        public float chanceFirst = 0.3f;
        public float chancePerExtra = 0.1f;
        public float ki = 8f; // Dec 2026: halved (was 15) with the auto-heal

        public override void OnKill(EffectContext ctx, int stacks, Health target)
        {
            if (target == null || !ctx.Roll(Stacking.Value(chanceFirst, chancePerExtra, stacks))) return;
            KiOrb.Spawn(target.transform.position, ctx, ki);
        }

        public override string Describe(int stacks) =>
            $"{Stacking.Value(chanceFirst, chancePerExtra, stacks):P0} per kill: Ki orb (+{ki:0} Ki)";

        public override string Status(EffectContext ctx, int stacks) =>
            $"Scavenger: {ctx.EffectiveChance(Stacking.Value(chanceFirst, chancePerExtra, stacks)):P0} Ki orb per kill";
    }


}
