using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// One possible doorway on a hand-made room's edge. Turn <see cref="isDoor"/> on to make it a real door (the wall
    /// opens there when baked). Green = door, grey = wall. Click the marker in the Scene view to toggle it.
    /// </summary>
    public class DoorMarker : MonoBehaviour
    {
        public Vector2Int cell;
        public Side side;
        [Range(0, 2)] public int slot;
        public bool isDoor;
        [Tooltip("Can the player get to this door from inside the room? (Raised side doors need a ledge under them.)")]
        public bool reachable = true;

        /// <summary>The opening in room-local units (what the generator uses).</summary>
        [Tooltip("Free placement (rooms of any size): use 'opening' instead of cell + slot.")]
        public bool free;
        public Rect opening;
        [Tooltip("A gated door: reached only with one of these (or a clever pogo = Skill). Only secret rooms are led " +
                 "through it. Setting this turns 'reachable' off.")]
        public MoveNeed needs;
        [Tooltip("Main path (Dec 2026): In = the path enters the room here, Out = it leaves here (in an exit room: the " +
                 "floor hole, so put it on the bottom). Any = either. The generator flips the room if that makes the " +
                 "doors fit. Re-bake after changing it.")]
        public DoorRole role;

        private void OnValidate() { if (needs != MoveNeed.None) reachable = false; }

        public Rect Opening(Vector2Int roomSize) => free ? opening :
            DoorGeometry.Opening(new DoorInfo { Cell = cell, Side = side, Slot = slot, Reachable = reachable }, roomSize);

        private void OnDrawGizmos()
        {
            var room = GetComponentInParent<RoomTemplate2>();
            if (room == null) return;
            Rect o = Opening(room.sizeInCells);
            Vector3 c = room.transform.TransformPoint(o.center);
            Vector3 size = new(Mathf.Max(o.width, 0.6f), Mathf.Max(o.height, 0.6f), 0.1f);
            Gizmos.color = isDoor && needs != MoveNeed.None ? new Color(0.75f, 0.35f, 1f, 0.55f) : isDoor ? (reachable ?new Color(0.2f, 1f, 0.3f, 0.55f) : new Color(1f, 0.85f, 0.2f, 0.55f))
                                  : new Color(0.6f, 0.6f, 0.6f, 0.18f);
            Gizmos.DrawCube(c, size);
            Gizmos.color = isDoor ? Color.green : new Color(0.7f, 0.7f, 0.7f, 0.5f);
            Gizmos.DrawWireCube(c, size);
#if UNITY_EDITOR
            if (isDoor && role != DoorRole.Any)
                UnityEditor.Handles.Label(c + new Vector3(-0.4f, 0.3f, 0f), role == DoorRole.In ? "IN" : "OUT",
                                          new GUIStyle { fontStyle = FontStyle.Bold, fontSize = 14,
                                                         normal = { textColor = role == DoorRole.In ? Color.cyan : new Color(1f, 0.6f, 0.1f) } });
#endif
        }
    }
}
