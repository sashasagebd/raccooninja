using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CLAW WAVE (Uncommon). Every slash also flings a small crescent wave in the slash's direction. It flies 6 units,
    /// passes through enemies (each hit once) and stops at walls. First copy: 20% slash per enemy. Each extra: +10%.
    /// Effect damage, so Whetstone boosts it and, with Ripple Charm, it can trigger on-hit items.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Claw Wave", fileName = "Effect_ClawWave")]
    public class ClawWaveEffect : UpgradeEffect
    {
        public float damageFirst = 0.2f;
        public float damagePerExtra = 0.1f;
        public float speed = 18f;
        public float range = 6f;
        public float radius = 0.45f;
        public Color color = new(0.8f, 0.95f, 1f, 0.85f);

        public override void OnSlash(EffectContext ctx, int stacks, AttackDirection direction)
        {
            Vector2 dir = direction switch
            {
                AttackDirection.Up => Vector2.up,
                AttackDirection.Down => Vector2.down,
                _ => new Vector2(ctx.Controller.Facing, 0f),
            };
            ClawWave.Fire(ctx, ctx.Position + dir * 0.8f, dir, speed, range, radius,
                          Stacking.Value(damageFirst, damagePerExtra, stacks), color);
            Sfx.Play("wave", 0.5f, 0.1f);
        }

        public override string Describe(int stacks) => $"Slashes fling a wave: {Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash";

        public override string Status(EffectContext ctx, int stacks) => "Claw Wave: " + Describe(stacks);
    }
}
