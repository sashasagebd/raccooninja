using UnityEditor;
using UnityEditor.U2D.Aseprite;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// First-import defaults for art under Assets/_Project/Art (except Placeholder/):
    /// 16 pixels per unit, point filtering, no compression, pivot at the bottom-center of the canvas (the feet).
    /// .aseprite files import as Animated Sprites: each tag becomes an animation clip and an Animator state
    /// with the same name, all layers merged per frame.
    /// Only applied when a file is imported for the first time, so later Inspector changes stick.
    /// </summary>
    public class PixelArtImportSettings : AssetPostprocessor
    {
        public const int PixelsPerUnit = 16;
        private const string ArtRoot = "Assets/_Project/Art/";

        private bool IsPixelArt =>
            assetPath.StartsWith(ArtRoot) && !assetPath.StartsWith(ArtRoot + "Placeholder/");

        private void OnPreprocessAsset()
        {
            if (!IsPixelArt || !assetImporter.importSettingsMissing) return;
            if (assetImporter is not AsepriteImporter ase) return;

            ase.importMode = FileImportModes.AnimatedSprite;
            ase.layerImportMode = LayerImportModes.MergeFrame;
            ase.spritePixelsPerUnit = PixelsPerUnit;
            ase.pivotSpace = PivotSpaces.Canvas;
            ase.pivotAlignment = SpriteAlignment.BottomCenter;
            ase.filterMode = FilterMode.Point;
            ase.mipmapEnabled = false;
            ase.generateModelPrefab = true;
            ase.generateAnimationClips = true;
            ase.addSortingGroup = false;
            ase.spritePadding = 1;

            var platform = ase.GetImporterPlatformSettings(BuildTarget.NoTarget);
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            ase.SetImporterPlatformSettings(platform);
        }

        private void OnPreprocessTexture()
        {
            if (!IsPixelArt || !assetImporter.importSettingsMissing) return;
            var tex = (TextureImporter)assetImporter;
            tex.textureType = TextureImporterType.Sprite;
            tex.spriteImportMode = SpriteImportMode.Single; // Unity can default to Multiple, which ignores the pivot below
            tex.spritePixelsPerUnit = PixelsPerUnit;
            tex.filterMode = FilterMode.Point;
            tex.mipmapEnabled = false;
            tex.textureCompression = TextureImporterCompression.Uncompressed;

            // Level tiles/decor/backgrounds: centered and full-rect (needed for tiled drawing). Characters: pivot at the feet.
            bool tiled = assetPath.Contains("/Tiles/") || assetPath.Contains("/Backgrounds/");
            bool levelArt = tiled || assetPath.Contains("/Decor/");
            var settings = new TextureImporterSettings();
            tex.ReadTextureSettings(settings);
            bool icon = assetPath.Contains("/Items/"); // item icons (cards, pickups): centered
            settings.spriteAlignment = (int)(levelArt || icon ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
            if (levelArt) settings.spriteMeshType = SpriteMeshType.FullRect;
            tex.SetTextureSettings(settings);
            if (tiled) tex.wrapMode = TextureWrapMode.Repeat;
        }
    }
}
