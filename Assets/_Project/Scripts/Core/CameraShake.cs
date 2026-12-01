using UnityEngine;

namespace Raccooninja
{
    /// <summary>Trauma-based screen shake. RoomCamera adds Offset to its position.</summary>
    public static class CameraShake
    {
        private static float trauma;
        public static float MaxOffset = 0.5f;
        /// <summary>Current shake amount 0–1 (read by the feel recorder).</summary>
        public static float Trauma => trauma;

        public static void Add(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        /// <summary>Call once per frame from the camera.</summary>
        public static Vector2 Tick(float unscaledDeltaTime)
        {
            if (trauma <= 0f) return Vector2.zero;
            float shake = trauma * trauma;
            float t = Time.unscaledTime * 25f;
            var offset = new Vector2(
                (Mathf.PerlinNoise(t, 0.1f) * 2f - 1f) * MaxOffset * shake,
                (Mathf.PerlinNoise(0.1f, t) * 2f - 1f) * MaxOffset * shake);
            trauma = Mathf.Max(0f, trauma - unscaledDeltaTime * 1.5f);
            return offset;
        }
    }
}
