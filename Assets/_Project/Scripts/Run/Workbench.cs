using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Tinker's workbench (hub slot "Workbench", there once the Tinker Squirrel is freed). For now it does one thing:
    /// pay <see cref="SmithPrice"/> Trash Tokens to smith a Common (pick 1 of 3) that you start your next run with.
    /// One at a time: it waits in the save file until a run starts, then it's applied and gone.
    /// Walk up and press Up, like the shopkeep. Greybox shapes for now.
    /// </summary>
    public class Workbench : MonoBehaviour
    {
        public const string SlotId = "Workbench";
        public const int SmithPrice = 3;
        private const int Choices = 3;

        private bool inside, upWasHeld;
        private PlayerInputReader input;
        private List<Upgrade> offer;
        private GUIStyle style;

        public static Workbench Spawn(Transform slot)
        {
            var go = new GameObject("Workbench");
            go.transform.SetParent(slot, false);
            var w = go.AddComponent<Workbench>();
            w.Build();
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(3.5f, 2.4f);
            col.offset = new Vector2(0f, 1.1f);
            return w;
        }

        private void Build()
        {
            var wood = new Color(0.5f, 0.34f, 0.2f);
            var dark = new Color(0.3f, 0.2f, 0.12f);
            Part("Top", ProceduralSprites.Square, new Vector2(0f, 0.95f), new Vector2(2.2f, 0.22f), wood, 3);
            Part("LegL", ProceduralSprites.Square, new Vector2(-0.9f, 0.42f), new Vector2(0.16f, 0.84f), dark, 2);
            Part("LegR", ProceduralSprites.Square, new Vector2(0.9f, 0.42f), new Vector2(0.16f, 0.84f), dark, 2);
            Part("Shelf", ProceduralSprites.Square, new Vector2(0f, 0.3f), new Vector2(1.9f, 0.1f), dark, 2);
            Part("Vice", ProceduralSprites.Square, new Vector2(-0.6f, 1.2f), new Vector2(0.35f, 0.3f), new Color(0.4f, 0.42f, 0.45f), 4);
            Part("Junk", ProceduralSprites.SoftCircle, new Vector2(0.45f, 1.18f), new Vector2(0.5f, 0.3f), new Color(0.55f, 0.82f, 0.74f), 4);
            Part("Hammer", ProceduralSprites.Square, new Vector2(0.05f, 1.1f), new Vector2(0.5f, 0.08f), dark, 4);
        }

        private void Part(string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            Vector2 unit = sprite.bounds.size;
            go.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
        }

        private static int Tokens => SaveFile.Data.trashTokens;

        /// <summary>The Common waiting for the next run, if one's been smithed.</summary>
        private static Upgrade Smithed
        {
            get
            {
                string id = SaveFile.Data.smithedItem;
                var run = RunManager.Instance;
                if (string.IsNullOrEmpty(id) || run == null) return null;
                foreach (var u in run.UpgradePool) if (u && u.name == id) return u;
                return null;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var reader = other.GetComponentInParent<PlayerInputReader>();
            if (reader == null) return;
            input = reader;
            inside = true;
            upWasHeld = reader.Move.y > 0.5f;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerInputReader>() != null) inside = false;
        }

        private void Update()
        {
            if (!inside || input == null || !input.enabled || CardPicker.IsOpen || GameMenus.IsOpen) return;
            bool up = input.Move.y > 0.5f;
            if (up && !upWasHeld) Use();
            upWasHeld = up;
        }

        private void Use()
        {
            var ready = Smithed;
            if (ready)
            {
                DebugHUD.Message($"{ready.displayName} is ready. You'll start your next run with it.");
                Sfx.Play("deny", 0.5f);
                return;
            }
            var run = RunManager.Instance;
            if (run == null) return;
            // the offer is rolled once per visit (so backing out and back in doesn't reroll it)
            offer ??= run.UpgradePool.Where(u => u && u.rarity == Rarity.Common).Distinct()
                         .OrderBy(_ => Random.value).Take(Choices).ToList();
            if (offer.Count == 0) { DebugHUD.Message("Tinker has no Commons to smith (Build Upgrade Items?)."); return; }
            Sfx.Play("ui_open", 1f, 0f);
            CardPicker.Open(offer, run.PlayerStats, Smith, null, $"Smith a starting item ({SmithPrice} Trash Tokens)",
                            "Leave", _ => SmithPrice, wallet: () => Tokens, currency: "Trash Tokens");
        }

        private void Smith(Upgrade u)
        {
            var save = SaveFile.Data;
            if (save.trashTokens < SmithPrice) { Sfx.Play("deny"); return; } // (the cards already checked)
            save.trashTokens -= SmithPrice;
            save.smithedItem = u.name;
            SaveFile.Write();
            offer = null;
            Sfx.Play("buy", 1f, 0f);
            FxSprite.Ring((Vector2)transform.position + Vector2.up * 1.2f, 1.4f, new Color(0.6f, 1f, 0.85f, 0.9f), 0.3f);
            DebugHUD.Message($"Tinker smithed {u.displayName}! You'll start your next run with it.", 4f);
        }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (!inside || cam == null || CardPicker.IsOpen || GameMenus.IsOpen || ColdOpen.Playing) return;
            float s = Screen.height / 540f;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            style.fontSize = Mathf.RoundToInt(14 * s);
            var ready = Smithed;
            string text = ready ? $"Ready: {ready.displayName}"
                        : Tokens >= SmithPrice ? $"[Up]  Smith a starting item ({SmithPrice} tokens)"
                        : $"Smithing costs {SmithPrice} Trash Tokens (you have {Tokens})";
            Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * 2.2f);
            var r = new Rect(sp.x - 200f * s, Screen.height - sp.y - 14f * s, 400f * s, 28f * s);
            style.normal.textColor = style.hover.textColor = new Color(0, 0, 0, 0.7f);
            GUI.Label(new Rect(r.x + 1.5f * s, r.y + 1.5f * s, r.width, r.height), text, style);
            style.normal.textColor = style.hover.textColor = new Color(0.75f, 1f, 0.9f);
            GUI.Label(r, text, style);
        }
    }
}
