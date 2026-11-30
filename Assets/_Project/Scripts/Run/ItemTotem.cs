using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A carved raccoon totem that offers items. Walk up to it and the cards pop up (<see cref="CardPicker"/>).
    /// Isaac-style (Nov 28): treasure rooms hold ONE item (take it or leave it); challenge, secret and reward-fight
    /// totems offer a choice of 2–3 with better rarity odds. Pick one and the totem goes dark; skip and you can come
    /// back (step away and return). The offer is rolled the first time you reach it and kept, except that an item
    /// you've since taken elsewhere is swapped for a new one (one of each item per run).
    /// </summary>
    public class ItemTotem : MonoBehaviour
    {
        private IReadOnlyList<Upgrade> pool;
        private List<Upgrade> offer;
        private System.Random rng;
        private int floorIndex;
        private string heading;
        private int choices = 3, rarityBonus;
        private Rarity minRarity = Rarity.Common;
        private bool used, armed = true;
        private SpriteRenderer sprite, glow;
        private Sprite spentSprite;
        private float riseStart = -1f;
        private Vector3 baseScale = Vector3.one;

        /// <summary>Place a totem standing on the ground below <paramref name="near"/>.</summary>
        /// <param name="choices">How many items it offers (1 = a single item: take it or leave it).</param>
        /// <param name="rarityBonus">Rolls rarity as if this many floors deeper.</param>
        /// <param name="minRarity">Offers nothing below this (boss totems: Legendary).</param>
        public static ItemTotem Spawn(Vector2 near, Transform parent, IReadOnlyList<Upgrade> pool, int seed, int floorIndex,
                                      string heading = "Choose an item", bool rise = false, int choices = 3, int rarityBonus = 0,
                                      Rarity minRarity = Rarity.Common)
        {
            // stand on the floor under the given point
            Physics2D.SyncTransforms(); // the room may have been placed this frame
            var hit = Physics2D.Raycast(near, Vector2.down, 8f, LayerMask.GetMask("Ground"));
            Vector2 feet = hit ? hit.point : near + Vector2.down * 1.2f; // reward points sit ~1.2 above the floor

            var go = new GameObject("ItemTotem");
            go.transform.SetParent(parent, true);
            go.transform.position = feet;
            var t = go.AddComponent<ItemTotem>();
            t.pool = pool;
            t.rng = new System.Random(seed);
            t.floorIndex = floorIndex;
            t.heading = heading;
            t.choices = Mathf.Max(1, choices);
            t.rarityBonus = rarityBonus;
            t.minRarity = minRarity;

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            t.glow = glowGo.AddComponent<SpriteRenderer>();
            t.glow.sprite = ProceduralSprites.SoftCircle;
            t.glow.sortingOrder = -2;

            var art = new GameObject("Art");
            art.transform.SetParent(go.transform, false);
            t.sprite = art.AddComponent<SpriteRenderer>();
            t.sprite.sprite = Resources.Load<Sprite>("Props/ItemTotem");
            t.spentSprite = Resources.Load<Sprite>("Props/ItemTotem_Spent");
            t.sprite.sortingOrder = 3;
            // Stand the sprite's bottom edge on the ground, whatever pivot it was imported with.
            if (t.sprite.sprite) art.transform.localPosition = new Vector3(0f, -t.sprite.sprite.bounds.min.y, 0f);
            if (t.sprite.sprite == null) // fallback if the art is missing: a plain post
            {
                t.sprite.sprite = ProceduralSprites.Square;
                art.transform.localScale = new Vector3(1f, 2.2f, 1f);
                art.transform.localPosition = new Vector3(0f, 1.1f, 0f);
                t.sprite.color = new Color(0.55f, 0.35f, 0.2f);
            }

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.2f, 2.6f);
            col.offset = new Vector2(0f, 1.3f);

            if (rise) { t.riseStart = Time.time; t.baseScale = Vector3.one; go.transform.localScale = new Vector3(1f, 0f, 1f); Sfx.Play("totem_rise", 1f, 0f); }
            return t;
        }

        private void Update()
        {
            if (riseStart >= 0f)
            {
                float k = Mathf.Clamp01((Time.time - riseStart) / 0.5f);
                transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f - Mathf.Pow(1f - k, 3f)), 1f);
                if (k >= 1f) riseStart = -1f;
            }
            if (glow)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
                glow.color = used ? new Color(1f, 0.8f, 0.4f, 0f) : new Color(1f, 0.82f, 0.35f, 0.18f + 0.12f * pulse);
                glow.transform.localScale = Vector3.one * (2.6f + 0.3f * pulse);
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => TryOpen(other);
        private void OnTriggerStay2D(Collider2D other) => TryOpen(other);

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null) armed = true;
        }

        private void TryOpen(Collider2D other)
        {
            if (used || !armed || riseStart >= 0f || CardPicker.IsOpen || GameMenus.IsOpen) return;
            var stats = other.GetComponentInParent<PlayerStats>();
            if (stats == null) return;
            var hp = stats.GetComponent<Health>();
            if (hp && hp.IsDead) return;

            armed = false;
            offer ??= LootTable.RollOffer(pool, stats, floorIndex, choices, rng, rarityBonus: rarityBonus, minRarity: minRarity);
            // one of each per run: anything you've taken since this offer was rolled is replaced
            offer.RemoveAll(u => u == null || stats.Count(u) > 0);
            if (offer.Count < choices)
                offer.AddRange(LootTable.RollOffer(pool, stats, floorIndex, choices - offer.Count, rng, wildcard: false,
                                                   rarityBonus: rarityBonus, exclude: offer, minRarity: minRarity));
            if (offer.Count == 0) return;
            Sfx.Play("totem_open", 1f, 0f);
            CardPicker.Open(offer, stats, item =>
            {
                stats.Apply(item);
                used = true;
                if (spentSprite) sprite.sprite = spentSprite;
                FxSprite.Ring(transform.position + Vector3.up * 1.3f, 1.6f, ItemText.RarityColor(item.rarity), 0.3f);
                DebugHUD.Message($"Got {item.displayName}");
            }, onSkip: null, heading, choices == 1 ? "Leave it" : "Skip", onRerolled: rolled => offer = rolled);
        }
    }
}
