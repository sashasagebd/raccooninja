using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Drag-and-drop spawn markers (Dec 1): while a hand room is open (prefab mode), drop an <c>Enemy_*</c> prefab from the
    /// Project window into the Scene view or the Hierarchy and it turns into an <see cref="EnemySpawnMarker"/> for that
    /// enemy, right where you dropped it: walkers get their feet snapped onto the tile line below (markers mark feet),
    /// flyers and ceiling-hangers keep the spot. It joins the set shown in the room's "Show in Scene" filter (A when it
    /// shows all sets), wave 1, and gets selected so you can change set, wave or chance in the Inspector. Undo removes it.
    /// </summary>
    [InitializeOnLoad]
    internal static class EnemyDropToMarker
    {
        private static bool queued;

        static EnemyDropToMarker() => EditorApplication.hierarchyChanged += OnHierarchyChanged;

        private static void OnHierarchyChanged()
        {
            if (queued || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!DroppedEnemies(out _)) return;
            queued = true;
            EditorApplication.delayCall += () => { queued = false; Convert(); }; // after the drop finishes
        }

        private static bool DroppedEnemies(out GameObject root)
        {
            root = null;
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null || !stage.prefabContentsRoot || !stage.prefabContentsRoot.GetComponent<HandRoom>()) return false;
            root = stage.prefabContentsRoot;
            // (the drag preview while you're still dragging is hidden: only real drops count)
            return root.GetComponentsInChildren<EnemyBase>(true).Any(e => e.gameObject.hideFlags == HideFlags.None);
        }

        private static void Convert()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !DroppedEnemies(out GameObject root)) return;
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            Transform points = root.transform.Find("Points");
            if (points == null)
            {
                points = new GameObject("Points").transform;
                points.SetParent(root.transform, false);
                Undo.RegisterCreatedObjectUndo(points.gameObject, "Enemy spawn marker");
            }
            int count = root.GetComponentsInChildren<EnemySpawnMarker>(true).Length;
            GameObject last = null;
            foreach (var e in root.GetComponentsInChildren<EnemyBase>(true))
            {
                if (e == null || e.gameObject.hideFlags != HideFlags.None) continue;
                var prefab = PrefabUtility.GetCorrespondingObjectFromOriginalSource(e.gameObject);
                if (prefab == null || !AssetDatabase.Contains(prefab))
                {
                    Debug.LogWarning($"{e.name} isn't from an enemy prefab: drag one from Assets/_Project/Prefabs instead. Left as is.");
                    continue;
                }

                // markers mark the enemy's feet (except flyers and ceiling-hangers, which mark the spot)
                Vector3 local = root.transform.InverseTransformPoint(e.transform.position);
                bool air = e.PreferredSpawn == SpawnSpot.Air || e.HangsFromCeiling;
                if (!air)
                {
                    local.y -= FeetToPivot(prefab);
                    float snapped = Mathf.Round(local.y);
                    if (Mathf.Abs(snapped - local.y) < 0.5f) local.y = snapped; // onto the tile line
                }
                local.z = 0f;

                var go = new GameObject($"EnemySpawn_{++count}_{prefab.name.Replace("Enemy_", "")}");
                go.transform.SetParent(points, false);
                go.transform.position = root.transform.TransformPoint(local);
                var marker = go.AddComponent<EnemySpawnMarker>();
                marker.enemy = prefab;
                marker.set = EnemySpawnMarker.GizmoSet ?? "A";
                marker.wave = 1;
                Undo.RegisterCreatedObjectUndo(go, "Enemy spawn marker");
                Undo.DestroyObjectImmediate(e.gameObject);
                last = go;
                Debug.Log($"Spawn marker for {prefab.name} (set {marker.SetName}, wave 1). Change set, wave or chance in the Inspector.");
            }
            if (last == null) return;
            Selection.activeGameObject = last;
            if (stage != null) EditorSceneManager.MarkSceneDirty(stage.scene);
        }

        /// <summary>Same as Room's: distance from the prefab's pivot down to its body collider's bottom.</summary>
        private static float FeetToPivot(GameObject prefab)
        {
            var col = prefab.GetComponent<BoxCollider2D>();
            float scaleY = Mathf.Abs(prefab.transform.localScale.y);
            return col ? (col.size.y * 0.5f - col.offset.y) * scaleY : 0.5f;
        }
    }
}
