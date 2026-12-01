using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Raccooninja
{
    /// <summary>
    /// Pause menu (Esc / P / gamepad Start) and the end-of-run screen (death or victory) with a run summary.
    /// Placeholder IMGUI, works with keyboard, gamepad and mouse. Creates itself in any scene with a player,
    /// so there's nothing to set up. Freezes the game through <see cref="HitStop.SetPaused"/>.
    /// </summary>
    public class GameMenus : MonoBehaviour
    {
        private enum Screen { None, Pause, RunEnd }

        private class Item
        {
            public Func<string> Label;
            public Action Confirm;
            public Action<int> Adjust; // left/right (sliders)
        }

        private static GameMenus instance;

        private Screen screen;
        private bool victory;
        private readonly List<Item> items = new();
        private int selected;
        private float stickRepeatAt;
        private Texture2D white;
        private GUIStyle title, body, small, button, buttonSelected;
        private float shownAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap() => Ensure();

        private static GameMenus Ensure()
        {
            if (instance) return instance;
            var go = new GameObject("[GameMenus]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameMenus>();
            return instance;
        }

        public static bool IsOpen => instance && instance.screen != Screen.None;

        /// <summary>Show the death / victory screen with this run's summary.</summary>
        public static void ShowRunEnd(bool victory)
        {
            var m = Ensure();
            m.victory = victory;
            m.Open(Screen.RunEnd);
            Sfx.Play(victory ? "pickup" : "ui_open", 1f, 0f);
        }

        // ------------------------------------------------------------------ open / close

        private void Open(Screen s)
        {
            screen = s;
            selected = 0;
            shownAt = Time.unscaledTime;
            items.Clear();
            var run = RunManager.Instance;
            if (s == Screen.Pause)
            {
                items.Add(new Item { Label = () => "Resume", Confirm = Close });
                bool inRun = !(run && run.InHub);
                if (inRun && run && run.HasHub) items.Add(new Item { Label = () => "Back to the nest (ends the run)", Confirm = ReturnToHub });
                if (inRun) items.Add(new Item { Label = () => "Restart run", Confirm = () => Restart(false) });
                items.Add(new Item
                {
                    Label = () => $"Sound   <  {Mathf.RoundToInt(Sfx.Volume * 10f)}  >",
                    Confirm = () => AdjustVolume(1),
                    Adjust = AdjustVolume,
                });
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (!inRun)
                {
                    items.Add(new Item { Label = () => "Replay the cold open (dev)", Confirm = ReplayColdOpen });
                    items.Add(new Item { Label = () => "Unlock the hub NPCs (dev)", Confirm = UnlockNpcs });
                    items.Add(new Item { Label = () => $"+10 Trash Tokens (dev, have {SaveFile.Data.trashTokens})", Confirm = () => { SaveFile.Data.trashTokens += 10; SaveFile.Write(); } });
                    items.Add(new Item { Label = () => "Delete save file (dev)", Confirm = DeleteSave });
                }
#endif
                items.Add(new Item { Label = () => "Quit game", Confirm = Quit });
            }
            else
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (run && !victory) items.Add(new Item { Label = () => "Revive here (dev)", Confirm = ReviveHere });
#endif
                if (run && run.HasHub) items.Add(new Item { Label = () => "Back to the nest", Confirm = ReturnToHub });
                items.Add(new Item { Label = () => run && run.HasHub ? "Try again (skip the nest)" : "Try again", Confirm = () => Restart(false) });
                if (run) items.Add(new Item { Label = () => "Same seed again", Confirm = () => Restart(true) });
                items.Add(new Item { Label = () => "Quit game", Confirm = Quit });
            }
            HitStop.SetPaused(true);
            SetPlayerInput(false);
        }

        private void Close()
        {
            if (screen == Screen.RunEnd) return; // the run is over: only restart/quit
            screen = Screen.None;
            HitStop.SetPaused(false);
            SetPlayerInput(true);
            Sfx.Play("ui_close", 1f, 0f);
        }

        private static void SetPlayerInput(bool on)
        {
            var reader = FindAnyObjectByType<PlayerInputReader>();
            if (reader == null) return;
            var run = RunManager.Instance;
            if (on && run && run.RunOver) return; // dead: keep input off
            reader.enabled = on;
        }

        private void ReplayColdOpen()
        {
            Close();
            if (RunManager.Instance) RunManager.Instance.PlayColdOpen();
        }

        /// <summary>Dev: the Badger Sensei (+ dummy) and the Tinker Squirrel move in, then the nest reloads.</summary>
        private void UnlockNpcs()
        {
            SaveFile.Unlock(RunManager.BadgerSenseiId, write: false);
            SaveFile.Unlock(Hub.TrainingDummyId, write: false);
            SaveFile.Unlock(TinkerCage.UnlockId, write: false);
            SaveFile.Write();
            screen = Screen.None;
            if (RunManager.Instance) RunManager.Instance.ReturnToHub();
        }

        /// <summary>Dev: forget everything (seen intro, tokens, unlocks) and reload: the cold open plays again.</summary>
        private void DeleteSave()
        {
            SaveFile.Delete();
            screen = Screen.None;
            if (RunManager.Instance) RunManager.Instance.ReturnToHub();
            else RunManager.ReloadScene();
        }

        /// <summary>Dev: back into the run at full health where you died (see RunManager.ReviveHere).</summary>
        private void ReviveHere()
        {
            screen = Screen.None;
            HitStop.SetPaused(false);
            RunManager.Instance.ReviveHere();
            SetPlayerInput(true);
            Sfx.Play("ui_close", 1f, 0f);
        }

        private void Restart(bool sameSeed)
        {
            screen = Screen.None;
            if (RunManager.Instance) RunManager.Instance.Restart(sameSeed);
            else RunManager.ReloadScene(); // dev sandbox
        }

        private void ReturnToHub()
        {
            screen = Screen.None;
            if (RunManager.Instance) RunManager.Instance.ReturnToHub();
            else RunManager.ReloadScene();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void AdjustVolume(int dir)
        {
            Sfx.Volume = Mathf.Clamp01(Mathf.Round(Sfx.Volume * 10f + dir) / 10f);
            Sfx.Play("ui_move", 1f, 0f);
        }

        // ------------------------------------------------------------------ input

        private void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool pausePressed = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) ||
                                (pad != null && pad.startButton.wasPressedThisFrame);

            if (screen == Screen.None)
            {
                bool canPause = !CardPicker.IsOpen && !ColdOpen.Playing && FindAnyObjectByType<PlayerController>() != null &&
                                !(RunManager.Instance && RunManager.Instance.RunOver);
                if (pausePressed && canPause)
                {
                    Open(Screen.Pause);
                    Sfx.Play("ui_open", 1f, 0f);
                }
                return;
            }

            if (pausePressed || (pad != null && pad.buttonEast.wasPressedThisFrame)) { Close(); return; }
            if (Time.unscaledTime - shownAt < 0.35f) return; // don't eat the button you died mashing

            int move = 0, side = 0;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) move = -1;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) move = 1;
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) side = -1;
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) side = 1;
            }
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame) move = -1;
                if (pad.dpad.down.wasPressedThisFrame) move = 1;
                if (pad.dpad.left.wasPressedThisFrame) side = -1;
                if (pad.dpad.right.wasPressedThisFrame) side = 1;
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.magnitude > 0.6f && Time.unscaledTime >= stickRepeatAt)
                {
                    if (Mathf.Abs(stick.y) > Mathf.Abs(stick.x)) move = stick.y > 0 ? -1 : 1;
                    else side = stick.x > 0 ? 1 : -1;
                    stickRepeatAt = Time.unscaledTime + 0.25f;
                }
                else if (stick.magnitude < 0.3f) stickRepeatAt = 0f;
            }
            if (move != 0 && items.Count > 0)
            {
                selected = (selected + move + items.Count) % items.Count;
                Sfx.Play("ui_move", 1f, 0f);
            }
            if (side != 0 && items.Count > 0) items[selected].Adjust?.Invoke(side);

            bool confirm = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame ||
                                           kb.zKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame)) ||
                           (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (confirm && items.Count > 0) items[selected].Confirm?.Invoke();
        }

        // ------------------------------------------------------------------ drawing

        private void OnGUI()
        {
            if (screen == Screen.None) return;
            GUI.depth = -100; // in front of the debug HUD
            float s = UnityEngine.Screen.height / 540f;
            EnsureStyles(s);

            Fill(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height),
                 screen == Screen.RunEnd && !victory ? new Color(0.08f, 0.02f, 0.03f, 0.82f) : new Color(0.02f, 0.04f, 0.03f, 0.75f));

            float w = 420f * s, x = (UnityEngine.Screen.width - w) * 0.5f, y = 70f * s;
            string heading = screen == Screen.Pause ? "Paused" : victory ? "You reached the bottom!" : "You fell.";
            GUI.Label(new Rect(x, y, w, 50f * s), heading, title);
            y += 60f * s;

            if (screen == Screen.RunEnd) y = DrawSummary(x, y, w, s);

            for (int i = 0; i < items.Count; i++)
            {
                var r = new Rect(x + w * 0.2f, y, w * 0.6f, 34f * s);
                bool sel = i == selected;
                if (sel) Fill(r, new Color(1f, 1f, 1f, 0.12f));
                if (GUI.Button(r, (sel ? "› " : "") + items[i].Label(), sel ? buttonSelected : button))
                {
                    selected = i;
                    items[i].Confirm?.Invoke();
                }
                y += 38f * s;
            }

            string hint = screen == Screen.Pause ? "Esc / Start: resume" : "";
            if (hint.Length > 0) GUI.Label(new Rect(x, y + 10f * s, w, 24f * s), hint, small);
            if (screen == Screen.Pause) DrawPauseInfo(x, y + 44f * s, w, s);
        }

        /// <summary>Pause: the run info the play HUD leaves out (build, seed, controls).</summary>
        private void DrawPauseInfo(float x, float y, float w, float s)
        {
            float wide = w + 240f * s, left = x - 120f * s;
            var run = RunManager.Instance;
            if (run && !run.InHub)
            {
                var owned = run.PlayerStats ? run.PlayerStats.Owned : null;
                if (owned != null && owned.Count > 0)
                {
                    string build = string.Join(",  ", owned.Where(u => u).GroupBy(u => u)
                        .Select(g => g.Count() > 1 ? $"{g.Key.displayName} ×{g.Count()}" : g.Key.displayName));
                    float h = body.CalcHeight(new GUIContent(build), wide);
                    GUI.Label(new Rect(left, y, wide, h), build, body); y += h + 6f * s;
                }
                GUI.Label(new Rect(left, y, wide, 22f * s), $"Floor {run.FloorIndex + 1} of {run.FloorCount}   ·   Seed {run.Seed}", small);
                y += 30f * s;
            }
            float ch = small.CalcHeight(new GUIContent(DebugHUD.ControlsHint), wide);
            GUI.Label(new Rect(left, y, wide, ch), DebugHUD.ControlsHint, small);
        }

        private float DrawSummary(float x, float y, float w, float s)
        {
            var run = RunManager.Instance;
            if (run == null) return y;
            int t = Mathf.FloorToInt(run.RunTime);
            string where = victory ? $"Cleared all {run.FloorCount} floors" : $"Floor {run.FloorIndex + 1} of {run.FloorCount} · {run.LevelName}";
            GUI.Label(new Rect(x, y, w, 26f * s), where, body); y += 28f * s;
            GUI.Label(new Rect(x, y, w, 26f * s), $"Time {t / 60}:{t % 60:00}   ·   Kills {run.Kills}   ·   Shinies {run.ShiniesEarned}" +
                      (run.TokensThisRun > 0 ? $"   ·   Trash Tokens +{run.TokensThisRun}" : ""), body);
            y += 36f * s;

            var owned = run.PlayerStats ? run.PlayerStats.Owned : null;
            string build = owned == null || owned.Count == 0
                ? "No items this run"
                : string.Join(",  ", owned.Where(u => u).GroupBy(u => u)
                    .Select(g => g.Count() > 1 ? $"{g.Key.displayName} ×{g.Count()}" : g.Key.displayName));
            GUI.Label(new Rect(x - 60f * s, y, w + 120f * s, 22f * s), "Build", small); y += 22f * s;
            float h = body.CalcHeight(new GUIContent(build), w + 120f * s);
            GUI.Label(new Rect(x - 60f * s, y, w + 120f * s, h), build, body); y += h + 12f * s;
            GUI.Label(new Rect(x, y, w, 22f * s), $"Seed {run.Seed}" +
                      (run.Revives > 0 ? $"   ·   Revived {run.Revives}× (dev)" : ""), small); y += 40f * s;
            return y;
        }

        private void EnsureStyles(float s)
        {
            int titleSize = Mathf.RoundToInt(34 * s);
            if (title != null && title.fontSize == titleSize) return;
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            title = new GUIStyle(GUI.skin.label) { fontSize = titleSize, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = new Color(0.95f, 0.92f, 0.85f);
            body = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * s), alignment = TextAnchor.UpperCenter, wordWrap = true };
            body.normal.textColor = new Color(0.88f, 0.88f, 0.9f);
            small = new GUIStyle(body) { fontSize = Mathf.RoundToInt(12 * s) };
            small.normal.textColor = new Color(0.6f, 0.62f, 0.66f);
            button = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(19 * s), alignment = TextAnchor.MiddleCenter };
            button.normal.textColor = new Color(0.7f, 0.72f, 0.76f);
            button.hover.textColor = Color.white;
            buttonSelected = new GUIStyle(button) { fontStyle = FontStyle.Bold };
            buttonSelected.normal.textColor = new Color(1f, 0.85f, 0.45f);
            buttonSelected.hover.textColor = buttonSelected.normal.textColor;
        }

        private void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }
    }
}
