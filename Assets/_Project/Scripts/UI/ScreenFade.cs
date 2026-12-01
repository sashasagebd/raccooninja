using System.Collections;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A full-screen black fade (in front of the HUD, behind the menus). Creates itself on first use and survives scene
    /// reloads. Runs on unscaled time. <c>ScreenFade.To(1f, 0.4f)</c> fades out, <c>ScreenFade.To(0f, 0.4f)</c> back in;
    /// <c>yield return ScreenFade.FadeTo(…)</c> waits for it.
    /// </summary>
    public class ScreenFade : MonoBehaviour
    {
        private static ScreenFade instance;
        private float alpha, from, to, startTime, duration;

        public static float Alpha => instance ? instance.alpha : 0f;
        /// <summary>A fade is still moving.</summary>
        public static bool Busy => instance && instance.alpha != instance.to;

        private static ScreenFade Ensure()
        {
            if (instance) return instance;
            var go = new GameObject("[ScreenFade]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ScreenFade>();
            return instance;
        }

        /// <summary>Jump straight to this opacity (1 = black).</summary>
        public static void Set(float a)
        {
            var f = Ensure();
            f.alpha = f.from = f.to = Mathf.Clamp01(a);
            f.duration = 0f;
        }

        /// <summary>Fade from the current opacity to <paramref name="a"/> over <paramref name="seconds"/>.</summary>
        public static void To(float a, float seconds)
        {
            var f = Ensure();
            f.from = f.alpha;
            f.to = Mathf.Clamp01(a);
            f.startTime = Time.unscaledTime;
            f.duration = Mathf.Max(0f, seconds);
            if (f.duration <= 0f) f.alpha = f.to;
        }

        public static IEnumerator FadeTo(float a, float seconds)
        {
            To(a, seconds);
            while (Busy) yield return null;
        }

        /// <summary>Black, then fade back in (hides a cut or a teleport).</summary>
        public static void FlashIn(float seconds)
        {
            Set(1f);
            To(0f, seconds);
        }

        private void Update()
        {
            if (alpha == to) return;
            float t = duration > 0f ? Mathf.Clamp01((Time.unscaledTime - startTime) / duration) : 1f;
            alpha = t >= 1f ? to : Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
        }

        private void OnGUI()
        {
            if (alpha <= 0.001f) return;
            GUI.depth = -50; // in front of the HUD (0), behind the menus (-100)
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
