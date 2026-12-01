using System;
using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Generation v2 room prefab. The room covers <see cref="sizeInCells"/> grid cells (each
    /// <see cref="DoorGeometry.CellSize"/> units, 24×16). Origin = bottom-left corner of the room.
    /// Doors sit in SLOTS on cell edges (3 per edge: low/mid/high on sides, left/center/right on top/bottom).
    /// Each door has a blocker that fills the opening when that door isn't used (or the room is locked).
    /// The Scene view draws the cell grid, every slot, and your doors (green = reachable, orange = entry only).
    /// </summary>
    public class RoomTemplate2 : MonoBehaviour
    {
        [Serializable]
        public class Door
        {
            [Tooltip("Local cell: (0,0) = TOP-left cell of the room.")]
            public Vector2Int cell;
            public Side side = Side.Left;
            [Tooltip("Side doors: 0 low, 1 mid, 2 high. Top/bottom doors: 0 left, 1 center, 2 right.")]
            [Range(0, 2)] public int slot;
            [Tooltip("Can the player reach this door from inside the room with the base moves? Needed to leave through it.")]
            public bool reachable = true;
            [Tooltip("Fills the opening when the door isn't connected, and while the room is locked for combat.")]
            public GameObject blocker;
            [Tooltip("Free placement (V3 rooms of any size): use 'opening' instead of cell + slot.")]
            public bool free;
            [Tooltip("Free doors: the opening in room-local units.")]
            public Rect opening;
            [Tooltip("Gated door (reachable off): needs one of these. Only secret rooms are led through it.")]
            public MoveNeed needs;
            [Tooltip("Main path: In = the path enters here, Out = it leaves here (exit rooms: the floor hole). Any = either.")]
            public DoorRole role;
            public bool Gated => !reachable && needs != MoveNeed.None;
        }

        public RoomTypeMask allowedTypes = RoomTypeMask.All;
        public Vector2Int sizeInCells = Vector2Int.one;
        [Min(0.01f)] public float weight = 1f;
        [Tooltip("The room's one idea (\"bridge\", \"pogo pit\", \"sap pool\"…). A floor avoids repeating ideas.")]
        public string idea = "";
        public List<Door> doors = new();
        [Tooltip("V3: the generator may also use this room flipped left↔right (only if it isn't symmetric already). " +
                 "Turn off for rooms that must keep their handedness.")]
        public bool allowMirror = true;
        [Tooltip("One of your finished rooms (it's in Rooms/<area>/Finished). Set automatically from the folder when you " +
                 "press Play. Fixed-path floors use finished rooms before mock-ups.")]
        public bool finished;

        [Header("Enemies")]
        [Tooltip("Optional: this room only spawns these enemy types (the amount still comes from the floor's scaling). " +
                 "Empty = the floor's usual enemies.")]
        public List<GameObject> enemyTypes = new();

        [Header("Points")]
        public Transform playerSpawn;
        public Transform rewardSpawn;
        public Transform[] enemySpawnPoints = Array.Empty<Transform>();

        private void OnValidate() => sizeInCells = Vector2Int.Max(sizeInCells, Vector2Int.one);

        [Tooltip("Rooms of any size (V3 only), in tiles, e.g. 16×24. Zero = sizeInCells × 24×16.")]
        public Vector2Int customSize;

        public Vector2 SizeInUnits => customSize != Vector2Int.zero ? (Vector2)customSize : Vector2.Scale(sizeInCells, DoorGeometry.CellSize);

        /// <summary>Fits the V2 cell grid (no custom size, no free doors). V3 can use every room.</summary>
        public bool IsGridRoom => customSize == Vector2Int.zero && doors.TrueForAll(d => !d.free);

        /// <summary>A door's opening in room-local units (free doors store it; grid doors compute it from cell + slot).</summary>
        public Rect OpeningOf(Door d) => d.free ? d.opening : DoorGeometry.Opening(ToDoorInfo(d), sizeInCells);

        /// <summary>V3 (free placement) view: every door becomes an exit with its opening in room-local tiles.</summary>
        /// <param name="mirrored">The left↔right flipped view (see <see cref="RoomMirror"/>).</param>
        public TemplateV3 ToInfoV3(bool mirrored = false)
        {
            Vector2 size = SizeInUnits;
            var t = new TemplateV3 { W = Mathf.RoundToInt(size.x), H = Mathf.RoundToInt(size.y), Allowed = allowedTypes,
                                     Weight = weight, Idea = idea ?? "", Source = this,
                                     CanMirror = !mirrored && RoomMirror.CanMirror(this) };
            for (int i = 0; i < doors.Count; i++)
            {
                var d = doors[i];
                Rect o = OpeningOf(d);
                if (mirrored) o = RoomMirror.MirrorRect(o, size.x);
                bool side = d.side == Side.Left || d.side == Side.Right;
                t.Exits.Add(new ExitV3
                {
                    Side = mirrored ? RoomMirror.MirrorSide(d.side) : d.side,
                    A = Mathf.RoundToInt(side ? o.yMin : o.xMin),
                    Len = side ? Mathf.FloorToInt(o.height) : Mathf.RoundToInt(o.width),
                    Reachable = d.reachable,
                    Needs = d.reachable ? MoveNeed.None : d.needs,
                    Door = i,
                    Role = d.role,
                });
            }
            return t;
        }

        public TemplateInfo ToInfo()
        {
            var info = new TemplateInfo { Size = sizeInCells, Allowed = allowedTypes, Weight = weight, Source = this, Idea = idea ?? "" };
            foreach (var d in doors)
                info.Doors.Add(new DoorInfo { Cell = d.cell, Side = d.side, Slot = d.slot, Reachable = d.reachable });
            return info;
        }

        public static DoorInfo ToDoorInfo(Door d) =>
            new() { Cell = d.cell, Side = d.side, Slot = d.slot, Reachable = d.reachable };

        private void OnDrawGizmos()
        {
            Vector2 origin = transform.position;
            Vector2 cs = DoorGeometry.CellSize;
            // cell grid (grid rooms only)
            Gizmos.color = new Color(1f, 1f, 1f, 0.15f);
            for (int x = 0; x < (customSize == Vector2Int.zero ? sizeInCells.x : 0); x++)
            for (int y = 0; y < sizeInCells.y; y++)
                Gizmos.DrawWireCube(origin + new Vector2((x + 0.5f) * cs.x, (y + 0.5f) * cs.y), cs);
            Gizmos.color = new Color(1f, 1f, 1f, 0.5f);
            Gizmos.DrawWireCube(origin + SizeInUnits * 0.5f, SizeInUnits);

            // every possible slot (faint), so authors can see where doors may go (grid rooms only)
            Gizmos.color = new Color(1f, 1f, 1f, 0.12f);
            int gridX = customSize == Vector2Int.zero ? sizeInCells.x : 0, gridY = customSize == Vector2Int.zero ? sizeInCells.y : 0;
            for (int x = 0; x < gridX; x++)
            for (int s = 0; s < 3; s++)
            {
                DrawOpening(origin, new DoorInfo { Cell = new Vector2Int(x, 0), Side = Side.Up, Slot = s });
                DrawOpening(origin, new DoorInfo { Cell = new Vector2Int(x, sizeInCells.y - 1), Side = Side.Down, Slot = s });
            }
            for (int y = 0; y < gridY; y++)
            for (int s = 0; s < 3; s++)
            {
                DrawOpening(origin, new DoorInfo { Cell = new Vector2Int(0, y), Side = Side.Left, Slot = s });
                DrawOpening(origin, new DoorInfo { Cell = new Vector2Int(sizeInCells.x - 1, y), Side = Side.Right, Slot = s });
            }

            // Room design guide overlays: drop lanes (blue), floor-hole keep-clear (blue), door safe zones (orange).
            bool guides = !(GetComponent<HandRoom>() is HandRoom hr && !hr.showGuides);
            foreach (var d in guides ? doors : new List<Door>())
            {
                Rect o = OpeningOf(d);
                if (d.side == Side.Up)
                {
                    Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.12f);
                    var lane = new Rect(o.xMin - 1f, 1f, o.width + 2f, SizeInUnits.y - 2f);
                    Gizmos.DrawCube(origin + lane.center, lane.size);
                }
                else if (d.side == Side.Down)
                {
                    Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.18f);
                    var keep = new Rect(o.xMin - 1f, 0f, o.width + 2f, 5f);
                    Gizmos.DrawCube(origin + keep.center, keep.size);
                }
                else
                {
                    Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.35f);
                    Gizmos.DrawWireSphere(origin + o.center, 6f); // no enemy spawns inside this circle
                }
            }

            // configured doors
            foreach (var d in doors)
            {
                Gizmos.color = d.Gated ? new Color(0.75f, 0.35f, 1f, 0.9f)
                             : d.reachable ? new Color(0.3f, 1f, 0.4f, 0.9f) : new Color(1f, 0.6f, 0.2f, 0.9f);
                Rect r = OpeningOf(d);
                Gizmos.DrawCube(origin + r.center, r.size);
            }
        }

        private void DrawOpening(Vector2 origin, DoorInfo d, bool solid = false)
        {
            Rect r = DoorGeometry.Opening(d, sizeInCells);
            Vector3 c = origin + r.center;
            if (solid) Gizmos.DrawCube(c, r.size);
            else Gizmos.DrawWireCube(c, r.size);
        }
    }
}
