using System;
using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A biome's layered parallax background (Terraria / Silksong style). Referenced from <see cref="FloorConfig"/>;
    /// <see cref="ParallaxBackground"/> builds it behind (and in front of) gameplay for the whole floor, so it flows
    /// across room boundaries. Layers are listed back to front.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Biome Background", fileName = "Background_")]
    public class BiomeBackground : ScriptableObject
    {
        [Serializable]
        public class Layer
        {
            public string name = "Layer";
            public Sprite sprite;
            [Tooltip("How fast the layer scrolls compared to gameplay. 0 = fixed to the screen (sky), 0.1 far, 0.6 near, " +
                     "1 = moves with the world, >1 = foreground passing in front of the camera.")]
            public Vector2 parallax = new(0.3f, 0.3f);
            [Tooltip("Stretch the sprite over the whole view instead of tiling it (sky gradients). Ignores parallax.")]
            public bool fitToView;
            public bool tileX = true;
            public bool tileY = true;
            [Tooltip("Units per second the pattern drifts on its own (leaves, haze, light shafts).")]
            public Vector2 drift;
            [Tooltip("World offset of the pattern (and, for a non-tiling axis, its height relative to the camera).")]
            public Vector2 offset;
            [Tooltip("Gameplay is around 0 (rooms' own backdrops -20, decor -5, player 10). Backgrounds < -20, foreground > 50.")]
            public int sortingOrder = -50;
            public Color tint = Color.white;
            [Tooltip("Fades the alpha in and out (0 = steady). For light shafts.")]
            [Range(0f, 1f)] public float pulse;
            [Min(0.01f)] public float pulseSpeed = 0.4f;
        }

        [Tooltip("Camera clear color behind every layer.")]
        public Color clearColor = new(0.55f, 0.7f, 0.55f);
        [Tooltip("Hide each room's flat 'Background' fill and the corridors' dark backdrop so the layers show through.")]
        public bool hideRoomBackdrops = true;
        [Tooltip("Material for the layers (leave empty for the default sprite material, which 2D lights affect).")]
        public Material material;
        public List<Layer> layers = new();
    }
}
