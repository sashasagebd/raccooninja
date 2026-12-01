using UnityEditor;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Fixed path (Dec 2026): keeps <see cref="RoomTemplate2.finished"/> in step with the room's folder
    /// (<c>Rooms/&lt;area&gt;/Finished</c> = finished, <c>/Mockups</c> = not), so moving a room between folders is all it
    /// takes. Runs every time you press Play, and from <i>Room Tools ▸ Mark Finished Rooms</i>.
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
            int changed = 0, finished = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", RoomTools.ExistingHandDirs))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var room = AssetDatabase.LoadAssetAtPath<RoomTemplate2>(path);
                if (room == null) continue;
                bool want = path.Contains("/Finished/") || path.StartsWith(RoomTools.OldHandDir + "/");
                if (want) finished++;
                if (room.finished == want) continue;
                room.finished = want;
                PrefabUtility.SavePrefabAsset(room.gameObject);
                changed++;
            }
            if (log || changed > 0)
                Debug.Log($"Finished rooms: {finished} (updated {changed} from their folders).");
        }
    }
}
