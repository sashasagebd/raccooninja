using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Builds the layered parallax backgrounds (<see cref="BiomeBackground"/>) from the generated layer PNGs
    /// (Tools/Art/Backgrounds/canopy_background.py) and assigns them to the floors.
    /// </summary>
    public static class BackgroundSetup
    {
        private const string CanopyArt = "Assets/_Project/Art/Canopy/Backgrounds";
        private const string DataDir = "Assets/_Project/Data/Backgrounds";
        private const string FloorDir = "Assets/_Project/Data/Floors";

        [MenuItem("Raccooninja/Build Canopy Background")]
        public static void BuildCanopyMenu()
        {
            var bg = Canopy();
            if (!bg)
            {
                Debug.LogError($"No Canopy background art in {CanopyArt}. Run Tools/Art/Backgrounds/canopy_background.py first.");
                return;
            }
            int n = 0;
            for (int i = 1; i <= 3; i++)
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>($"{FloorDir}/Floor_{i}.asset");
                if (!f) continue;
                f.background = bg;
                EditorUtility.SetDirty(f);
                n++;
            }
            AssetDatabase.SaveAssets();
            Selection.activeObject = bg;
            Debug.Log($"Built {AssetDatabase.GetAssetPath(bg)} ({bg.layers.Count} layers) and set it on {n} Canopy floors.");
        }

        /// <summary>Creates or refreshes the Canopy background asset. Null if the layer art is missing.</summary>
        public static BiomeBackground Canopy()
        {
            Sprite S(string n) => File.Exists($"{CanopyArt}/CanopyBG_{n}.png")
                ? GreyboxSetup.LoadLevelSprite($"{CanopyArt}/CanopyBG_{n}.png", true) : null;
            var sky = S("Sky");
            if (!sky) return null;

            if (!AssetDatabase.IsValidFolder(DataDir)) AssetDatabase.CreateFolder("Assets/_Project/Data", "Backgrounds");
            string path = $"{DataDir}/Background_Canopy.asset";
            var bg = AssetDatabase.LoadAssetAtPath<BiomeBackground>(path);
            if (!bg)
            {
                bg = ScriptableObject.CreateInstance<BiomeBackground>();
                AssetDatabase.CreateAsset(bg, path);
            }

            bg.clearColor = new Color32(0x65, 0x96, 0x7a, 0xff);
            bg.hideRoomBackdrops = true;
            bg.layers = new List<BiomeBackground.Layer>
            {
                new() { name = "Sky", sprite = sky, fitToView = true, parallax = Vector2.zero, sortingOrder = -100 },
                new() { name = "Far", sprite = S("Far"), parallax = new(0.1f, 0.08f), sortingOrder = -90 },
                new() { name = "Mid", sprite = S("Mid"), parallax = new(0.3f, 0.25f), sortingOrder = -80 },
                new() { name = "Shafts", sprite = S("Shafts"), parallax = new(0.45f, 0.4f), sortingOrder = -75,
                        drift = new(0.15f, 0f), pulse = 0.35f, pulseSpeed = 0.15f },
                new() { name = "Near", sprite = S("Near"), parallax = new(0.6f, 0.55f), sortingOrder = -70 },
                new() { name = "Front", sprite = S("Front"), parallax = new(1.3f, 1.3f), sortingOrder = 100,
                        tint = new Color(1f, 1f, 1f, 0.9f) },
            };
            bg.layers.RemoveAll(l => !l.sprite);
            EditorUtility.SetDirty(bg);
            return bg;
        }
    }
}
