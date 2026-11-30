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
        [Tooltip("Testing: floor index (0-based) the run starts on. 3 = first Trunk floor.")]
        [SerializeField, Min(0)] private int startFloor;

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
        public int ShiniesEarned { get; private set; }
        /// <summary>Seconds of play this run (game time, so pauses and hit-stops don't count).</summary>
        public float RunTime => (RunOver ? endTime : Time.time) - startTime;
        public PlayerStats PlayerStats => playerStats;
        /// <summary>Name of the current level (biome), from the floor config.</summary>
        public string LevelName => floors.Count > 0 && floors[FloorIndex].useTrunkZones ? "The Hollow Trunk" : "The Canopy";

        /// <summary>Floors per level (biome); a boss will close each level.</summary>
        public const int FloorsPerLevel = 3;
        /// <summary>Floors (0-based) that get a bath: one per level, never on a level's first floor.</summary>
        private readonly HashSet<int> bathFloors = new();

        /// <summary>Seed for the next run after a scene reload ("retry same seed"). 0 = normal.</summary>
        private static int pendingSeed;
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
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            playerHealth.Died += OnPlayerDied;
            EnemyBase.AnyKilled += OnEnemyKilled;
            StartRun();
        }

        private void OnEnemyKilled(EnemyBase _) { if (!RunOver) Kills++; }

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
            Kills = ShiniesEarned = 0;
            PickBathFloors();
            roomsSeenThisRun.Clear(); // each floor avoids rooms used earlier in the run
            Won = false;
            FloorIndex = Mathf.Clamp(startFloor, 0, Mathf.Max(0, floors.Count - 1));
            Shinies = 0;
            RunOver = false;
            BuildFloor();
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
            int floorSeed = unchecked(Seed + FloorIndex * 7919);
            Vector2 spawn = generator.Build(config, floorSeed, player.transform, upgradePool, pickupPrefab,
                                            includeBath: bathFloors.Contains(FloorIndex), roomsSeenThisRun: roomsSeenThisRun);
            player.Teleport(spawn);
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
        }

        public bool TrySpendShinies(int amount)
        {
            if (Shinies < amount) return false;
            Shinies -= amount;
            return true;
        }

        private void OnPlayerDied(DamageInfo _)
        {
            if (RunOver) return;
            RunOver = true;
            endTime = Time.time;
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
            playerHealth.Revive();
            playerHealth.GrantInvulnerability(2.5f);
            player.GetComponent<PlayerInputReader>().enabled = true;
            DebugHUD.Message("Revived (dev)");
        }

        /// <summary>Start over. sameSeed: the same floors again (practice a run).</summary>
        public void Restart(bool sameSeed)
        {
            pendingSeed = sameSeed ? Seed : 0;
            ReloadScene();
        }

        /// <summary>Simplest reliable reset for now. Later: return to a hub scene and keep meta currency.</summary>
        public static void ReloadScene()
        {
            HitStop.SetPaused(false);
            Time.timeScale = HitStop.BaseTimeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
