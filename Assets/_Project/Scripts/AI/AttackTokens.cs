using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// The fight director (AI v3, Nov 30): keeps crowds hard but readable.
    /// <list type="bullet">
    /// <item><b>Melee slots by weight:</b> a Rat costs 1, a Quill Brute 2 (<see cref="EnemyBase.AttackWeight"/>). The budget
    /// grows with depth (<see cref="Budget"/>: 2 on floors 1–2, 3 on 3–4, 4 deeper). One attacker may always go, even a
    /// heavy one. Enemies without a slot position themselves and pressure you instead of queuing in your face.</item>
    /// <item><b>Rhythm:</b> any two attacks (melee or ranged) start at least <see cref="Gap"/> apart (0.35 s on floor 1 →
    /// 0.2 s deep), so attacks don't land on the same frame.</item>
    /// <item><b>Ranged budget:</b> at most <see cref="RangedPerSecond"/> shots/bombs/lashes start per second (2 → 4).</item>
    /// </list>
    /// Boss rooms are exempt. Projectile attackers ignore the melee slots but use the ranged budget.
    /// </summary>
    public static class AttackTokens
    {
        /// <summary>Melee budget on the first floors.</summary>
        public static int MaxConcurrent = 2;
        private static readonly Dictionary<EnemyBase, int> holders = new();
        private static readonly Queue<float> rangedStarts = new();
        private static float lastAttackStart = -10f;
        private static readonly List<EnemyBase> stale = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            holders.Clear();
            rangedStarts.Clear();
            lastAttackStart = -10f;
        }

        public static int Budget => MaxConcurrent + Mathf.Min(2, AIDifficulty.Level / 2);
        public static float Gap => Mathf.Lerp(0.35f, 0.2f, Mathf.Clamp01(AIDifficulty.Level / 5f));
        public static int RangedPerSecond => 2 + Mathf.Min(2, AIDifficulty.Level / 3);

        /// <summary>Melee slot weight in use.</summary>
        public static int Active
        {
            get
            {
                Cleanup();
                int sum = 0;
                foreach (var kv in holders) sum += kv.Value;
                return sum;
            }
        }

        public static int RangedLastSecond
        {
            get { Trim(Time.time); return rangedStarts.Count; }
        }

        public static bool Holds(EnemyBase e) => holders.ContainsKey(e);

        /// <summary>Would <see cref="TryAcquire"/> succeed right now? (No side effects: used to decide whether to close in.)</summary>
        public static bool WouldGrant(EnemyBase e, bool melee = false)
        {
            if (melee ? e.InBossRoom : e.IgnoresAttackLimit) return true;
            Cleanup();
            if (holders.ContainsKey(e)) return true;
            int used = Active, w = Mathf.Max(1, e.AttackWeight);
            return used == 0 || used + w <= Budget;
        }

        /// <param name="melee">A melee move from an enemy that's otherwise exempt (Termite charge): only boss rooms exempt it.</param>
        public static bool TryAcquire(EnemyBase e, bool melee = false)
        {
            if (melee ? e.InBossRoom : e.IgnoresAttackLimit) return true;
            Cleanup();
            if (holders.ContainsKey(e)) return true;
            int used = Active, w = Mathf.Max(1, e.AttackWeight);
            if (used > 0 && used + w > Budget) return false;
            float now = Time.time;
            if (now - lastAttackStart < Gap) return false;
            holders[e] = w;
            lastAttackStart = now;
            return true;
        }

        /// <summary>A shot, bomb or lash wants to start: false = wait a moment and try again (too many in the air).</summary>
        public static bool TryRanged(EnemyBase e)
        {
            if (e.InBossRoom) return true;
            float now = Time.time;
            Trim(now);
            if (rangedStarts.Count >= RangedPerSecond) return false;
            if (now - lastAttackStart < Gap * 0.5f) return false; // a shot may follow a melee start a bit sooner
            rangedStarts.Enqueue(now);
            lastAttackStart = now;
            return true;
        }

        public static void Release(EnemyBase e) => holders.Remove(e);

        private static void Trim(float now)
        {
            while (rangedStarts.Count > 0 && now - rangedStarts.Peek() > 1f) rangedStarts.Dequeue();
        }

        private static void Cleanup()
        {
            stale.Clear();
            foreach (var kv in holders)
                if (kv.Key == null || kv.Key.IsDead || !kv.Key.isActiveAndEnabled) stale.Add(kv.Key);
            foreach (var k in stale) holders.Remove(k);
        }
    }

    /// <summary>Per-floor AI sharpness. Deeper floors react a little faster (not more HP).</summary>
    public static class AIDifficulty
    {
        /// <summary>0 = first floor. Set by RunManager.</summary>
        public static int Level;

        /// <summary>Multiplier for reaction delays: 1.0 on floor 1, down to 0.6 deep in the tree.</summary>
        public static float ReactionScale => Mathf.Clamp(1f - 0.06f * Level, 0.6f, 1f);

        /// <summary>How strongly enemies go for your other side (pincers): 1 on floor 1 → 2 deep in the tree.</summary>
        public static float FlankScale => Mathf.Lerp(1f, 2f, Mathf.Clamp01(Level / 5f));
    }

    /// <summary>Debug switches for AI (toggled from the dev sandbox).</summary>
    public static class NavDebug
    {
        /// <summary>Draw each enemy's planned path and chosen spot with Debug.DrawLine (enable Gizmos in the Game view).</summary>
        public static bool ShowPaths;
    }
}
