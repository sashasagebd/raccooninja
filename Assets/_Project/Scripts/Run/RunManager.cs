using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Raccooninja
{
    /// <summary>
    /// Owns a single run: seed, floor index, shinies, upgrade pool. Builds each floor via
    /// FloorGenerator. The previous floor is destroyed on descent, so you can't go back up.
    /// </summary>
    public class RunManager : MonoBehaviour
    {
        public static RunManager Instance { get; private set; }

        [SerializeField] private List<FloorConfig> floors = new();
        [Tooltip("0 = random seed each run.")]
        [SerializeField] private int seed;
        [SerializeField] private FloorGenerator generator;
        [SerializeField] private PlayerController player;
        [SerializeField] private List<Upgrade> upgradePool = new();
        [SerializeField] private GameObject pickupPrefab;
        [SerializeField] private float restartDelay = 2f;
        [Tooltip("Testing: floor index (0-based) the run starts on. 4 = first Trunk floor (after the Boss floor).")]
        [SerializeField, Min(0)] private int startFloor;
        [Tooltip("The lobby (Raccooninja ▸ Build Hub (Crown Nest)). Empty = the run starts straight away, as before.")]
        [SerializeField] private Hub hubPrefab;
        [Tooltip("Testing: skip the lobby and start the run as soon as you press Play.")]
        [SerializeField] private bool skipHub;
        [Tooltip("The bird in the first-launch cold open (the Nest Mother prefab: only its Art is used). Set by Build Hub.")]
        [SerializeField] private GameObject coldOpenBird;
        [Tooltip("Testing: play the cold open every time you enter the nest at launch (normally only on the first launch).")]
        [SerializeField] private bool alwaysPlayColdOpen;

        /// <summary>In the lobby (no run yet: no floor, no timer).</summary>
        public bool InHub { get; private set; }
        /// <summary>A lobby is set up (the menus offer "Back to the nest").</summary>
        public bool HasHub => hubPrefab;
        public int Seed { get; private set; }
        public int FloorIndex { get; private set; }
        public int FloorCount => floors.Count;
        public int Shinies { get; private set; }
        public bool RunOver { get; private set; }
        /// <summary>Every item the run can offer (Raccoon's Rummage digs a Common out of it).</summary>
        public IReadOnlyList<Upgrade> UpgradePool => upgradePool;
        /// <summary>The item pickup prefab (a swapped-out active item is dropped as one).</summary>
        public GameObject PickupPrefab => pickupPrefab;
        public bool Won { get; private set; }
        public int Kills { get; private set; }
        /// <summary>Times "Revive here (dev)" was used this run (shown in the run summary).</summary>
        public int Revives { get; private set; }
        public int ShiniesEarned { get; private set; }
        /// <summary>Seconds of play this run (game time, so pauses and hit-stops don't count).</summary>
        public float RunTime => (RunOver ? endTime : Time.time) - startTime;
        public PlayerStats PlayerStats => playerStats;
        /// <summary>Name of the current level (biome), from the floor config.</summary>
        public string LevelName => floors.Count == 0 ? "The Canopy"
            : floors[FloorIndex].isRoots ? "The Roots" : floors[FloorIndex].useTrunkZones ? "The Hollow Trunk" : "The Canopy";

        /// <summary>Floors per level (biome); a boss will close each level.</summary>
        public const int FloorsPerLevel = 3;
        /// <summary>Floors (0-based) that get a bath: one per level, never on a level's first floor.</summary>
        private readonly HashSet<int> bathFloors = new();

        /// <summary>Seed for the next run after a scene reload ("retry same seed"). 0 = normal.</summary>
        private static int pendingSeed;
        /// <summary>The next scene load goes straight into a run ("Try again" / "Restart run"), not to the lobby.</summary>
        private static bool skipHubOnce;
        /// <summary>Where the lobby is built: high above the tree, well clear of any floor.</summary>
        private static readonly Vector2 HubOrigin = new(0f, 400f);
        private Hub hub;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { pendingSeed = 0; skipHubOnce = false; }
        private float startTime, endTime;
        public FloorGenerator Generator => generator;
        public PlayerController Player => player;

        private Light2D globalLight;
        private Color defaultLightColor = Color.white;
        private float defaultLightIntensity = 1f;
        private Health playerHealth;
        private PlayerStats playerStats;

        private void Awake()
        {
            Instance = this;
            ConfigureLayerCollisions();
            upgradePool.RemoveAll(u => u == null || u.shelved); // shelved items never show up in a run
            if (generator == null) generator = GetComponent<FloorGenerator>();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            playerHealth = player.GetComponent<Health>();
            playerStats = player.GetComponent<PlayerStats>();

            foreach (var light in FindObjectsByType<Light2D>())
            {
                if (light.lightType != Light2D.LightType.Global) continue;
                globalLight = light;
                defaultLightColor = light.color;
                defaultLightIntensity = light.intensity;
                break;
            }
        }

        private void OnDestroy()
        {
            EnemyBase.AnyKilled -= OnEnemyKilled;
            RunLog.RunClosed("abandoned");
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            playerHealth.Died += OnPlayerDied;
            EnemyBase.AnyKilled += OnEnemyKilled;
            bool toHub = hubPrefab && !skipHub && !skipHubOnce;
            skipHubOnce = false;
            ScreenFade.FlashIn(0.4f); // every load (launch, death, restart) fades in
            if (toHub) EnterHub(intro: !SaveFile.Data.seenIntro || alwaysPlayColdOpen);
            else StartRun();
        }

        // ================================================================== lobby

        /// <summary>Build the lobby and put the player in it (no run yet).</summary>
        private void EnterHub(bool intro)
        {
            generator.Clear();
            hub = Instantiate(hubPrefab, HubOrigin, Quaternion.identity);
            hub.name = "Hub";
            InHub = true;
            RunOver = false;
            FloorIndex = 0;
            player.Teleport(hub.Spawn);

            var cam = Camera.main;
            if (cam)
            {
                cam.backgroundColor = hub.skyColor;
                BiomeBackground bg = floors.Count > 0 && floors[0] ? floors[0].background : null;
                ParallaxBackground.For(cam).Show(bg);
                if (bg && bg.hideRoomBackdrops) hub.HideBackdrop();
                if (cam.TryGetComponent(out RoomCamera rc)) rc.SetFixedBounds(hub.Bounds);
            }
            if (globalLight)
            {
                globalLight.color = hub.lightColor;
                globalLight.intensity = hub.lightIntensity;
            }
            if (intro) PlayColdOpen();
            else DebugHUD.Message("The Crown Nest");
        }

        /// <summary>
        /// The bird-snatch cold open (first launch; the pause menu's dev option replays it). Skippable once it's been
        /// seen, and always in the editor.
        /// </summary>
        public void PlayColdOpen()
        {
            if (!InHub || !hub || ColdOpen.Playing) return;
            bool skippable = SaveFile.Data.seenIntro || Application.isEditor;
            ColdOpen.Play(hub, player, coldOpenBird, skippable, () => DebugHUD.Message("The Crown Nest"));
        }

        /// <summary>Walked off the lobby's drop-off edge: tear the lobby down and start the run.</summary>
        public void LeaveHub()
        {
            if (!InHub) return;
            InHub = false;
            if (hub) Destroy(hub.gameObject);
            hub = null;
            if (Camera.main && Camera.main.TryGetComponent(out RoomCamera rc)) rc.ClearFixedBounds();
            Sfx.Play("floor_exit", 1f, 0f);
            ScreenFade.FlashIn(0.45f); // hides the jump to floor 1
            StartRun();
        }

        private int bossesThisRun;

        private void OnEnemyKilled(EnemyBase e)
        {
            if (RunOver) return;
            Kills++;
            if (e && e.IsBoss)
            {
                bossesThisRun++;
                SaveFile.Data.bossKills++;
                TrashTokenPickup.Burst((Vector2)e.transform.position + Vector2.up, TokensPerBoss);
            }
        }

        /// <summary>Trash Tokens a boss bursts into (the meta currency, GameDesign §3).</summary>
        public const int TokensPerBoss = 3;
        /// <summary>Trash Tokens picked up this run (they're saved as soon as you get them).</summary>
        public int TokensThisRun { get; private set; }

        public void AddTrashTokens(int amount)
        {
            if (amount <= 0) return;
            TokensThisRun += amount;
            SaveFile.Data.trashTokens += amount;
            SaveFile.Write();
            DebugHUD.Message($"Trash Token! ({SaveFile.Data.trashTokens} in the hoard)", 1.5f);
        }

        /// <summary>Keep how the run ended (NPCs react to it) and save.</summary>
        private void RecordRunEnd(bool won)
        {
            var save = SaveFile.Data;
            if (won) save.wins++; else save.deaths++;
            save.lastRun = won ? 2 : 1;
            save.lastRunBosses = bossesThisRun;
            if (!won) // the Old Badger Sensei moves in after your first fall (with his dummy)
            {
                SaveFile.Unlock(BadgerSenseiId, write: false);
                SaveFile.Unlock(Hub.TrainingDummyId, write: false);
            }
            SaveFile.Write();
        }

        public const string BadgerSenseiId = "BadgerSensei";

        /// <summary>
        /// Player and enemy bodies are solid to each other (you can't walk through enemies, and can stand on them).
        /// Enemies pass through each other. Attack triggers don't collide with anything physically.
        /// </summary>
        public static void ConfigureLayerCollisions()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int enemy = LayerMask.NameToLayer("Enemy");
            int enemyAttack = LayerMask.NameToLayer("EnemyAttack");
            int ground = LayerMask.NameToLayer("Ground");
            if (playerLayer < 0 || enemy < 0 || enemyAttack < 0) return;
            Physics2D.IgnoreLayerCollision(playerLayer, enemy, false);
            Physics2D.IgnoreLayerCollision(enemy, enemy, true);
            Physics2D.IgnoreLayerCollision(enemyAttack, enemy, true);
            Physics2D.IgnoreLayerCollision(enemyAttack, enemyAttack, true);
            if (ground >= 0) Physics2D.IgnoreLayerCollision(enemyAttack, ground, true);
            int slope = LayerMask.NameToLayer("Slope"); // stair ramps: the player and enemies walk on them, attacks pass through
            if (slope >= 0)
            {
                Physics2D.IgnoreLayerCollision(slope, enemy, false);
                Physics2D.IgnoreLayerCollision(slope, enemyAttack, true);
            }
        }

        private readonly HashSet<object> roomsSeenThisRun = new();

        public void StartRun()
        {
            Seed = pendingSeed != 0 ? pendingSeed : seed != 0 ? seed : Random.Range(1, int.MaxValue);
            pendingSeed = 0;
            startTime = Time.time;
            RunLog.RunStarted(this);
            Kills = ShiniesEarned = bossesThisRun = TokensThisRun = 0;
            PickBathFloors();
            roomsSeenThisRun.Clear(); // each floor avoids rooms used earlier in the run
            Won = false;
            SaveFile.Data.runsStarted++;
            SaveFile.Data.lastRun = 0; // abandoning a run (back to the nest from pause) counts as neither
            SaveFile.Write();
            FloorIndex = Mathf.Clamp(startFloor, 0, Mathf.Max(0, floors.Count - 1));
            Shinies = 0;
            RunOver = false;
            BuildFloor();
            GiveSmithedItem();
        }

        /// <summary>The Common smithed at Tinker's workbench: you start the run with it (it's used up).</summary>
        private void GiveSmithedItem()
        {
            var save = SaveFile.Data;
            if (string.IsNullOrEmpty(save.smithedItem)) return;
            Upgrade item = null;
            foreach (var u in upgradePool) if (u && u.name == save.smithedItem) { item = u; break; }
            save.smithedItem = "";
            SaveFile.Write();
            if (item == null || playerStats == null) return;
            playerStats.Apply(item);
            DebugHUD.Message($"Smithed by Tinker: {item.displayName} ({item.description})", 4f);
        }

        public void GoToNextFloor()
        {
            if (RunOver) return;
            FloorIndex++;
            if (FloorIndex >= floors.Count)
            {
                FloorIndex = floors.Count - 1;
                RunOver = true;
                Won = true;
                endTime = Time.time;
                RecordRunEnd(won: true);
                RunLog.Won();
                GameMenus.ShowRunEnd(victory: true);
                return;
            }
            BuildFloor();
        }

        private void BuildFloor()
        {
            if (floors.Count == 0)
            {
                Debug.LogError("RunManager has no FloorConfigs. Run Raccooninja ▸ Build Canopy Content.");
                return;
            }
            FloorConfig config = floors[FloorIndex];
            AIDifficulty.Level = FloorIndex;
            RunLog.Floor(FloorIndex, config);
            int floorSeed = unchecked(Seed + FloorIndex * 7919);
            Vector2 spawn = generator.Build(config, floorSeed, player.transform, upgradePool, pickupPrefab,
                                            includeBath: bathFloors.Contains(FloorIndex), roomsSeenThisRun: roomsSeenThisRun);
            if (generator.ArrivesFalling)
            {
                // Floor change (Dec 2026): no teleport feel. You fell through the exit hole; a quick blink hides the swap and
                // you're still falling, now down the new floor's long chute into the start room.
                player.TeleportFalling(spawn, 6f);
                if (FloorIndex > 0) ScreenFade.FlashIn(0.3f);
            }
            else player.Teleport(spawn);
            if (Camera.main)
            {
                Camera.main.backgroundColor = config.backgroundTint;
                ParallaxBackground.For(Camera.main).Show(config.background); // sets its own clear color
            }
            if (globalLight)
            {
                globalLight.color = config.overrideGlobalLight ? config.globalLightColor : defaultLightColor;
                globalLight.intensity = config.overrideGlobalLight ? config.globalLightIntensity : defaultLightIntensity;
            }
            DebugHUD.Message($"Floor {FloorIndex + 1}");
        }

        /// <summary>
        /// Exactly one bath per level, on a random floor that isn't the level's first (seeded by the run). A level is a run
        /// of ordinary floors; boss floors end one (and never get a bath).
        /// </summary>
        private void PickBathFloors()
        {
            bathFloors.Clear();
            var rng = new System.Random(unchecked(Seed * 31 + 7));
            int first = 0;
            for (int i = 0; i <= floors.Count; i++)
            {
                bool boss = i < floors.Count && floors[i] && floors[i].isBossFloor;
                bool levelEnds = i == floors.Count || boss || i - first == FloorsPerLevel;
                if (!levelEnds) continue;
                if (i - first >= 2) bathFloors.Add(rng.Next(first + 1, i)); // floors 2..n of the level
                first = boss ? i + 1 : i;
            }
        }

        public void AddShinies(int amount)
        {
            Shinies += Mathf.Max(0, amount);
            ShiniesEarned += Mathf.Max(0, amount);
            if (amount > 0) RunLog.Shinies(amount, Shinies);
        }

        public bool TrySpendShinies(int amount)
        {
            if (Shinies < amount) return false;
            Shinies -= amount;
            RunLog.Spent(amount, Shinies);
            return true;
        }

        private void OnPlayerDied(DamageInfo _)
        {
            if (InHub) { StartCoroutine(ReloadAfter(restartDelay)); return; } // nothing to lose in the lobby
            if (RunOver) return;
            RunOver = true;
            endTime = Time.time;
            RecordRunEnd(won: false);
            player.GetComponent<PlayerInputReader>().enabled = false;
            StartCoroutine(ShowDeathScreenAfter(restartDelay * 0.6f)); // let the death animation play first
        }

        private IEnumerator ShowDeathScreenAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            GameMenus.ShowRunEnd(victory: false);
        }

        /// <summary>
        /// Dev testing: undo the death. Full health, back where you fell, same floor, items and shinies; the run
        /// timer keeps going. A few seconds of invulnerability so whatever killed you can't do it again instantly.
        /// </summary>
        public void ReviveHere()
        {
            if (!RunOver || Won) return;
            RunOver = false;
            Revives++;
            RunLog.Revived();
            playerHealth.Revive();
            playerHealth.GrantInvulnerability(2.5f);
            player.GetComponent<PlayerInputReader>().enabled = true;
            DebugHUD.Message("Revived (dev)");
        }

        private IEnumerator ReloadAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            ReloadScene();
        }

        /// <summary>Start a new run straight away, skipping the lobby. sameSeed: the same floors again (practice a run).</summary>
        public void Restart(bool sameSeed)
        {
            pendingSeed = sameSeed ? Seed : 0;
            skipHubOnce = true;
            ReloadScene();
        }

        /// <summary>End the run (if any) and go back to the lobby. Later: bank the run's Trash Tokens first.</summary>
        public void ReturnToHub()
        {
            pendingSeed = 0;
            skipHubOnce = false;
            ReloadScene();
        }

        /// <summary>Simplest reliable reset: reload the scene (the RunManager then puts you in the lobby or a new run).</summary>
        public static void ReloadScene()
        {
            HitStop.SetPaused(false);
            Time.timeScale = HitStop.BaseTimeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
