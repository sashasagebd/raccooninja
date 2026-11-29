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
                "mushrooms, pogo orbs, ropes, jump-through planks · Hazards: thorns, sap · Decor: looks only · LockSpikes: spikes that pop up while the room is " +
                "locked for a fight and retract when it's cleared; paint them anywhere, even in doorways).\n" +
                "2. With the Move tool (W) active, click the door boxes in the Scene view to turn doors on (green) or off (grey); while a paint brush is active they're just markers, so you can paint over doorways. Yellow = door you can't " +
                "reach from inside (fine for ceiling entries).\n" +
                "3. Bake & Validate, then Play This Room.", MessageType.Info);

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
            EditorGUILayout.LabelField("Size", $"{room.sizeInCells.x}×{room.sizeInCells.y} cells ({room.SizeInUnits.x}×{room.SizeInUnits.y} units)");
            EditorGUILayout.LabelField("Doors on", hand.doorMarkers.Count(m => m && m.isDoor).ToString());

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
            serializedObject.ApplyModifiedProperties();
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
            string guess = $"{RoomTools.HandDir}/{name}.prefab";
            return System.IO.File.Exists(guess) ? guess : "";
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
        private RoomBiome biome = RoomBiome.Canopy;
        private string idea = "";
        private static readonly Vector2Int[] Sizes = { new(1, 1), new(2, 1), new(1, 2), new(1, 3), new(2, 2) };
        private static readonly string[] SizeNames =
        {
            "1×1 Pocket (24×16)", "2×1 Hall (48×16)", "1×2 Short shaft (24×32)", "1×3 Deep shaft (24×48)", "2×2 Arena (48×32)",
        };

        public static void Open()
        {
            var w = GetWindow<NewRoomWindow>(true, "New V2 Room");
            w.minSize = new Vector2(360, 190);
        }

        private void OnGUI()
        {
            roomName = EditorGUILayout.TextField("Name", roomName);
            sizeIndex = EditorGUILayout.Popup("Size", sizeIndex, SizeNames);
            biome = (RoomBiome)EditorGUILayout.EnumPopup("Biome", biome);
            idea = EditorGUILayout.TextField(new GUIContent("Idea", "One sentence, e.g. \"thorn pit with two pogo targets\""), idea);
            EditorGUILayout.HelpBox("Start with 1×1 pockets. Write the idea first; if it doesn't fit in one sentence, the room is doing too much.", MessageType.None);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(roomName)))
                if (GUILayout.Button("Create and open", GUILayout.Height(28)))
                {
                    string safe = string.Concat(roomName.Trim().Select(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_'));
                    if (RoomTools.CreateRoom(safe, Sizes[sizeIndex], biome, idea) != null) Close();
                }
        }
    }
}
