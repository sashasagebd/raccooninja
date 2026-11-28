using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Limits how many enemies may run a MELEE attack at the same time, so crowds stay fair and readable.
    /// Enemies without a token hold position at mid range. Projectile attackers (Crow, Spore Puff) and anything in a
    /// boss room ignore the limit (EnemyBase.IgnoresAttackLimit).
    /// </summary>
    public static class AttackTokens
    {
        public static int MaxConcurrent = 2;
        private static readonly HashSet<EnemyBase> holders = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => holders.Clear();

        public static int Active
        {
            get { holders.RemoveWhere(h => h == null || h.IsDead); return holders.Count; }
        }

        /// <param name="melee">A melee move from an enemy that's otherwise exempt (Termite charge): only boss rooms exempt it.</param>
        public static bool TryAcquire(EnemyBase e, bool melee = false)
        {
            if (melee ? e.InBossRoom : e.IgnoresAttackLimit) return true;
            holders.RemoveWhere(h => h == null || h.IsDead || !h.isActiveAndEnabled);
            if (holders.Contains(e)) return true;
            if (holders.Count >= MaxConcurrent) return false;
            holders.Add(e);
            return true;
        }

        public static void Release(EnemyBase e) => holders.Remove(e);
    }

    /// <summary>Per-floor AI sharpness. Deeper floors react a little faster (not more HP).</summary>
    public static class AIDifficulty
    {
        /// <summary>0 = first floor. Set by RunManager.</summary>
        public static int Level;

        /// <summary>Multiplier for reaction delays: 1.0 on floor 1, down to 0.6 deep in the tree.</summary>
        public static float ReactionScale => Mathf.Clamp(1f - 0.06f * Level, 0.6f, 1f);
    }

    /// <summary>Debug switches for AI (toggled from the dev sandbox).</summary>
    public static class NavDebug
    {
        /// <summary>Draw each enemy's planned path with Debug.DrawLine (enable Gizmos in the Game view to see it).</summary>
        public static bool ShowPaths;
    }
}
