using UnityEngine;

namespace Raccooninja
{
    public enum HubSlotKind { Npc, Station }

    /// <summary>
    /// A spot in the lobby for an NPC or a station (workbench, mask rack, …). The transform is where its feet stand.
    /// Until something is unlocked here it shows a placeholder prop (a tarp-covered crate), so you can see there's
    /// more to come. Unlocks fill their slot later (GameDesign §3 "The hub": build steps 4–5).
    /// </summary>
    public class HubSlot : MonoBehaviour
    {
        [Tooltip("What goes here, e.g. \"BadgerSensei\", \"Workbench\". The unlock code looks slots up by this.")]
        public string id = "";
        public HubSlotKind kind = HubSlotKind.Npc;
        [Tooltip("Shown in the editor (what this slot is meant for).")]
        public string note = "";

        [Tooltip("Placeholder size while locked.")]
        public Vector2 placeholderSize = new(1.4f, 1.1f);

        private GameObject placeholder;
        private bool filled;

        /// <summary>Something unlocked stands here now (the Hub fills slots from the save file).</summary>
        public bool Filled => filled;

        private void Start() { if (!filled) ShowPlaceholder(true); }

        public void Fill()
        {
            filled = true;
            ShowPlaceholder(false);
        }

        public void ShowPlaceholder(bool show)
        {
            if (!show) { if (placeholder) Destroy(placeholder); placeholder = null; return; }
            if (placeholder) return;
            placeholder = new GameObject("Locked");
            placeholder.transform.SetParent(transform, false);
            Sprite sq = ProceduralSprites.Square;
            Vector2 unit = sq.bounds.size;
            var crate = MakePiece("Crate", sq, new Vector2(0f, placeholderSize.y * 0.5f), placeholderSize,
                                  kind == HubSlotKind.Npc ? new Color(0.24f, 0.17f, 0.12f) : new Color(0.2f, 0.18f, 0.15f), unit);
            MakePiece("Tarp", sq, new Vector2(0f, placeholderSize.y * 0.82f), new Vector2(placeholderSize.x + 0.2f, placeholderSize.y * 0.4f),
                      new Color(0.42f, 0.36f, 0.26f), unit);
            crate.sortingOrder = -2;
        }

        private SpriteRenderer MakePiece(string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, Vector2 unit)
        {
            var go = new GameObject(name);
            go.transform.SetParent(placeholder.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = -1;
            return sr;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = kind == HubSlotKind.Npc ? new Color(0.5f, 0.9f, 1f, 0.8f) : new Color(1f, 0.8f, 0.4f, 0.8f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 1f, new Vector3(1.4f, 2f, 0f));
            UnityEditor.Handles.Label(transform.position + Vector3.up * 2.4f, string.IsNullOrEmpty(id) ? kind.ToString() : id);
        }
#endif
    }
}
