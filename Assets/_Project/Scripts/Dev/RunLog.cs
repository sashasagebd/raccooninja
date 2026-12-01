using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Dev tool (editor and development builds only): writes one JSON-lines file per run to
    /// <c>RunLogs/&lt;date time&gt;_&lt;seed&gt;.jsonl</c> (project folder in the editor, <c>persistentDataPath</c> in builds),
    /// for tuning the Canopy without reviewing video. Every line is <c>{"t": run seconds, "ev": name, ...}</c>:
    /// run_start / run_end, floor, room (entered), fight / clear (encounter set, fight time), hurt (source, amount, masks
    /// left, Ki), death, revive, heal, focus / focus_cancel, parry, kill, offer / reroll / pick / skip (card choices),
    /// item (any item gained), shiny / spend, and a 1 s sample of masks + Ki.
    /// It only listens (events + a few calls from <see cref="RunManager"/>, <see cref="CardPicker"/>,
    /// <see cref="PlayerStats"/>): gameplay doesn't change. Read with <c>python3 Tools/RunLog/summary.py</c>.
    /// </summary>
    public class RunLog : MonoBehaviour
    {
        public static bool Enabled => Application.isEditor || Debug.isDebugBuild;

        private static RunLog instance;
        private StreamWriter writer;
        private RunManager run;
        private PlayerCombat combat;
        private Health health;
        private FloorGenerator generator;
        private Room room;
        private float nextSampleAt;
        private readonly StringBuilder sb = new();

        public static string Folder => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "RunLogs"))
            : Path.Combine(Application.persistentDataPath, "RunLogs");

        // ================================================================== calls from game code

        /// <summary>RunManager.StartRun: opens the file and hooks the player.</summary>
        public static void RunStarted(RunManager manager)
        {
            if (!Enabled || manager == null) return;
            if (instance == null)
            {
                var go = new GameObject("[RunLog]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<RunLog>();
            }
            instance.Begin(manager);
        }

        /// <summary>RunManager.OnDestroy (scene reload: restart, back to the nest) and quitting.</summary>
        public static void RunClosed(string why)
        {
            if (instance) instance.End(why);
        }

        public static void Floor(int index, FloorConfig config) =>
            Write("floor", ("index", index), ("name", config ? config.name : ""));

        public static void Won() { if (instance) instance.End("won"); }
        public static void Revived() => Write("revive");
        public static void Shinies(int amount, int total) => Write("shiny", ("n", amount), ("total", total));
        public static void Spent(int amount, int total) => Write("spend", ("n", amount), ("total", total));
        public static void ItemGained(Upgrade u) => Write("item", ("item", Name(u)), ("rarity", u ? u.rarity.ToString() : ""));

        public static void Offer(string heading, List<Upgrade> items) => Write("offer", ("source", heading), ("items", Names(items)));
        public static void Reroll(List<Upgrade> items) => Write("reroll", ("items", Names(items)));
        public static void Picked(Upgrade u) => Write("pick", ("item", Name(u)));
        public static void Skipped(List<Upgrade> items) => Write("skip", ("items", Names(items)));

        public static void FightStarted(Room r, int enemies) =>
            Write("fight", ("room", r ? r.name : ""), ("set", r ? r.CurrentSet ?? "" : ""), ("enemies", enemies));

        // ================================================================== lifecycle

        private void Begin(RunManager manager)
        {
            End("abandoned"); // a run still open (shouldn't happen: the scene reloads between runs)
            run = manager;
            Directory.CreateDirectory(Folder);
            string file = Path.Combine(Folder, $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}_{run.Seed}.jsonl");
            writer = new StreamWriter(file, false, new UTF8Encoding(false)) { AutoFlush = true };
            Debug.Log($"Run log: {file}");

            var player = run.Player;
            combat = player ? player.GetComponent<PlayerCombat>() : null;
            health = player ? player.GetComponent<Health>() : null;
            generator = run.Generator;
            if (combat)
            {
                combat.ParrySucceeded += OnParry;
                combat.FocusCompleted += OnFocus;
                combat.FocusCancelled += OnFocusCancel;
            }
            if (health)
            {
                health.Damaged += OnHurt;
                health.Healed += OnHealed;
                health.Died += OnDied;
            }
            if (generator) generator.RoomChanged += OnRoomChanged;
            EnemyBase.AnyKilled += OnKilled;
            Room.AnyCleared += OnCleared;

            Line("run_start", ("seed", run.Seed), ("floors", run.FloorCount), ("date", DateTime.Now.ToString("s")),
                 ("version", Application.version), ("editor", Application.isEditor),
                 ("masks", health ? health.Max : 0), ("ki_max", combat ? combat.MaxKi : 0f),
                 ("focus_cost", combat ? combat.FocusCost : 0f));
            nextSampleAt = 0f;
        }

        private void End(string why)
        {
            if (writer == null) return;
            if (why != "won" && run != null && run.RunOver && !run.Won) why = "died";
            if (run != null)
                Line("run_end", ("result", why), ("time", run.RunTime), ("floor", run.FloorIndex), ("kills", run.Kills),
                     ("revives", run.Revives), ("shinies", run.ShiniesEarned));
            if (combat)
            {
                combat.ParrySucceeded -= OnParry;
                combat.FocusCompleted -= OnFocus;
                combat.FocusCancelled -= OnFocusCancel;
            }
            if (health)
            {
                health.Damaged -= OnHurt;
                health.Healed -= OnHealed;
                health.Died -= OnDied;
            }
            if (generator) generator.RoomChanged -= OnRoomChanged;
            EnemyBase.AnyKilled -= OnKilled;
            Room.AnyCleared -= OnCleared;
            writer.Dispose();
            writer = null;
            run = null; combat = null; health = null; generator = null; room = null;
        }

        private void OnApplicationQuit() => End("quit");
        private void OnDestroy() => End("quit");

        private void Update()
        {
            if (writer == null || run == null || run.RunOver || !health) return;
            float t = run.RunTime;
            if (t < nextSampleAt) return;
            nextSampleAt = t + 1f;
            Line("sample", ("masks", health.Current), ("max", health.Max), ("ki", combat ? combat.Ki : 0f), ("room", RoomName));
        }

        // ================================================================== hooks

        private string RoomName => room ? room.name : "";

        private void OnRoomChanged(Room r, bool newFloor)
        {
            room = r;
            if (r) Line("room", ("room", r.name), ("type", r.Type.ToString()), ("cleared", r.State == Room.RoomState.Cleared));
        }

        private void OnCleared(Room r) => Line("clear", ("room", r ? r.name : ""), ("fight_time", r ? r.FightTime : 0f));

        private void OnHurt(DamageInfo info) =>
            Line("hurt", ("src", Src(info.Source)), ("n", info.Amount), ("masks", health ? health.Current : 0),
                 ("ki", combat ? combat.Ki : 0f), ("parryable", info.Parryable), ("room", RoomName));

        private void OnDied(DamageInfo info) => Line("death", ("src", Src(info.Source)), ("room", RoomName));
        private void OnHealed(int n) => Line("heal", ("n", n), ("masks", health ? health.Current : 0),
                                             ("focus", combat && combat.IsFocusing), ("room", RoomName));
        private void OnFocus() => Line("focus", ("ki", combat ? combat.Ki : 0f), ("room", RoomName));
        private void OnFocusCancel() => Line("focus_cancel", ("ki", combat ? combat.Ki : 0f), ("room", RoomName));
        private void OnParry(DamageInfo info) => Line("parry", ("src", Src(info.Source)), ("room", RoomName));

        private void OnKilled(EnemyBase e)
        {
            if (!e) return;
            Line("kill", ("enemy", Clean(e.name)), ("elite", e.IsElite), ("boss", e.IsBoss), ("room", RoomName));
        }

        // ================================================================== writing

        private static void Write(string ev, params (string key, object value)[] fields)
        {
            if (instance) instance.Line(ev, fields);
        }

        private void Line(string ev, params (string key, object value)[] fields)
        {
            if (writer == null) return;
            sb.Clear();
            sb.Append("{\"t\":").Append((run != null ? run.RunTime : 0f).ToString("0.00", CultureInfo.InvariantCulture));
            sb.Append(",\"ev\":");
            Str(ev);
            foreach (var (key, value) in fields)
            {
                sb.Append(',');
                Str(key);
                sb.Append(':');
                Value(value);
            }
            sb.Append('}');
            try { writer.WriteLine(sb.ToString()); }
            catch (Exception ex) { Debug.LogWarning($"Run log: {ex.Message}"); writer = null; }
        }

        private void Value(object v)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int i: sb.Append(i); break;
                case float f: sb.Append(f.ToString("0.##", CultureInfo.InvariantCulture)); break;
                case string s: Str(s); break;
                case IEnumerable<string> list:
                    sb.Append('[');
                    bool first = true;
                    foreach (var s in list) { if (!first) sb.Append(','); first = false; Str(s); }
                    sb.Append(']');
                    break;
                default: Str(v.ToString()); break;
            }
        }

        private void Str(string s)
        {
            sb.Append('"');
            foreach (char c in s ?? "")
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
        }

        private static string Name(Upgrade u) => u ? u.name : "";

        private static List<string> Names(List<Upgrade> items)
        {
            var names = new List<string>();
            if (items != null) foreach (var u in items) names.Add(Name(u));
            return names;
        }

        /// <summary>Who hit you: "Enemy_X" (body), "Enemy_X/SwipeHitbox" (an attack), "Enemy_X/shot", or a hazard's name.</summary>
        private static string Src(GameObject go)
        {
            if (!go) return "?";
            if (go.TryGetComponent(out EnemyProjectile p))
                return $"{Clean(string.IsNullOrEmpty(p.FiredBy) ? "?" : p.FiredBy)}/{(go.name == "EnemyProjectile" ? "shot" : go.name)}";
            var e = go.GetComponentInParent<EnemyBase>();
            if (e && e.gameObject != go) return $"{Clean(e.name)}/{go.name}";
            return Clean(go.name);
        }
        private static string Clean(string n) => n.Replace("(Clone)", "").Trim();
    }
}
