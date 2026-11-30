using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Shortcut to the exit (decided Nov 30): once every room on the floor has been discovered (the exit room too;
    /// secrets and corridors don't count), the last room you discovered opens a portal to the exit room, unless that
    /// last room is the exit itself. The exit room gets the other end, so it works both ways. Stand in it and press Up.
    /// A locked fight room opens its portal once it's cleared. Made by <see cref="FloorGenerator"/>.
    /// </summary>
    public class FloorPortal : MonoBehaviour
    {
        private FloorPortal partner;
        private Room room;
        private PlayerInputReader input;
        private bool inside, upWasHeld;
        private Transform ring, glow;
        private static float usableAt;

        /// <summary>Open a linked pair: one in <paramref name="from"/>, one in the exit room.</summary>
        public static void OpenPair(Room from, Vector2 fromFeet, Room exit, Vector2 exitFeet)
        {
            var a = Create(from, fromFeet);
            var b = Create(exit, exitFeet);
            a.partner = b;
            b.partner = a;
            Sfx.Play("spawn", 0.9f);
            DebugHUD.Message("Every room found: a portal to the exit opened.", 2.5f);
        }

        private static FloorPortal Create(Room room, Vector2 feet)
        {
            var go = new GameObject("FloorPortal");
            go.transform.SetParent(room.transform, false);
            go.transform.position = feet;
            var p = go.AddComponent<FloorPortal>();
            p.room = room;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.4f, 2f);
            col.offset = new Vector2(0f, 1f);

            p.glow = Sprite(go.transform, "Glow", ProceduralSprites.SoftCircle, new Color(0.55f, 0.85f, 1f, 0.45f), new Vector2(2.6f, 3.2f), -1);
            p.ring = Sprite(go.transform, "Ring", ProceduralSprites.Ring, new Color(0.7f, 0.95f, 1f, 0.95f), new Vector2(1.5f, 2.1f), 2);
            FxSprite.Ring((Vector2)go.transform.position + Vector2.up, 2f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.4f);
            return p;
        }

        private static Transform Sprite(Transform parent, string name, Sprite sprite, Color color, Vector2 size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 1f, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return go.transform;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var reader = other.GetComponentInParent<PlayerInputReader>();
            if (reader == null) return;
            input = reader;
            inside = true;
            upWasHeld = reader.Move.y > 0f; // press Up after stepping in (arriving doesn't bounce you back)
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerInputReader>() != null) inside = false;
        }

        private void Update()
        {
            float t = Time.time;
            if (ring) ring.localScale = new Vector3(1.5f + 0.08f * Mathf.Sin(t * 4f), 2.1f + 0.08f * Mathf.Cos(t * 3.3f), 1f);
            if (glow) glow.localScale = new Vector3(2.6f, 3.2f, 1f) * (1f + 0.07f * Mathf.Sin(t * 2.2f));

            if (!inside || input == null || !input.enabled || partner == null || CardPicker.IsOpen || GameMenus.IsOpen) return;
            bool up = input.Move.y > 0f;
            if (up && !upWasHeld && t >= usableAt) Travel();
            upWasHeld = up;
        }

        private void Travel()
        {
            var player = input.GetComponent<PlayerController>();
            var body = input.GetComponent<Rigidbody2D>();
            var col = input.GetComponent<Collider2D>();
            if (player == null || body == null) return;
            usableAt = Time.time + 0.6f;
            float feetOffset = col ? body.position.y - col.bounds.min.y : 0.75f;
            Vector2 to = (Vector2)partner.transform.position + Vector2.up * (feetOffset + 0.05f);
            FxSprite.Ring(body.position, 1.6f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.3f);
            body.position = to;
            player.transform.position = to;
            body.linearVelocity = Vector2.zero;
            inside = false;
            partner.inside = true;          // you arrive standing in the other end
            partner.input = input;
            partner.upWasHeld = true;       // must let go of Up first
            FxSprite.Ring(to, 1.6f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.3f);
            Sfx.Play("spawn", 0.8f);
            var cam = FindAnyObjectByType<RoomCamera>();
            if (cam) cam.SnapTo(partner.room);
        }
    }
}
