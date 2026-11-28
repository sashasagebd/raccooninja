using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>Readable text for items: values at a stack count, rarity names/colors, synergy hints.</summary>
    public static class ItemText
    {
        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Uncommon => new Color(0.45f, 0.85f, 0.4f),
            Rarity.Legendary => new Color(0.95f, 0.35f, 0.3f),
            _ => new Color(0.88f, 0.88f, 0.9f),
        };

        public static string BuildName(BuildTag tags)
        {
            if (tags == BuildTag.None) return "General";
            var names = new List<string>();
            if ((tags & BuildTag.Shadow) != 0) names.Add("Shadow");
            if ((tags & BuildTag.Pogo) != 0) names.Add("Pogo");
            if ((tags & BuildTag.Riposte) != 0) names.Add("Riposte");
            return string.Join(" / ", names);
        }

        private static string Pct(float x) => $"{Mathf.RoundToInt(x * 100f)}%";

        /// <summary>The item's numbers at this stack count: stat totals plus its effect's own description.</summary>
        public static string ValueAt(Upgrade u, int stacks)
        {
            if (u == null || stacks <= 0) return "";
            var totals = new Dictionary<StatType, float>();
            for (int i = 0; i < stacks; i++)
                foreach (var m in u.ModifiersForCopy(i))
                {
                    totals.TryGetValue(m.Stat, out float v);
                    totals[m.Stat] = v + m.Amount;
                }
            var parts = totals.Select(kv => Stat(kv.Key, kv.Value)).Where(t => t != null).ToList();
            string effect = u.effect ? u.effect.Describe(stacks) : null;
            if (!string.IsNullOrEmpty(effect)) parts.Add(effect);
            return string.Join(", ", parts);
        }

        private static string Stat(StatType stat, float v) => stat switch
        {
            StatType.MaxHealth => $"+{Mathf.RoundToInt(v)} max mask{(Mathf.RoundToInt(v) == 1 ? "" : "s")}",
            StatType.Damage => $"+{Pct(v)} slash damage",
            StatType.AttackSpeed => $"+{Pct(v)} attack speed",
            StatType.MoveSpeed => $"+{Pct(v)} move speed",
            StatType.ExtraAirJumps => Mathf.RoundToInt(v) == 1 ? "Double jump" : $"+{Mathf.RoundToInt(v)} air jumps",
            StatType.DashInvulnerable => "Invulnerable dash",
            StatType.ParryWindow => $"+{v:0.00} s parry window",
            StatType.KiGain => $"+{Pct(v)} Ki gain",
            StatType.Knockback => $"+{Pct(v)} knockback",
            StatType.DashDistance => $"+{Pct(v)} dash distance",
            StatType.AirJumpHeight => $"+{Pct(v)} air-jump height",
            StatType.EffectDamage => $"+{Pct(v)} effect damage",
            StatType.HurtInvulnerability => $"+{v:0.0} s invulnerability when hit",
            StatType.PogoHeight => $"+{Pct(v)} pogo height",
            _ => null,
        };

        /// <summary>Owned items this one combines with: its synergy list first, then items sharing a build tag.</summary>
        public static List<string> WorksWith(Upgrade u, PlayerStats owner, int max = 3)
        {
            var result = new List<string>();
            if (u == null || owner == null) return result;
            var owned = owner.Owned.Where(o => o && o != u).Distinct().ToList();
            foreach (var s in u.synergies)
                if (s && owned.Contains(s) && !result.Contains(s.displayName)) result.Add(s.displayName);
            foreach (var o in owned)  // two-way: items that list THIS one
                if (o.synergies.Contains(u) && !result.Contains(o.displayName)) result.Add(o.displayName);
            if (u.tags != BuildTag.None)
                foreach (var o in owned)
                    if ((o.tags & u.tags) != 0 && !result.Contains(o.displayName)) result.Add(o.displayName);
            return result.Take(max).ToList();
        }
    }
}
