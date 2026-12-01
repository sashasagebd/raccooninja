using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Marks a challenge room at its doors, so taking it is a choice (Dec 2026 quick fixes): an orange banner on a pole
    /// outside each side door (the minimap's challenge colour; red and bright yellow are reserved for telegraphs), and a
    /// one-time message when you first come near. Banners come down once the room is cleared. Added by FloorGenerator.
    /// </summary>
    public class ChallengeMarker : MonoBehaviour
    {
        private static readonly Color Cloth = new(1f, 0.45f, 0.15f);
        private static readonly Color Band = new(0.45f, 0.16f, 0.06f);
        private static readonly Color Pole = new(0.32f, 0.22f, 0.14f);
        private const float NoticeDistance = 7f;

        private Room room;
        private Transform player;
        private bool told;
        private readonly System.Collections.Generic.List<Vector2> doors = new();
        private readonly System.Collections.Generic.List<Transform> cloths = new();
        private GameObject markers;

        public static void Attach(Room room) => room.gameObject.AddComponent<ChallengeMarker>().Build(room);

        private void Build(Room r)
        {
            room = r;
            markers = new GameObject("ChallengeMarkers");
            markers.transform.SetParent(r.transform, false);
            foreach (var (side, local) in r.OpenExits)
            {
                var w = new Rect(r.Bounds.position + local.position, local.size);
                switch (side)
                {
                    case Side.Left: Banner(new Vector2(r.Bounds.xMin - 1.2f, w.yMin), hanging: false); break;
                    case Side.Right: Banner(new Vector2(r.Bounds.xMax + 1.2f, w.yMin), hanging: false); break;
                    case Side.Up: // flank the hole in the ceiling, hanging inside the room
                        Banner(new Vector2(w.xMin - 0.8f, w.yMin), hanging: true);
                        Banner(new Vector2(w.xMax + 0.8f, w.yMin), hanging: true);
                        break;
                    default: // a hole in the floor: stand beside it
                        Banner(new Vector2(w.xMin - 0.8f, w.yMax), hanging: false);
                        Banner(new Vector2(w.xMax + 0.8f, w.yMax), hanging: false);
                        break;
                }
                doors.Add(w.center);
            }
            r.Cleared += _ => { if (markers) markers.SetActive(false); };
        }

        /// <summary>Standing: a pole from <paramref name="at"/> (its foot) with the banner at the top. Hanging: from a ceiling.</summary>
        private void Banner(Vector2 at, bool hanging)
        {
            const float poleH = 3.2f, clothW = 0.9f, clothH = 1.5f;
            Vector2 top = hanging ? at : at + Vector2.up * poleH;
            if (!hanging) Part("Pole", ProceduralSprites.Square, at + Vector2.up * poleH * 0.5f, new Vector2(0.14f, poleH), Pole, -3);
            Part("Rod", ProceduralSprites.Square, top + Vector2.down * 0.05f, new Vector2(clothW + 0.3f, 0.1f), Pole, -2);
            // the cloth pivots at its top edge so it can sway
            var pivot = new GameObject("Cloth").transform;
            pivot.SetParent(markers.transform, false);
            pivot.position = top + Vector2.down * 0.1f;
            Part("Cloth", ProceduralSprites.Banner, pivot.position + Vector3.down * clothH * 0.5f, new Vector2(clothW, clothH), Cloth, -2, pivot);
            Part("Band", ProceduralSprites.Square, pivot.position + Vector3.down * 0.3f, new Vector2(clothW * 0.84f, 0.16f), Band, -1, pivot);
            cloths.Add(pivot);
        }

        private void Part(string name, Sprite sprite, Vector2 center, Vector2 size, Color color, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : markers.transform, true);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
        }

        private void Start()
        {
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }

        private void Update()
        {
            // a slow sway, each banner a little out of step
            for (int i = 0; i < cloths.Count; i++)
                if (cloths[i]) cloths[i].localRotation = Quaternion.Euler(0, 0, 4f * Mathf.Sin(Time.time * 1.7f + i * 1.3f));

            if (told || player == null || room == null) return;
            if (room.Visited || room.State == Room.RoomState.Cleared) { told = true; return; }
            Vector2 p = player.position;
            foreach (Vector2 d in doors)
                if ((d - p).sqrMagnitude < NoticeDistance * NoticeDistance)
                {
                    told = true;
                    DebugHUD.Message("<color=#ffa060>Challenge:</color> a harder fight for a better reward", 3.5f);
                    break;
                }
        }
    }
}
