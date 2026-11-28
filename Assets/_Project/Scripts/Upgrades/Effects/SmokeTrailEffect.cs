using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SMOKE TRAIL (Shadow). Dashing leaves smoke clouds that damage enemies inside them.
    /// First copy: 30% slash per 0.25 s tick for 1 s. Each extra copy: +15% per tick.
    /// An enemy can only be hurt by smoke once per tick, however many clouds overlap it.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Smoke Trail", fileName = "Effect_SmokeTrail")]
    public class SmokeTrailEffect : UpgradeEffect
    {
        [Header("Stacking (fraction of slash damage per tick)")]
        public float damageFirst = 0.30f;
        public float damagePerExtra = 0.15f;

        [Header("Clouds")]
        public float lifetime = 1f;
        public float tickInterval = 0.25f;
        public float radius = 0.9f;
        [Tooltip("Seconds between clouds dropped while dashing.")]
        public float dropInterval = 0.05f;
        public Color color = new(0.75f, 0.75f, 0.8f, 0.55f);

        public class RuntimeState
        {
            public float nextDrop;
            /// <summary>Shared by all clouds: next time each enemy may take smoke damage.</summary>
            public readonly Dictionary<Health, float> nextHit = new();
        }

        public override void OnDashStarted(EffectContext ctx, int stacks, int direction) =>
            ctx.State<RuntimeState>(this).nextDrop = 0f;

        public override void OnDashTick(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (Time.time < st.nextDrop) return;
            st.nextDrop = Time.time + dropInterval;
            float percent = Stacking.Value(damageFirst, damagePerExtra, stacks);
            SmokeCloud.Spawn(ctx, st, ctx.Position, percent, this);
        }

        public override string Describe(int stacks) => $"{Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash per smoke tick";

        public override string Status(EffectContext ctx, int stacks) =>
            $"Smoke Trail: {Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash per tick";
    }
}
