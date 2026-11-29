using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// LANTERN MOTH (Uncommon, General, companion). A glowing moth follows you and lights the way. Every 2 s it zaps
    /// the nearest enemy within 6 for 20% slash. Secret walls within 9 of you glow warm gold, and the moth flutters
    /// over to the nearest one to point it out.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Lantern Moth", fileName = "Effect_LanternMoth")]
    public class LanternMothEffect : UpgradeEffect
    {
        public float zapPercent = 0.2f;
        public float zapInterval = 2f;
        public float zapRange = 6f;
        public float revealRange = 9f;

        private class RuntimeState { public LanternMoth moth; }

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (newStacks > 0 && !st.moth) st.moth = LanternMoth.Spawn(ctx, this);
            else if (newStacks == 0 && st.moth) Destroy(st.moth.gameObject);
        }

        public override string Describe(int stacks) =>
            $"Zaps the nearest enemy every {zapInterval:0.#} s for {zapPercent:P0}; secret walls within {revealRange:0} glow";
    }
}
