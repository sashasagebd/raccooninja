using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// MOMENTUM (Pogo, small scaling). Each consecutive pogo without landing makes your down-slashes
    /// stronger. First copy: +5% per pogo in the chain. Each extra copy: +3% per pogo. Chain caps at
    /// 10 pogos and resets when you land.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Momentum", fileName = "Effect_Momentum")]
    public class MomentumEffect : UpgradeEffect
    {
        [Header("Stacking (bonus per pogo in the chain)")]
        public float perPogoFirst = 0.05f;
        public float perPogoPerExtra = 0.03f;
        public int maxChain = 10;

        private class RuntimeState { public int chain; }

        public override void OnPogo(EffectContext ctx, int stacks, Vector2 position)
        {
            var st = ctx.State<RuntimeState>(this);
            st.chain = Mathf.Min(st.chain + 1, maxChain);
        }

        public override void OnLanded(EffectContext ctx, int stacks, float fallSpeed) =>
            ctx.State<RuntimeState>(this).chain = 0;

        public override float DamageMultiplier(EffectContext ctx, int stacks, Health target, DamageKind kind)
        {
            if (kind != DamageKind.SlashDown) return 1f;
            return 1f + Stacking.Value(perPogoFirst, perPogoPerExtra, stacks) * ctx.State<RuntimeState>(this).chain;
        }

        public override string Describe(int stacks) => $"+{Stacking.Value(perPogoFirst, perPogoPerExtra, stacks):P0} down-slash per chained pogo";

        public override string Status(EffectContext ctx, int stacks)
        {
            int chain = ctx.State<RuntimeState>(this).chain;
            float bonus = Stacking.Value(perPogoFirst, perPogoPerExtra, stacks) * chain;
            return $"Momentum: chain {chain}/{maxChain} → down-slash +{bonus:P0}";
        }
    }
}
