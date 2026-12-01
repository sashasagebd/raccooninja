using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Raccooninja
{
    /// <summary>
    /// Slay the Spire-style item choice: cards slide up one after another, you pick one (or skip). With prices (the
    /// firefly shop) each card shows its cost, your shinies show under the heading, and a card you can't afford
    /// shakes instead of being taken.
    /// Each card shows rarity, build, description, what owning another copy changes (now → next), and which of
    /// your items it works with. Keyboard (A/D or arrows, Enter/Z/J, Esc), gamepad (stick/d-pad, South, East)
    /// and mouse (hover, click) all work. The game is frozen while it's open.
    /// Placeholder IMGUI, created on first use.
    /// </summary>
    public class CardPicker : MonoBehaviour
    {
        private static CardPicker instance;

        public static bool IsOpen => instance && instance.open;

        private bool open;
        private string heading;
        private List<Upgrade> offer = new();
        private PlayerStats owner;
        private Action<Upgrade> onPick;
        private Action onSkip;
        private string skipLabel = "Skip";
        private int selected;          // 0..n-1 = cards, n = Skip
        private float openedAt;
        private float stickRepeatAt;
        private int flipsPlayed;
        private float closingAt = -1f; // picked: brief "chosen" beat before closing
        private int chosen = -1;
        private Func<Upgrade, int> priceOf;   // shop: shinies per item (null = free choice)
        private Func<int> walletOf;           // what you pay with (null = this run's shinies)
        private string currency = "shinies";
        private Action<List<Upgrade>> onRerolled; // the opener keeps the rerolled offer (shop stock, totem)

        // Gambler's Dice: rerolls used this floor (keyed by run seed + floor)
        private static int diceSeed = int.MinValue, diceFloor = -1, diceUsed;
        private int RerollsLeft
        {
            get
            {
                if (!owner) return 0;
                var run = RunManager.Instance;
                int seed = run ? run.Seed : 0, floor = run ? run.FloorIndex : 0;
                if (seed != diceSeed || floor != diceFloor) { diceSeed = seed; diceFloor = floor; diceUsed = 0; }
                return Mathf.RoundToInt(owner.Get(StatType.FloorRerolls)) - diceUsed;
            }
        }
        private int deniedIndex = -1;
        private float deniedAt = -10f;

        private Texture2D white, circle;
        private GUIStyle nameStyle, smallStyle, bodyStyle, valueStyle, headingStyle, skipStyle, letterStyle;
        private int styleSize;
        private Vector2 lastMouse;
        private bool mouseMoved;

        private const float CardW = 190f, CardH = 280f, Gap = 26f, Stagger = 0.09f, SlideTime = 0.28f;

        /// <summary>Show a choice of items. onPick gets the chosen item; onSkip runs if the player skips.</summary>
        /// <param name="priceOf">Shop: each item's price in shinies; a card you can't afford can't be picked.</param>
        public static void Open(List<Upgrade> items, PlayerStats owner, Action<Upgrade> onPick, Action onSkip,
                                string heading = "Choose an item", string skipLabel = "Skip", Func<Upgrade, int> priceOf = null,
                                Action<List<Upgrade>> onRerolled = null, Func<int> wallet = null, string currency = "shinies")
        {
            if (items == null || items.Count == 0) { onSkip?.Invoke(); return; }
            if (instance == null)
            {
                var go = new GameObject("[CardPicker]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<CardPicker>();
            }
            var p = instance;
            p.offer = new List<Upgrade>(items);
            p.owner = owner;
            p.onPick = onPick;
            p.onSkip = onSkip;
            p.heading = heading;
            p.skipLabel = skipLabel;
            p.selected = Mathf.Min(1, items.Count - 1); // start on the middle card
            p.openedAt = Time.unscaledTime;
            p.flipsPlayed = 0;
            p.closingAt = -1f;
            p.chosen = -1;
            p.priceOf = priceOf;
            p.walletOf = wallet;
            p.currency = currency;
            p.onRerolled = onRerolled;
            p.deniedIndex = -1;
            p.open = true;
            RunLog.Offer(heading, p.offer);
            HitStop.SetPaused(true);
            SetPlayerInput(false);
        }

        private static void SetPlayerInput(bool on)
        {
            var reader = FindAnyObjectByType<PlayerInputReader>();
            if (reader) reader.enabled = on;
        }

        private void Close()
        {
            open = false;
            HitStop.SetPaused(false);
            SetPlayerInput(true);
        }

        private void Pick(int index)
        {
            if (closingAt >= 0f || index < 0 || index >= offer.Count) return;
            if (!CanAfford(offer[index]))
            {
                deniedIndex = index;
                deniedAt = Time.unscaledTime;
                Sfx.Play("deny", 1f, 0f);
                return;
            }
            chosen = index;
            closingAt = Time.unscaledTime;
            Sfx.Play("card_pick", 1f, 0f);
        }

        private int Wallet => walletOf != null ? walletOf() : RunManager.Instance ? RunManager.Instance.Shinies : 0;
        private bool CanAfford(Upgrade u) => priceOf == null || Wallet >= priceOf(u);

        /// <summary>Gambler's Dice: swap the whole offer for new items (the floor's odds, nothing already shown).</summary>
        private void Reroll()
        {
            if (closingAt >= 0f) return;
            var run = RunManager.Instance;
            List<Upgrade> rolled = RerollsLeft > 0 && run
                ? LootTable.RollOffer(run.UpgradePool, owner, run.FloorIndex, offer.Count, new System.Random(), wildcard: false, exclude: offer)
                : null;
            if (rolled == null || rolled.Count == 0) { Sfx.Play("deny", 1f, 0f); return; }
            diceUsed++;
            offer = rolled;
            openedAt = Time.unscaledTime;
            flipsPlayed = 0;
            deniedIndex = -1;
            selected = Mathf.Min(1, offer.Count - 1);
            Sfx.Play("card_pick", 0.8f, 0f, 1.3f);
            RunLog.Reroll(offer);
            onRerolled?.Invoke(new List<Upgrade>(offer));
        }

        private void Skip()
        {
            if (closingAt >= 0f) return;
            Sfx.Play("ui_close", 1f, 0f);
            Close();
            RunLog.Skipped(offer);
            onSkip?.Invoke();
        }

        // ------------------------------------------------------------------ input

        private void Update()
        {
            if (!open) return;
            float t = Time.unscaledTime - openedAt;

            // card "flip" sounds as they arrive
            while (flipsPlayed < offer.Count && t >= flipsPlayed * Stagger)
            {
                Sfx.Play("card_flip", 0.7f, 0.05f, 1f + 0.08f * flipsPlayed);
                flipsPlayed++;
            }

            if (closingAt >= 0f)
            {
                if (Time.unscaledTime - closingAt >= 0.35f)
                {
                    Upgrade item = offer[chosen];
                    Close();
                    RunLog.Picked(item);
                    onPick?.Invoke(item);
                }
                return;
            }
            if (t < 0.3f) return; // don't take the input that opened it

            var kb = Keyboard.current;
            var pad = Gamepad.current;
            int dx = 0, dy = 0;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) dx = -1;
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) dx = 1;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) dy = 1;
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) dy = -1;
            }
            if (pad != null)
            {
                if (pad.dpad.left.wasPressedThisFrame) dx = -1;
                if (pad.dpad.right.wasPressedThisFrame) dx = 1;
                if (pad.dpad.down.wasPressedThisFrame) dy = 1;
                if (pad.dpad.up.wasPressedThisFrame) dy = -1;
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.magnitude > 0.6f && Time.unscaledTime >= stickRepeatAt)
                {
                    if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) dx = stick.x > 0 ? 1 : -1;
                    else dy = stick.y > 0 ? -1 : 1;
                    stickRepeatAt = Time.unscaledTime + 0.25f;
                }
                else if (stick.magnitude < 0.3f) stickRepeatAt = 0f;
            }

            int before = selected;
            if (dy > 0) selected = offer.Count;                               // down → Skip
            else if (dy < 0 && selected == offer.Count) selected = Mathf.Min(1, offer.Count - 1);
            else if (dx != 0 && selected < offer.Count) selected = Mathf.Clamp(selected + dx, 0, offer.Count - 1);
            if (selected != before) Sfx.Play("ui_move", 1f, 0f);

            bool confirm = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame ||
                                           kb.zKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame)) ||
                           (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (back) { Skip(); return; }
            bool reroll = (kb != null && kb.rKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            if (reroll && RerollsLeft > 0) { Reroll(); return; }
            if (confirm)
            {
                if (selected == offer.Count) Skip();
                else Pick(selected);
            }
        }

        // ------------------------------------------------------------------ drawing

        private void OnGUI()
        {
            if (!open) return;
            GUI.depth = -90;
            float s = Screen.height / 540f;
            EnsureStyles(s);
            float t = Time.unscaledTime - openedAt;
            Matrix4x4 baseMatrix = GUI.matrix;
            if (Event.current.type == EventType.Repaint)
            {
                mouseMoved = (Event.current.mousePosition - lastMouse).sqrMagnitude > 1f;
                lastMouse = Event.current.mousePosition;
            }

            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.04f, Mathf.Clamp01(t / 0.2f) * 0.78f));
            GUI.Label(new Rect(0, 40f * s, Screen.width, 40f * s), heading, headingStyle);
            if (priceOf != null)
            {
                skipStyle.normal.textColor = new Color(1f, 0.86f, 0.4f);
                GUI.Label(new Rect(0, 78f * s, Screen.width, 24f * s), $"You have {Wallet} {currency}", skipStyle);
            }

            int n = offer.Count;
            float w = CardW * s, h = CardH * s, gap = Gap * s;
            float total = n * w + (n - 1) * gap;
            float x0 = (Screen.width - total) * 0.5f, y0 = (Screen.height - h) * 0.5f - 10f * s;

            for (int i = 0; i < n; i++)
            {
                float local = Mathf.Clamp01((t - i * Stagger) / SlideTime);
                float ease = 1f - Mathf.Pow(1f - local, 3f);
                bool sel = i == selected && closingAt < 0f;
                bool picked = i == chosen;
                float lift = sel ? 14f * s : picked ? 24f * s : 0f;
                float shake = i == deniedIndex ? Mathf.Sin((Time.unscaledTime - deniedAt) * 60f) * 6f * s *
                                                 Mathf.Clamp01(1f - (Time.unscaledTime - deniedAt) / 0.3f) : 0f;
                var r = new Rect(x0 + i * (w + gap) + shake, y0 + (1f - ease) * 340f * s - lift, w, h);

                // mouse: hover selects, click picks
                if (closingAt < 0f && t > 0.3f && r.Contains(Event.current.mousePosition))
                {
                    if (mouseMoved && Event.current.type == EventType.Repaint && selected != i) { selected = i; Sfx.Play("ui_move", 1f, 0f); }
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0) { Pick(i); Event.current.Use(); }
                }

                float scale = sel ? 1.06f : picked ? 1.1f : 1f;
                float alpha = ease;
                if (closingAt >= 0f && !picked) alpha *= 1f - Mathf.Clamp01((Time.unscaledTime - closingAt) / 0.2f);
                GUI.matrix = baseMatrix;
                GUIUtility.ScaleAroundPivot(Vector2.one * scale, r.center);
                DrawCard(r, offer[i], s, alpha, sel || picked);
            }
            GUI.matrix = baseMatrix;

            // Skip
            var skipRect = new Rect((Screen.width - 160f * s) * 0.5f, y0 + h + 28f * s, 160f * s, 30f * s);
            bool skipSel = selected == n;
            if (skipSel) Fill(skipRect, new Color(1f, 1f, 1f, 0.12f));
            if (closingAt < 0f && t > 0.3f && skipRect.Contains(Event.current.mousePosition))
            {
                if (mouseMoved && Event.current.type == EventType.Repaint && !skipSel) { selected = n; Sfx.Play("ui_move", 1f, 0f); }
                if (Event.current.type == EventType.MouseDown) { Event.current.Use(); Skip(); }
            }
            skipStyle.normal.textColor = skipSel ? new Color(1f, 0.85f, 0.45f) : new Color(0.65f, 0.67f, 0.7f);
            GUI.Label(skipRect, skipSel ? "› " + skipLabel : skipLabel, skipStyle);

            // Gambler's Dice
            if (RerollsLeft > 0)
            {
                var rr = new Rect((Screen.width - 260f * s) * 0.5f, skipRect.yMax + 8f * s, 260f * s, 26f * s);
                bool hover = rr.Contains(Event.current.mousePosition);
                if (hover) Fill(rr, new Color(1f, 1f, 1f, 0.1f));
                skipStyle.normal.textColor = hover ? new Color(1f, 0.85f, 0.45f) : new Color(0.8f, 0.75f, 0.55f);
                GUI.Label(rr, "[R] Reroll (Gambler's Dice)", skipStyle);
                if (closingAt < 0f && t > 0.3f && hover && Event.current.type == EventType.MouseDown) { Event.current.Use(); Reroll(); }
            }
        }

        private void DrawCard(Rect r, Upgrade u, float s, float alpha, bool highlighted)
        {
            Color rarity = ItemText.RarityColor(u.rarity);
            float b = 3f * s;
            // frame: rarity border, dark body, a lighter header band
            Fill(new Rect(r.x - b, r.y - b, r.width + 2 * b, r.height + 2 * b), new Color(0, 0, 0, 0.6f * alpha));
            Fill(r, WithA(rarity, alpha));
            var inner = new Rect(r.x + b, r.y + b, r.width - 2 * b, r.height - 2 * b);
            Fill(inner, new Color(0.11f, 0.1f, 0.13f, alpha));
            var header = new Rect(inner.x, inner.y, inner.width, 34f * s);
            Fill(header, WithA(Color.Lerp(rarity, Color.black, 0.55f), alpha));
            if (highlighted) Fill(new Rect(inner.x, inner.yMax - 3f * s, inner.width, 3f * s), WithA(rarity, alpha));

            float pad = 10f * s;
            nameStyle.normal.textColor = WithA(Color.white, alpha);
            GUI.Label(header, u.displayName, nameStyle);

            // emblem: item-colored medallion with its initial
            float d = 58f * s;
            var em = new Rect(inner.center.x - d * 0.5f, header.yMax + 10f * s, d, d);
            DrawCircle(new Rect(em.x - 3f * s, em.y - 3f * s, d + 6f * s, d + 6f * s), WithA(rarity, alpha));
            if (u.icon && u.icon.texture)
            {
                // the item's icon on a dark medallion tinted with its color
                DrawCircle(em, WithA(Color.Lerp(u.color, new Color(0.08f, 0.08f, 0.1f), 0.7f), alpha));
                DrawSprite(new Rect(em.x + d * 0.1f, em.y + d * 0.1f, d * 0.8f, d * 0.8f), u.icon, alpha);
            }
            else
            {
                DrawCircle(em, WithA(Color.Lerp(u.color, Color.black, 0.25f), alpha));
                DrawCircle(new Rect(em.x + d * 0.18f, em.y + d * 0.12f, d * 0.64f, d * 0.64f), WithA(u.color, alpha));
                letterStyle.normal.textColor = WithA(new Color(0.08f, 0.08f, 0.1f), alpha);
                GUI.Label(em, u.displayName.Substring(0, 1), letterStyle);
            }

            float y = em.yMax + 8f * s;
            smallStyle.normal.textColor = WithA(rarity, alpha);
            GUI.Label(new Rect(inner.x, y, inner.width, 16f * s), $"{u.rarity.ToString().ToUpper()}  ·  {ItemText.BuildName(u.tags)}", smallStyle);
            y += 20f * s;

            var textRect = new Rect(inner.x + pad, y, inner.width - 2 * pad, 0);
            bodyStyle.normal.textColor = WithA(new Color(0.9f, 0.9f, 0.92f), alpha);
            textRect.height = bodyStyle.CalcHeight(new GUIContent(u.description), textRect.width);
            GUI.Label(textRect, u.description, bodyStyle);
            y = textRect.yMax + 6f * s;

            // stacks: now → next
            int owned = owner ? owner.Count(u) : 0;
            if (owned > 0)
            {
                valueStyle.normal.textColor = WithA(new Color(1f, 0.85f, 0.45f), alpha);
                string now = ItemText.ValueAt(u, owned), next = ItemText.ValueAt(u, owned + 1);
                string txt = $"Owned ×{owned} → ×{owned + 1}\nNow: {now}\nNext: {next}";
                var vr = new Rect(inner.x + pad, y, inner.width - 2 * pad, valueStyle.CalcHeight(new GUIContent(txt), inner.width - 2 * pad));
                GUI.Label(vr, txt, valueStyle);
                y = vr.yMax + 4f * s;
            }

            // shop: price tag along the bottom (gold if you can afford it, red if not)
            float bottom = inner.yMax;
            if (priceOf != null)
            {
                var tag = new Rect(inner.x, inner.yMax - 26f * s, inner.width, 26f * s);
                bool afford = CanAfford(u);
                Fill(tag, WithA(afford ? new Color(0.32f, 0.25f, 0.08f) : new Color(0.3f, 0.08f, 0.08f), alpha));
                float c = 12f * s;
                DrawCircle(new Rect(tag.center.x - 34f * s, tag.center.y - c * 0.5f, c, c), WithA(new Color(1f, 0.85f, 0.35f), alpha));
                nameStyle.normal.textColor = WithA(afford ? new Color(1f, 0.88f, 0.45f) : new Color(1f, 0.45f, 0.4f), alpha);
                GUI.Label(new Rect(tag.x + 14f * s, tag.y, tag.width, tag.height), priceOf(u).ToString(), nameStyle);
                bottom = tag.y;
            }

            var works = ItemText.WorksWith(u, owner);
            if (works.Count > 0)
            {
                valueStyle.normal.textColor = WithA(new Color(0.55f, 0.85f, 1f), alpha);
                string txt = "Works with: " + string.Join(", ", works);
                float hh = valueStyle.CalcHeight(new GUIContent(txt), inner.width - 2 * pad);
                GUI.Label(new Rect(inner.x + pad, Mathf.Max(y, bottom - hh - 8f * s), inner.width - 2 * pad, hh), txt, valueStyle);
            }
        }

        // ------------------------------------------------------------------ helpers

        private void EnsureStyles(float s)
        {
            int size = Mathf.RoundToInt(100 * s);
            if (nameStyle != null && styleSize == size) return;
            styleSize = size;
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            if (circle == null)
            {
                const int N = 64;
                circle = new Texture2D(N, N) { filterMode = FilterMode.Bilinear };
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x - N / 2f + 0.5f, dy = y - N / 2f + 0.5f;
                    float a = Mathf.Clamp01(N / 2f - Mathf.Sqrt(dx * dx + dy * dy));
                    circle.SetPixel(x, y, new Color(1, 1, 1, a));
                }
                circle.Apply();
            }
            nameStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(10 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(12 * s), alignment = TextAnchor.UpperCenter, wordWrap = true };
            valueStyle = new GUIStyle(bodyStyle) { fontSize = Mathf.RoundToInt(10.5f * s) };
            headingStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            headingStyle.normal.textColor = new Color(0.95f, 0.92f, 0.85f);
            skipStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * s), alignment = TextAnchor.MiddleCenter };
            letterStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(28 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        private static Color WithA(Color c, float a) => new(c.r, c.g, c.b, c.a * a);

        private void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        /// <summary>A sprite's pixels (point-filtered by its import settings) stretched over a rect.</summary>
        private static void DrawSprite(Rect r, Sprite sp, float alpha)
        {
            Texture2D tex = sp.texture;
            Rect tr = sp.textureRect;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTextureWithTexCoords(r, tex, uv);
            GUI.color = old;
        }

        private void DrawCircle(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, circle);
            GUI.color = old;
        }
    }
}
