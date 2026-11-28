using UnityEngine;

namespace Raccooninja
{
    /// <summary>What kind of player damage is being dealt (for effects that only boost some of it).</summary>
    public enum DamageKind { SlashSide, SlashUp, SlashDown, Effect }

    /// <summary>
    /// Base class for item behaviors (Smoke Trail, Shockwave, …). An effect is a ScriptableObject
    /// holding tuning values; per-player runtime state lives in <see cref="EffectContext.State{T}"/>.
    /// Every hook receives the current stack count, so one formula covers all copies:
    /// value = <see cref="Stacking.Value"/>(first, perExtra, stacks).
    ///
    /// Rule: damage dealt BY effects does not trigger other on-hit effects (avoids runaway chains).
    /// It does count for kills and is boosted by damage multipliers (e.g. Exploit Weakness).
    /// </summary>
    public abstract class UpgradeEffect : ScriptableObject
    {
        /// <summary>Stack count changed (0 → n when gained, n → 0 when lost). Clean up here.</summary>
        public virtual void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks) { }

        public virtual void OnDashStarted(EffectContext ctx, int stacks, int direction) { }
        /// <summary>Every physics step while dashing (before the physics step moves the player).</summary>
        public virtual void OnDashTick(EffectContext ctx, int stacks) { }
        public virtual void OnDashEnded(EffectContext ctx, int stacks) { }

        /// <summary>A down-slash bounced the player.</summary>
        public virtual void OnPogo(EffectContext ctx, int stacks, Vector2 position) { }
        public virtual void OnLanded(EffectContext ctx, int stacks, float fallSpeed) { }

        /// <summary>A parry succeeded against this hit.</summary>
        public virtual void OnParry(EffectContext ctx, int stacks, DamageInfo parried) { }

        /// <summary>A slash hit (not effect damage) landed.</summary>
        public virtual void OnHitLanded(EffectContext ctx, int stacks, Health target) { }
        public virtual void OnKill(EffectContext ctx, int stacks, Health target) { }

        /// <summary>Multiplier on damage the player deals to this target. Different effects multiply together.</summary>
        public virtual float DamageMultiplier(EffectContext ctx, int stacks, Health target, DamageKind kind) => 1f;

        /// <summary>Optional one-line live status for the dev panel (e.g. "chain 3: +15%").</summary>
        public virtual string Status(EffectContext ctx, int stacks) => null;
    }
}
