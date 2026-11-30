using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Rolls item offers. Rarity odds improve with depth. Items that share a build tag (or a listed synergy) with
    /// what you own are likelier, but the last card of an offer is a WILDCARD from outside your tags, so bridges and
    /// mixed builds keep showing up. Offers never repeat an item.
    /// Isaac-style (decided Nov 28): every item can be had ONCE per run, so items you own are never offered.
    /// (For now an item leaves the pool only once taken; with more items it will leave once shown.)
    /// </summary>
    public static class LootTable
    {
        /// <summary>Percent odds (Common, Uncommon, Legendary) on this floor (0-based).</summary>
        public static (float common, float uncommon, float legendary) Odds(int floorIndex)
        {
            float legendary = 1f + 1.5f * floorIndex;            // 1% on floor 1 → 8.5% on floor 6
            float common = Mathf.Max(35f, 75f - 8f * floorIndex); // 75% → 35%
            return (common, 100f - common - legendary, legendary);
        }

        public static Rarity RollRarity(System.Random rng, int floorIndex)
        {
            var (c, u, _) = Odds(floorIndex);
            double r = rng.NextDouble() * 100.0;
            return r < c ? Rarity.Common : r < c + u ? Rarity.Uncommon : Rarity.Legendary;
        }

        /// <param name="rarityBonus">Rolls rarity as if this many floors deeper (special rooms give better items).</param>
        /// <param name="exclude">Items not to offer (e.g. already in this offer).</param>
        /// <param name="minRarity">Never roll below this (bosses: Legendary). Falls back to lower tiers only if it's empty.</param>
        public static List<Upgrade> RollOffer(IReadOnlyList<Upgrade> pool, PlayerStats owner, int floorIndex, int count,
                                              System.Random rng, bool wildcard = true, int rarityBonus = 0,
                                              ICollection<Upgrade> exclude = null, Rarity minRarity = Rarity.Common)
        {
            var offer = new List<Upgrade>();
            if (pool == null) return offer;
            var owned = owner ? owner.Owned.Where(o => o).Distinct().ToList() : new List<Upgrade>();
            // one of each per run: never offer what you already have
            var items = pool.Where(u => u && !owned.Contains(u) && (exclude == null || !exclude.Contains(u))).Distinct().ToList();
            BuildTag ownedTags = BuildTag.None;
            foreach (var o in owned) ownedTags |= o.tags;

            for (int i = 0; i < count; i++)
            {
                bool wild = wildcard && i == count - 1 && ownedTags != BuildTag.None;
                var candidates = items.Where(u => !offer.Contains(u) && (!wild || (u.tags & ownedTags) == 0)).ToList();
                if (candidates.Count == 0) candidates = items.Where(u => !offer.Contains(u)).ToList();
                if (candidates.Count == 0) break;

                Rarity rarity = RollRarity(rng, floorIndex + rarityBonus);
                if (rarity < minRarity) rarity = minRarity;
                List<Upgrade> tier = null;
                // Rolled tier empty? Try lower tiers, then higher.
                foreach (Rarity r in new[] { rarity, rarity - 1, rarity - 2, rarity + 1, rarity + 2 })
                {
                    if (r < Rarity.Common || r > Rarity.Legendary) continue;
                    tier = candidates.Where(u => u.rarity == r).ToList();
                    if (tier.Count > 0) break;
                }
                if (tier == null || tier.Count == 0) tier = candidates;

                offer.Add(Weighted(tier, u => wild ? 1f : Weight(u, owned, ownedTags), rng));
            }
            return offer;
        }

        /// <summary>Build-aware weight: shared tag ×2.5, listed synergy with something owned ×1.5.</summary>
        private static float Weight(Upgrade u, List<Upgrade> owned, BuildTag ownedTags)
        {
            float w = 1f;
            if (u.tags != BuildTag.None && (u.tags & ownedTags) != 0) w *= 2.5f;
            if (owned.Any(o => u.synergies.Contains(o) || o.synergies.Contains(u))) w *= 1.5f;
            return w;
        }

        private static Upgrade Weighted(List<Upgrade> list, System.Func<Upgrade, float> weight, System.Random rng)
        {
            float total = list.Sum(weight);
            double r = rng.NextDouble() * total;
            foreach (var u in list)
            {
                r -= weight(u);
                if (r <= 0) return u;
            }
            return list[list.Count - 1];
        }

        /// <summary>Shop price by rarity.</summary>
        public static int Price(Rarity r) => r switch { Rarity.Uncommon => 30, Rarity.Legendary => 55, _ => 15 };
    }
}
