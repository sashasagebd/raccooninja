using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A hub NPC standing in its <see cref="HubSlot"/> (GameDesign §3 "The hub"). Walk up and press Up to talk, like the
    /// shopkeep; Up again shows the next speech bubble. What it says comes from its <see cref="HubNpcDef"/>:
    /// the first meeting once, then (first talk after each run) a line about how the run went, then tips in order.
    /// A "!" floats over it until you've met. Placeholder look built from shapes until the def has idle frames.
    /// </summary>
    public class HubNpc : MonoBehaviour
    {
        private HubNpcDef def;
        private Transform body;
        private SpriteRenderer framesRenderer;
        private bool inside, upWasHeld, talkedThisVisit;
        private PlayerInputReader input;
        private List<string> bubbles;
        private int bubble = -1; // -1 = not talking
        private float height;
        private GUIStyle nameStyle, textStyle, promptStyle;

        /// <summary>Which tip each NPC says next (cycles; kept across scene reloads, reset each launch).</summary>
        private static readonly Dictionary<string, int> nextTip = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => nextTip.Clear();

        public bool Talking => bubble >= 0;
        private bool Met => SaveFile.Data.met.Contains(def.id);

        public static HubNpc Spawn(HubNpcDef def, Transform slot)
        {
            var go = new GameObject($"Npc ({def.displayName})");
            go.transform.SetParent(slot, false);
            var npc = go.AddComponent<HubNpc>();
            npc.def = def;
            npc.Build();
            var col = go.AddComponent<BoxCollider2D>(); // "close enough to talk"
            col.isTrigger = true;
            col.size = new Vector2(3.5f, 2.6f);
            col.offset = new Vector2(0f, 1.2f);
            return npc;
        }

        private void Build()
        {
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            if (def.faceLeft) body.localScale = new Vector3(-1f, 1f, 1f);
            Vector2 s = def.size;
            height = s.y;
            if (def.idleFrames != null && def.idleFrames.Length > 0 && def.idleFrames[0])
            {
                framesRenderer = Part("Art", def.idleFrames[0], Vector2.zero, Vector2.zero, Color.white, 2);
                framesRenderer.transform.localScale = Vector3.one;
                height = Mathf.Max(height, framesRenderer.bounds.size.y);
                return;
            }
            Color dark = Color.Lerp(def.bodyColor, Color.black, 0.3f);
            if (def.bushyTail)
                Part("Tail", ProceduralSprites.SoftCircle, new Vector2(-0.5f * s.x, 0.62f * s.y), new Vector2(0.8f * s.x, 0.95f * s.y), dark, 1);
            Part("Body", ProceduralSprites.SoftCircle, new Vector2(0f, 0.36f * s.y), new Vector2(s.x, 0.74f * s.y), def.bodyColor, 2);
            Part("Belly", ProceduralSprites.SoftCircle, new Vector2(0.12f * s.x, 0.32f * s.y), new Vector2(0.5f * s.x, 0.5f * s.y),
                 Color.Lerp(def.bodyColor, def.accentColor, 0.35f), 3);
            Part("Head", ProceduralSprites.SoftCircle, new Vector2(0.18f * s.x, 0.82f * s.y), new Vector2(0.62f * s.x, 0.42f * s.y), def.bodyColor, 4);
            Part("Ear", ProceduralSprites.SoftCircle, new Vector2(0.02f * s.x, 1.0f * s.y), new Vector2(0.18f * s.x, 0.16f * s.y), dark, 3);
            Part("Stripe", ProceduralSprites.Square, new Vector2(0.2f * s.x, 0.86f * s.y), new Vector2(0.14f * s.x, 0.34f * s.y), def.accentColor, 5);
            Part("Eye", ProceduralSprites.SoftCircle, new Vector2(0.36f * s.x, 0.85f * s.y), new Vector2(0.09f, 0.09f), new Color(0.08f, 0.06f, 0.05f), 6);
            Part("Nose", ProceduralSprites.SoftCircle, new Vector2(0.48f * s.x, 0.79f * s.y), new Vector2(0.11f, 0.09f), new Color(0.12f, 0.08f, 0.08f), 6);
        }

        private SpriteRenderer Part(string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(body, false);
            go.transform.localPosition = pos;
            Vector2 unit = sprite ? (Vector2)sprite.bounds.size : Vector2.one;
            if (size != Vector2.zero) go.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order; // behind the player (10)
            return sr;
        }

        // ------------------------------------------------------------------ idle + talking

        private void Update()
        {
            // a 2-frame idle: a stepped breath (or the def's frames)
            int frame = Mathf.FloorToInt(Time.time * def.idleFps);
            if (framesRenderer) framesRenderer.sprite = def.idleFrames[frame % def.idleFrames.Length];
            else body.localScale = new Vector3(body.localScale.x, frame % 2 == 0 ? 1f : 0.96f, 1f);

            if (!inside || input == null || !input.enabled || CardPicker.IsOpen || GameMenus.IsOpen) return;
            bool up = input.Move.y > 0.5f;
            if (up && !upWasHeld) Advance();
            upWasHeld = up;
        }

        private void Advance()
        {
            if (bubble < 0) { StartTalk(); bubble = 0; }
            else bubble++;
            if (bubbles == null || bubble >= bubbles.Count) { bubble = -1; Sfx.Play("ui_close", 0.6f, 0f); return; }
            Sfx.Play("ui_move", 0.8f);
        }

        private void StartTalk()
        {
            var save = SaveFile.Data;
            NpcTalk talk = null;
            if (!Met)
            {
                talk = Pick(def.Of(NpcMoment.FirstMeeting));
                save.met.Add(def.id);
                SaveFile.Write();
                talkedThisVisit = true; // the first meeting covers this visit
            }
            if (talk == null && !talkedThisVisit)
            {
                if (save.lastRun == 2) talk = Pick(def.Of(NpcMoment.AfterWin));
                else if (save.lastRun == 1 && save.lastRunBosses > 0) talk = Pick(def.Of(NpcMoment.AfterBoss));
                if (talk == null && save.lastRun == 1) talk = Pick(def.Of(NpcMoment.AfterDeath));
            }
            talkedThisVisit = true;
            if (talk == null)
            {
                var tips = def.Of(NpcMoment.Tip);
                if (tips.Count > 0)
                {
                    nextTip.TryGetValue(def.id, out int i);
                    talk = tips[i % tips.Count];
                    nextTip[def.id] = i + 1;
                }
            }
            bubbles = talk != null ? talk.bubbles : new List<string> { "…" };
        }

        private static NpcTalk Pick(List<NpcTalk> list) => list.Count == 0 ? null : list[Random.Range(0, list.Count)];

        private void OnTriggerEnter2D(Collider2D other)
        {
            var reader = other.GetComponentInParent<PlayerInputReader>();
            if (reader == null) return;
            input = reader;
            inside = true;
            upWasHeld = reader.Move.y > 0.5f; // press Up after walking up
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerInputReader>() == null) return;
            inside = false;
            bubble = -1; // walking away ends the talk
        }

        // ------------------------------------------------------------------ drawing

        private void OnGUI()
        {
            var cam = Camera.main;
            if (cam == null || def == null || GameMenus.IsOpen || CardPicker.IsOpen || ColdOpen.Playing) return;
            float s = Screen.height / 540f;
            EnsureStyles(s);
            Vector3 head = cam.WorldToScreenPoint(transform.position + Vector3.up * (height + 0.5f));
            float hx = head.x, hy = Screen.height - head.y;

            if (Talking)
            {
                string text = bubbles[bubble];
                float w = 300f * s;
                float th = textStyle.CalcHeight(new GUIContent(text), w - 20f * s);
                float h = th + 44f * s;
                var r = new Rect(Mathf.Clamp(hx - w * 0.5f, 6f * s, Screen.width - w - 6f * s), hy - h - 6f * s, w, h);
                Fill(new Rect(r.x + 3f * s, r.y + 3f * s, r.width, r.height), new Color(0f, 0f, 0f, 0.35f));
                Fill(r, new Color(0.98f, 0.95f, 0.86f, 0.97f));
                Fill(new Rect(hx - 5f * s, r.yMax, 10f * s, 6f * s), new Color(0.98f, 0.95f, 0.86f, 0.97f)); // the tail
                GUI.Label(new Rect(r.x + 10f * s, r.y + 5f * s, w - 20f * s, 18f * s), def.displayName, nameStyle);
                GUI.Label(new Rect(r.x + 10f * s, r.y + 22f * s, w - 20f * s, th), text, textStyle);
                string more = bubble < bubbles.Count - 1 ? "[Up] ▸" : "[Up] ✓";
                GUI.Label(new Rect(r.x, r.yMax - 18f * s, w - 8f * s, 16f * s), more, promptStyle);
                return;
            }
            if (!Met) Shadowed(new Rect(hx - 20f * s, hy - 34f * s, 40f * s, 30f * s), "!", nameStyle, new Color(1f, 0.85f, 0.3f), 22);
            if (inside) Shadowed(new Rect(hx - 100f * s, hy - 4f * s, 200f * s, 24f * s), "[Up]  Talk", nameStyle, new Color(1f, 0.93f, 0.6f), 14);
        }

        private void Shadowed(Rect r, string text, GUIStyle style, Color color, int size)
        {
            float s = Screen.height / 540f;
            int old = style.fontSize;
            Color oldColor = style.normal.textColor;
            style.fontSize = Mathf.RoundToInt(size * s);
            style.alignment = TextAnchor.MiddleCenter;
            style.normal.textColor = style.hover.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 1.5f * s, r.y + 1.5f * s, r.width, r.height), text, style);
            style.normal.textColor = style.hover.textColor = color;
            GUI.Label(r, text, style);
            style.fontSize = old;
            style.alignment = TextAnchor.UpperLeft;
            style.normal.textColor = style.hover.textColor = oldColor;
        }

        private void EnsureStyles(float s)
        {
            int size = Mathf.RoundToInt(13 * s);
            if (textStyle != null && textStyle.fontSize == size) return;
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = size, wordWrap = true };
            textStyle.normal.textColor = textStyle.hover.textColor = new Color(0.16f, 0.12f, 0.1f);
            nameStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(12 * s), fontStyle = FontStyle.Bold };
            nameStyle.normal.textColor = nameStyle.hover.textColor = new Color(0.55f, 0.3f, 0.15f);
            promptStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(10 * s), alignment = TextAnchor.LowerRight };
            promptStyle.normal.textColor = promptStyle.hover.textColor = new Color(0.45f, 0.38f, 0.32f);
        }

        private static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
