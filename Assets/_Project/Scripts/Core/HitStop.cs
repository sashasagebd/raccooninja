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
        /// <summary>While true (pause menu, death screen) time stays frozen; hit-stops don't restore it.</summary>
        public static bool Paused { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Paused = false; BaseTimeScale = 1f; }

        /// <summary>Freeze (true) or resume (false) the game.</summary>
        public static void SetPaused(bool paused)
        {
            Paused = paused;
            if (paused) Time.timeScale = 0f;
            else if (instance == null || !instance.active) Time.timeScale = BaseTimeScale;
        }
        private float frozenUntil; // unscaled time
        private bool active;

        public static void Do(float duration)
        {
            if (duration <= 0f || Paused) return;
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
                if (!Paused) Time.timeScale = BaseTimeScale;
            }
        }
    }
}
