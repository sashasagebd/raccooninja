using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Checks V2 rooms against the room design guide (Docs/GameDesign.md §5) by reading the room's actual colliders,
    /// so it works for generated and hand-made rooms alike.
    /// Menu: Raccooninja ▸ Validate V2 Rooms (all), or right-click a RoomTemplate2 component ▸ Validate Room.
    /// </summary>
    public static class RoomValidator
    {
        // Movement-derived limits (keep in sync with the guide / GreyboxSetup).
        private const float FloorTop = 1f, MaxRise = 3.4f, MaxGap = 5f, Headroom = 2.5f, DoorSafeRadius = 6f,
                            CatchLedgeWidth = 6f, MinDoorLedge = 3.5f, MinFightingFloor = 10f;

        private struct Solid
        {
            public Rect Rect;
            public string Name;
            public bool IsBlocker;
            public bool IsOneWay; // jump-through: you pass up through it, so it's never low headroom
        }

        private struct Surface
        {
            public float xMin, xMax, top;
            public string Name;
            public float Width => xMax - xMin;
        }

        [MenuItem("Raccooninja/Validate V2 Rooms")]
        public static void ValidateAll()
        {
            int rooms = 0, problems = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent<RoomTemplate2>() == null) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var issues = Validate(root.GetComponent<RoomTemplate2>());
                    rooms++;
                    problems += issues.Count;
                    if (issues.Count > 0)
                        Debug.LogWarning($"{path}: {issues.Count} issue(s)\n• " + string.Join("\n• ", issues),
                            AssetDatabase.LoadAssetAtPath<GameObject>(path));
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log(problems == 0 ? $"Room validator: all {rooms} V2 rooms pass." :
                                      $"Room validator: {problems} issue(s) across {rooms} V2 rooms (see warnings above).");
        }

        [MenuItem("CONTEXT/RoomTemplate2/Validate Room")]
        private static void ValidateContext(MenuCommand command)
        {
            var t = (RoomTemplate2)command.context;
            var issues = Validate(t);
            if (issues.Count == 0) Debug.Log($"{t.name}: passes the room design guide.", t);
            else Debug.LogWarning($"{t.name}: {issues.Count} issue(s)\n• " + string.Join("\n• ", issues), t);
        }

        /// <summary>Returns human-readable issues (empty = passes).</summary>
        public static List<string> Validate(RoomTemplate2 t)
        {
            var issues = new List<string>();
            Transform root = t.transform;
            Vector2 size = t.SizeInUnits;
            float W = size.x, H = size.y, wl = DoorGeometry.Wall;

            // ---- doors: on the room's edge, slot in range, with a blocker
            foreach (var d in t.doors)
            {
                Rect op = t.OpeningOf(d);
                bool onEdge = d.free ? d.side switch
                {
                    Side.Left => op.xMin < 0.5f, Side.Right => op.xMax > W - 0.5f,
                    Side.Up => op.yMax > H - 0.5f, _ => op.yMin < 0.5f,
                } : d.side switch
                {
                    Side.Left => d.cell.x == 0, Side.Right => d.cell.x == t.sizeInCells.x - 1,
                    Side.Up => d.cell.y == 0, _ => d.cell.y == t.sizeInCells.y - 1,
                };
                if (!onEdge) issues.Add($"Door {Describe(d)} isn't on the room's {d.side} edge.");
                if (d.blocker == null) issues.Add($"Door {Describe(d)} has no blocker (the opening can't be closed).");
            }

            // ---- gather solid geometry (room-local)
            var blockerSet = new HashSet<GameObject>(t.doors.Where(d => d.blocker).Select(d => d.blocker));
            var solids = new List<Solid>();
            foreach (var col in root.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (col.isTrigger || col.gameObject.layer != LayerMask.NameToLayer("Ground")) continue;
                solids.Add(new Solid { Rect = LocalRect(root, col), Name = col.name, IsBlocker = blockerSet.Contains(col.gameObject),
                                       IsOneWay = col.GetComponent<PlatformEffector2D>() != null });
            }
            var geometry = solids.Where(s => !s.IsBlocker).ToList();

            // walkable surfaces = top edges of non-blocker solids (inside the room)
            var surfaces = geometry.Where(s => s.Rect.yMax < H - wl - 0.01f && s.Rect.yMax > 0.5f)
                .Select(s => new Surface { xMin = s.Rect.xMin, xMax = s.Rect.xMax, top = s.Rect.yMax, Name = s.Name })
                .Where(s => s.Width > 0.5f && !(s.xMax <= wl + 0.01f) && !(s.xMin >= W - wl - 0.01f)) // skip wall tops
                .ToList();

            // ---- drop lanes under ceiling openings
            foreach (var d in t.doors.Where(d => d.side == Side.Up))
            {
                Rect o = t.OpeningOf(d);
                var lane = new Rect(o.xMin - 1f, FloorTop + 0.01f, o.width + 2f, H - wl - FloorTop - 0.02f);
                foreach (var s in geometry)
                {
                    if (!lane.Overlaps(s.Rect)) continue;
                    if (s.Rect.yMax <= FloorTop + 0.01f) continue;                 // the floor itself
                    if (s.Rect.width >= CatchLedgeWidth && s.Rect.height <= 1f) continue; // deliberate catch ledge
                    issues.Add($"Drop lane under ceiling door {Describe(d)} is blocked by '{s.Name}' at height {s.Rect.yMax:0.#}.");
                    break;
                }
            }
            // ---- floor holes uncovered
            foreach (var d in t.doors.Where(d => d.side == Side.Down))
            {
                Rect o = t.OpeningOf(d);
                var above = new Rect(o.xMin, wl + 0.01f, o.width, 2.5f);
                var hit = geometry.FirstOrDefault(s => above.Overlaps(s.Rect) && s.Rect.yMax > wl + 0.01f);
                if (hit.Name != null) issues.Add($"Floor hole {Describe(d)} is covered by '{hit.Name}'.");
            }

            // ---- reachability from the floor (rise ≤ MaxRise, horizontal gap ≤ MaxGap; dropping is free)
            var reachable = new HashSet<int>();
            var queue = new Queue<int>();
            for (int i = 0; i < surfaces.Count; i++)
                if (surfaces[i].top <= FloorTop + 0.01f) { reachable.Add(i); queue.Enqueue(i); }
            while (queue.Count > 0)
            {
                var a = surfaces[queue.Dequeue()];
                for (int j = 0; j < surfaces.Count; j++)
                {
                    if (reachable.Contains(j)) continue;
                    var b = surfaces[j];
                    float gap = Mathf.Max(0f, Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax));
                    float rise = b.top - a.top;
                    if (gap <= MaxGap && rise <= MaxRise) { reachable.Add(j); queue.Enqueue(j); }
                }
            }

            // ---- raised side doors need a reachable ledge right inside them
            foreach (var d in t.doors.Where(d => d.side == Side.Left || d.side == Side.Right))
            {
                Rect o = t.OpeningOf(d);
                float doorFloor = o.yMin;
                if (doorFloor <= FloorTop + 0.01f) continue; // floor-level door
                bool left = d.side == Side.Left;
                int ledge = -1;
                for (int i = 0; i < surfaces.Count; i++)
                {
                    var s = surfaces[i];
                    bool touchesWall = left ? s.xMin <= wl + 1f : s.xMax >= W - wl - 1f;
                    if (touchesWall && Mathf.Abs(s.top - doorFloor) < 0.3f) { ledge = i; break; }
                }
                if (ledge < 0)
                {
                    if (doorFloor - FloorTop > MaxRise || d.reachable)
                        issues.Add($"Raised door {Describe(d)} has no ledge under it.");
                    continue;
                }
                if (surfaces[ledge].Width < MinDoorLedge) issues.Add($"Ledge under door {Describe(d)} is only {surfaces[ledge].Width:0.#} wide (min {MinDoorLedge}).");
                if (d.reachable && !reachable.Contains(ledge)) issues.Add($"Door {Describe(d)} is marked reachable but its ledge can't be reached from the floor.");
                if (d.Gated && reachable.Contains(ledge))
                    issues.Add($"Door {Describe(d)} is marked 'with items' but can be reached with the base moves: the gate is too easy.");
            }

            // ---- headroom over walkways
            foreach (var s in surfaces)
            {
                foreach (var o in geometry)
                {
                    if (o.IsOneWay) continue; // you jump up through these
                    float overlap = Mathf.Min(s.xMax, o.Rect.xMax) - Mathf.Max(s.xMin, o.Rect.xMin);
                    if (overlap < 1f) continue;
                    float clearance = o.Rect.yMin - s.top;
                    if (clearance > 0.01f && clearance < Headroom)
                    {
                        issues.Add($"Low headroom ({clearance:0.#}) above '{s.Name}' (under '{o.Name}').");
                        break;
                    }
                }
            }

            // ---- one fighting space ≥ 10 wide
            if ((t.allowedTypes & (RoomTypeMask.Combat | RoomTypeMask.Shaft | RoomTypeMask.Boss)) != 0)
            {
                // floor segments are separated only by holes, which are closed unless used, so measure the floor span.
                float floorSpan = W - 2f * wl;
                float widest = Mathf.Max(floorSpan, surfaces.Where(s => s.top > FloorTop + 0.01f).Select(s => s.Width).DefaultIfEmpty(0f).Max());
                if (widest < MinFightingFloor) issues.Add($"No flat fighting space ≥ {MinFightingFloor} wide.");
            }

            // ---- enemy spawns away from doors and out of drop lanes
            foreach (var sp in t.enemySpawnPoints.Where(sp => sp))
            {
                Vector2 p = root.InverseTransformPoint(sp.position);
                foreach (var d in t.doors)
                {
                    Rect o = t.OpeningOf(d);
                    bool side = d.side == Side.Left || d.side == Side.Right;
                    if (side && Vector2.Distance(o.center, p) < DoorSafeRadius)
                    {
                        issues.Add($"Enemy spawn '{sp.name}' is {Vector2.Distance(o.center, p):0.#} from door {Describe(d)} (min {DoorSafeRadius}).");
                        break;
                    }
                    if (d.side == Side.Up && p.x > o.xMin - 1f && p.x < o.xMax + 1f)
                    {
                        issues.Add($"Enemy spawn '{sp.name}' is in the drop lane of ceiling door {Describe(d)}.");
                        break;
                    }
                }
            }
            if (t.enemySpawnPoints.Count(sp => sp) < 2) issues.Add("Fewer than 2 enemy spawn points.");
            return issues;
        }

        private static string Describe(RoomTemplate2.Door d)
        {
            if (d.free) return $"{d.side}@({d.opening.x:0},{d.opening.y:0})";
            string slot = d.side is Side.Left or Side.Right ? new[] { "low", "mid", "high" }[d.slot] : new[] { "left", "center", "right" }[d.slot];
            return $"{d.side}@({d.cell.x},{d.cell.y}) {slot}";
        }

        /// <summary>BoxCollider2D rectangle in the room root's local space (works in edit mode / prefab contents).</summary>
        private static Rect LocalRect(Transform root, BoxCollider2D col)
        {
            Transform tf = col.transform;
            Vector2 c = root.InverseTransformPoint(tf.TransformPoint(col.offset));
            Vector3 scale = tf.lossyScale;
            Vector3 rootScale = root.lossyScale;
            var sz = new Vector2(col.size.x * Mathf.Abs(scale.x / rootScale.x), col.size.y * Mathf.Abs(scale.y / rootScale.y));
            return new Rect(c - sz * 0.5f, sz);
        }
    }
}
