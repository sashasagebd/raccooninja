using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// EMBER CLAWS (Uncommon). 15% chance on hit to ignite: burn ticks of 15% slash every 0.5 s.
    /// First copy: 4 ticks (2 s). Each extra copy: +2 ticks. Re-igniting refreshes the burn.
    /// Burn is effect damage: Whetstone and Exploit Weakness boost it.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Ember Claws", fileName = "Effect_EmberClaws")]
    public class EmberClawsEffect : UpgradeEffect
    {
        public float chance = 0.15f;
        public int ticksFirst = 4;
        public int ticksPerExtra = 2;
        public float damagePerTick = 0.15f;
        public float tickInterval = 0.5f;

        public override void OnProcHit(EffectContext ctx, int stacks, ProcHit hit)
        {
            if (hit.Target == null || hit.Target.IsDead || !ctx.Roll(chance, hit.Coefficient)) return;
            int ticks = Mathf.RoundToInt(Stacking.Value(ticksFirst, ticksPerExtra, stacks));
            Burn.Apply(hit.Target, ctx, ticks, damagePerTick, tickInterval, hit.Depth);
        }

        public override string Describe(int stacks)
        {
            int ticks = Mathf.RoundToInt(Stacking.Value(ticksFirst, ticksPerExtra, stacks));
            return $"{chance:P0} on hit: burn {ticks} × {damagePerTick:P0} over {ticks * tickInterval:0.#} s";
        }

        public override string Status(EffectContext ctx, int stacks) =>
            $"Ember Claws: {ctx.EffectiveChance(chance):P0} to ignite, {Mathf.RoundToInt(Stacking.Value(ticksFirst, ticksPerExtra, stacks))} ticks";
    }


}
