using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>Inspector + Scene view controls for hand-made rooms: door toggles, Bake &amp; Validate, Play This Room.</summary>
    [CustomEditor(typeof(HandRoom))]
    public class HandRoomEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var hand = (HandRoom)target;
            var room = hand.GetComponent<RoomTemplate2>();

            // What exactly is selected? (Bake only works on the room file, not a copy in a running test.)
            string path = AssetPath(hand);
            if (EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("This is a copy of the room inside the running test. Stop Play mode (the ▶ button) and " +
                                        "open the room file to edit and bake it.", MessageType.Warning);
                string src = SourcePath(hand);
                if (!string.IsNullOrEmpty(src)) EditorGUILayout.LabelField("Room file", src);
                return;
            }
            if (string.IsNullOrEmpty(path))
            {
                string src = SourcePath(hand);
                EditorGUILayout.HelpBox("This is a copy of the room in a scene. Edit the room file instead.", MessageType.Warning);
                if (!string.IsNullOrEmpty(src) && GUILayout.Button("Open the room file", GUILayout.Height(26)))
                    AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<GameObject>(src));
                return;
            }
            EditorGUILayout.LabelField("Editing", path, EditorStyles.boldLabel);
            if (RoomTools.LastBakeTime.TryGetValue(path, out var when))
                EditorGUILayout.LabelField("Last baked", when.ToString("HH:mm:ss"));
            else EditorGUILayout.LabelField("Last baked", "not since Unity opened");

            EditorGUILayout.HelpBox(
                "1. In the Tile Palette pick \"Raccooninja Rooms\" and the layer to paint (Solid: walls, floors, platforms, " +
                "mushrooms, pogo orbs, jump-through planks, spike traps · Ropes: ropes (they can overlap other tiles) · Hazards: thorns, sap, wind (up/down/left/right) · Decor: looks only · LockSpikes: spikes that pop up while the room is " +
                "locked for a fight and retract when it's cleared; paint them anywhere, even in doorways).\n" +
                "2. With the Move tool (W) active, click the door boxes in the Scene view to turn doors on (green) or off (grey); while a paint brush is active they're just markers, so you can paint over doorways. Yellow = door you can't " +
                "reach from inside (fine for ceiling entries).\n" +
                "3. Bake & Validate, then Play This Room.", MessageType.Info);

            if (GUILayout.Button(new GUIContent("Add free pogo orb",
                    "A pogo orb you can put anywhere, e.g. the exact middle of an even-width room (a painted orb tile is always " +
                    "centered in its tile). It's added at the room's center line: move it with W (hold Ctrl to step by whole " +
                    "tiles and stay on the line). Bake doesn't touch it.")))
                AddFreePogoOrb(hand, room);

            EditorGUI.BeginChangeCheck();
            var biome = (RoomBiome)EditorGUILayout.EnumPopup("Biome (which floors)", hand.biome);
            string idea = EditorGUILayout.TextField(new GUIContent("Idea", "One sentence: the room's one idea. A floor avoids repeating ideas."), room.idea);
            float weight = EditorGUILayout.Slider(new GUIContent("Weight", "How often the generator picks it (placeholders are 1)."), room.weight, 0.1f, 10f);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObjects(new Object[] { hand, room }, "Room settings");
                hand.biome = biome;
                room.idea = idea;
                room.weight = weight;
                EditorUtility.SetDirty(hand);
                EditorUtility.SetDirty(room);
            }
            bool shelved = EditorGUILayout.Toggle(new GUIContent("Shelved",
                "Keep the room in the project but leave it off every floor. Untick to put it back in the rotation."), hand.shelved);
            if (shelved != hand.shelved)
            {
                Undo.RecordObject(hand, "Shelve room");
                hand.shelved = shelved;
                EditorUtility.SetDirty(hand);
                // editing the prefab asset directly: update the floors now (in prefab mode it applies on the next Bake)
                if (PrefabStageUtility.GetCurrentPrefabStage() == null && EditorUtility.IsPersistent(hand))
                    RoomTools.Register(room, hand.biome);
            }
            if (hand.shelved) EditorGUILayout.HelpBox("Shelved: not used on any floor." +
                (PrefabStageUtility.GetCurrentPrefabStage() != null ? " (Bake & Validate to apply.)" : ""), MessageType.Info);
            EditorGUILayout.LabelField("Size", $"{room.SizeInUnits.x}×{room.SizeInUnits.y} tiles");
            DoorList(hand, room);
            EnemySection(hand, room);
            bool guides = EditorGUILayout.Toggle(new GUIContent("Show guides", "Blue overlays: drop lanes under ceiling doors, keep-clear over floor holes."), hand.showGuides);
            if (guides != hand.showGuides)
            {
                Undo.RecordObject(hand, "Show guides");
                hand.showGuides = guides;
                EditorUtility.SetDirty(hand);
                SceneView.RepaintAll();
            }

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(path)))
            {
                if (GUILayout.Button("Bake & Validate", GUILayout.Height(30)))
                {
                    var stage = PrefabStageUtility.GetCurrentPrefabStage();
                    if (stage != null && stage.prefabContentsRoot == hand.gameObject) RoomTools.Bake(hand.gameObject, path, saveFromStage: true);
                    else RoomTools.BakeAsset(path);
                }
                if (GUILayout.Button("Play This Room", GUILayout.Height(30))) RoomTools.PlayRoom(path);
            }

            if (!string.IsNullOrEmpty(path) && RoomTools.LastIssues.TryGetValue(path, out var issues))
            {
                if (issues.Count == 0) EditorGUILayout.HelpBox("Last bake: passes the room design guide.", MessageType.None);
                else EditorGUILayout.HelpBox("Last bake:\n• " + string.Join("\n• ", issues), MessageType.Warning);
            }
            else if (!hand.baked) EditorGUILayout.HelpBox("Not baked yet: the generator won't use it until you Bake & Validate.", MessageType.Warning);

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("solid"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("hazards"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("decor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("lockSpikes"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ropes"));
            serializedObject.ApplyModifiedProperties();
        }

        private static bool enemiesFoldout = true;

        /// <summary>Room enemy types + hand-placed spawn markers.</summary>
        private static void EnemySection(HandRoom hand, RoomTemplate2 room)
        {
            var markers = hand.GetComponentsInChildren<EnemySpawnMarker>(true);
            enemiesFoldout = EditorGUILayout.Foldout(enemiesFoldout,
                $"Enemies ({(room.enemyTypes.Count(e => e) == 0 ? "floor's usual types" : room.enemyTypes.Count(e => e) + " chosen types")}, {markers.Length} spawn markers)", true);
            if (!enemiesFoldout) return;
            EditorGUI.indentLevel++;
            var so = new SerializedObject(room);
            EditorGUILayout.PropertyField(so.FindProperty("enemyTypes"),
                new GUIContent("Enemy types", "Only these spawn here (the amount still comes from the floor's scaling). Empty = the floor's usual enemies. Drag enemy prefabs from Assets/_Project/Prefabs."), true);
            so.ApplyModifiedProperties();

            // encounter sets: each fight picks one set the floor has unlocked every enemy of, and spawns it wave by wave
            var sets = markers.GroupBy(m => m.SetName).OrderBy(g => g.Key).ToList();
            var floors = FloorsUsing(room);
            if (sets.Count > 0)
            {
                string[] filterNames = new[] { "All sets" }.Concat(sets.Select(g => "Set " + g.Key)).ToArray();
                int current = EnemySpawnMarker.GizmoSet == null ? 0 : Mathf.Max(0, sets.FindIndex(g => g.Key == EnemySpawnMarker.GizmoSet) + 1);
                int chosen = EditorGUILayout.Popup(new GUIContent("Show in Scene", "Draw only this set's markers brightly."), current, filterNames);
                if (chosen != current)
                {
                    EnemySpawnMarker.GizmoSet = chosen == 0 ? null : sets[chosen - 1].Key;
                    SceneView.RepaintAll();
                }
            }
            foreach (var set in sets)
            {
                var prev = GUI.color;
                GUI.color = Color.Lerp(Color.white, EnemySpawnMarker.ColorOf(set.Key), 0.5f);
                var ok = floors.Where(f => set.All(m => m.enemy == null || Unlocked(f, m.enemy))).Select(f => f.name).ToList();
                EditorGUILayout.LabelField($"Set {set.Key}", floors.Count == 0 ? "(room isn't on any floor)" :
                    ok.Count == 0 ? "on no floor: an enemy isn't unlocked anywhere this room is used" : "floors: " + string.Join(", ", ok),
                    EditorStyles.boldLabel);
                GUI.color = prev;
                foreach (var wave in set.GroupBy(m => Mathf.Max(1, m.wave)).OrderBy(g => g.Key))
                foreach (var m in wave)
                {
                    EditorGUILayout.BeginHorizontal();
                    string what = $"wave {wave.Key} · " + (m.enemy ? m.enemy.name.Replace("Enemy_", "") : "any") +
                                  (m.chance < 1f ? $" · {m.chance:P0}" : "") + (m.elite ? " · elite" : "");
                    EditorGUILayout.LabelField(m.name, what);
                    if (GUILayout.Button("Select", GUILayout.Width(60))) Selection.activeGameObject = m.gameObject;
                    EditorGUILayout.EndHorizontal();
                }
            }
            if (GUILayout.Button("Add enemy spawn"))
            {
                Transform points = hand.transform.Find("Points");
                if (points == null)
                {
                    points = new GameObject("Points").transform;
                    points.SetParent(hand.transform, false);
                    Undo.RegisterCreatedObjectUndo(points.gameObject, "Add enemy spawn");
                }
                var go = new GameObject($"EnemySpawn_{markers.Length + 1}");
                go.transform.SetParent(points, false);
                go.transform.localPosition = new Vector3(room.SizeInUnits.x * 0.5f, 1f, 0f); // on the floor, mid-room
                go.AddComponent<EnemySpawnMarker>();
                Undo.RegisterCreatedObjectUndo(go, "Add enemy spawn");
                Selection.activeGameObject = go; // move it with the Move tool (W), set enemy/chance in the Inspector
            }
            EditorGUILayout.HelpBox("Encounter sets: give each marker a Set (A, B, C…) and a Wave (1–3). Each fight picks one set " +
                                    "whose enemies the floor has unlocked and spawns exactly that; the next wave comes when the " +
                                    "current one is down to one enemy. No usable set: the floor's random fill. Put the marker's " +
                                    "center where the enemy's feet go (on a floor or platform).\n" +
                                    "Quicker: drag an Enemy_ prefab from Assets/_Project/Prefabs into the Scene view. It becomes " +
                                    "a marker for that enemy (feet snapped to the tile line), in the set picked in \"Show in " +
                                    "Scene\" (A when showing all), wave 1.", MessageType.None);
            EditorGUI.indentLevel--;
        }

        /// <summary>
        /// A free-placed pogo orb (Nov 30): the same trigger, Pogoable and PogoOrb as a baked orb tile, plus its sprite, as
        /// one object under "Props" (outside "Baked", so baking keeps it). Room mirroring flips it with the room.
        /// </summary>
        private static void AddFreePogoOrb(HandRoom hand, RoomTemplate2 room)
        {
            Transform props = hand.transform.Find("Props");
            if (props == null)
            {
                props = new GameObject("Props").transform;
                props.SetParent(hand.transform, false);
                Undo.RegisterCreatedObjectUndo(props.gameObject, "Add free pogo orb");
            }
            int n = props.GetComponentsInChildren<PogoOrb>(true).Length + 1;
            var go = new GameObject($"FreePogoOrb_{n}") { layer = LayerMask.NameToLayer("EnemyAttack") };
            go.transform.SetParent(props, false);
            go.transform.localPosition = new Vector3(room.SizeInUnits.x * 0.5f, Mathf.Round(room.SizeInUnits.y * 0.5f) + 0.5f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 0.8f);
            go.AddComponent<Pogoable>();
            go.AddComponent<PogoOrb>();
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GreyboxSetup.LoadLevelSprite("Assets/_Project/Art/Canopy/Tiles/Room_PogoOrb.png", true); // same import as the tile
            sr.sortingOrder = 1;
            Undo.RegisterCreatedObjectUndo(go, "Add free pogo orb");
            Selection.activeGameObject = go;
        }

        /// <summary>The floors whose room list has this room (cached per inspector repaint is fine: few assets).</summary>
        private static List<FloorConfig> FloorsUsing(RoomTemplate2 room)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(room);
            var asset = source != null ? source : room;
            string path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path) && PrefabStageUtility.GetPrefabStage(room.gameObject) is var stage && stage != null)
                path = stage.assetPath;
            var result = new List<FloorConfig>();
            foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig"))
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (f && f.v2Templates.Concat(f.v2OutsideTemplates).Any(t => t && AssetDatabase.GetAssetPath(t) == path)) result.Add(f);
            }
            return result.OrderBy(f => f.name).ToList();
        }

        private static bool Unlocked(FloorConfig f, GameObject enemy)
        {
            var all = f.enemyPrefabs.Concat(f.outsideEnemyPrefabs).Where(e => e).ToList();
            return all.Count == 0 || all.Contains(enemy);
        }

        private static bool doorsFoldout = true;

        /// <summary>Every door spot with a checkbox (works without clicking in the Scene view).</summary>
        private static void DoorList(HandRoom hand, RoomTemplate2 room)
        {
            int on = hand.doorMarkers.Count(m => m && m.isDoor);
            doorsFoldout = EditorGUILayout.Foldout(doorsFoldout, $"Doors ({on} on of {hand.doorMarkers.Count(m => m)} spots)", true);
            if (!doorsFoldout) return;
            EditorGUI.indentLevel++;
            foreach (Side side in new[] { Side.Left, Side.Right, Side.Up, Side.Down })
            {
                var list = hand.doorMarkers.Where(m => m && m.side == side)
                    .OrderBy(m => side is Side.Left or Side.Right ? m.Opening(room.sizeInCells).y : m.Opening(room.sizeInCells).x).ToList();
                if (list.Count == 0) continue;
                string wall = side switch { Side.Left => "Left wall", Side.Right => "Right wall", Side.Up => "Ceiling", _ => "Floor" };
                EditorGUILayout.LabelField(wall, EditorStyles.miniBoldLabel);
                foreach (var m in list)
                {
                    Rect o = m.Opening(room.sizeInCells);
                    string where = side is Side.Left or Side.Right ? $"{o.y:0} tiles up" : $"{o.x:0} tiles from the left";
                    EditorGUILayout.BeginHorizontal();
                    bool door = EditorGUILayout.ToggleLeft(where, m.isDoor, GUILayout.Width(130));
                    using (new EditorGUI.DisabledScope(!m.isDoor))
                    {
                        bool reach = EditorGUILayout.ToggleLeft(new GUIContent("reachable", "Can the player get to this door from inside the room?"), m.reachable, GUILayout.Width(80));
                        if (reach != m.reachable) { Undo.RecordObject(m, "Door reachable"); m.reachable = reach; if (reach) m.needs = MoveNeed.None; Changed(hand, m); }
                        bool items = EditorGUILayout.ToggleLeft(new GUIContent("with items", "Reachable only with a movement item " +
                            "or a clever pogo. Only secret rooms are led through it (never the exit path or a required room)."),
                            m.needs != MoveNeed.None, GUILayout.Width(80));
                        if (items != (m.needs != MoveNeed.None))
                        {
                            Undo.RecordObject(m, "Door reachable with items");
                            m.needs = items ? MoveNeeds.AnyItem : MoveNeed.None;
                            if (items) m.reachable = false;
                            Changed(hand, m);
                        }
                    }
                    EditorGUILayout.EndHorizontal();
                    if (door != m.isDoor) { Undo.RecordObjects(new Object[] { m, hand }, "Toggle door"); m.isDoor = door; Changed(hand, m); }
                }
            }
            EditorGUI.indentLevel--;
        }

        private static void Changed(HandRoom hand, DoorMarker m)
        {
            hand.baked = false;
            EditorUtility.SetDirty(m);
            EditorUtility.SetDirty(hand);
            SceneView.RepaintAll();
        }

        /// <summary>Clickable door boxes in the Scene view.</summary>
        private void OnSceneGUI()
        {
            var hand = (HandRoom)target;
            var room = hand.GetComponent<RoomTemplate2>();
            // While a Tile Palette tool (brush, eraser, fill…) is active, don't make the door boxes clickable:
            // otherwise painting over a doorway toggles the door instead of placing the tile.
            var tool = UnityEditor.EditorTools.ToolManager.activeToolType;
            bool painting = tool != null && typeof(UnityEditor.Tilemaps.TilemapEditorTool).IsAssignableFrom(tool);
            foreach (var m in hand.doorMarkers)
            {
                if (m == null) continue;
                Rect o = m.Opening(room.sizeInCells);
                Vector3 c = hand.transform.TransformPoint(o.center);
                float size = Mathf.Max(o.width, o.height) * 0.5f;
                Handles.color = m.isDoor ? Color.green : new Color(0.8f, 0.8f, 0.8f, 0.8f);
                if (painting)
                {
                    Handles.RectangleHandleCap(0, c, Quaternion.identity, size, EventType.Repaint);
                    continue;
                }
                if (Handles.Button(c, Quaternion.identity, size, size, Handles.RectangleHandleCap))
                {
                    Undo.RecordObjects(new Object[] { m, hand }, "Toggle door");
                    m.isDoor = !m.isDoor;
                    hand.baked = false;
                    EditorUtility.SetDirty(m);
                    EditorUtility.SetDirty(hand);
                }
                Handles.Label(c + Vector3.up * (size + 0.3f), m.isDoor ? "door" : "", EditorStyles.miniBoldLabel);
            }
        }

        /// <summary>The room file a scene copy came from (or "").</summary>
        private static string SourcePath(HandRoom hand)
        {
            var src = PrefabUtility.GetCorrespondingObjectFromSource(hand.gameObject);
            if (src) return AssetDatabase.GetAssetPath(src);
            // a runtime copy made by RoomTester isn't linked; find it by name
            string name = hand.gameObject.name.Replace("(Clone)", "").Trim();
            foreach (string dir in RoomTools.HandDirs) // subfolders too (Finished/Side, Finished/Unused)
            {
                if (!System.IO.Directory.Exists(dir)) continue;
                var hits = System.IO.Directory.GetFiles(dir, name + ".prefab", System.IO.SearchOption.AllDirectories);
                if (hits.Length > 0) return hits[0].Replace('\\', '/');
            }
            return "";
        }

        private static string AssetPath(HandRoom hand)
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot == hand.gameObject) return stage.assetPath;
            return AssetDatabase.GetAssetPath(hand.gameObject);
        }
    }

    /// <summary>The New V2 Room dialog.</summary>
    public class NewRoomWindow : EditorWindow
    {
        private string roomName = "Canopy_Hand_01";
        private int sizeIndex;
        private Vector2Int customTiles = new(20, 30);
        private RoomBiome biome = RoomBiome.Canopy;
        private string idea = "";
        // cells for grid rooms; tiles (x100) mark the free-size presets
        private static readonly Vector2Int[] Sizes = { new(1, 1), new(-12, -16), new(-24, -8), new(2, 1), new(1, 2), new(1, 3), new(2, 2), new(-16, -24), new(-16, -48), new(-1, -1) };
        private static readonly string[] SizeNames =
        {
            "1×1 Pocket (24×16)", "½ Narrow pocket (12×16) · V3 only", "½ Low pocket (24×8) · V3 only", "2×1 Hall (48×16)", "1×2 Short shaft (24×32)", "1×3 Deep shaft (24×48)", "2×2 Arena (48×32)",
            "Tall pocket (16×24) · V3 only", "Tall shaft (16×48) · V3 only", "Custom size… · V3 only",
        };

        public static void Open()
        {
            var w = GetWindow<NewRoomWindow>(true, "New V2 Room");
            w.minSize = new Vector2(380, 220);
        }

        private void OnGUI()
        {
            roomName = EditorGUILayout.TextField("Name", roomName);
            sizeIndex = EditorGUILayout.Popup("Size", sizeIndex, SizeNames);
            Vector2Int pick = Sizes[sizeIndex];
            if (pick == new Vector2Int(-1, -1))
            {
                customTiles = EditorGUILayout.Vector2IntField("Size in tiles", customTiles);
                customTiles = Vector2Int.Max(customTiles, new Vector2Int(10, 8)); // 8 high: a side door is 3.5 tall
            }
            if (pick.x < 0) EditorGUILayout.HelpBox("Free-size rooms only appear on floors using Generation V3 (corridors).", MessageType.None);
            biome = (RoomBiome)EditorGUILayout.EnumPopup("Biome", biome);
            idea = EditorGUILayout.TextField(new GUIContent("Idea", "One sentence, e.g. \"thorn pit with two pogo targets\""), idea);
            EditorGUILayout.HelpBox("Start with 1×1 pockets. Write the idea first; if it doesn't fit in one sentence, the room is doing too much.", MessageType.None);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(roomName)))
                if (GUILayout.Button("Create and open", GUILayout.Height(28)))
                {
                    string safe = string.Concat(roomName.Trim().Select(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_'));
                    Vector2Int tiles = pick == new Vector2Int(-1, -1) ? customTiles : pick.x < 0 ? -pick : Vector2Int.zero;
                    Vector2Int cells = pick.x > 0 ? pick : Vector2Int.one;
                    if (RoomTools.CreateRoom(safe, cells, biome, idea, tiles) != null) Close();
                }
        }
    }
}
