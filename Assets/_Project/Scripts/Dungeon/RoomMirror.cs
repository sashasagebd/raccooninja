using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Raccooninja
{
    /// <summary>
    /// Left↔right room mirroring (generation V3): a free variant of every room that isn't symmetric.
    /// <para>The symmetry check reads the hand-room tile layers once per room and is cached (a few thousand tile
    /// lookups, once per session). Mirroring an instance flips the room's direct children around its center, so the
    /// room root itself stays unflipped: enemies, pickups and totems spawned under it face the right way.</para>
    /// </summary>
    public static class RoomMirror
    {
        private static readonly Dictionary<RoomTemplate2, bool> symmetric = new(); // keyed by the prefab asset

        // rooms may be repainted between play sessions (domain reload can be off): check them again each time
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => symmetric.Clear();

        /// <summary>Worth mirroring: allowed on the room, a hand-made/mock-up room, and not already symmetric.</summary>
        public static bool CanMirror(RoomTemplate2 room) => room.allowMirror && room.GetComponent<HandRoom>() && !IsSymmetric(room);

        /// <summary>Tiles (solid, hazards, ropes, lock spikes) and doors look the same flipped. Decor is ignored.</summary>
        public static bool IsSymmetric(RoomTemplate2 room)
        {
            if (symmetric.TryGetValue(room, out bool s)) return s;
            symmetric[room] = s = CheckSymmetric(room);
            return s;
        }

        private static bool CheckSymmetric(RoomTemplate2 room)
        {
            var hand = room.GetComponent<HandRoom>();
            if (hand == null) return true;
            Vector2 size = room.SizeInUnits;
            int w = Mathf.RoundToInt(size.x), h = Mathf.RoundToInt(size.y);
            foreach (Tilemap map in new[] { hand.solid, hand.hazards, hand.ropes, hand.lockSpikes })
            {
                if (map == null) continue;
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w / 2; x++)
                    if (!SameFlipped(map.GetTile(new Vector3Int(x, y, 0)), map.GetTile(new Vector3Int(w - 1 - x, y, 0))))
                        return false;
            }
            foreach (var d in room.doors)
            {
                Rect m = MirrorRect(room.OpeningOf(d), size.x);
                Side side = MirrorSide(d.side);
                if (!room.doors.Exists(e => e.side == side && e.reachable == d.reachable && e.needs == d.needs && e.role == d.role && Close(room.OpeningOf(e), m)))
                    return false;
            }
            return true;
        }

        /// <summary>Tile a flipped is tile b (side winds swap direction).</summary>
        private static bool SameFlipped(TileBase a, TileBase b)
        {
            if (a is RoomTile ra && b is RoomTile rb) return MirrorKind(ra.kind) == rb.kind && (ra.kind != rb.kind || a == b);
            return a == b;
        }

        private static TileKind MirrorKind(TileKind k) =>
            k == TileKind.WindLeft ? TileKind.WindRight : k == TileKind.WindRight ? TileKind.WindLeft :
            k == TileKind.ConveyorLeft ? TileKind.ConveyorRight : k == TileKind.ConveyorRight ? TileKind.ConveyorLeft : k;

        private static bool Close(Rect a, Rect b) =>
            Mathf.Abs(a.x - b.x) < 0.05f && Mathf.Abs(a.y - b.y) < 0.05f &&
            Mathf.Abs(a.width - b.width) < 0.05f && Mathf.Abs(a.height - b.height) < 0.05f;

        public static Side MirrorSide(Side s) => s == Side.Left ? Side.Right : s == Side.Right ? Side.Left : s;

        /// <summary>A room-local rect flipped across a room <paramref name="width"/> wide.</summary>
        public static Rect MirrorRect(Rect r, float width) => new(width - r.xMax, r.y, r.width, r.height);

        /// <summary>
        /// Flip a freshly instantiated room (before <c>Room.Init</c>). Doors become free doors with mirrored openings,
        /// so <see cref="RoomTemplate2.OpeningOf"/> and the blockers line up with the mirrored layout.
        /// </summary>
        public static void Apply(RoomTemplate2 room)
        {
            Vector2 size = room.SizeInUnits;
            foreach (var d in room.doors)
            {
                Rect o = room.OpeningOf(d);
                d.opening = MirrorRect(o, size.x);
                d.free = true;
                d.side = MirrorSide(d.side);
                d.cell.x = room.sizeInCells.x - 1 - d.cell.x;
                if (d.side is Side.Up or Side.Down) d.slot = 2 - d.slot;
            }
            foreach (Transform child in room.transform)
            {
                Vector3 p = child.localPosition;
                p.x = size.x - p.x;
                child.localPosition = p;
                Vector3 s = child.localScale;
                s.x = -s.x;
                child.localScale = s;
            }
            foreach (var air in room.GetComponentsInChildren<AirCurrent>(true))
                air.direction.x = -air.direction.x;
            foreach (var belt in room.GetComponentsInChildren<Conveyor>(true))
                belt.speed = -belt.speed;
        }
    }
}
