using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// RUBBER BAND (Uncommon, projectiles). Your waves and shots bounce off walls up to 2 times, +30% damage per bounce,
    /// and can hit every enemy again after each bounce: Claw Wave, Thousand Claws' rings, Amber Coffin shards, and
    /// shots you parry back (Mirror Shell, the Nest Mother's orbs). The projectiles read <see cref="Bounces"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Rubber Band", fileName = "Effect_RubberBand")]
    public class RubberBandEffect : UpgradeEffect
    {
        public int bounces = 2;

        /// <summary>Wall bounces your projectiles get (0 without the item). One player, so a static is fine.</summary>
        public static int Bounces { get; private set; }
        public const float DamagePerBounce = 0.3f;
        /// <summary>A bounced wave can always fly at least this far again.</summary>
        public const float RangeAfterBounce = 5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Bounces = 0; // play mode without a domain reload

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks) =>
            Bounces = newStacks > 0 ? bounces : 0;

        public override string Describe(int stacks) => $"Waves and shots bounce off walls {bounces}×, +{DamagePerBounce:P0} damage per bounce";
    }
}
