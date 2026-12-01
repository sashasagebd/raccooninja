using UnityEditor;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Fixed path (Dec 2026): keeps rooms in step with their folder, so moving a room between folders is all it takes.
    /// <list type="bullet">
    /// <item><see cref="RoomTemplate2.finished"/>: <c>Rooms/&lt;area&gt;/Finished</c> (and its subfolders) = finished,
    /// <c>/Mockups</c> = not.</item>
    /// <item><see cref="HandRoom.shelved"/> for finished rooms: <c>Finished/Unused</c> = shelved (off every floor), anywhere
    /// else under Finished = in the pool. Boss arenas stay shelved (the boss floors use them directly). Mock-ups keep
    /// their checkbox (the Room Pool window).</item>
    /// </list>
    /// Runs every time you press Play, and from <i>Room Tools ▸ Mark Finished Rooms</i>.
    /// </summary>
    [InitializeOnLoad]
    internal static class FinishedRoomSync
    {
        static FinishedRoomSync() => EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.ExitingEditMode) Sync(log: false);
        };

        [MenuItem("Raccooninja/Room Tools/Mark Finished Rooms", priority = 21)]
        private static void SyncFromMenu() => Sync(log: true);

        public static void Sync(bool log)
        {
            int changed = 0, finished = 0, unused = 0, shelfChanged = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", RoomTools.ExistingHandDirs))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var room = AssetDatabase.LoadAssetAtPath<RoomTemplate2>(path);
                if (room == null) continue;
                bool want = RoomTools.IsFinishedPath(path);
                bool dirty = false;
                if (want) finished++;
                if (room.finished != want) { room.finished = want; dirty = true; changed++; }
                var hand = room.GetComponent<HandRoom>();
                if (want && hand != null)
                {
                    bool shelve = RoomTools.IsUnusedPath(path) || RoomTools.IsBossOnly(room);
                    if (RoomTools.IsUnusedPath(path)) unused++;
                    if (hand.shelved != shelve) { hand.shelved = shelve; dirty = true; shelfChanged++; }
                }
                if (dirty) PrefabUtility.SavePrefabAsset(room.gameObject);
            }
            if (shelfChanged > 0 || changed > 0)
            {
                // put rooms on / take them off the floors (and drop references to rooms deleted since)
                foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig", new[] { GreyboxSetup.FloorDir }))
                {
                    var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                    if (f == null) continue;
                    f.v2Templates.RemoveAll(t => t == null);
                    f.v2OutsideTemplates.RemoveAll(t => t == null);
                    RoomTools.AddHandRoomsTo(f);
                    EditorUtility.SetDirty(f);
                }
                AssetDatabase.SaveAssets();
            }
            if (log || changed > 0 || shelfChanged > 0)
                Debug.Log($"Finished rooms: {finished}, {unused} of them in Unused (updated {changed} finished flag(s) and " +
                          $"{shelfChanged} shelved flag(s) from their folders).");
        }
    }
}
