using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Builds the layered parallax backgrounds (<see cref="BiomeBackground"/>) from the generated layer PNGs
    /// (Tools/Art/Backgrounds/canopy_background.py, deep_backgrounds.py) and assigns them to the floors.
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
        public static BiomeBackground Canopy() => Build("Canopy", CanopyArt, "CanopyBG", new Color32(0x65, 0x96, 0x7a, 0xff),
            shaftsDrift: new(0.15f, 0f), shaftsPulse: 0.35f);

        // ================================================================== Trunk + Roots (Dec 2)

        private const string TrunkArt = "Assets/_Project/Art/Trunk/Backgrounds";
        private const string RootsArt = "Assets/_Project/Art/Roots/Backgrounds";

        /// <summary>The Trunk's hollow (amber light from above, a wood wall, dust motes drifting up). Null if the art is missing.</summary>
        public static BiomeBackground Trunk() => Build("Trunk", TrunkArt, "TrunkBG", new Color32(0x3a, 0x23, 0x11, 0xff),
            shaftsDrift: new(0.05f, 0.25f), shaftsPulse: 0.2f);

        /// <summary>The Roots (indigo dark, root curtains, buried junk, glowing spores). Null if the art is missing.</summary>
        public static BiomeBackground Roots() => Build("Roots", RootsArt, "RootsBG", new Color32(0x0f, 0x0d, 0x1f, 0xff),
            shaftsDrift: new(0.12f, 0.18f), shaftsPulse: 0.45f);

        /// <summary>
        /// Builds the Trunk and Roots backgrounds (Tools/Art/Backgrounds/deep_backgrounds.py) and sets them on their floors:
        /// Trunk = Floor_4–6_Trunk + Floor_Boss2 (the Termite Queen), Roots = Floor_7–9_Roots + Floor_Boss3 (Old Brock).
        /// </summary>
        [MenuItem("Raccooninja/Build Trunk + Roots Backgrounds")]
        public static void BuildDeepMenu()
        {
            var trunk = Trunk();
            var roots = Roots();
            if (!trunk && !roots)
            {
                Debug.LogError("No Trunk/Roots background art. Run Tools/Art/Backgrounds/deep_backgrounds.py first.");
                return;
            }
            int n = 0;
            void SetOn(string floor, BiomeBackground bg)
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>($"{FloorDir}/{floor}.asset");
                if (!f || !bg) return;
                f.background = bg;
                EditorUtility.SetDirty(f);
                n++;
            }
            foreach (string f in new[] { "Floor_4_Trunk", "Floor_5_Trunk", "Floor_6_Trunk", "Floor_Boss2" }) SetOn(f, trunk);
            foreach (string f in new[] { "Floor_7_Roots", "Floor_8_Roots", "Floor_9_Roots", "Floor_Boss3" }) SetOn(f, roots);
            AssetDatabase.SaveAssets();
            Debug.Log($"Built the Trunk and Roots backgrounds and set them on {n} floors.");
        }

        /// <summary>Creates or refreshes Background_&lt;biome&gt; from &lt;prefix&gt;_Sky/Far/Mid/Shafts/Near/Front.png. Null if
        /// there's no sky layer.</summary>
        private static BiomeBackground Build(string biome, string dir, string prefix, Color clear, Vector2 shaftsDrift, float shaftsPulse)
        {
            Sprite S(string n) => File.Exists($"{dir}/{prefix}_{n}.png")
                ? GreyboxSetup.LoadLevelSprite($"{dir}/{prefix}_{n}.png", true) : null;
            var sky = S("Sky");
            if (!sky) return null;

            if (!AssetDatabase.IsValidFolder(DataDir)) AssetDatabase.CreateFolder("Assets/_Project/Data", "Backgrounds");
            string path = $"{DataDir}/Background_{biome}.asset";
            var bg = AssetDatabase.LoadAssetAtPath<BiomeBackground>(path);
            if (!bg)
            {
                bg = ScriptableObject.CreateInstance<BiomeBackground>();
                AssetDatabase.CreateAsset(bg, path);
            }

            bg.clearColor = clear;
            bg.hideRoomBackdrops = true;
            bg.layers = new List<BiomeBackground.Layer>
            {
                new() { name = "Sky", sprite = sky, fitToView = true, parallax = Vector2.zero, sortingOrder = -100 },
                new() { name = "Far", sprite = S("Far"), parallax = new(0.1f, 0.08f), sortingOrder = -90 },
                new() { name = "Mid", sprite = S("Mid"), parallax = new(0.3f, 0.25f), sortingOrder = -80 },
                new() { name = "Shafts", sprite = S("Shafts"), parallax = new(0.45f, 0.4f), sortingOrder = -75,
                        drift = shaftsDrift, pulse = shaftsPulse, pulseSpeed = 0.15f },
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
