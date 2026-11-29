using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// THOUSAND CLAWS (Legendary, slash build). Every 4th slash hit bursts into a ring of 8 claw waves flying out from
    /// you (40% slash each, passing through enemies, stopping at walls). Faster and more frequent hits (Quick Paws,
    /// groups) fill the ring more often. Effect damage, so Whetstone boosts it and Ripple Charm lets it proc.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Thousand Claws", fileName = "Effect_ThousandClaws")]
    public class ThousandClawsEffect : UpgradeEffect
    {
        public int hitsPerBurst = 4;
        public int waves = 8;
        public float damage = 0.4f;
        public float speed = 16f;
        public float range = 7f;
        public float radius = 0.5f;
        public Color color = new(1f, 0.85f, 0.45f, 0.9f);

        private class Counter { public int hits; }

        public override void OnHitLanded(EffectContext ctx, int stacks, Health target)
        {
            var c = ctx.State<Counter>(this);
            if (++c.hits < hitsPerBurst) return;
            c.hits = 0;
            for (int i = 0; i < waves; i++)
            {
                float a = i * Mathf.PI * 2f / waves;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                ClawWave.Fire(ctx, ctx.Position + dir * 0.6f, dir, speed, range, radius, damage, color);
            }
            FxSprite.Ring(ctx.Position, 1.4f, color, 0.2f);
            Sfx.Play("wave", 0.8f, 0.1f);
        }

        public override string Describe(int stacks) => $"Every {hitsPerBurst}th slash hit: a ring of {waves} claw waves ({damage:P0} slash each)";

        public override string Status(EffectContext ctx, int stacks) =>
            $"Thousand Claws: {ctx.State<Counter>(this).hits}/{hitsPerBurst} hits";
    }
}
