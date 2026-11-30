using UnityEngine;

namespace Raccooninja
{
    /// <summary>What kind of player damage is being dealt (for effects that only boost some of it).</summary>
    public enum DamageKind { SlashSide, SlashUp, SlashDown, Effect }

    /// <summary>
    /// A hit that can trigger on-hit items. Slashes have Coefficient 1. Effect damage only triggers them with
    /// Ripple Charm (its coefficient), and only at Depth 0, so chains can't loop forever.
    /// </summary>
    public struct ProcHit
    {
        public Health Target;
        /// <summary>Multiplies every chance rolled for this hit (1 = full chance).</summary>
        public float Coefficient;
        /// <summary>0 = a slash, or effect damage that came from one. Damage from a Depth 1 hit can't ripple again.</summary>
        public int Depth;
    }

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

        /// <summary>Every frame while owned (not while paused or dead). For items that watch input or run timers.</summary>
        public virtual void OnUpdate(EffectContext ctx, int stacks) { }

        public virtual void OnDashStarted(EffectContext ctx, int stacks, int direction) { }
        /// <summary>Every physics step while dashing (before the physics step moves the player).</summary>
        public virtual void OnDashTick(EffectContext ctx, int stacks) { }
        public virtual void OnDashEnded(EffectContext ctx, int stacks) { }

        /// <summary>The player started a slash (hit or miss).</summary>
        public virtual void OnSlash(EffectContext ctx, int stacks, AttackDirection direction) { }

        /// <summary>A down-slash bounced the player.</summary>
        public virtual void OnPogo(EffectContext ctx, int stacks, Vector2 position) { }
        public virtual void OnLanded(EffectContext ctx, int stacks, float fallSpeed) { }

        /// <summary>A parry succeeded against this hit.</summary>
        public virtual void OnParry(EffectContext ctx, int stacks, DamageInfo parried) { }

        /// <summary>A slash hit (not effect damage) landed.</summary>
        public virtual void OnHitLanded(EffectContext ctx, int stacks, Health target) { }

        /// <summary>
        /// An on-hit trigger point for chance-based items (Static Whiskers, Ember Claws): every slash hit, plus
        /// effect hits when Ripple Charm is owned. Roll with <see cref="EffectContext.Roll"/>(chance, hit.Coefficient)
        /// and pass hit.Depth to any damage you deal.
        /// </summary>
        public virtual void OnProcHit(EffectContext ctx, int stacks, ProcHit hit) { }

        /// <summary>The player took damage (after it was applied).</summary>
        public virtual void OnPlayerDamaged(EffectContext ctx, int stacks, DamageInfo info) { }

        /// <summary>
        /// Ringtail Talisman: true for the item that adds stacks to every OTHER effect item.
        /// </summary>
        public virtual bool BoostsOtherEffects => false;

        /// <summary>
        /// The item's numbers at this stack count, for the pick card ("50% slash, radius 2.0").
        /// Keep it short. Null = the card shows only the description.
        /// </summary>
        public virtual string Describe(int stacks) => null;
        public virtual void OnKill(EffectContext ctx, int stacks, Health target) { }

        /// <summary>Multiplier on damage the player deals to this target. Different effects multiply together.</summary>
        public virtual float DamageMultiplier(EffectContext ctx, int stacks, Health target, DamageKind kind) => 1f;

        /// <summary>Optional one-line live status for the dev panel (e.g. "chain 3: +15%").</summary>
        public virtual string Status(EffectContext ctx, int stacks) => null;

        /// <summary>Optional short counter shown under the Ki bar (e.g. "Trophy Fangs 5: +20%"). Null = nothing.</summary>
        public virtual string HudText(EffectContext ctx, int stacks) => null;
    }
}
