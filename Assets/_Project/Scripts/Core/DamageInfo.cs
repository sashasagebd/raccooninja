using UnityEngine;

namespace Raccooninja
{
    public enum Team { Player, Enemy, Neutral }

    /// <summary>Implemented by anything that reacts to its attack being parried (usually enemies).</summary>
    public interface IParryable
    {
        void OnParried(GameObject parrier);
    }

    /// <summary>Implemented by enemies that can be staggered (e.g. by a parry).</summary>
    public interface IStaggerable
    {
        bool IsStaggered { get; }
    }

    public struct DamageInfo
    {
        public int Amount;
        public Vector2 SourcePosition;
        /// <summary>Knockback strength applied away from SourcePosition.</summary>
        public float Knockback;
        public bool Parryable;
        public Team SourceTeam;
        public GameObject Source;
        /// <summary>Who gets staggered if this hit is parried. May be null.</summary>
        public IParryable ParryTarget;
        /// <summary>A direct slash from the player (not item effect damage). Guards and armor check this.</summary>
        public bool IsSlash;

        public Vector2 DirectionTo(Vector2 targetPosition)
        {
            Vector2 dir = targetPosition - SourcePosition;
            return dir.sqrMagnitude < 0.0001f ? Vector2.up : dir.normalized;
        }
    }
}
