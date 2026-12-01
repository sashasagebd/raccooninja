using System;
using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    [Serializable]
    public struct StatModifier
    {
        public StatType Stat;
        public float Amount;
    }

    /// <summary>Which build an item belongs to. Used for synergy bonuses and loot weighting later.</summary>
    [Flags]
    public enum BuildTag
    {
        None = 0,
        Shadow = 1 << 0,   // dash
        Pogo = 1 << 1,     // aerial
        Riposte = 1 << 2,  // parry
    }

    /// <summary>Loot tier (see "Rarity philosophy" in the design doc). Multiplicative items are never Common.</summary>
    public enum Rarity { Common, Uncommon, Legendary }

    /// <summary>
    /// An item. Risk of Rain-style stacking: the FIRST copy grants <see cref="modifiers"/>; each EXTRA
    /// copy grants <see cref="extraCopyModifiers"/> (or the same modifiers again if that list is empty).
    /// An optional <see cref="effect"/> adds behavior; it receives the stack count.
    /// Create via Assets ▸ Create ▸ Raccooninja ▸ Upgrade.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Upgrade", fileName = "Upgrade_")]
    public class Upgrade : ScriptableObject
    {
        public string displayName = "New Upgrade";
        [TextArea] public string description;
        public Sprite icon;
        public Color color = Color.white;
        public BuildTag tags;
        public Rarity rarity;
        [Tooltip("Items this one combines well with. The pick card says \"works with\" for the ones you own.")]
        public List<Upgrade> synergies = new();

        [Tooltip("Stat changes from the FIRST copy.")]
        public List<StatModifier> modifiers = new();
        [Tooltip("Stat changes from EACH extra copy. Leave empty to repeat the first-copy modifiers.")]
        public List<StatModifier> extraCopyModifiers = new();

        [Tooltip("Optional behavior (smoke trail, shockwave…). Its strength scales with stack count.")]
        public UpgradeEffect effect;

        [Tooltip("Kept out of runs (still in the Dev Sandbox). Set by Build Upgrade Items from GreyboxSetup.ShelvedItems.")]
        public bool shelved;

        /// <summary>Modifiers granted by the copy at this index (0 = first copy).</summary>
        public IReadOnlyList<StatModifier> ModifiersForCopy(int copyIndex) =>
            copyIndex == 0 || extraCopyModifiers == null || extraCopyModifiers.Count == 0
                ? modifiers
                : extraCopyModifiers;
    }

    /// <summary>Risk of Rain-style stack math: first copy gives <c>first</c>, each extra copy adds <c>perExtra</c>.</summary>
    public static class Stacking
    {
        public static float Value(float first, float perExtra, int stacks) =>
            stacks <= 0 ? 0f : first + perExtra * (stacks - 1);
    }
}
