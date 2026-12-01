using UnityEditor;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>*Raccooninja ▸ Dev ▸ …*: the save file (seen intro, Trash Tokens, unlocks).</summary>
    public static class SaveFileMenu
    {
        [MenuItem("Raccooninja/Dev/Delete Save File")]
        public static void Delete()
        {
            if (!EditorUtility.DisplayDialog("Delete save file",
                    $"Delete {SaveFile.FilePath}?\nThe next Play starts fresh (the cold open plays again).", "Delete", "Cancel")) return;
            SaveFile.Delete();
            Debug.Log("Save file deleted.");
        }

        [MenuItem("Raccooninja/Dev/Show Save File")]
        public static void Show()
        {
            if (System.IO.File.Exists(SaveFile.FilePath)) EditorUtility.RevealInFinder(SaveFile.FilePath);
            else Debug.Log($"No save file yet ({SaveFile.FilePath}).");
        }
    }
}
