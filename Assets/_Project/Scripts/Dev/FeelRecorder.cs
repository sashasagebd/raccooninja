using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Raccooninja
{
    /// <summary>
    /// Dev tool (editor and development builds only): always keeps the last <see cref="DataSeconds"/> s of per-frame
    /// player data and the last <see cref="FrameSeconds"/> s of small screenshots in memory. Press <b>F9</b> (or <b>\</b>,
    /// or the pad's Select/View button) right after something feels off and it saves them to <c>FeelCaptures/&lt;time&gt;/</c>
    /// in the project folder:
    /// <list type="bullet">
    /// <item><c>data.csv</c>: one row per rendered frame: time, time scale (hit-stop), position, velocity, move state,
    /// inputs (held + pressed this frame), attack / parry / focus state, Ki, health, i-frames, camera and shake, nearest
    /// enemy, and events (attacks, hits, parries, pogos, hurts, kills).</item>
    /// <item><c>frames/</c> + <c>sheet.png</c>: the screenshots (480×270) and a contact sheet of every 3rd one.</item>
    /// <item><c>settings.json</c>: the controller's and combat's tuning values at that moment; <c>summary.txt</c>.</item>
    /// </list>
    /// Then run <c>python3 Tools/Feel/analyze.py &lt;capture folder&gt;</c> (jump arcs, dash, input latency, hit-stops,
    /// frame spikes, plus a plot). Created by itself at startup: no scene setup.
    /// </summary>
    public class FeelRecorder : MonoBehaviour
    {
        public const float DataSeconds = 10f;
        public const float FrameSeconds = 2.5f;
        private const int MaxRows = 2400;           // 10 s at up to 240 fps
        private const int FrameW = 480, FrameH = 270;
        private const int FrameRate = 60;           // screenshots are taken at most this often

        private struct Row
        {
            public int frame;
            public float tu, t, dtu, timeScale;
            public Vector2 pos, vel, cam;
            public MoveState state;
            public bool grounded, wall, dashing, sprinting, climbing, gliding;
            public int facing;
            public Vector2 move;
            public byte held, pressed;              // bits: jump, dash, attack, parry, focus
            public bool attacking, recovering, parrying, parryRecovering, focusing;
            public AttackDirection attackDir;
            public float ki, shake;
            public int hp;
            public bool iframes, paused;
            public string nearest;
            public float nearestDist;
            public string events;
        }

        private readonly Row[] rows = new Row[MaxRows];
        private int rowHead, rowCount;
        private readonly StringBuilder frameEvents = new();

        private RenderTexture[] ring;
        private float[] ringTime;
        private int ringHead, ringCount;
        private RenderTexture full;
        private float nextShotAt;

        private PlayerController controller;
        private PlayerCombat combat;
        private PlayerInputReader input;
        private Health health;
        private byte lastHeld;
        private float nextFindAt;
        private bool saving;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (FindAnyObjectByType<FeelRecorder>()) return;
            var go = new GameObject("[FeelRecorder]");
            DontDestroyOnLoad(go);
            go.AddComponent<FeelRecorder>();
        }

        private void OnEnable() => EnemyBase.AnyKilled += OnEnemyKilled;

        private void OnDisable()
        {
            EnemyBase.AnyKilled -= OnEnemyKilled;
            Unhook();
            if (ring != null) foreach (var rt in ring) if (rt) rt.Release();
            if (full) full.Release();
        }

        private void Start()
        {
            int n = Mathf.CeilToInt(FrameSeconds * FrameRate);
            ring = new RenderTexture[n];
            ringTime = new float[n];
            StartCoroutine(CaptureLoop());
        }

        // ================================================================== hooks

        private void FindPlayer()
        {
            if (controller && controller.isActiveAndEnabled) return;
            if (Time.unscaledTime < nextFindAt) return;
            nextFindAt = Time.unscaledTime + 0.5f;
            Unhook();
            controller = FindAnyObjectByType<PlayerController>();
            if (!controller) return;
            combat = controller.GetComponent<PlayerCombat>();
            input = controller.GetComponent<PlayerInputReader>();
            health = controller.GetComponent<Health>();
            if (combat)
            {
                combat.AttackStarted += OnAttack;
                combat.HitLanded += OnHit;
                combat.Pogoed += OnPogo;
                combat.ParryStarted += OnParryStart;
                combat.ParrySucceeded += OnParryOk;
                combat.FocusStarted += OnFocusStart;
                combat.FocusCompleted += OnFocusDone;
                combat.FocusCancelled += OnFocusCancel;
            }
            if (health) health.Damaged += OnHurt;
        }

        private void Unhook()
        {
            if (combat)
            {
                combat.AttackStarted -= OnAttack;
                combat.HitLanded -= OnHit;
                combat.Pogoed -= OnPogo;
                combat.ParryStarted -= OnParryStart;
                combat.ParrySucceeded -= OnParryOk;
                combat.FocusStarted -= OnFocusStart;
                combat.FocusCompleted -= OnFocusDone;
                combat.FocusCancelled -= OnFocusCancel;
            }
            if (health) health.Damaged -= OnHurt;
            controller = null; combat = null; input = null; health = null;
        }

        private void Log(string e)
        {
            if (frameEvents.Length > 0) frameEvents.Append(' ');
            frameEvents.Append(e.Replace(' ', '_').Replace(',', '_'));
        }

        private void OnAttack(AttackDirection d) => Log($"attack:{d}");
        private void OnHit(Health h) => Log($"hit:{(h ? Clean(h.name) : "?")}");
        private void OnPogo(Vector2 at) => Log("pogo");
        private void OnParryStart() => Log("parry_start");
        private void OnParryOk(DamageInfo info) => Log($"parry_ok:{(info.Source ? Clean(info.Source.name) : "?")}");
        private void OnFocusStart() => Log("focus_start");
        private void OnFocusDone() => Log("focus_done");
        private void OnFocusCancel() => Log("focus_cancel");
        private void OnHurt(DamageInfo info) => Log($"hurt:{(info.Source ? Clean(info.Source.name) : "?")}:{info.Amount}");
        private void OnEnemyKilled(EnemyBase e) => Log($"kill:{(e ? Clean(e.name) : "?")}");

        private static string Clean(string n) => n.Replace("(Clone)", "").Trim();

        // ================================================================== recording

        private void Update()
        {
            if (DumpPressed() && !saving) StartCoroutine(Save());
        }

        private static bool DumpPressed()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && (kb.f9Key.wasPressedThisFrame || kb.backslashKey.wasPressedThisFrame)) ||
                   (pad != null && pad.selectButton.wasPressedThisFrame);
        }

        private void LateUpdate()
        {
            FindPlayer();
            var r = new Row
            {
                frame = Time.frameCount, tu = Time.unscaledTime, t = Time.time, dtu = Time.unscaledDeltaTime,
                timeScale = Time.timeScale, paused = HitStop.Paused, shake = CameraShake.Trauma,
                events = frameEvents.ToString(), nearest = "",
            };
            frameEvents.Clear();
            var cam = Camera.main;
            if (cam) r.cam = cam.transform.position;
            if (controller)
            {
                var rb = controller.GetComponent<Rigidbody2D>();
                r.pos = controller.transform.position;
                r.vel = rb ? rb.linearVelocity : Vector2.zero;
                r.state = controller.State;
                r.grounded = controller.IsGrounded;
                r.wall = controller.IsWallSliding;
                r.dashing = controller.IsDashing;
                r.sprinting = controller.IsSprinting;
                r.climbing = controller.IsClimbing;
                r.gliding = controller.IsGliding;
                r.facing = controller.Facing;
                var nearest = NearestEnemy(r.pos, out r.nearestDist);
                r.nearest = nearest ? Clean(nearest.name) : "";
            }
            if (input)
            {
                r.move = input.Move;
                byte held = 0;
                if (input.JumpHeld) held |= 1;
                if (input.DashHeld) held |= 2;
                if (input.AttackHeld) held |= 4;
                if (input.ParryHeld) held |= 8;
                if (input.FocusHeld) held |= 16;
                r.held = held;
                r.pressed = (byte)(held & ~lastHeld);
                lastHeld = held;
            }
            if (combat)
            {
                r.attacking = combat.IsAttacking;
                r.recovering = combat.IsAttackRecovering;
                r.attackDir = combat.CurrentAttack;
                r.parrying = combat.IsParrying;
                r.parryRecovering = combat.IsParryRecovering;
                r.focusing = combat.IsFocusing;
                r.ki = combat.Ki;
            }
            if (health)
            {
                r.hp = health.Current;
                r.iframes = health.HasIFrames;
            }
            rows[rowHead] = r;
            rowHead = (rowHead + 1) % MaxRows;
            rowCount = Mathf.Min(rowCount + 1, MaxRows);
        }

        private static EnemyBase NearestEnemy(Vector2 from, out float dist)
        {
            EnemyBase best = null;
            dist = -1f;
            foreach (var e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (!e || e.IsDead) continue;
                float d = Vector2.Distance(from, e.transform.position);
                if (best == null || d < dist) { best = e; dist = d; }
            }
            return best;
        }

        /// <summary>A small screenshot every frame (up to 60 a second) into a ring of render textures.</summary>
        private IEnumerator CaptureLoop()
        {
            var wait = new WaitForEndOfFrame();
            while (true)
            {
                yield return wait;
                if (saving || Time.unscaledTime < nextShotAt) continue;
                nextShotAt = Time.unscaledTime + 1f / FrameRate - 0.002f;
                if (!full || full.width != Screen.width || full.height != Screen.height)
                {
                    if (full) full.Release();
                    full = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
                }
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                var slot = ring[ringHead];
                if (!slot)
                {
                    slot = ring[ringHead] = new RenderTexture(FrameW, FrameH, 0, RenderTextureFormat.ARGB32);
                    slot.Create();
                }
                // the capture comes out upside down on APIs whose UVs start at the top (Vulkan, D3D, Metal)
                if (SystemInfo.graphicsUVStartsAtTop) Graphics.Blit(full, slot, new Vector2(1f, -1f), new Vector2(0f, 1f));
                else Graphics.Blit(full, slot);
                ringTime[ringHead] = Time.unscaledTime;
                ringHead = (ringHead + 1) % ring.Length;
                ringCount = Mathf.Min(ringCount + 1, ring.Length);
            }
        }

        // ================================================================== saving

        private static string CapturesRoot => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "FeelCaptures"))
            : Path.Combine(Application.persistentDataPath, "FeelCaptures");

        private IEnumerator Save()
        {
            saving = true;
            string dir = Path.Combine(CapturesRoot, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            Directory.CreateDirectory(Path.Combine(dir, "frames"));

            // snapshot both rings now (the screenshots are read back below; capturing pauses meanwhile)
            var snapRows = new List<Row>(rowCount);
            for (int i = 0; i < rowCount; i++) snapRows.Add(rows[(rowHead - rowCount + i + MaxRows) % MaxRows]);
            WriteCsv(Path.Combine(dir, "data.csv"), snapRows);
            WriteSettings(Path.Combine(dir, "settings.json"));
            WriteSummary(Path.Combine(dir, "summary.txt"), snapRows);

            int n = ringCount;
            var pixels = new byte[n][];
            var times = new float[n];
            int pending = n;
            for (int i = 0; i < n; i++)
            {
                int idx = (ringHead - n + i + ring.Length) % ring.Length;
                times[i] = ringTime[idx];
                int k = i;
                AsyncGPUReadback.Request(ring[idx], 0, TextureFormat.RGBA32, req =>
                {
                    if (!req.hasError) pixels[k] = req.GetData<byte>().ToArray();
                    pending--;
                });
            }
            float giveUp = Time.unscaledTime + 5f;
            while (pending > 0 && Time.unscaledTime < giveUp) yield return null;

            float t0 = snapRows.Count > 0 ? snapRows[0].tu : 0f;
            var index = new StringBuilder("file,tu\n");
            for (int i = 0; i < n; i++)
            {
                if (pixels[i] == null) continue;
                string name = $"f{i:000}.png";
                var png = ImageConversion.EncodeArrayToPNG(pixels[i], UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
                                                          FrameW, FrameH);
                File.WriteAllBytes(Path.Combine(dir, "frames", name), png);
                index.Append(name).Append(',').Append(F(times[i] - t0)).Append('\n');
                if (i % 20 == 19) yield return null; // spread the encoding out a little
            }
            File.WriteAllText(Path.Combine(dir, "frames", "index.csv"), index.ToString());
            WriteSheet(Path.Combine(dir, "sheet.png"), pixels, times, t0);

            saving = false;
            string shown = Application.isEditor ? $"FeelCaptures/{Path.GetFileName(dir)}" : dir;
            DebugHUD.Message($"Feel capture saved: {shown} (tell Claude what felt off)", 4f);
            Debug.Log($"Feel capture saved to {dir}");
        }

        private static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        private static string B(bool v) => v ? "1" : "0";

        private static void WriteCsv(string path, List<Row> list)
        {
            var sb = new StringBuilder();
            sb.Append("frame,tu,t,dtu,timescale,paused,x,y,vx,vy,state,grounded,wall,dashing,sprinting,climbing,gliding,facing," +
                      "mx,my,jump,dash,attack,parry,focus,p_jump,p_dash,p_attack,p_parry,p_focus," +
                      "attacking,attack_dir,recovering,parrying,parry_recovering,focusing,ki,hp,iframes,cam_x,cam_y,shake," +
                      "nearest,nearest_dist,events\n");
            float t0 = list.Count > 0 ? list[0].tu : 0f;
            foreach (var r in list)
            {
                sb.Append(r.frame).Append(',').Append(F(r.tu - t0)).Append(',').Append(F(r.t)).Append(',').Append(F(r.dtu)).Append(',')
                  .Append(F(r.timeScale)).Append(',').Append(B(r.paused)).Append(',')
                  .Append(F(r.pos.x)).Append(',').Append(F(r.pos.y)).Append(',').Append(F(r.vel.x)).Append(',').Append(F(r.vel.y)).Append(',')
                  .Append(r.state).Append(',').Append(B(r.grounded)).Append(',').Append(B(r.wall)).Append(',').Append(B(r.dashing)).Append(',')
                  .Append(B(r.sprinting)).Append(',').Append(B(r.climbing)).Append(',').Append(B(r.gliding)).Append(',').Append(r.facing).Append(',')
                  .Append(F(r.move.x)).Append(',').Append(F(r.move.y)).Append(',');
                for (int b = 0; b < 5; b++) sb.Append((r.held >> b) & 1).Append(',');
                for (int b = 0; b < 5; b++) sb.Append((r.pressed >> b) & 1).Append(',');
                sb.Append(B(r.attacking)).Append(',').Append(r.attackDir).Append(',').Append(B(r.recovering)).Append(',')
                  .Append(B(r.parrying)).Append(',').Append(B(r.parryRecovering)).Append(',').Append(B(r.focusing)).Append(',')
                  .Append(F(r.ki)).Append(',').Append(r.hp).Append(',').Append(B(r.iframes)).Append(',')
                  .Append(F(r.cam.x)).Append(',').Append(F(r.cam.y)).Append(',').Append(F(r.shake)).Append(',')
                  .Append(r.nearest).Append(',').Append(F(r.nearestDist)).Append(',').Append(r.events).Append('\n');
            }
            File.WriteAllText(path, sb.ToString());
        }

        private void WriteSettings(string path)
        {
            var sb = new StringBuilder("{\n");
            sb.Append("\"PlayerController\": ").Append(controller ? JsonUtility.ToJson(controller, true) : "null").Append(",\n");
            sb.Append("\"PlayerCombat\": ").Append(combat ? JsonUtility.ToJson(combat, true) : "null").Append(",\n");
            sb.Append("\"fixedDeltaTime\": ").Append(F(Time.fixedDeltaTime)).Append(",\n");
            sb.Append("\"gravity\": ").Append(F(Physics2D.gravity.y)).Append("\n}\n");
            File.WriteAllText(path, sb.ToString());
        }

        private static void WriteSummary(string path, List<Row> list)
        {
            var run = RunManager.Instance;
            var sb = new StringBuilder();
            sb.AppendLine($"Saved: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
            if (run) sb.AppendLine($"Run seed: {run.Seed}, floor index: {run.FloorIndex}");
            sb.AppendLine($"Screen: {Screen.width}x{Screen.height}, target fps: {Application.targetFrameRate}, vSync: {QualitySettings.vSyncCount}");
            if (list.Count > 1)
            {
                float span = list[^1].tu - list[0].tu;
                float worst = 0f;
                foreach (var r in list) if (r.timeScale > 0f && !r.paused) worst = Mathf.Max(worst, r.dtu);
                sb.AppendLine($"Recorded: {span:0.00} s, {list.Count} frames (avg {list.Count / Mathf.Max(0.01f, span):0} fps), " +
                              $"slowest unpaused frame {worst * 1000f:0.0} ms");
            }
            sb.AppendLine("Columns: see FeelRecorder.cs. Analyze: python3 Tools/Feel/analyze.py <this folder>");
            File.WriteAllText(path, sb.ToString());
        }

        /// <summary>Every 3rd screenshot at half size in a grid, labelled by time only in index.csv (row-major order).</summary>
        private static void WriteSheet(string path, byte[][] frames, float[] times, float t0)
        {
            const int step = 3, cols = 8, w = FrameW / 2, h = FrameH / 2, pad = 2;
            var picks = new List<int>();
            for (int i = 0; i < frames.Length; i += step) if (frames[i] != null) picks.Add(i);
            if (picks.Count == 0) return;
            int rowsN = (picks.Count + cols - 1) / cols;
            int W = cols * (w + pad), H = rowsN * (h + pad);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(20, 20, 28, 255);
            for (int p = 0; p < picks.Count; p++)
            {
                byte[] src = frames[picks[p]];
                int ox = (p % cols) * (w + pad);
                int oy = H - (p / cols + 1) * (h + pad); // texture rows go bottom-up; first frame at the top left
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int s = ((y * 2) * FrameW + x * 2) * 4;
                        px[(oy + y) * W + ox + x] = new Color32(src[s], src[s + 1], src[s + 2], 255);
                    }
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
