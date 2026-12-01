using System;
using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    public enum StatType
    {
        MaxHealth,          // additive masks
        Damage,             // multiplier bonus, e.g. 0.25 = +25% slash damage (copies add up)
        AttackSpeed,        // multiplier bonus, e.g. 0.15 = 15% faster
        MoveSpeed,          // multiplier bonus
        ExtraAirJumps,      // additive (1 = double jump)
        DashInvulnerable,   // > 0 means dash grants i-frames
        ParryWindow,        // additive seconds
        KiGain,             // multiplier bonus
        Knockback,          // multiplier bonus on how far your hits push enemies
        DashDistance,       // multiplier bonus on dash length (extra Shadow Dash copies)
        AirJumpHeight,      // multiplier bonus on air-jump height (extra Cloud Step copies)
        // (append new stats at the end: item assets store these as numbers)
        EffectDamage,       // multiplier bonus on all effect damage (Whetstone)
        HurtInvulnerability,// additive seconds of extra invulnerability after taking damage (Thick Fur)
        PogoHeight,         // multiplier bonus on pogo bounce height (Acorn Cap)
        EnemyPogos,         // additive: extra pogos off enemies before you land (Springy Tail); the base is 1
        AttackRange,        // multiplier bonus on attack hitbox size/reach (Long Claws)
        SpearMode,          // > 0: side attacks become a charge-up spear thrust (Bamboo Spear)
        WallRunner,         // > 0: wall slide + wall jump, touching a wall refreshes the dash (Wall Runner's Wraps)
        TailWhip,           // > 0: the air down-slash is a spinning tail whip that hits all around (Tail Whip)
        CursedMask,         // > 0: max masks capped at 2, slash damage ×2 (Cursed Mask)
        FinalPogoDamage,    // bonus damage on the down-slash that can't bounce you (no enemy pogos left) (Heel Drop)
        ParryAllAround,     // unused since Dec 2 (the parry covers every side in the base kit; Whirlwind Guard cut)
        ParryProjectiles,   // > 0: projectiles the parry blocks are sent back (Mirror Shell)
        ExtraAirDashes,     // additive: more dashes before you land; the base is 1 (Momentum Sandals)
        Glide,              // > 0: hold Jump while falling to glide; air currents carry you twice as far (Glider Leaf)
        WallCling,          // > 0: hang on walls/ceilings up to 1.5 s per airtime, wall jump off them (Wall Cling Claws)
        MeteorDive,         // > 0: Down + Dash in the air dives straight down, landing in a shockwave (Meteor Dive)
        CounterStance,      // > 0: hold Parry to keep it open, draining Ki (Counter Stance)
        ShopDiscount,       // fraction off shop prices (Firefly Jar)
        ShinyMagnet,        // radius in tiles: loose shinies fly to you (Firefly Jar)
        RevealMap,          // > 0: the minimap shows the whole floor (Scout's Map)
        FloorRerolls,       // rerolls of an item choice per floor (Gambler's Dice)
        SlashProjectiles,   // > 0: the slash cuts enemy projectiles apart (Arrow Cutter; Dec 2: no longer base kit)
    }

    /// <summary>
    /// Stacking rule: all modifiers to the same stat ADD together (3× +25% damage = +75%, i.e. ×1.75).
    /// Different sources (stagger bonus, conditional effects) multiply on top of that in the
    /// systems that use them. See Docs/GameDesign.md §6 "Stacking & damage math".
    ///
    /// Run-scoped modifiers granted by upgrades. Movement/combat read from here, so upgrades
    /// never need to know about those scripts.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        private readonly Dictionary<StatType, float> values = new();
        private readonly List<Upgrade> owned = new();

        public IReadOnlyList<Upgrade> Owned => owned;
        public event Action Changed;

        private Health health;
        private int baseMaxHealth = -1;

        private void Awake()
        {
            health = GetComponent<Health>();
            // Effects runtime lives next to the stats; added automatically so existing prefabs work.
            if (GetComponent<PlayerEffects>() == null) gameObject.AddComponent<PlayerEffects>();
            if (GetComponent<PlayerActiveItem>() == null) gameObject.AddComponent<PlayerActiveItem>(); // the item button
        }
        private void Start() { if (health) baseMaxHealth = health.Max; }

        public int Count(Upgrade upgrade)
        {
            int n = 0;
            foreach (var u in owned) if (u == upgrade) n++;
            return n;
        }

        public float Get(StatType stat) => values.TryGetValue(stat, out float v) ? v : 0f;
        public float Multiplier(StatType stat) => 1f + Get(stat);

        public void Add(StatType stat, float amount)
        {
            values[stat] = Get(stat) + amount;
            NotifyChanged();
        }

        /// <summary>Adds one copy. The first copy grants the item's first-copy modifiers, later copies the extra-copy ones.</summary>
        public void Apply(Upgrade upgrade)
        {
            if (upgrade == null) return;
            int copyIndex = Count(upgrade);
            foreach (var mod in upgrade.ModifiersForCopy(copyIndex)) values[mod.Stat] = Get(mod.Stat) + mod.Amount;
            owned.Add(upgrade);
            RunLog.ItemGained(upgrade);
            NotifyChanged();
        }

        /// <summary>Removes one copy (dev sandbox), undoing exactly what that copy added.</summary>
        public bool Remove(Upgrade upgrade)
        {
            if (upgrade == null || !owned.Remove(upgrade)) return false;
            int copyIndex = Count(upgrade); // index of the copy just removed
            foreach (var mod in upgrade.ModifiersForCopy(copyIndex)) values[mod.Stat] = Get(mod.Stat) - mod.Amount;
            NotifyChanged();
            return true;
        }

        /// <summary>Number of owned items (counting copies) with this build tag. For synergy bonuses.</summary>
        public int TagCount(BuildTag tag)
        {
            int n = 0;
            foreach (var u in owned) if ((u.tags & tag) != 0) n++;
            return n;
        }

        public void ResetAll()
        {
            values.Clear();
            owned.Clear();
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            ApplyMaxHealth();
            if (health) health.BonusInvulnerability = Get(StatType.HurtInvulnerability);
            Changed?.Invoke();
        }

        /// <summary>Cursed Mask: max masks can't go above this, whatever else you own.</summary>
        public const int CursedMaxMasks = 2;

        /// <summary>Max masks = base + MaxHealth stat (Cursed Mask caps it). Gaining masks also heals them.</summary>
        private void ApplyMaxHealth()
        {
            if (health == null) return;
            if (baseMaxHealth < 0) baseMaxHealth = health.Max;
            int target = Mathf.Max(1, baseMaxHealth + Mathf.RoundToInt(Get(StatType.MaxHealth)));
            if (Get(StatType.CursedMask) > 0f) target = Mathf.Min(target, CursedMaxMasks); // Cursed Mask
            if (target == health.Max) return;
            int gained = target - health.Max;
            health.SetMax(target, fill: false);
            if (gained > 0) health.Heal(gained);
        }
    }
}
