using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Raccooninja
{
    /// <summary>
    /// Dev testing scene controller. Draws a panel (Tab to toggle) to add/remove any item,
    /// toggle god mode / infinite Ki / training-dummy enemy, change the respawn delay, and
    /// slow down time to inspect hitboxes. The player auto-revives on death.
    /// </summary>
    public class DevSandbox : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private EnemySpawner[] spawners = System.Array.Empty<EnemySpawner>();
        [SerializeField] private List<Upgrade> items = new();
        [SerializeField] private Transform playerSpawn;
        [SerializeField] private float reviveDelay = 1f;

        private PlayerStats stats;
        private PlayerCombat combat;
        private Health health;
        private PlayerCombatVisuals combatVisuals;
        private PlayerEffects effects;

        private bool showPanel = true;
        private bool godMode;
        private bool infiniteKi;
        private bool enemyAI = true;
        private float timeScale = 1f;
        private Vector2 scroll;
        private float reviveAt = float.PositiveInfinity;
        private GUIStyle label, small, header;

        private void Awake()
        {
            RunManager.ConfigureLayerCollisions();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            stats = player.GetComponent<PlayerStats>();
            combat = player.GetComponent<PlayerCombat>();
            health = player.GetComponent<Health>();
            combatVisuals = player.GetComponent<PlayerCombatVisuals>();
            health.Died += _ => reviveAt = Time.unscaledTime + reviveDelay;
            items.RemoveAll(i => i == null);
#if UNITY_EDITOR
            // Editor convenience: always offer every Upgrade asset in the project, including new ones.
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:Upgrade"))
            {
                var u = UnityEditor.AssetDatabase.LoadAssetAtPath<Upgrade>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (u != null && !items.Contains(u)) items.Add(u);
            }
            items.Sort((a, b) => string.CompareOrdinal(a.displayName, b.displayName));
#endif
        }

        private void OnDestroy()
        {
            HitStop.BaseTimeScale = 1f;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame) showPanel = !showPanel;

            if (Time.unscaledTime >= reviveAt)
            {
                reviveAt = float.PositiveInfinity;
                health.Revive();
                ResetPosition();
                DebugHUD.Message("Revived");
            }

            health.GodMode = godMode;
            if (infiniteKi) combat.AddKi(combat.MaxKi);
        }

        /// <summary>Open the 1-of-3 card screen with a real loot-table roll (rarity odds of the given floor).</summary>
        private void TestCardPick(int floorIndex)
        {
            var stats = player.GetComponent<PlayerStats>();
            var offer = LootTable.RollOffer(items, stats, floorIndex, 3, new System.Random());
            CardPicker.Open(offer, stats, item => stats.Apply(item), null, $"Test offer (floor {floorIndex + 1} odds)");
        }

        private void ResetPosition()
        {
            if (playerSpawn) player.Teleport(playerSpawn.position);
        }

        private void SetTimeScale(float value)
        {
            timeScale = value;
            HitStop.BaseTimeScale = value;
            if (Time.timeScale > 0f) Time.timeScale = value; // don't cut a hit-stop short
        }

        // ------------------------------------------------------------------ panel

        private void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true, wordWrap = true };
            header ??= new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, richText = true };

            const float w = 340f;
            if (!showPanel)
            {
                GUI.Label(new Rect(Screen.width - 190, 10, 180, 24), "<color=#aaaaaa>Tab: dev panel</color>", label);
                return;
            }

            var area = new Rect(Screen.width - w - 12, 12, w, Screen.height - 24);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10, area.y + 8, area.width - 20, area.height - 16));
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("DEV SANDBOX  <size=12><color=#aaaaaa>(Tab to hide)</color></size>", header);

            // ---- Items
            GUILayout.Space(6);
            GUILayout.Label("<b>Items</b>", label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Card pick (floor 1 odds)")) TestCardPick(0);
            if (GUILayout.Button("Card pick (floor 6 odds)")) TestCardPick(5);
            GUILayout.EndHorizontal();
            foreach (var item in items)
            {
                if (item == null) continue;
                int count = stats.Count(item);
                GUILayout.BeginHorizontal();
                string countText = count > 0 ? $"<color=#ffd34d>x{count}</color>" : "<color=#666666>x0</color>";
                GUILayout.Label($"{countText}  {item.displayName}", label, GUILayout.Width(200));
                GUI.enabled = count > 0;
                if (GUILayout.Button("−", GUILayout.Width(36))) stats.Remove(item);
                GUI.enabled = true;
                if (GUILayout.Button("+", GUILayout.Width(36))) stats.Apply(item);
                GUILayout.EndHorizontal();
                string tag = item.tags == BuildTag.None ? "General" : item.tags.ToString();
                string kind = item.effect != null ? "effect" : "stat";
                string rarityHex = ColorUtility.ToHtmlStringRGB(ItemText.RarityColor(item.rarity));
                GUILayout.Label($"<color=#{rarityHex}>{item.rarity}</color> <color=#7fb8ff>[{tag} · {kind}]</color> <color=#999999>{item.description}</color>", small);
            }
            if (GUILayout.Button("Remove all items")) stats.ResetAll();

            // ---- Live effect / build status
            if (effects == null) effects = player.GetComponent<PlayerEffects>();
            GUILayout.Space(6);
            GUILayout.Label($"<b>Builds</b>  <size=12>Shadow {stats.TagCount(BuildTag.Shadow)} · " +
                            $"Pogo {stats.TagCount(BuildTag.Pogo)} · Riposte {stats.TagCount(BuildTag.Riposte)}</size>", label);
            if (effects != null)
                foreach (string line in effects.StatusLines())
                    GUILayout.Label($"<color=#b8ffb8>{line}</color>", small);
            if (combat) GUILayout.Label($"<color=#999999>Slash damage: {combat.SlashDamage:0.#}</color>", small);

            // ---- Player
            GUILayout.Space(10);
            GUILayout.Label("<b>Player</b>", label);
            DevSettings.InfiniteHealth = GUILayout.Toggle(DevSettings.InfiniteHealth, " Infinite health (F1 or `, any scene; hits still land)");
            godMode = GUILayout.Toggle(godMode, " God mode (no damage)");
            infiniteKi = GUILayout.Toggle(infiniteKi, " Infinite Ki");
            NavDebug.ShowPaths = GUILayout.Toggle(NavDebug.ShowPaths, " Show enemy paths + chosen spots (turn on Gizmos in the Game view)");
            int alerted = 0;
            foreach (var e in EnemyBase.AllActive) if (e && e.IsAlerted) alerted++;
            GUILayout.Label($"  AI: melee slots {AttackTokens.Active}/{AttackTokens.Budget} · shots {AttackTokens.RangedLastSecond}/{AttackTokens.RangedPerSecond} per s · " +
                            $"gap {AttackTokens.Gap:0.00}s · alerted {alerted}/{EnemyBase.AllActive.Count}");
            if (combatVisuals)
                combatVisuals.ShowHitboxOverlay = GUILayout.Toggle(combatVisuals.ShowHitboxOverlay, " Show slash hitboxes");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Heal full")) health.Heal(health.Max);
            if (GUILayout.Button("Fill Ki")) combat.AddKi(combat.MaxKi);
            if (GUILayout.Button("Reset position")) ResetPosition();
            GUILayout.EndHorizontal();

            // ---- Enemies
            GUILayout.Space(10);
            GUILayout.Label("<b>Enemies</b>", label);
            bool ai = GUILayout.Toggle(enemyAI, " Enemy AI on (off = training dummy)");
            if (ai != enemyAI)
            {
                enemyAI = ai;
                foreach (var s in spawners) if (s) s.AIEnabled = ai;
            }
            if (spawners.Length > 0 && spawners[0])
            {
                float current = spawners[0].RespawnDelay;
                GUILayout.Label($"Respawn delay: {current:0.0}s", label);
                float delay = GUILayout.HorizontalSlider(current, 0f, 5f);
                if (!Mathf.Approximately(delay, current))
                    foreach (var s in spawners) if (s) s.RespawnDelay = delay;
                GUILayout.Space(4);
            }
            foreach (var s in spawners)
            {
                if (!s) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{s.EnemyName}  <color=#999999>kills {s.Kills}</color>", label, GUILayout.Width(200));
                if (GUILayout.Button("Respawn")) s.Spawn();
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Respawn all"))
                foreach (var s in spawners) if (s) s.Spawn();

            // ---- Time
            GUILayout.Space(10);
            GUILayout.Label($"<b>Time scale</b>: {timeScale:0.00}×  <size=12><color=#aaaaaa>(slow-mo to inspect hitboxes)</color></size>", label);
            float ts = GUILayout.HorizontalSlider(timeScale, 0.05f, 1f);
            if (!Mathf.Approximately(ts, timeScale)) SetTimeScale(ts);
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("0.1×")) SetTimeScale(0.1f);
            if (GUILayout.Button("0.25×")) SetTimeScale(0.25f);
            if (GUILayout.Button("0.5×")) SetTimeScale(0.5f);
            if (GUILayout.Button("1×")) SetTimeScale(1f);
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
