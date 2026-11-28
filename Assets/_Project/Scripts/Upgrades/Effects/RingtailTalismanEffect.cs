using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// RINGTAIL TALISMAN (Legendary, global booster). +1 stack to every OTHER effect item you own: a longer smoke
    /// trail, wider shockwaves, more chain targets… all at once. Each extra copy: +1 more. Stat items are unaffected.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Ringtail Talisman", fileName = "Effect_RingtailTalisman")]
    public class RingtailTalismanEffect : UpgradeEffect
    {
        public override bool BoostsOtherEffects => true;

        public override string Describe(int stacks) => $"+{stacks} stack(s) to every effect item you own";

        public override string Status(EffectContext ctx, int stacks) => $"Ringtail Talisman: +{stacks} to effect items";
    }
}
