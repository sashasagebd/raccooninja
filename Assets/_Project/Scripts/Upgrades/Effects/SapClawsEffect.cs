using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SAP CLAWS (Uncommon). Your slashes coat enemies in sticky sap: they move at half speed for 1.5 s (amber tint).
    /// Slowed walkers and flyers are easier to chase down, juggle and line up for spear thrusts or claw waves.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Sap Claws", fileName = "Effect_SapClaws")]
    public class SapClawsEffect : UpgradeEffect
    {
        [Range(0.1f, 1f)] public float speedFactor = 0.5f;
        public float duration = 1.5f;

        public override void OnHitLanded(EffectContext ctx, int stacks, Health target)
        {
            var enemy = target ? target.GetComponentInParent<EnemyBase>() : null;
            if (enemy) enemy.Slow(speedFactor, duration);
        }

        public override string Describe(int stacks) => $"Slashed enemies move at {speedFactor:P0} speed for {duration:0.0} s";

        public override string Status(EffectContext ctx, int stacks) => "Sap Claws: " + Describe(stacks);
    }
}
