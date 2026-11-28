using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Freezes time briefly on impactful moments. Overlapping requests extend to the longest one.
    /// Usage: HitStop.Do(0.05f);
    /// </summary>
    public class HitStop : MonoBehaviour
    {
        private static HitStop instance;

        /// <summary>Time scale restored after a hit-stop. The dev sandbox uses this for slow motion.</summary>
        public static float BaseTimeScale = 1f;
        private float frozenUntil; // unscaled time
        private bool active;

        public static void Do(float duration)
        {
            if (duration <= 0f) return;
            if (instance == null)
            {
                var go = new GameObject("[HitStop]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<HitStop>();
            }
            instance.frozenUntil = Mathf.Max(instance.frozenUntil, Time.unscaledTime + duration);
            instance.active = true;
            Time.timeScale = 0f;
        }

        private void Update()
        {
            if (active && Time.unscaledTime >= frozenUntil)
            {
                active = false;
                Time.timeScale = BaseTimeScale;
            }
        }
    }
}
