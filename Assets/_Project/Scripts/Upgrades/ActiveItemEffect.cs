using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// An ACTIVE item: used with the item button (E / B / gamepad left shoulder) instead of working on its own.
    /// You hold one at a time (picking up another swaps them: the old one is dropped where you stand). It recharges by
    /// winning fights: <see cref="roomsToRecharge"/> cleared rooms for a full charge. New ones arrive fully charged.
    /// See <see cref="PlayerActiveItem"/>.
    /// </summary>
    public abstract class ActiveItemEffect : UpgradeEffect
    {
        [Tooltip("Fights you need to win to recharge it after a use.")]
        [Min(1)] public int roomsToRecharge = 2;
        [Tooltip("> 0: recharges over this many seconds instead of by winning fights (movement tools like Grappling Tail).")]
        public float cooldownSeconds;

        /// <summary>Use it now. Return false if it couldn't be used (the charge is kept).</summary>
        public abstract bool Use(EffectContext ctx);
    }
}
