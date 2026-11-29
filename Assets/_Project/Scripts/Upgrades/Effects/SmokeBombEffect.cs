using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SMOKE BOMB POUCH (Uncommon, ACTIVE). Item button: throw a smoke bomb in an arc ahead of you. It bursts on
    /// impact (ground, wall or enemy) into a smoke cloud for 3 s. Enemies inside lose track of you (they go and look
    /// where they last saw you) and take +50% damage while they're in it, plus a moment after. Recharges after 2 fights.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Smoke Bomb", fileName = "Effect_SmokeBomb")]
    public class SmokeBombEffect : ActiveItemEffect
    {
        public Vector2 throwVelocity = new(9f, 7f);
        public float radius = 3f;
        public float cloudSeconds = 3f;
        [Tooltip("Damage bonus against enemies in (or just out of) the smoke.")]
        public float exposedBonus = 0.5f;

        public class RuntimeState { public readonly Dictionary<Health, float> exposedUntil = new(); }

        public override bool Use(EffectContext ctx)
        {
            if (ctx == null) return false;
            int facing = ctx.Controller ? ctx.Controller.Facing : 1;
            SmokeBomb.Throw(ctx.Position + Vector2.up * 0.8f, new Vector2(throwVelocity.x * facing, throwVelocity.y), this, ctx);
            Sfx.Play("dash", 0.7f, 0.05f, 1.4f);
            return true;
        }

        /// <summary>Called every few frames by a live cloud for each enemy inside it.</summary>
        public void Expose(EffectContext ctx, Health h, float seconds)
        {
            var st = ctx.State<RuntimeState>(this);
            st.exposedUntil[h] = Mathf.Max(st.exposedUntil.TryGetValue(h, out float u) ? u : 0f, Time.time + seconds);
        }

        public override float DamageMultiplier(EffectContext ctx, int stacks, Health target, DamageKind kind)
        {
            var st = ctx.State<RuntimeState>(this);
            return target && st.exposedUntil.TryGetValue(target, out float until) && Time.time < until ? 1f + exposedBonus : 1f;
        }

        public override string Describe(int stacks) =>
            $"Throw: smoke {radius:0} wide for {cloudSeconds:0} s; enemies lose you and take +{exposedBonus:P0}. Recharge: {roomsToRecharge} fights";
    }
}
