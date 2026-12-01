using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Raccooninja ▸ Room Tools ▸ Room Pool (Dec 2026): every hand-made and mock-up room with an on/off switch for the room
    /// pool (the HandRoom's Shelved flag, inverted; for finished rooms the switch moves them into / out of Finished/Unused). Turn a whole area off, then bring rooms back one at a time. Floors are
    /// updated right away, and the generator skips shelved rooms anyway (<c>FloorGenerator.InPool</c>). Warns when no room
    /// left in the pool can be a start, exit, shop, … (the generator then uses any room for that slot).
    /// </summary>
    public class RoomPoolWindow : EditorWindow
    {
        private class Entry
        {
            public string path, name;
            public bool finished;
            public HandRoom hand;
            public RoomTemplate2 room;
        }

        private static readonly (RoomTypeMask mask, string label)[] Needed =
        {
            (RoomTypeMask.Start, "Start"), (RoomTypeMask.Combat, "Fight"), (RoomTypeMask.Exit, "Exit"),
            (RoomTypeMask.Treasure, "Treasure"), (RoomTypeMask.Challenge, "Challenge"), (RoomTypeMask.Shop, "Shop"),
            (RoomTypeMask.Bath, "Bath"),
        };

        private List<Entry> entries = new();
        private int area;
        private string search = "";
        private Vector2 scroll;

        [MenuItem("Raccooninja/Room Tools/Room Pool", priority = 3)]
        public static void Open() => GetWindow<RoomPoolWindow>("Room Pool").Reload();

        private void OnFocus() => Reload();

        private void Reload()
        {
            entries = new List<Entry>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", RoomTools.ExistingHandDirs))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                var hand = go.GetComponent<HandRoom>();
                var room = go.GetComponent<RoomTemplate2>();
                if (hand == null || room == null) continue;
                entries.Add(new Entry { path = path, name = Path.GetFileNameWithoutExtension(path), hand = hand, room = room,
                                        finished = RoomTools.IsFinishedPath(path) });
            }
            entries = entries.OrderBy(e => !e.finished).ThenBy(e => e.name).ToList();
            Repaint();
        }

        private IEnumerable<Entry> InArea() => entries.Where(e => e.hand && RoomTools.AreaOf(e.hand.biome) == RoomTools.Areas[area]);

        private void OnGUI()
        {
            area = GUILayout.Toolbar(area, RoomTools.Areas);
            var list = InArea().ToList();
            int on = list.Count(e => !e.hand.shelved);
            EditorGUILayout.LabelField($"In the pool: {on} of {list.Count} rooms", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("All off")) SetShelved(list, _ => true);
                if (GUILayout.Button("All on")) SetShelved(list, _ => false);
                // finished rooms keep their folder (Unused stays off); only the mock-ups go off
                if (GUILayout.Button(new GUIContent("Finished only", "Mock-ups off. Finished rooms stay as their folder says (Unused stays off).")))
                    SetShelved(list, e => e.finished ? e.hand.shelved : true);
                if (GUILayout.Button("Refresh", GUILayout.Width(70))) Reload();
            }

            // a slot with no room left that can fill it: the generator falls back to any room there
            var pool = list.Where(e => !e.hand.shelved && e.hand.baked).ToList();
            var missing = Needed.Where(n => !pool.Any(e => (e.room.allowedTypes & n.mask) != 0)).Select(n => n.label).ToList();
            if (pool.Count == 0)
                EditorGUILayout.HelpBox($"No baked {RoomTools.Areas[area]} room is in the pool: its floors can't be built.", MessageType.Error);
            else if (missing.Count > 0)
                EditorGUILayout.HelpBox($"No room in the pool can be: {string.Join(", ", missing)}. The generator uses any room " +
                                        "for those slots (the console says which).", MessageType.Warning);

            search = EditorGUILayout.TextField("Search", search);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            bool? lastFinished = null;
            foreach (var e in list)
            {
                if (!string.IsNullOrEmpty(search) && e.name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (lastFinished != e.finished)
                {
                    lastFinished = e.finished;
                    EditorGUILayout.Space(4);
                    EditorGUILayout.LabelField(e.finished ? "Finished" : "Mock-ups", EditorStyles.miniBoldLabel);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(e.finished && RoomTools.IsBossOnly(e.room))) // boss arenas: always off
                    {
                        bool inPool = EditorGUILayout.Toggle(!e.hand.shelved, GUILayout.Width(18));
                        if (inPool == e.hand.shelved) SetShelved(new List<Entry> { e }, _ => !inPool);
                    }
                    var label = new GUIContent(e.name, string.IsNullOrEmpty(e.room.idea) ? e.path : e.room.idea);
                    if (GUILayout.Button(label, EditorStyles.label, GUILayout.MinWidth(160)))
                    {
                        Selection.activeObject = e.room.gameObject;
                        EditorGUIUtility.PingObject(e.room.gameObject);
                    }
                    GUILayout.FlexibleSpace();
                    string types = e.room.allowedTypes == RoomTypeMask.All ? "any" : e.room.allowedTypes.ToString();
                    GUILayout.Label(e.hand.baked ? types : types + "  (not baked)", EditorStyles.miniLabel);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// Take rooms out of the pool or put them back. Mock-ups: their Shelved flag. Finished rooms (Dec 2026): the folder
        /// decides, so they move into <c>Finished/Unused</c> or back out of it (to Side for side rooms) and
        /// <see cref="FinishedRoomSync"/> sets the flag. Boss arenas never change. Floors are updated right away.
        /// </summary>
        private void SetShelved(List<Entry> list, System.Func<Entry, bool> shelved)
        {
            var changed = list.Where(e => e.hand && e.hand.shelved != shelved(e) && !(e.finished && RoomTools.IsBossOnly(e.room)))
                              .ToList();
            if (changed.Count == 0) return;
            var mocks = changed.Where(e => !e.finished).ToList();
            Undo.RecordObjects(mocks.Select(e => (Object)e.hand).ToArray(), "Room pool");
            foreach (var e in mocks)
            {
                e.hand.shelved = shelved(e);
                EditorUtility.SetDirty(e.hand);
            }
            foreach (var e in changed.Where(e => e.finished))
                RoomTools.MoveRoom(e.path, shelved(e) ? RoomTools.UnusedDir(e.hand.biome) : RoomTools.InUseDirFor(e.room, e.hand.biome));
            AssetDatabase.SaveAssets();
            FinishedRoomSync.Sync(log: false); // finished rooms: shelved from their new folder
            foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig", new[] { GreyboxSetup.FloorDir }))
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (f == null) continue;
                RoomTools.AddHandRoomsTo(f); // drops shelved rooms, adds baked unshelved ones to the floors that want them
                EditorUtility.SetDirty(f);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Room pool: {changed.Count} room(s) {(shelved(changed[0]) ? "taken out" : "put back")}" +
                      (changed.Any(e => e.finished) ? " (finished rooms moved into / out of Finished/Unused)." : "."));
            Reload();
        }
    }
}
