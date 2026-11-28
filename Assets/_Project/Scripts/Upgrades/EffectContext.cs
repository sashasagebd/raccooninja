using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Everything an UpgradeEffect needs at runtime: the player's components, per-effect state,
    /// and helpers to find and damage enemies. One per player (owned by PlayerEffects).
    /// </summary>
    public class EffectContext
    {
        public readonly PlayerEffects Host;
        public readonly PlayerController Controller;
        public readonly PlayerCombat Combat;
        public readonly PlayerStats Stats;
        public readonly Health Health;

        private readonly Dictionary<UpgradeEffect, object> state = new();
        private readonly List<Collider2D> buffer = new();
        private readonly HashSet<Health> unique = new();
        private ContactFilter2D enemyFilter;

        public EffectContext(PlayerEffects host, PlayerController controller, PlayerCombat combat,
                             PlayerStats stats, Health health)
        {
            Host = host;
            Controller = controller;
            Combat = combat;
            Stats = stats;
            Health = health;
            // Enemy bodies are solid colliders on the Enemy layer.
            enemyFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = LayerMask.GetMask("Enemy") };
        }

        public Vector2 Position => Controller.transform.position;
        /// <summary>Current slash damage after stat upgrades. Effect damage is a percentage of this.</summary>
        public float SlashDamage => Combat ? Combat.SlashDamage : 10f;

        /// <summary>Per-effect runtime state (created on first use).</summary>
        public T State<T>(UpgradeEffect key) where T : class, new()
        {
            if (!state.TryGetValue(key, out object s)) state[key] = s = new T();
            return (T)s;
        }

        public void ClearState(UpgradeEffect key) => state.Remove(key);

        /// <summary>Enemy colliders (bodies) overlapping a box. Reuses an internal list; copy if you keep it.</summary>
        public List<Collider2D> EnemyCollidersInBox(Vector2 center, Vector2 size)
        {
            Physics2D.OverlapBox(center, size, 0f, enemyFilter, buffer);
            return buffer;
        }

        /// <summary>Living, damageable enemies (one entry each) within a circle.</summary>
        public List<Health> EnemiesInCircle(Vector2 center, float radius)
        {
            Physics2D.OverlapCircle(center, radius, enemyFilter, buffer);
            return CollectHealth(buffer);
        }

        /// <summary>Living, damageable enemies (one entry each) within a box.</summary>
        public List<Health> EnemiesInBox(Vector2 center, Vector2 size)
        {
            Physics2D.OverlapBox(center, size, 0f, enemyFilter, buffer);
            return CollectHealth(buffer);
        }

        private List<Health> CollectHealth(List<Collider2D> cols)
        {
            unique.Clear();
            var result = new List<Health>();
            foreach (var c in cols)
            {
                var h = c.GetComponentInParent<Health>();
                if (h && !h.IsDead && h.CanBeHurtBy(Team.Player) && unique.Add(h)) result.Add(h);
            }
            return result;
        }

        /// <summary>
        /// Deal effect damage = slash damage × percent × all damage multipliers (e.g. Exploit Weakness).
        /// Rounds half up, minimum 1. Doesn't trigger on-hit effects; does report kills.
        /// </summary>
        public bool DealDamage(Health target, float percentOfSlash, Vector2 from, float knockback = 0f)
        {
            if (target == null || target.IsDead || percentOfSlash <= 0f) return false;
            float raw = SlashDamage * percentOfSlash * Host.DamageMultiplier(target, DamageKind.Effect);
            int amount = Mathf.Max(1, Mathf.FloorToInt(raw + 0.5f));
            bool applied = target.TakeDamage(new DamageInfo
            {
                Amount = amount,
                SourcePosition = from,
                Knockback = knockback,
                Parryable = false,
                SourceTeam = Team.Player,
                Source = Host.gameObject,
            });
            if (applied && target.IsDead) Host.NotifyKill(target);
            return applied;
        }

        /// <summary>Damage every enemy in a circle. Returns how many were hit.</summary>
        public int DamageCircle(Vector2 center, float radius, float percentOfSlash, float knockback = 0f)
        {
            int hits = 0;
            foreach (var h in EnemiesInCircle(center, radius))
                if (DealDamage(h, percentOfSlash, center, knockback)) hits++;
            return hits;
        }
    }
}
