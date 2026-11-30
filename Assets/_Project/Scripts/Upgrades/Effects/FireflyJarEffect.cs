using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// FIREFLY JAR (Uncommon). A tiny firefly follows you and lights the way. Loose shinies fly to you from 3 tiles
    /// away (StatType.ShinyMagnet), and the firefly shopkeep is family: 20% off (StatType.ShopDiscount).
    /// This effect is the companion; the stats come from the item's modifiers.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Firefly Jar", fileName = "Effect_FireflyJar")]
    public class FireflyJarEffect : UpgradeEffect
    {
        private class RuntimeState { public FireflyCompanion bug; }

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (newStacks > 0 && !st.bug) st.bug = FireflyCompanion.Spawn(ctx.Controller.transform);
            else if (newStacks == 0 && st.bug) Destroy(st.bug.gameObject);
        }

        public override string Describe(int stacks) => "A firefly lights the way; shinies come to you; 20% off at the firefly shop";
    }
}
