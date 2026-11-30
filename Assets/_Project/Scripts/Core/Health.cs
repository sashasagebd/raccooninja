using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Generic health for player, enemies and breakables. Team decides who can damage it.
    /// A DamageInterceptor (used by the player's parry) can cancel incoming hits.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private Team team = Team.Enemy;
        [SerializeField] private int maxHealth = 5;
        [Tooltip("Seconds of invulnerability after taking damage. ~1s for the player, 0 for most enemies.")]
        [SerializeField] private float invulnerabilityTime = 0f;

        public Team Team => team;
        public int Max => maxHealth;
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;
        public bool IsInvulnerable => Time.time < invulnerableUntil || externalInvulnerable || GodMode;
        /// <summary>Real i-frames (after a hit, dash, parry), not dev god mode. For visuals.</summary>
        public bool HasIFrames => Time.time < invulnerableUntil || externalInvulnerable;

        /// <summary>Dev/testing: ignore all damage (parries still trigger).</summary>
        public bool GodMode { get; set; }

        /// <summary>Dev/testing: hits land normally (events, knockback, i-frames) but health never drops.</summary>
        public bool InfiniteHealth { get; set; }

        /// <summary>Scales incoming damage, e.g. 2 while an enemy is staggered by a parry.</summary>
        public float IncomingDamageMultiplier { get; set; } = 1f;
        /// <summary>Optional per-hit multiplier, asked once the hit is certain to land (the sneak attack on an unaware enemy).</summary>
        public Func<DamageInfo, float> HitMultiplier;
        /// <summary>Extra seconds of invulnerability after a hit (Thick Fur).</summary>
        public float BonusInvulnerability { get; set; }
        /// <summary>Damage past 0 health on the killing hit (Domino Tile). 0 if the last hit didn't kill.</summary>
        public int LastOverkill { get; private set; }

        /// <summary>Return true to swallow the hit (e.g., parry). Called before invulnerability checks.</summary>
        public Func<DamageInfo, bool> DamageInterceptor;

        /// <summary>
        /// Extra filters checked after the interceptor: return true to ignore the hit
        /// (e.g. Phantom Step ignores contact damage from enemies you're dashing through).
        /// </summary>
        public readonly System.Collections.Generic.List<Func<DamageInfo, bool>> DamageFilters = new();

        public event Action<DamageInfo> Damaged;
        public event Action<int> Healed;
        public event Action<DamageInfo> Died;
        public event Action HealthChanged;

        private float invulnerableUntil;
        private bool externalInvulnerable;

        private void Awake()
        {
            Current = maxHealth;
        }

        public bool CanBeHurtBy(Team attacker) => attacker != team || attacker == Team.Neutral;

        /// <returns>True if damage was applied.</returns>
        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead || !CanBeHurtBy(info.SourceTeam)) return false;
            if (DamageInterceptor != null && DamageInterceptor(info)) return false;
            foreach (var filter in DamageFilters) if (filter(info)) return false;
            if (IsInvulnerable) return false;

            float scale = IncomingDamageMultiplier * (HitMultiplier != null ? HitMultiplier(info) : 1f);
            info.Amount = Mathf.Max(1, Mathf.FloorToInt(info.Amount * scale + 0.5f));
            int before = Current;
            if (!InfiniteHealth) Current = Mathf.Max(0, Current - info.Amount);
            LastOverkill = Current == 0 ? Mathf.Max(0, info.Amount - before) : 0;
            invulnerableUntil = Time.time + invulnerabilityTime + BonusInvulnerability;
            Damaged?.Invoke(info);
            HealthChanged?.Invoke();
            if (Current == 0) Died?.Invoke(info);
            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            int before = Current;
            Current = Mathf.Min(maxHealth, Current + amount);
            if (Current != before)
            {
                Healed?.Invoke(Current - before);
                HealthChanged?.Invoke();
            }
        }

        public void SetMax(int newMax, bool fill)
        {
            maxHealth = Mathf.Max(1, newMax);
            Current = fill ? maxHealth : Mathf.Min(Current, maxHealth);
            HealthChanged?.Invoke();
        }

        public void SetInvulnerable(bool value) => externalInvulnerable = value;

        /// <summary>Restore to full health after death (used by the dev sandbox).</summary>
        public void Revive()
        {
            Current = maxHealth;
            invulnerableUntil = Time.time + 1f;
            HealthChanged?.Invoke();
        }
        public void GrantInvulnerability(float seconds) =>
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }
}
