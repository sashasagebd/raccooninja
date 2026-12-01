using System.Collections;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// The Tinker Squirrel's rescue (GameDesign §3 "The hub"): until it's rescued, one combat room on each Trunk floor has
    /// a cage with a squirrel in it. Clear the room, walk up and press Up: the squirrel scampers off up the tree and
    /// waits for you in the Crown Nest (saved straight away, so it counts even if the run ends badly).
    /// Greybox shapes for now. Spawned by the FloorGenerator.
    /// </summary>
    public class TinkerCage : MonoBehaviour
    {
        public const string UnlockId = "TinkerSquirrel";

        private Room room;
        private bool inside, upWasHeld, opened;
        private PlayerInputReader input;
        private Transform squirrel, bars;
        private GUIStyle style;

        private bool CanOpen => !opened && (room == null || room.State == Room.RoomState.Cleared);

        public static TinkerCage Spawn(Vector2 near, Room room)
        {
            Physics2D.SyncTransforms();
            var hit = Physics2D.Raycast(near, Vector2.down, 8f, LayerMask.GetMask("Ground"));
            Vector2 feet = hit ? hit.point : near + Vector2.down * 1.2f;
            var go = new GameObject("Tinker Squirrel's cage");
            go.transform.SetParent(room ? room.transform : null, true);
            go.transform.position = feet;
            var c = go.AddComponent<TinkerCage>();
            c.room = room;
            c.Build();
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(3f, 2.4f);
            col.offset = new Vector2(0f, 1.1f);
            return c;
        }

        private void Build()
        {
            var iron = new Color(0.3f, 0.3f, 0.33f);
            // the squirrel inside
            squirrel = new GameObject("Squirrel").transform;
            squirrel.SetParent(transform, false);
            var fur = new Color(0.72f, 0.42f, 0.2f);
            Part("Tail", ProceduralSprites.SoftCircle, new Vector2(-0.3f, 0.65f), new Vector2(0.6f, 0.85f), Color.Lerp(fur, Color.black, 0.25f), 1, squirrel);
            Part("Body", ProceduralSprites.SoftCircle, new Vector2(0.05f, 0.35f), new Vector2(0.6f, 0.6f), fur, 2, squirrel);
            Part("Head", ProceduralSprites.SoftCircle, new Vector2(0.2f, 0.75f), new Vector2(0.42f, 0.36f), fur, 3, squirrel);
            Part("Eye", ProceduralSprites.SoftCircle, new Vector2(0.3f, 0.78f), new Vector2(0.08f, 0.08f), Color.black, 4, squirrel);
            // the cage
            bars = new GameObject("Bars").transform;
            bars.SetParent(transform, false);
            Part("Floor", ProceduralSprites.Square, new Vector2(0f, 0.06f), new Vector2(1.6f, 0.12f), iron, 5, bars);
            Part("Top", ProceduralSprites.Square, new Vector2(0f, 1.5f), new Vector2(1.6f, 0.12f), iron, 5, bars);
            Part("Ring", ProceduralSprites.Square, new Vector2(0f, 1.66f), new Vector2(0.12f, 0.2f), iron, 5, bars);
            for (int i = 0; i < 5; i++)
                Part("Bar", ProceduralSprites.Square, new Vector2(-0.72f + i * 0.36f, 0.78f), new Vector2(0.07f, 1.44f), iron, 5, bars);
            Part("Lock", ProceduralSprites.Square, new Vector2(0.55f, 0.75f), new Vector2(0.22f, 0.26f), new Color(0.75f, 0.62f, 0.25f), 6, bars);
        }

        private static void Part(string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Vector2 unit = sprite.bounds.size;
            go.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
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
            if (opened) return;
            // fidgets while caged
            squirrel.localPosition = new Vector3(Mathf.Sin(Time.time * 1.7f) * 0.15f, Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.04f, 0f);
            if (!inside || input == null || !input.enabled || GameMenus.IsOpen || CardPicker.IsOpen) return;
            bool up = input.Move.y > 0.5f;
            if (up && !upWasHeld && CanOpen) StartCoroutine(Open());
            upWasHeld = up;
        }

        private IEnumerator Open()
        {
            opened = true;
            Sfx.Play("door_unlock", 1f, 0f);
            FxSprite.Ring((Vector2)transform.position + Vector2.up * 0.8f, 1.5f, new Color(1f, 0.9f, 0.6f, 0.9f), 0.3f);
            Destroy(bars.gameObject);
            SaveFile.Unlock(UnlockId);
            DebugHUD.Message("You freed a squirrel! It scampers off up the tree, toward the Crown Nest.", 4f);

            // a happy hop, then off up and away
            Vector3 start = squirrel.position;
            float t0 = Time.time;
            while (Time.time - t0 < 0.4f)
            {
                float k = (Time.time - t0) / 0.4f;
                squirrel.position = start + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
                yield return null;
            }
            Sfx.Play("jump", 0.8f);
            start = squirrel.position;
            t0 = Time.time;
            while (Time.time - t0 < 1.2f)
            {
                float k = (Time.time - t0) / 1.2f;
                squirrel.position = start + new Vector3(k * 3f, k * k * 14f, 0f);
                yield return null;
            }
            Destroy(gameObject);
        }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (!inside || opened || cam == null || GameMenus.IsOpen || CardPicker.IsOpen) return;
            float s = Screen.height / 540f;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            style.fontSize = Mathf.RoundToInt(14 * s);
            Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * 2.4f);
            var r = new Rect(sp.x - 150f * s, Screen.height - sp.y - 14f * s, 300f * s, 28f * s);
            string text = CanOpen ? "[Up]  Open the cage" : "Clear the room first";
            style.normal.textColor = style.hover.textColor = new Color(0, 0, 0, 0.7f);
            GUI.Label(new Rect(r.x + 1.5f * s, r.y + 1.5f * s, r.width, r.height), text, style);
            style.normal.textColor = style.hover.textColor = new Color(1f, 0.93f, 0.6f);
            GUI.Label(r, text, style);
        }
    }
}
