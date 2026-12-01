using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Level objects that react to the player's slash without having health (Flip-Leaf platforms, Dec 2026). Put it on
    /// the object or a parent of a trigger on a layer the slash hits (EnemyAttack). Called once per swing.
    /// </summary>
    public interface ISlashable
    {
        void OnSlashed(AttackDirection direction, Vector2 attackerPosition);
    }
}
