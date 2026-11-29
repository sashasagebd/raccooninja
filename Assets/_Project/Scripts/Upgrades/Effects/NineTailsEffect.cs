using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// NINE TAILS (Legendary, Shadow). Every dash leaves a shadow clone where it started. The clone copies your next
    /// 2 attacks from where it stands (same direction and reach, your pose, 70% damage each), then fades. Up to 3 at a
    /// time; each lasts 3 s. Rewards positioning: dash past an enemy and hit it from both sides.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Nine Tails", fileName = "Effect_NineTails")]
    public class NineTailsEffect : UpgradeEffect
    {
        public float damagePercent = 0.7f;
        public float knockback = 10f;
        public int attacksPerClone = 2;
        public float cloneSeconds = 3f;
        public int maxClones = 3;

        private class RuntimeState { public readonly List<ShadowClone> clones = new(); }

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            if (newStacks > 0) return;
            foreach (var c in ctx.State<RuntimeState>(this).clones) if (c) c.Vanish();
        }

        public override void OnDashStarted(EffectContext ctx, int stacks, int direction)
        {
            var st = ctx.State<RuntimeState>(this);
            st.clones.RemoveAll(c => !c || c.Spent);
            while (st.clones.Count >= maxClones) { st.clones[0].Vanish(); st.clones.RemoveAt(0); }
            st.clones.Add(ShadowClone.Spawn(ctx, this));
            Sfx.Play("dash", 0.4f, 0.05f, 0.7f);
        }

        public override void OnSlash(EffectContext ctx, int stacks, AttackDirection direction)
        {
            if (!ctx.Combat) return;
            Vector2 offset = ctx.Combat.CurrentHitboxCenter - ctx.Position; // already facing-adjusted
            Vector2 size = ctx.Combat.CurrentHitboxSize;
            foreach (var c in ctx.State<RuntimeState>(this).clones)
                if (c && !c.Spent) c.Mirror(offset, size, direction);
        }

        public override string Describe(int stacks) =>
            $"Dash leaves a clone that copies your next {attacksPerClone} attacks ({damagePercent:P0} each), up to {maxClones}";
    }
}
