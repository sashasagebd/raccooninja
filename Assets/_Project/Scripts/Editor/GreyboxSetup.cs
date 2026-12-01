using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Menu: Raccooninja ▸ Build Canopy Content.
    /// Creates layers, a placeholder sprite, Player/Enemy/Pickup prefabs, 4 room templates,
    /// upgrades, 3 floor configs and a playable Tower scene. Safe to re-run (overwrites the
    /// generated assets, so don't hand-edit those—duplicate them first).
    /// </summary>
    public static class GreyboxSetup
    {
        private const string Root = "Assets/_Project";
        private const string ArtDir = Root + "/Art/Placeholder";
        internal const string PrefabDir = Root + "/Prefabs";
        private const string RoomDir = PrefabDir + "/Rooms";
        private const string DataDir = Root + "/Data";
        private const string UpgradeDir = DataDir + "/Upgrades";
        internal const string FloorDir = DataDir + "/Floors";
        private const string ScenePath = "Assets/Scenes/Tower.unity";
        internal const string TemplateScene = "Assets/Scenes/SampleScene.unity";

        private static readonly Vector2 RoomSize = new(40f, 24f);
        private static readonly Color WallColor = new(0.32f, 0.32f, 0.38f);
        internal static readonly Color BlockerColor = new(0.55f, 0.4f, 0.25f);
        private static readonly Color PlatformColor = new(0.42f, 0.42f, 0.48f);

        private static int groundLayer, playerLayer, enemyLayer, enemyAttackLayer;

        [MenuItem("Raccooninja/Build Canopy Content")]
        public static void Build()
        {
            if (!EditorUtility.DisplayDialog("Build Canopy Content",
                    "This creates/overwrites generated prefabs and data under Assets/_Project and the scene " +
                    ScenePath + ". Continue?", "Build", "Cancel"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureLayers();
            RunManager.ConfigureLayerCollisions(); // also written to Physics2D settings
            EnsureFolders();

            Sprite square = CreateSquareSprite();
            GameObject player = CreatePlayerPrefab(square);
            GameObject enemy = CreateEnemyPrefab(square);
            GameObject pickup = CreatePickupPrefab(square);
            var rooms = new List<RoomTemplate>(); // V1 rooms retired Nov 28: floors use V3 with the hand-made + mock-up rooms
            List<Upgrade> upgrades = CreateUpgrades();
            List<FloorConfig> floors = CreateFloors(rooms, enemy);
            AssignEnemyPools();
            CreateScene(player, pickup, upgrades, floors, square);
            // Rebuilding the Player/enemy prefabs and the scene drops the art setup: put it back.
            ApplyPlayerArt();
            ApplyEnemyArt();
            ApplyAIProfiles();
            ApplyPixelCamera(ScenePath);

            AssetDatabase.SaveAssets();
            Debug.Log("Raccooninja greybox built. Open Assets/Scenes/Tower.unity and press Play.");
        }

        // ------------------------------------------------------------------ setup

        private static void EnsureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            int Ensure(string name)
            {
                for (int i = 0; i < layers.arraySize; i++)
                    if (layers.GetArrayElementAtIndex(i).stringValue == name) return i;
                for (int i = 6; i < layers.arraySize; i++)
                {
                    SerializedProperty p = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(p.stringValue))
                    {
                        p.stringValue = name;
                        return i;
                    }
                }
                throw new System.Exception($"No free layer slot for '{name}'.");
            }

            groundLayer = Ensure("Ground");
            playerLayer = Ensure("Player");
            enemyLayer = Ensure("Enemy");
            enemyAttackLayer = Ensure("EnemyAttack");
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolders()
        {
            foreach (string dir in new[] { ArtDir, UpgradeDir, FloorDir })
            {
                string[] parts = dir.Split('/');
                string current = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = current + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                    current = next;
                }
            }
        }

        private static Sprite CreateSquareSprite()
        {
            string path = ArtDir + "/Square.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var pixels = Enumerable.Repeat(new Color32(255, 255, 255, 255), 16 * 16).ToArray();
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Axis-aligned box from bottom-left corner + size, in parent-local units.</summary>
        private static GameObject Box(string name, Transform parent, Vector2 min, Vector2 size, Sprite sprite,
                                      Color color, int layer, bool collider, int order = 0)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = min + size * 0.5f;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            if (collider) go.AddComponent<BoxCollider2D>(); // auto-sized to the 1x1 sprite, scaled by transform
            return go;
        }

        private static void Set(Object target, string property, System.Action<SerializedProperty> assign)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null)
            {
                Debug.LogError($"{target.GetType().Name} has no serialized field '{property}'.");
                return;
            }
            assign(p);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetList<T>(Object target, string property, IList<T> items) where T : Object =>
            Set(target, property, p =>
            {
                p.arraySize = items.Count;
                for (int i = 0; i < items.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            });

        private static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static T CreateOrLoad<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ------------------------------------------------------------------ prefabs

        private static GameObject CreatePlayerPrefab(Sprite sq)
        {
            var root = new GameObject("Player") { layer = playerLayer };
            var rb = root.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            var capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.8f, 1.5f);

            root.AddComponent<PlayerInputReader>();
            root.AddComponent<PlayerStats>();
            var health = root.AddComponent<Health>();
            Set(health, "team", p => p.enumValueIndex = (int)Team.Player);
            Set(health, "maxHealth", p => p.intValue = 5);
            Set(health, "invulnerabilityTime", p => p.floatValue = 1f);
            var controller = root.AddComponent<PlayerController>();
            var combat = root.AddComponent<PlayerCombat>();

            // Silhouette placeholder: dark body, glowing mask band, red scarf.
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            Box("Body", visual.transform, new Vector2(-0.4f, -0.75f), new Vector2(0.8f, 1.5f), sq,
                new Color(0.1f, 0.1f, 0.13f), playerLayer, false, 10);
            Box("MaskBand", visual.transform, new Vector2(-0.1f, 0.3f), new Vector2(0.55f, 0.16f), sq,
                new Color(0.75f, 0.95f, 1f), playerLayer, false, 11);
            Box("Scarf", visual.transform, new Vector2(-0.75f, 0.05f), new Vector2(0.5f, 0.14f), sq,
                new Color(0.85f, 0.15f, 0.15f), playerLayer, false, 9);

            Set(controller, "visual", p => p.objectReferenceValue = visual.transform);
            Set(controller, "groundMask", p => p.intValue = 1 << groundLayer);
            Set(combat, "hitMask", p => p.intValue = (1 << enemyLayer) | (1 << enemyAttackLayer));
            var combatVisuals = root.AddComponent<PlayerCombatVisuals>();
            Set(combatVisuals, "body", p => p.objectReferenceValue = visual.transform);
            root.AddComponent<PlayerEffects>();
            var feel = root.AddComponent<PlayerFeel>();
            Set(feel, "visual", p => p.objectReferenceValue = visual.transform);

            return SavePrefab(root, PrefabDir + "/Player.prefab");
        }

        private static GameObject CreateEnemyPrefab(Sprite sq)
        {
            var root = new GameObject("RoninRat") { layer = enemyLayer };
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            var body = root.AddComponent<BoxCollider2D>();
            body.size = new Vector2(0.9f, 0.9f);
            var health = root.AddComponent<Health>();
            Set(health, "team", p => p.enumValueIndex = (int)Team.Enemy);
            Set(health, "maxHealth", p => p.intValue = 40); // player slash = 10
            var melee = root.AddComponent<EnemyMelee>();

            GameObject sprite = Box("Body", root.transform, new Vector2(-0.5f, -0.5f), Vector2.one, sq,
                new Color(0.7f, 0.25f, 0.25f), enemyLayer, false, 5);
            Box("Eye", root.transform, new Vector2(0.15f, 0.1f), new Vector2(0.25f, 0.15f), sq,
                Color.white, enemyLayer, false, 6);

            var contact = new GameObject("ContactDamage") { layer = enemyAttackLayer };
            contact.transform.SetParent(root.transform, false);
            var contactCol = contact.AddComponent<BoxCollider2D>();
            contactCol.size = new Vector2(1.1f, 1.1f); // body (0.9) + margin: bodies are solid
            contactCol.isTrigger = true;
            var contactHb = contact.AddComponent<EnemyHitbox>();
            Set(contactHb, "parryable", p => p.boolValue = false);

            GameObject slash = Box("Slash", root.transform, new Vector2(0.4f, -0.45f), new Vector2(1.7f, 0.9f), sq,
                new Color(1f, 1f, 1f, 0.45f), enemyAttackLayer, true, 7);
            slash.GetComponent<BoxCollider2D>().isTrigger = true;
            slash.GetComponent<SpriteRenderer>().enabled = false;
            var slashHb = slash.AddComponent<EnemyHitbox>();
            Set(slashHb, "parryable", p => p.boolValue = true);

            Set(melee, "attackHitbox", p => p.objectReferenceValue = slashHb);
            Set(melee, "body", p => p.objectReferenceValue = sprite.GetComponent<SpriteRenderer>());
            Set(melee, "groundMask", p => p.intValue = 1 << groundLayer);
            Set(melee, "backsteps", p => p.boolValue = true); // Ronin Rat only: clones turn it off
            Set(melee, "recoverTime", p => p.floatValue = 0.4f); // Dec 2026: shorter gaps between attacks
            Set(melee, "attackCooldown", p => p.floatValue = 0.9f); // Dec 2026: more time between attacks (Ronin Rat only)

            return SavePrefab(root, PrefabDir + "/Enemy_RoninRat.prefab");
        }

        private static GameObject CreatePickupPrefab(Sprite sq)
        {
            var root = new GameObject("UpgradePickup");
            var col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.6f;
            col.isTrigger = true;
            GameObject visual = Box("Visual", root.transform, new Vector2(-0.35f, -0.35f), new Vector2(0.7f, 0.7f), sq,
                new Color(1f, 0.85f, 0.2f), 0, false, 8);
            visual.transform.localRotation = Quaternion.Euler(0, 0, 45f);
            var pickup = root.AddComponent<UpgradePickup>();
            Set(pickup, "visual", p => p.objectReferenceValue = visual.GetComponent<SpriteRenderer>());
            return SavePrefab(root, PrefabDir + "/UpgradePickup.prefab");
        }

        // ------------------------------------------------------------------ rooms

        private struct RoomSpec
        {
            public string Name;
            public RoomTypeMask Types;
            public Rect[] Platforms;
            public Rect[] Spikes;
            public Vector2[] EnemySpawns;
            public Color Background;
            // Optional (Level 2+). Colors with alpha 0 fall back to the defaults.
            public Color Wall, Platform;
            public Rect[] Sap;
            public Rect[] BouncePads;
            public (Rect rect, Color color)[] Decor; // visual only, no collision
        }

        private static List<RoomTemplate> CreateRoomTemplates(Sprite sq, RoomSkin skin = null)
        {
            // Floor surface is y = 1. Max jump ≈ 3.8, so platform tops are spaced 3 apart.
            var specs = new[]
            {
                new RoomSpec
                {
                    Name = "Room_Arena", Types = RoomTypeMask.All, Background = new Color(0.12f, 0.12f, 0.17f),
                    Platforms = new[] { new Rect(5, 3.5f, 7, 0.5f), new Rect(28, 3.5f, 7, 0.5f), new Rect(14, 6.5f, 12, 0.5f) },
                    EnemySpawns = new[] { new Vector2(8, 2), new Vector2(32, 2), new Vector2(15, 2), new Vector2(25, 2) },
                },
                new RoomSpec
                {
                    Name = "Room_Tiers", Types = RoomTypeMask.All, Background = new Color(0.1f, 0.13f, 0.15f),
                    Platforms = new[]
                    {
                        new Rect(4, 3.5f, 5, 0.5f), new Rect(10, 6.5f, 5, 0.5f), new Rect(16, 9.5f, 8, 0.5f),
                        new Rect(25, 6.5f, 5, 0.5f), new Rect(31, 3.5f, 5, 0.5f),
                    },
                    EnemySpawns = new[] { new Vector2(6, 2), new Vector2(34, 2), new Vector2(12, 8), new Vector2(27, 8) },
                },
                new RoomSpec
                {
                    Name = "Room_Spikes", Types = RoomTypeMask.Combat, Background = new Color(0.15f, 0.1f, 0.12f),
                    Platforms = new[] { new Rect(6, 4f, 6, 0.5f), new Rect(28, 4f, 6, 0.5f) },
                    Spikes = new[] { new Rect(7, 1, 4, 0.5f), new Rect(29, 1, 4, 0.5f) },
                    EnemySpawns = new[] { new Vector2(3, 2), new Vector2(15, 2), new Vector2(25, 2), new Vector2(37, 2) },
                },
                new RoomSpec
                {
                    Name = "Room_Pillars", Types = RoomTypeMask.Combat, Background = new Color(0.11f, 0.14f, 0.12f),
                    Platforms = new[] { new Rect(10, 1, 2, 3), new Rect(28, 1, 2, 3), new Rect(15, 6.5f, 10, 0.5f) },
                    EnemySpawns = new[] { new Vector2(5, 2), new Vector2(15, 2), new Vector2(25, 2), new Vector2(35, 2) },
                },
            };

            var result = new List<RoomTemplate>();
            foreach (RoomSpec spec in specs) result.Add(BuildRoom(spec, sq, skin));
            return result;
        }

        private static RoomTemplate BuildRoom(RoomSpec spec, Sprite sq, RoomSkin skin = null)
        {
            float w = RoomSize.x, h = RoomSize.y;
            // With a skin, geometry uses tiled pixel-art sprites (same colliders); otherwise flat colored boxes.
            GameObject Geo(string name, Transform parent, Vector2 min, Vector2 size, Sprite art, Color fallback,
                           int layer, bool collider, int order = 0) =>
                art != null ? SkinBox(name, parent, min, size, art, layer, collider, order)
                            : Box(name, parent, min, size, sq, fallback, layer, collider, order);
            Color wallColor = spec.Wall.a > 0f ? spec.Wall : WallColor;
            Color platformColor = spec.Platform.a > 0f ? spec.Platform : PlatformColor;
            var root = new GameObject(spec.Name);
            var template = root.AddComponent<RoomTemplate>();
            template.allowedTypes = spec.Types;
            template.supportedSides = Side.All;

            Geo("Background", root.transform, Vector2.zero, RoomSize, skin?.background, spec.Background, 0, false, -20);

            var geo = new GameObject("Geometry").transform;
            geo.SetParent(root.transform, false);
            // Standard openings: side = floor level, 4 tall (y 1..5). Up/Down = 4 wide at center (x 18..22).
            Geo("Floor_L", geo, new Vector2(0, 0), new Vector2(18, 1), skin?.floor, wallColor, groundLayer, true);
            Geo("Floor_R", geo, new Vector2(22, 0), new Vector2(18, 1), skin?.floor, wallColor, groundLayer, true);
            Geo("Ceiling_L", geo, new Vector2(0, h - 1), new Vector2(18, 1), skin?.ceiling, wallColor, groundLayer, true);
            Geo("Ceiling_R", geo, new Vector2(22, h - 1), new Vector2(18, 1), skin?.ceiling, wallColor, groundLayer, true);
            Geo("Wall_L", geo, new Vector2(0, 5), new Vector2(1, h - 6), skin?.wall, wallColor, groundLayer, true);
            Geo("Wall_R", geo, new Vector2(w - 1, 5), new Vector2(1, h - 6), skin?.wall, wallColor, groundLayer, true);

            var blockers = new GameObject("Blockers").transform;
            blockers.SetParent(root.transform, false);
            template.blockerUp = Geo("Blocker_Up", blockers, new Vector2(18, h - 1), new Vector2(4, 1), skin?.blocker, BlockerColor, groundLayer, true);
            template.blockerDown = Geo("Blocker_Down", blockers, new Vector2(18, 0), new Vector2(4, 1), skin?.blocker, BlockerColor, groundLayer, true);
            template.blockerLeft = Geo("Blocker_Left", blockers, new Vector2(0, 1), new Vector2(1, 4), skin?.blocker, BlockerColor, groundLayer, true);
            template.blockerRight = Geo("Blocker_Right", blockers, new Vector2(w - 1, 1), new Vector2(1, 4), skin?.blocker, BlockerColor, groundLayer, true);

            var interior = new GameObject("Interior").transform;
            interior.SetParent(root.transform, false);
            for (int i = 0; i < spec.Platforms.Length; i++)
            {
                Rect r = spec.Platforms[i];
                Sprite art = skin == null ? null : r.height <= 0.75f ? skin.platform : skin.pillar;
                Geo($"Platform_{i}", interior, r.position, r.size, art, platformColor, groundLayer, true);
            }
            if (spec.Spikes != null)
            {
                for (int i = 0; i < spec.Spikes.Length; i++)
                {
                    Rect r = spec.Spikes[i];
                    GameObject spike = Geo($"Spikes_{i}", interior, r.position, r.size, skin?.spikes,
                        new Color(0.9f, 0.2f, 0.25f), enemyAttackLayer, true, 1);
                    spike.GetComponent<BoxCollider2D>().isTrigger = true;
                    spike.AddComponent<Hazard>();
                }
            }

            if (spec.Sap != null)
            {
                for (int i = 0; i < spec.Sap.Length; i++)
                {
                    Rect r = spec.Sap[i];
                    GameObject sap = Box($"Sap_{i}", interior, r.position, r.size, sq,
                        new Color(0.95f, 0.6f, 0.1f, 0.7f), 0, true, 2);
                    sap.GetComponent<BoxCollider2D>().isTrigger = true;
                    sap.AddComponent<SapSurface>();
                }
            }
            if (spec.BouncePads != null)
            {
                for (int i = 0; i < spec.BouncePads.Length; i++)
                {
                    Rect r = spec.BouncePads[i];
                    GameObject pad = Box($"Mushroom_{i}", interior, r.position, r.size, sq,
                        new Color(0.3f, 0.95f, 0.9f), groundLayer, true, 2);
                    pad.AddComponent<BouncePad>();
                }
            }
            if (spec.Decor != null)
            {
                var decor = new GameObject("Decor").transform;
                decor.SetParent(root.transform, false);
                for (int i = 0; i < spec.Decor.Length; i++)
                    Box($"Decor_{i}", decor, spec.Decor[i].rect.position, spec.Decor[i].rect.size, sq,
                        spec.Decor[i].color, 0, false, -10);
            }

            if (skin != null) AddSkinDecor(root.transform, spec, skin);

            var points = new GameObject("Points").transform;
            points.SetParent(root.transform, false);
            template.playerSpawn = Point("PlayerSpawn", points, new Vector2(4, 2.5f));
            template.rewardSpawn = Point("RewardSpawn", points, new Vector2(12, 2f));
            template.enemySpawnPoints = spec.EnemySpawns.Select((p, i) => Point($"Enemy_{i}", points, p)).ToArray();

            GameObject prefab = SavePrefab(root, $"{RoomDir}/{spec.Name}.prefab");
            return prefab.GetComponent<RoomTemplate>();
        }

        private static Transform Point(string name, Transform parent, Vector2 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        // ------------------------------------------------------------------ data

        private const string EffectDir = UpgradeDir + "/Effects";

        private static StatModifier Mod(StatType stat, float amount) => new() { Stat = stat, Amount = amount };

        /// <summary>
        /// Creates/updates every item asset. Risk of Rain stacking: first-copy modifiers, extra-copy
        /// modifiers, build tags, and an optional effect. Values match Docs/GameDesign.md §6.
        /// </summary>
        private static List<Upgrade> CreateUpgrades()
        {
            if (!AssetDatabase.IsValidFolder(EffectDir)) AssetDatabase.CreateFolder(UpgradeDir, "Effects");

            var smoke = CreateOrLoad<SmokeTrailEffect>($"{EffectDir}/Effect_SmokeTrail.asset");
            var phantom = CreateOrLoad<PhantomStepEffect>($"{EffectDir}/Effect_PhantomStep.asset");
            var shockwave = CreateOrLoad<ShockwaveEffect>($"{EffectDir}/Effect_Shockwave.asset");
            var counter = CreateOrLoad<CounterSlashEffect>($"{EffectDir}/Effect_CounterSlash.asset");
            var exploit = CreateOrLoad<ExploitWeaknessEffect>($"{EffectDir}/Effect_ExploitWeakness.asset");
            var wallSlam = CreateOrLoad<WallSlamEffect>($"{EffectDir}/Effect_WallSlam.asset");
            var whiskers = CreateOrLoad<StaticWhiskersEffect>($"{EffectDir}/Effect_StaticWhiskers.asset");
            var ember = CreateOrLoad<EmberClawsEffect>($"{EffectDir}/Effect_EmberClaws.asset");
            var scavenger = CreateOrLoad<ScavengerEffect>($"{EffectDir}/Effect_Scavenger.asset");
            var thorns = CreateOrLoad<ThornMantleEffect>($"{EffectDir}/Effect_ThornMantle.asset");
            var thousand = CreateOrLoad<ThousandClawsEffect>($"{EffectDir}/Effect_ThousandClaws.asset");
            var moon = CreateOrLoad<MoonMirrorEffect>($"{EffectDir}/Effect_MoonMirror.asset");
            var sap = CreateOrLoad<SapClawsEffect>($"{EffectDir}/Effect_SapClaws.asset");
            var ripple = CreateOrLoad<RippleCharmEffect>($"{EffectDir}/Effect_RippleCharm.asset");
            var clawWave = CreateOrLoad<ClawWaveEffect>($"{EffectDir}/Effect_ClawWave.asset");
            var bell = CreateOrLoad<TempleBellEffect>($"{EffectDir}/Effect_TempleBell.asset");
            var rummage = CreateOrLoad<RummageEffect>($"{EffectDir}/Effect_Rummage.asset");
            var moth = CreateOrLoad<LanternMothEffect>($"{EffectDir}/Effect_LanternMoth.asset");
            var kiBurst = CreateOrLoad<KiBurstEffect>($"{EffectDir}/Effect_KiBurst.asset");
            var nineTails = CreateOrLoad<NineTailsEffect>($"{EffectDir}/Effect_NineTails.asset");
            var smokeBomb = CreateOrLoad<SmokeBombEffect>($"{EffectDir}/Effect_SmokeBomb.asset");
            var cursed = CreateOrLoad<CursedMaskEffect>($"{EffectDir}/Effect_CursedMask.asset");
            var grapple = CreateOrLoad<GrapplingTailEffect>($"{EffectDir}/Effect_GrapplingTail.asset");
            var glider = CreateOrLoad<GliderLeafEffect>($"{EffectDir}/Effect_GliderLeaf.asset");
            var meteor = CreateOrLoad<MeteorDiveEffect>($"{EffectDir}/Effect_MeteorDive.asset");
            var bouncy = CreateOrLoad<BouncyBonesEffect>($"{EffectDir}/Effect_BouncyBones.asset");
            var acorns = CreateOrLoad<AcornStashEffect>($"{EffectDir}/Effect_AcornStash.asset");
            var ribbon = CreateOrLoad<DuelistRibbonEffect>($"{EffectDir}/Effect_DuelistRibbon.asset");
            var firefly = CreateOrLoad<FireflyJarEffect>($"{EffectDir}/Effect_FireflyJar.asset");
            var magpie = CreateOrLoad<MagpieEyeEffect>($"{EffectDir}/Effect_MagpieEye.asset");
            var firecracker = CreateOrLoad<FirecrackerPeltEffect>($"{EffectDir}/Effect_FirecrackerPelt.asset");
            var domino = CreateOrLoad<DominoTileEffect>($"{EffectDir}/Effect_DominoTile.asset");
            var rubber = CreateOrLoad<RubberBandEffect>($"{EffectDir}/Effect_RubberBand.asset");
            var spiritJar = CreateOrLoad<SpiritJarEffect>($"{EffectDir}/Effect_SpiritJar.asset");
            var fangs = CreateOrLoad<TrophyFangsEffect>($"{EffectDir}/Effect_TrophyFangs.asset");
            var taiko = CreateOrLoad<TaikoDrumEffect>($"{EffectDir}/Effect_TaikoDrum.asset");
            var stampede = CreateOrLoad<StampedeHornsEffect>($"{EffectDir}/Effect_StampedeHorns.asset");
            var amber = CreateOrLoad<AmberCoffinEffect>($"{EffectDir}/Effect_AmberCoffin.asset");

            const Rarity C = Rarity.Common, U = Rarity.Uncommon, L = Rarity.Legendary;
            var none = new StatModifier[0];
            var defs = new (string file, string name, string desc, Color color, BuildTag tags, Rarity rarity,
                            StatModifier[] first, StatModifier[] extra, UpgradeEffect effect)[]
            {
                // ---- General stat items
                ("SharpClaws", "Sharp Claws", "+35% slash damage",
                    new Color(1f, 0.5f, 0.4f), BuildTag.None, C, new[] { Mod(StatType.Damage, 0.35f) }, none, null),
                ("LongClaws", "Long Claws", "+25% attack reach (every direction)",
                    new Color(0.85f, 0.8f, 0.6f), BuildTag.None, C, new[] { Mod(StatType.AttackRange, 0.25f) }, none, null),
                ("BottleShard", "Bottle Shard", "+20% slash damage and +5% move speed",
                    new Color(0.55f, 0.85f, 0.6f), BuildTag.None, C, new[] { Mod(StatType.Damage, 0.2f), Mod(StatType.MoveSpeed, 0.05f) }, none, null),
                ("QuickPaws", "Quick Paws", "+25% attack speed",
                    new Color(1f, 0.8f, 0.3f), BuildTag.None, C, new[] { Mod(StatType.AttackSpeed, 0.25f) }, none, null),
                ("CoffeeBean", "Coffee Bean", "+15% attack speed and +8% move speed",
                    new Color(0.55f, 0.38f, 0.25f), BuildTag.None, C, new[] { Mod(StatType.AttackSpeed, 0.15f), Mod(StatType.MoveSpeed, 0.08f) }, none, null),
                ("HeavyPaws", "Heavy Paws", "+60% knockback",
                    new Color(0.9f, 0.6f, 0.3f), BuildTag.None, C, new[] { Mod(StatType.Knockback, 0.6f) },
                    new[] { Mod(StatType.Knockback, 0.25f) }, null),
                ("TrashLidArmor", "Trash-Lid Armor", "+1 max mask",
                    new Color(0.8f, 0.8f, 0.9f), BuildTag.None, C, new[] { Mod(StatType.MaxHealth, 1f) }, none, null),
                ("RipePersimmon", "Ripe Persimmon", "+1 max mask and +0.2 s invulnerability after being hit",
                    new Color(1f, 0.55f, 0.2f), BuildTag.None, C, new[] { Mod(StatType.MaxHealth, 1f), Mod(StatType.HurtInvulnerability, 0.2f) }, none, null),
                ("FireflyJar", "Firefly Jar", "A firefly lights the way; loose shinies fly to you; 20% off at the firefly shop",
                    new Color(1f, 0.95f, 0.5f), BuildTag.None, C,
                    new[] { Mod(StatType.ShopDiscount, 0.2f), Mod(StatType.ShinyMagnet, 3f) }, none, firefly),
                ("MagpieEye", "Magpie's Eye", "+1 shiny per kill; elites you kill leave an item",
                    new Color(0.4f, 0.45f, 0.7f), BuildTag.None, C, none, none, magpie),
                ("GamblersDice", "Gambler's Dice", "Once per floor, reroll an item choice (shops, totems, treasure)",
                    new Color(0.95f, 0.95f, 0.9f), BuildTag.None, C, new[] { Mod(StatType.FloorRerolls, 1f) }, none, null),
                ("ScoutsMap", "Scout's Map", "The minimap shows the whole floor, secret rooms included",
                    new Color(0.9f, 0.82f, 0.6f), BuildTag.None, C, new[] { Mod(StatType.RevealMap, 1f) }, none, null),
                ("Whetstone", "Whetstone", "+25% damage for all item effects",
                    new Color(0.7f, 0.75f, 0.85f), BuildTag.None, C, new[] { Mod(StatType.EffectDamage, 0.25f) }, none, null),
                ("ThickFur", "Thick Fur", "+0.5 s invulnerability after being hit",
                    new Color(0.65f, 0.55f, 0.45f), BuildTag.None, C, new[] { Mod(StatType.HurtInvulnerability, 0.5f) }, none, null),

                // ---- Shadow (dash)
                ("GrapplingTail", "Grappling Tail", "ACTIVE [E]: your tail latches onto a rope, plank or enemy ahead and yanks you to it (light enemies get yanked to you). Recharges in 1.2 s",
                    new Color(0.55f, 0.5f, 0.65f), BuildTag.Shadow, L, none, none, grapple),
                ("WallClingClaws", "Wall Cling Claws", "Hang on walls and ceilings for up to 1.5 s (hold toward a wall, or Up under a ceiling) and wall jump off them",
                    new Color(0.7f, 0.7f, 0.75f), BuildTag.Shadow, C, new[] { Mod(StatType.WallCling, 1f) }, none, null),
                ("MomentumSandals", "Momentum Sandals", "+1 dash in the air",
                    new Color(0.8f, 0.65f, 0.45f), BuildTag.Shadow, C, new[] { Mod(StatType.ExtraAirDashes, 1f) }, none, null),
                ("ShadowDash", "Shadow Dash", "Dash grants invulnerability",
                    new Color(0.5f, 0.4f, 0.8f), BuildTag.Shadow, U, new[] { Mod(StatType.DashInvulnerable, 1f) },
                    new[] { Mod(StatType.DashDistance, 0.2f) }, null),
                ("FleetFeet", "Fleet Feet", "+20% move speed",
                    new Color(0.5f, 1f, 0.6f), BuildTag.Shadow, C, new[] { Mod(StatType.MoveSpeed, 0.2f) }, none, null),
                ("SmokeTrail", "Smoke Trail", "Dashing leaves smoke: 30% damage per tick (+15% per stack)",
                    new Color(0.75f, 0.75f, 0.8f), BuildTag.Shadow, U, none, none, smoke),
                ("PhantomStep", "Phantom Step", "Dash through enemies, hitting each for 100% (+50% per stack)",
                    new Color(0.6f, 0.5f, 1f), BuildTag.Shadow, U, none, none, phantom),

                // ---- Pogo master (aerial)
                ("CloudStep", "Cloud Step", "Double jump",
                    new Color(0.6f, 0.9f, 1f), BuildTag.Pogo, U, new[] { Mod(StatType.ExtraAirJumps, 1f) },
                    new[] { Mod(StatType.AirJumpHeight, 0.15f) }, null),
                ("Shockwave", "Shockwave", "Pogo bounces burst for 50% in radius 2 (+25%, +0.5 radius per stack)",
                    new Color(0.55f, 0.9f, 1f), BuildTag.Pogo, U, none, none, shockwave),
                ("SpringyTail", "Springy Tail", "Pogo off enemies one more time before you land",
                    new Color(0.65f, 0.9f, 0.75f), BuildTag.Pogo, C, new[] { Mod(StatType.EnemyPogos, 1f) }, none, null),
                ("MeteorDive", "Meteor Dive", "Down + Dash in the air: plunge straight down and land in a shockwave that grows the further you fell",
                    new Color(1f, 0.6f, 0.3f), BuildTag.Pogo, L, new[] { Mod(StatType.MeteorDive, 1f) }, none, meteor),
                ("BouncyBones", "Bouncy Bones", "Enemies you pogo off are stunned for 0.5 s",
                    new Color(0.95f, 0.92f, 0.8f), BuildTag.Pogo, U, none, none, bouncy),
                ("AcornStash", "Acorn Stash", "Each pogo drops an acorn bomb: 60% slash in a small burst",
                    new Color(0.75f, 0.5f, 0.25f), BuildTag.Pogo, U, none, none, acorns),
                ("GliderLeaf", "Glider Leaf", "Hold Jump while falling to glide; air currents carry you twice as far",
                    new Color(0.5f, 0.8f, 0.35f), BuildTag.Pogo, C, new[] { Mod(StatType.Glide, 1f) }, none, glider),
                ("HeelDrop", "Heel Drop", "Down-slashing an enemy when you have no pogo left deals +50% damage",
                    new Color(0.95f, 0.65f, 0.3f), BuildTag.Pogo, C, new[] { Mod(StatType.FinalPogoDamage, 0.5f) }, none, null),

                // ---- Riposte (parry)
                // Dec 2: Whirlwind Guard cut (the base parry covers every side again); Arrow Cutter took its Common slot
                ("ArrowCutter", "Arrow Cutter", "Your slash cuts enemy projectiles apart",
                    new Color(0.85f, 0.9f, 0.95f), BuildTag.None, C, new[] { Mod(StatType.SlashProjectiles, 1f) }, none, null),
                ("MirrorShell", "Mirror Shell", "Projectiles you parry fly back at their shooter for 200% slash",
                    new Color(0.65f, 0.95f, 1f), BuildTag.Riposte, U, new[] { Mod(StatType.ParryProjectiles, 1f) }, none, null),
                ("CounterStance", "Counter Stance", "Hold Parry to keep it open (drains Ki): anything that hits you is parried",
                    new Color(0.8f, 0.9f, 1f), BuildTag.Riposte, L, new[] { Mod(StatType.CounterStance, 1f) }, none, null),
                ("DuelistRibbon", "Duelist's Ribbon", "+20% damage for each parry in a row (up to +100%) until you get hit",
                    new Color(0.9f, 0.25f, 0.25f), BuildTag.Riposte, U, none, none, ribbon),
                ("KeenEyes", "Keen Eyes", "+0.08 s parry window",
                    new Color(1f, 1f, 0.7f), BuildTag.Riposte, C, new[] { Mod(StatType.ParryWindow, 0.08f) },
                    new[] { Mod(StatType.ParryWindow, 0.03f) }, null),
                ("InnerKi", "Inner Ki", "+35% Ki gain",
                    new Color(0.5f, 0.8f, 1f), BuildTag.Riposte, C, new[] { Mod(StatType.KiGain, 0.35f) }, none, null),
                ("CounterSlash", "Counter-Slash", "Parrying strikes the attacker for 100% (+50% per stack)",
                    new Color(1f, 0.95f, 0.6f), BuildTag.Riposte, U, none, none, counter),
                ("ExploitWeakness", "Exploit Weakness", "Staggered enemies take +25% damage (+15% per stack)",
                    new Color(1f, 0.7f, 0.5f), BuildTag.Riposte, U, none, none, exploit),
                ("Scavenger", "Scavenger", "Kills have a 30% chance to drop a Ki orb, +8 Ki",
                    new Color(0.45f, 0.85f, 1f), BuildTag.Riposte, C, none, none, scavenger),
                ("ThornMantle", "Thorn Mantle", "When hit: thorns burst for 150% and stagger nearby enemies 0.4 s (+50%, +0.2 s per stack)",
                    new Color(0.55f, 0.85f, 0.35f), BuildTag.Riposte, U, none, none, thorns),

                // ---- Bridges (connect builds)
                ("WallSlam", "Wall Slam", "Enemies knocked into walls are staggered 0.6 s (+0.2 s per stack)",
                    new Color(0.7f, 0.8f, 1f), BuildTag.Riposte, U, none, none, wallSlam),

                // ---- Chance-based (procs)
                ("StaticWhiskers", "Static Whiskers", "20% chance on hit: lightning chains to 2 nearby enemies for 40% (+1 enemy per stack)",
                    new Color(0.65f, 0.9f, 1f), BuildTag.None, U, none, none, whiskers),
                ("EmberClaws", "Ember Claws", "15% chance on hit to ignite: 4 burn ticks of 15% over 2 s (+2 ticks per stack)",
                    new Color(1f, 0.55f, 0.2f), BuildTag.None, U, none, none, ember),

                // ---- Slash / parry payoffs
                ("SapClaws", "Sap Claws", "Slashed enemies move at half speed for 1.5 s",
                    new Color(0.95f, 0.7f, 0.3f), BuildTag.None, U, none, none, sap),
                ("ClawWave", "Claw Wave", "Every slash flings a small wave that passes through enemies for 20% (+10% per stack)",
                    new Color(0.8f, 0.95f, 1f), BuildTag.None, U, none, none, clawWave),
                ("TempleBell", "Temple Bell", "Parrying rings a bell: 120% damage to enemies within 3 (+40%, +0.5 radius per stack)",
                    new Color(1f, 0.85f, 0.4f), BuildTag.Riposte, U, none, none, bell),

                // ---- Nov 29 batch: loot, companion, Ki spender, movement, attack change, active item
                ("Rummage", "Raccoon's Rummage", "Fights won can turn up a find (shinies or Ki); secret walls always do. Once per floor a trash pile hides a Common item [Up]",
                    new Color(0.7f, 0.6f, 0.45f), BuildTag.None, U, none, none, rummage),
                ("LanternMoth", "Lantern Moth", "A glowing moth follows you: zaps the nearest enemy every 2 s for 20%, and makes nearby secret walls glow",
                    new Color(1f, 0.85f, 0.45f), BuildTag.None, U, none, none, moth),
                ("KiBurst", "Ki Burst", "In the air at full Ki, press Focus: spend it all on a 250% shockwave that staggers 1 s",
                    new Color(0.45f, 0.85f, 1f), BuildTag.Riposte, U, none, none, kiBurst),
                ("WallRunnerWraps", "Wall Runner's Wraps", "Slide down walls and wall jump off them; touching a wall refreshes your dash",
                    new Color(0.85f, 0.75f, 0.6f), BuildTag.Shadow, U, new[] { Mod(StatType.WallRunner, 1f) }, none, null),
                ("TailWhip", "Tail Whip", "Your air down-slash becomes a spinning tail whip that hits all around you",
                    new Color(0.75f, 0.7f, 0.85f), BuildTag.Pogo, U, new[] { Mod(StatType.TailWhip, 1f) }, none, null),
                ("SmokeBombPouch", "Smoke Bomb Pouch", "ACTIVE [E]: throw a smoke bomb. Enemies in the smoke lose track of you and take +50% damage. Recharges after 2 fights",
                    new Color(0.6f, 0.6f, 0.68f), BuildTag.Shadow, U, none, none, smokeBomb),

                // ---- Legendary (build-wide multipliers)
                ("ThousandClaws", "Thousand Claws", "Every 4th slash hit bursts into a ring of 8 claw waves (40% each)",
                    new Color(1f, 0.85f, 0.45f), BuildTag.None, L, none, none, thousand),
                ("BambooSpear", "Bamboo Spear", "Side attacks become a spear thrust with long reach. Hold attack to charge: up to 250% damage and a lunge",
                    new Color(0.6f, 0.8f, 0.4f), BuildTag.None, L, new[] { Mod(StatType.SpearMode, 1f) }, none, null),
                ("MoonMirror", "Moon Mirror", "Parrying hits every enemy on screen for 150% and staggers them 0.8 s",
                    new Color(0.75f, 0.85f, 1f), BuildTag.Riposte, L, none, none, moon),
                ("NineTails", "Nine Tails", "Each dash leaves a shadow clone that copies your next 2 attacks (70% each)",
                    new Color(0.62f, 0.45f, 1f), BuildTag.Shadow, L, none, none, nineTails),
                ("CursedMask", "Cursed Mask", "Max masks are capped at 2, but slash damage is doubled and every kill restores Ki",
                    new Color(0.55f, 0.2f, 0.7f), BuildTag.None, L, new[] { Mod(StatType.CursedMask, 1f) }, none, cursed),
                ("RippleCharm", "Ripple Charm", "Item effect damage can trigger on-hit items at 50% chance (+25% per stack, max 100%)",
                    new Color(0.4f, 0.7f, 1f), BuildTag.None, L, none, none, ripple),

                // ---- Dec 2 batch: kills that snowball, combos, the sprint
                ("FirecrackerPelt", "Firecracker Pelt", "Kills have a 35% chance to explode for 150% in a big blast. Blast kills can explode too (less likely each time)",
                    new Color(1f, 0.45f, 0.25f), BuildTag.None, U, none, none, firecracker),
                ("DominoTile", "Domino Tile", "Damage left over after a kill jumps to the nearest enemy, and keeps going while it kills",
                    new Color(0.95f, 0.95f, 0.9f), BuildTag.None, U, none, none, domino),
                ("RubberBand", "Rubber Band", "Your waves and parried shots bounce off walls twice, +30% damage per bounce",
                    new Color(0.95f, 0.55f, 0.4f), BuildTag.None, U, none, none, rubber),
                ("SpiritJar", "Spirit Jar", "Kills store a wisp that circles you (max 8). Slashes launch one at the nearest enemy (60%). A wisp blocks one shot",
                    new Color(0.65f, 1f, 0.85f), BuildTag.None, L, none, none, spiritJar),
                ("TrophyFangs", "Trophy Fangs", "+4% damage for each kind of enemy you kill this run (+15% per boss)",
                    new Color(0.95f, 0.92f, 0.8f), BuildTag.None, U, none, none, fangs),
                ("TaikoDrum", "Taiko Drum", "Every 5 hits without getting hurt: +10% damage and attack speed (max +50%). At max, slashes send a shockwave. Getting hit resets it",
                    new Color(0.9f, 0.3f, 0.25f), BuildTag.None, L, none, none, taiko),
                ("StampedeHorns", "Stampede Horns", "Sprinting into an enemy launches it: 80% damage and a 0.6 s stagger. It bowls over enemies it hits",
                    new Color(0.95f, 0.85f, 0.65f), BuildTag.Shadow, U, none, none, stampede),
                ("AmberCoffin", "Amber Coffin", "Kills leave an amber block for 5 s to stand on. Slash or pogo it to shatter it into 6 shards (60% each) that fly at enemies, up and down too",
                    new Color(1f, 0.68f, 0.2f), BuildTag.None, L, none, none, amber),
            };

            var list = new List<Upgrade>();
            var byFile = new Dictionary<string, Upgrade>();
            foreach (var d in defs)
            {
                var u = CreateOrLoad<Upgrade>($"{UpgradeDir}/Upgrade_{d.file}.asset");
                u.displayName = d.name;
                u.description = d.desc;
                u.color = d.color;
                u.tags = d.tags;
                u.rarity = d.rarity;
                u.modifiers = new List<StatModifier>(d.first);
                u.extraCopyModifiers = new List<StatModifier>(d.extra);
                u.effect = d.effect;
                u.shelved = ShelvedItems.Contains(d.name);
                // placeholder icon (Tools/Art/Items/item_icons.py → Art/Items/<id>.png); keeps a hand-set icon if none
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/Items/{d.file}.png");
                if (icon) u.icon = icon;
                list.Add(u);
                byFile[d.file] = u;
            }

            // "Works with" hints on the pick cards (the design doc's combination tables). Listed one way is enough:
            // the card checks both directions.
            var synergies = new (string item, string[] with)[]
            {
                ("ShadowDash", new[] { "SmokeTrail", "PhantomStep" }),
                ("SmokeTrail", new[] { "Whetstone", "RippleCharm", "ExploitWeakness" }),
                ("PhantomStep", new[] { "Whetstone" }),
                ("Shockwave", new[] { "SpringyTail", "CloudStep", "QuickPaws", "Whetstone", "ExploitWeakness", "RippleCharm" }),
                ("SpringyTail", new[] { "CloudStep" }),
                ("HeelDrop", new[] { "TailWhip", "Shockwave", "HeavyPaws", "SharpClaws" }),
                ("MirrorShell", new[] { "TempleBell", "CounterStance", "RubberBand" }),
                ("CounterStance", new[] { "InnerKi", "DuelistRibbon", "CounterSlash", "MirrorShell" }),
                ("DuelistRibbon", new[] { "KeenEyes", "CounterSlash" }),
                ("MeteorDive", new[] { "Shockwave", "GliderLeaf", "CloudStep", "AcornStash" }),
                ("BouncyBones", new[] { "SpringyTail", "HeelDrop", "ExploitWeakness" }),
                ("AcornStash", new[] { "SpringyTail", "Shockwave", "Whetstone" }),
                ("GliderLeaf", new[] { "CloudStep", "GrapplingTail", "MomentumSandals" }),
                ("GrapplingTail", new[] { "WallClingClaws", "MomentumSandals", "ShadowDash" }),
                ("WallClingClaws", new[] { "WallRunnerWraps", "MomentumSandals" }),
                ("FireflyJar", new[] { "MagpieEye", "Rummage", "GamblersDice" }),
                ("MagpieEye", new[] { "Scavenger", "Rummage" }),
                ("ArrowCutter", new[] { "LongClaws", "BambooSpear" }),
                ("CounterSlash", new[] { "ExploitWeakness", "KeenEyes", "Whetstone" }),
                ("ExploitWeakness", new[] { "WallSlam", "EmberClaws", "ThornMantle", "StaticWhiskers" }),
                ("WallSlam", new[] { "HeavyPaws", "CounterSlash" }),
                ("Scavenger", new[] { "InnerKi" }),
                ("ThornMantle", new[] { "ThickFur", "CounterSlash", "Whetstone" }),
                ("StaticWhiskers", new[] { "RippleCharm", "Whetstone", "ThousandClaws" }),
                ("EmberClaws", new[] { "RippleCharm", "Whetstone", "ThousandClaws" }),
                ("ClawWave", new[] { "QuickPaws", "SharpClaws", "Whetstone", "RippleCharm" }),
                ("TempleBell", new[] { "CounterSlash", "KeenEyes", "ExploitWeakness", "Whetstone" }),
                ("ThousandClaws", new[] { "QuickPaws", "CoffeeBean", "Whetstone", "RippleCharm", "SharpClaws" }),
                ("MoonMirror", new[] { "KeenEyes", "ExploitWeakness", "CounterSlash", "TempleBell", "Whetstone" }),
                ("BottleShard", new[] { "ClawWave", "FleetFeet" }),
                ("BambooSpear", new[] { "LongClaws", "SapClaws", "SharpClaws", "BottleShard", "ExploitWeakness", "HeavyPaws" }),
                ("SapClaws", new[] { "ClawWave", "ThousandClaws", "LongClaws" }),
                ("KiBurst", new[] { "InnerKi", "Scavenger", "ExploitWeakness", "Whetstone", "CloudStep", "CursedMask" }),
                ("LanternMoth", new[] { "Whetstone", "RippleCharm", "StaticWhiskers", "EmberClaws" }),
                ("Rummage", new[] { "Scavenger", "InnerKi" }),
                ("WallRunnerWraps", new[] { "ShadowDash", "SmokeTrail", "PhantomStep", "NineTails", "CloudStep" }),
                ("TailWhip", new[] { "Shockwave", "SpringyTail", "LongClaws", "CloudStep" }),
                ("SmokeBombPouch", new[] { "ExploitWeakness", "NineTails", "PhantomStep", "SmokeTrail" }),
                ("NineTails", new[] { "ShadowDash", "SmokeTrail", "PhantomStep", "QuickPaws", "LongClaws" }),
                ("CursedMask", new[] { "SharpClaws", "BottleShard", "ThickFur", "ShadowDash", "Scavenger" }),
                ("FirecrackerPelt", new[] { "DominoTile", "MoonMirror", "Whetstone", "RippleCharm", "SpiritJar" }),
                ("DominoTile", new[] { "BambooSpear", "HeelDrop", "CursedMask", "SharpClaws", "SpiritJar" }),
                ("RubberBand", new[] { "ClawWave", "ThousandClaws", "MirrorShell", "AmberCoffin" }),
                ("SpiritJar", new[] { "QuickPaws", "CoffeeBean", "Whetstone", "TaikoDrum" }),
                ("TrophyFangs", new[] { "SharpClaws", "Whetstone" }),
                ("TaikoDrum", new[] { "KeenEyes", "DuelistRibbon", "ShadowDash", "ThickFur", "QuickPaws" }),
                ("StampedeHorns", new[] { "WallSlam", "ExploitWeakness", "FleetFeet", "HeavyPaws" }),
                ("AmberCoffin", new[] { "SpringyTail", "Shockwave", "AcornStash", "CloudStep" }),
            };
            foreach (var u in list) u.synergies = new List<Upgrade>();
            foreach (var (item, with) in synergies)
                foreach (var w in with)
                    if (byFile.TryGetValue(item, out var a) && byFile.TryGetValue(w, out var b) && !a.synergies.Contains(b))
                        a.synergies.Add(b);
            foreach (var u in list) EditorUtility.SetDirty(u);
            return list;
        }

        /// <summary>
        /// Items built (and in the Dev Sandbox) but kept out of the run's pool for now. Dec 2026: the Ki spenders left with
        /// the auto-heal (a full Ki bar heals, so nothing else should drain it).
        /// </summary>
        private static readonly HashSet<string> ShelvedItems = new() { "Ki Burst", "Counter Stance" };

        private static List<Upgrade> InPool(List<Upgrade> items) => items.FindAll(u => !u.shelved);

        /// <summary>
        /// Creates/updates all item assets and puts every one (but <see cref="ShelvedItems"/>) in the Tower run's upgrade pool.
        /// Doesn't touch prefabs or rooms. The dev sandbox picks items up automatically.
        /// </summary>
        [MenuItem("Raccooninja/Build Upgrade Items")]
        public static void BuildUpgradeItems()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolders();

            UnityEngine.SceneManagement.Scene scene = default;
            bool hasTower = File.Exists(ScenePath);
            // Open the scene BEFORE loading assets (opening unloads unreferenced assets).
            if (hasTower) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            List<Upgrade> items = CreateUpgrades();
            AssetDatabase.SaveAssets();

            if (hasTower)
            {
                var run = Object.FindAnyObjectByType<RunManager>();
                if (run != null)
                {
                    SetList(run, "upgradePool", InPool(items));
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            Debug.Log($"Built {items.Count} items and set the Tower upgrade pool. Try them in the Dev Sandbox.");
        }

        private static List<FloorConfig> CreateFloors(List<RoomTemplate> rooms, GameObject enemy)
        {
            var defs = new (int w, int h, int count, bool shop, Vector2Int enemies, Color bg)[]
            {
                (4, 3, 6, false, new Vector2Int(1, 2), new Color(0.06f, 0.06f, 0.09f)),
                (5, 4, 8, true, new Vector2Int(2, 3), new Color(0.07f, 0.05f, 0.08f)),
                (5, 4, 10, true, new Vector2Int(2, 4), new Color(0.05f, 0.07f, 0.07f)),
            };

            var list = new List<FloorConfig>();
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                var f = CreateOrLoad<FloorConfig>($"{FloorDir}/Floor_{i + 1}.asset");
                f.gridWidth = d.w;
                f.gridHeight = d.h;
                f.roomCount = d.count;
                f.includeShop = d.shop;
                f.isBossFloor = false;
                f.roomSize = RoomSize;
                f.templates = new List<RoomTemplate>(rooms);
                f.generation = GenerationVersion.V3_Corridors;
                f.v2Templates.RemoveAll(t => t == null);
                RoomTools.AddHandRoomsTo(f); // the Canopy plays the hand-made + mock-up rooms
                f.enemyPrefabs = new List<GameObject> { enemy };
                f.enemiesPerRoom = d.enemies;
                f.backgroundTint = d.bg;
                f.background = BackgroundSetup.Canopy(); // layered parallax (null if the art isn't generated)
                EditorUtility.SetDirty(f);
                list.Add(f);
            }
            return list;
        }

        // ------------------------------------------------------------------ scene

        private static void CreateScene(GameObject playerPrefab, GameObject pickupPrefab, List<Upgrade> upgrades,
                                        List<FloorConfig> floors, Sprite sq)
        {
            if (!File.Exists(ScenePath))
            {
                // Copy the template scene so we keep its URP 2D camera + Global Light 2D setup.
                if (File.Exists(TemplateScene)) AssetDatabase.CopyAsset(TemplateScene, ScenePath);
                else EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects), ScenePath);
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Remove objects from a previous build.
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "Player" || go.name == "Run") Object.DestroyImmediate(go);

            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            playerGo.name = "Player";

            var run = new GameObject("Run");
            var generator = run.AddComponent<FloorGenerator>();
            Set(generator, "markerSprite", p => p.objectReferenceValue = sq);
            var manager = run.AddComponent<RunManager>();
            SetList(manager, "floors", floors);
            SetList(manager, "upgradePool", InPool(upgrades));
            Set(manager, "generator", p => p.objectReferenceValue = generator);
            Set(manager, "player", p => p.objectReferenceValue = playerGo.GetComponent<PlayerController>());
            Set(manager, "pickupPrefab", p => p.objectReferenceValue = pickupPrefab);
            run.AddComponent<DebugHUD>();

            Camera cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.transform.position = new Vector3(0, 0, -10);
            }
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.09f);
            var rc = cam.GetComponent<RoomCamera>();
            if (rc == null) rc = cam.gameObject.AddComponent<RoomCamera>();
            Set(rc, "target", p => p.objectReferenceValue = playerGo.GetComponent<PlayerController>());
            Set(rc, "generator", p => p.objectReferenceValue = generator);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            var buildScenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            buildScenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }

        // ------------------------------------------------------------------ dev sandbox

        private const string SandboxPath = "Assets/Scenes/DevSandbox.unity";

        [MenuItem("Raccooninja/Build Dev Sandbox Scene")]
        public static void BuildSandbox()
        {
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Player.prefab");
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Enemy_RoninRat.prefab");
            if (playerPrefab == null || enemyPrefab == null)
            {
                EditorUtility.DisplayDialog("Dev Sandbox", "Run Raccooninja ▸ Build Canopy Content first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureLayers();
            if (!File.Exists(SandboxPath))
            {
                if (File.Exists(TemplateScene)) AssetDatabase.CopyAsset(TemplateScene, SandboxPath);
                else EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects), SandboxPath);
            }
            var scene = EditorSceneManager.OpenScene(SandboxPath, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "Player" || go.name == "Sandbox" || go.name == "Arena") Object.DestroyImmediate(go);

            // Load assets AFTER opening the scene: OpenScene unloads unreferenced assets, which
            // would turn earlier-loaded ScriptableObject references into nulls.
            Sprite sq = CreateSquareSprite();
            playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Player.prefab");
            enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Enemy_RoninRat.prefab");
            List<Upgrade> items = AssetDatabase.FindAssets("t:Upgrade", new[] { DataDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Upgrade>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(u => u != null).OrderBy(u => u.displayName).ToList();

            // ---- Enemies: every Enemy_* prefab gets its own pen.
            var enemyPrefabs = AssetDatabase.FindAssets("t:GameObject Enemy_", new[] { PrefabDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(go => go != null && go.name.StartsWith("Enemy_") && go.GetComponent<Health>() != null &&
                             go.GetComponent<EnemyNestMother>() == null) // bosses need their arena: test on the boss floor
                .OrderBy(go => go.name).ToList();
            if (enemyPrefabs.Count == 0) enemyPrefabs.Add(enemyPrefab);

            // Layout (floor top at y = 0):  [movement] [pogo + mushroom + sap] [pen][pen]...
            const float penWidth = 18f, penGap = 3f, pensStart = 16f;
            float right = pensStart + enemyPrefabs.Count * (penWidth + penGap) + 2f;
            const float left = -32f;
            float width = right - left;

            var arena = new GameObject("Arena").transform;
            Box("Background", arena, new Vector2(left, -1), new Vector2(width + 1, 18), sq, new Color(0.13f, 0.14f, 0.19f), 0, false, -20);
            Box("Floor", arena, new Vector2(left + 1, -1), new Vector2(width - 1, 1), sq, WallColor, groundLayer, true);
            Box("Wall_L", arena, new Vector2(left, -1), new Vector2(1, 18), sq, WallColor, groundLayer, true);
            Box("Wall_R", arena, new Vector2(right, -1), new Vector2(1, 18), sq, WallColor, groundLayer, true);
            Box("Ceiling", arena, new Vector2(left, 16), new Vector2(width + 1, 1), sq, WallColor, groundLayer, true);

            // Movement area: stepped platforms (tops 3 apart, within jump height)
            Box("Platform_1", arena, new Vector2(-26, 2.5f), new Vector2(6, 0.5f), sq, PlatformColor, groundLayer, true);
            Box("Platform_2", arena, new Vector2(-18, 5.5f), new Vector2(6, 0.5f), sq, PlatformColor, groundLayer, true);
            Box("Platform_3", arena, new Vector2(-26, 8.5f), new Vector2(6, 0.5f), sq, PlatformColor, groundLayer, true);
            Box("Platform_High", arena, new Vector2(-16, 11.5f), new Vector2(10, 0.5f), sq, PlatformColor, groundLayer, true);

            // Pogo practice: floating targets over plain floor (no hazards).
            for (int i = 0; i < 4; i++)
            {
                GameObject target = Box($"PogoTarget_{i}", arena, new Vector2(-6.5f + i * 3.5f, 3.5f), new Vector2(1, 1), sq,
                    new Color(0.4f, 0.8f, 1f), enemyAttackLayer, true, 1);
                target.GetComponent<BoxCollider2D>().isTrigger = true;
                target.AddComponent<Pogoable>();
            }

            // Trunk mechanics: mushroom bounce pad and a sap strip.
            GameObject mushroom = Box("Mushroom", arena, new Vector2(-10.5f, 0), new Vector2(2.5f, 0.5f), sq,
                new Color(0.3f, 0.95f, 0.9f), groundLayer, true, 2);
            mushroom.AddComponent<BouncePad>();
            GameObject sandboxSap = Box("Sap", arena, new Vector2(8, 0), new Vector2(5, 0.6f), sq,
                new Color(0.75f, 0.55f, 0.2f, 0.6f), 0, true, 2);
            sandboxSap.GetComponent<BoxCollider2D>().isTrigger = true;
            sandboxSap.AddComponent<SapSurface>();

            // ---- Player
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            playerGo.name = "Player";
            playerGo.transform.position = new Vector3(-22, 1.5f, 0);

            // ---- Sandbox controller + one pen per enemy
            var sandbox = new GameObject("Sandbox");
            var spawnPoint = new GameObject("PlayerSpawn").transform;
            spawnPoint.SetParent(sandbox.transform, false);
            spawnPoint.position = new Vector3(-22, 1.5f, 0);

            var spawners = new List<EnemySpawner>();
            for (int i = 0; i < enemyPrefabs.Count; i++)
            {
                float x0 = pensStart + i * (penWidth + penGap);
                var prefabRb = enemyPrefabs[i].GetComponent<Rigidbody2D>();
                bool flying = prefabRb != null && prefabRb.gravityScale == 0f;
                if (flying)
                {
                    // Flyers: tall walls + roof, with a low doorway at the bottom you can walk through.
                    const float door = 1.8f, roof = 7.5f;
                    Box($"Pen{i}_Wall_L", arena, new Vector2(x0, door), new Vector2(1, roof - door), sq, BlockerColor, groundLayer, true);
                    Box($"Pen{i}_Wall_R", arena, new Vector2(x0 + penWidth - 1, door), new Vector2(1, roof - door), sq, BlockerColor, groundLayer, true);
                    Box($"Pen{i}_Roof", arena, new Vector2(x0, roof), new Vector2(penWidth, 0.5f), sq, BlockerColor, groundLayer, true);
                }
                else
                {
                    // Walls you can jump over (3.5 < your 3.8 jump) but no enemy can (Ronin Rat jumps 3.2).
                    Box($"Pen{i}_Wall_L", arena, new Vector2(x0, 0), new Vector2(1, 3.5f), sq, BlockerColor, groundLayer, true);
                    Box($"Pen{i}_Wall_R", arena, new Vector2(x0 + penWidth - 1, 0), new Vector2(1, 3.5f), sq, BlockerColor, groundLayer, true);
                    // Nav test platforms: low one (2.5 up) and a higher one (5.5 up), kept away from the walls.
                    Box($"Pen{i}_Platform_Low", arena, new Vector2(x0 + 4, 2f), new Vector2(6, 0.5f), sq, PlatformColor, groundLayer, true);
                    Box($"Pen{i}_Platform_High", arena, new Vector2(x0 + 9, 5f), new Vector2(4, 0.5f), sq, PlatformColor, groundLayer, true);
                    var nav = new GameObject($"Pen{i}_NavArea").AddComponent<NavArea>();
                    nav.transform.SetParent(arena, false);
                    nav.Bounds = new Rect(x0 + 1, -1f, penWidth - 2, 12f);
                }
                Box($"Pen{i}_Floor_Tint", arena, new Vector2(x0 + 1, -0.2f), new Vector2(penWidth - 2, 0.2f), sq,
                    new Color(0.7f, 0.3f, 0.3f), 0, false, 1);

                var spawnerGo = new GameObject($"Spawner_{enemyPrefabs[i].name}");
                spawnerGo.transform.SetParent(sandbox.transform, false);
                spawnerGo.transform.position = new Vector3(x0 + penWidth * 0.5f, 1.2f, 0);
                var spawner = spawnerGo.AddComponent<EnemySpawner>();
                Set(spawner, "enemyPrefab", p => p.objectReferenceValue = enemyPrefabs[i]);
                spawners.Add(spawner);
            }

            var dev = sandbox.AddComponent<DevSandbox>();
            Set(dev, "player", p => p.objectReferenceValue = playerGo.GetComponent<PlayerController>());
            Set(dev, "playerSpawn", p => p.objectReferenceValue = spawnPoint);
            SetList(dev, "spawners", spawners);
            SetList(dev, "items", items);
            sandbox.AddComponent<DebugHUD>();

            // ---- Camera
            Camera cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.transform.position = new Vector3(0, 0, -10);
            }
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.09f);
            var rc = cam.GetComponent<RoomCamera>();
            if (rc == null) rc = cam.gameObject.AddComponent<RoomCamera>();
            Set(rc, "target", p => p.objectReferenceValue = playerGo.GetComponent<PlayerController>());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            var buildScenes = EditorBuildSettings.scenes.ToList();
            if (buildScenes.All(s => s.path != SandboxPath))
            {
                buildScenes.Add(new EditorBuildSettingsScene(SandboxPath, true));
                EditorBuildSettings.scenes = buildScenes.ToArray();
            }
            ApplyPixelCamera(SandboxPath);
            Debug.Log($"Dev sandbox built with {items.Count} items. Press Play in {SandboxPath}.");
        }

        // ------------------------------------------------------------------ Level 2: The Hollow Trunk

        private static readonly Color TrunkBg = new(0.15f, 0.1f, 0.07f);
        private static readonly Color TrunkWall = new(0.36f, 0.24f, 0.14f);
        private static readonly Color TrunkPlatform = new(0.5f, 0.34f, 0.2f);
        private static readonly Color Fungus = new(0.3f, 0.95f, 0.85f, 0.55f);
        private static readonly Color OutcropBg = new(0.2f, 0.36f, 0.2f);
        private static readonly Color OutcropWall = new(0.16f, 0.4f, 0.17f);
        private static readonly Color Branch = new(0.45f, 0.3f, 0.17f);
        private static readonly Color LeafLight = new(0.35f, 0.65f, 0.3f, 0.9f);
        private static readonly Color Sunbeam = new(1f, 0.95f, 0.6f, 0.08f);

        /// <summary>
        /// Builds Level 2 greybox content (trunk + outcrop rooms, Termite Soldier, Floors 4–6) and
        /// appends the floors to the Tower scene's run. Does NOT touch the Player prefab.
        /// </summary>
        [MenuItem("Raccooninja/Build Trunk (Level 2) Content")]
        public static void BuildTrunk()
        {
            if (!File.Exists(ScenePath) || AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Enemy_RoninRat.prefab") == null)
            {
                EditorUtility.DisplayDialog("Trunk Content", "Run Raccooninja ▸ Build Canopy Content first.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Build Trunk (Level 2) Content",
                    "Creates/overwrites Trunk room templates, the Termite Soldier enemy and Floor_4–6, then adds " +
                    "those floors to the Tower scene's RunManager. The Player prefab is not touched. Continue?",
                    "Build", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureLayers();
            EnsureFolders();
            // Open the scene FIRST: opening a scene unloads unreferenced assets, which would null out
            // references to anything loaded before it.
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Sprite sq = CreateSquareSprite();
            var ronin = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Enemy_RoninRat.prefab");
            GameObject termite = CreateTermiteSoldier(ronin);

            var inside = new List<RoomTemplate>();
            var outside = new List<RoomTemplate>();
            // (V1 Trunk rooms retired Nov 28: Trunk floors use V3 with the Trunk_*/Outcrop_* rooms from Build Generation V2 Content)

            var defs = new (int rooms, float outsideChance, int sideways, Vector2Int enemies, bool shop)[]
            {
                (10, 0.5f, 2, new Vector2Int(2, 3), false), // 2-1: just below the canopy, leafy
                (11, 0.3f, 2, new Vector2Int(2, 3), true),  // 2-2
                (12, 0.1f, 1, new Vector2Int(2, 4), true),  // 2-3: dark heartwood
            };
            var floors = new List<FloorConfig>();
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                var f = CreateOrLoad<FloorConfig>($"{FloorDir}/Floor_{4 + i}_Trunk.asset");
                f.gridWidth = 5;
                f.gridHeight = 6;
                f.roomCount = d.rooms;
                f.includeShop = d.shop;
                f.isBossFloor = false;
                f.downChance = 0.6f;
                f.maxSidewaysSteps = d.sideways;
                f.markShafts = true;
                f.useTrunkZones = true;
                f.trunkColumns = new Vector2Int(1, 3);
                f.outsideBranchChance = d.outsideChance;
                f.roomSize = RoomSize;
                f.templates = new List<RoomTemplate>(inside);
                f.outsideTemplates = new List<RoomTemplate>(outside);
                f.enemyPrefabs = new List<GameObject> { termite, ronin };
                f.outsideEnemyPrefabs = new List<GameObject> { ronin };
                f.enemiesPerRoom = d.enemies;
                f.backgroundTint = new Color(0.05f, 0.035f, 0.025f);
                f.overrideGlobalLight = true;
                f.globalLightColor = new Color(1f, 0.85f, 0.65f);
                f.globalLightIntensity = 0.9f - 0.05f * i;
                EditorUtility.SetDirty(f);
                floors.Add(f);
            }

            AssignEnemyPools();
            var run = Object.FindAnyObjectByType<RunManager>();
            if (run == null)
            {
                Debug.LogError("No RunManager in the Tower scene. Run Build Canopy Content first.");
                return;
            }
            Set(run, "floors", p =>
            {
                var existing = new List<Object>();
                for (int i = 0; i < p.arraySize; i++) existing.Add(p.GetArrayElementAtIndex(i).objectReferenceValue);
                foreach (var f in floors)
                {
                    if (existing.Contains(f)) continue;
                    p.arraySize++;
                    p.GetArrayElementAtIndex(p.arraySize - 1).objectReferenceValue = f;
                }
            });

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            ApplyEnemyArt();
            ApplyAIProfiles();
            Debug.Log("Trunk content built: Floors 4–6 added to the run. Tip: set RunManager's floor order or " +
                      "temporarily remove Floors 1–3 to jump straight to the Trunk.");
        }

        private static GameObject CreateTermiteSoldier(GameObject roninPrefab)
        {
            // Heavier, slower, armored variant of the melee enemy.
            var go = (GameObject)Object.Instantiate(roninPrefab);
            go.name = "TermiteSoldier";
            go.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            Set(go.GetComponent<Health>(), "maxHealth", p => p.intValue = 60);
            var melee = go.GetComponent<EnemyMelee>();
            Set(melee, "backsteps", p => p.boolValue = false);
            Set(melee, "attackCooldown", p => p.floatValue = 0f);
            Set(melee, "hitKnockbackResist", p => p.floatValue = 0.6f);
            Set(melee, "chaseSpeed", p => p.floatValue = 3.5f);
            Set(melee, "windupTime", p => p.floatValue = 0.55f);
            Set(melee, "lungeSpeed", p => p.floatValue = 9f);
            Set(melee, "shinyDrop", p => p.intValue = 5);
            var body = go.transform.Find("Body");
            if (body) body.GetComponent<SpriteRenderer>().color = new Color(0.62f, 0.42f, 0.22f);
            ConvertToShooter(go);
            return SavePrefab(go, PrefabDir + "/Enemy_TermiteSoldier.prefab");
        }

        private static (Rect, Color)[] FungusDecor(params Vector2[] spots) =>
            spots.Select(p => (new Rect(p.x, p.y, 0.6f, 0.6f), Fungus)).ToArray();

        private static RoomSpec[] TrunkInsideSpecs() => new[]
        {
            new RoomSpec
            {
                Name = "Trunk_Heartwood", Types = RoomTypeMask.All & ~RoomTypeMask.Shaft,
                Background = TrunkBg, Wall = TrunkWall, Platform = TrunkPlatform,
                Platforms = new[]
                {
                    new Rect(5, 3.5f, 7, 0.5f), new Rect(28, 3.5f, 7, 0.5f), new Rect(14, 6.5f, 12, 0.5f),
                    new Rect(4, 9.5f, 6, 0.5f), new Rect(30, 9.5f, 6, 0.5f),
                },
                EnemySpawns = new[] { new Vector2(8, 2), new Vector2(32, 2), new Vector2(15, 2), new Vector2(25, 2), new Vector2(20, 8) },
                Decor = FungusDecor(new(2, 1), new(3, 1.2f), new(37, 1), new(12, 4), new(33, 10), new(6, 10)),
            },
            new RoomSpec
            {
                Name = "Trunk_Shaft", Types = RoomTypeMask.Shaft | RoomTypeMask.Combat,
                Background = new Color(0.12f, 0.08f, 0.06f), Wall = TrunkWall, Platform = TrunkPlatform,
                // Side ledges up the walls; the middle stays open so you can fall straight through.
                Platforms = new[]
                {
                    new Rect(1, 6, 7, 0.5f), new Rect(32, 6, 7, 0.5f),
                    new Rect(1, 12, 7, 0.5f), new Rect(32, 12, 7, 0.5f),
                    new Rect(1, 18, 5, 0.5f), new Rect(34, 18, 5, 0.5f),
                },
                BouncePads = new[] { new Rect(9, 1, 3, 0.5f), new Rect(28, 1, 3, 0.5f) },
                EnemySpawns = new[] { new Vector2(4, 7), new Vector2(36, 7), new Vector2(4, 13), new Vector2(36, 13), new Vector2(6, 2), new Vector2(34, 2) },
                Decor = FungusDecor(new(2, 6.5f), new(37, 12.5f), new(3, 18.5f), new(15, 1), new(24, 1)),
            },
            new RoomSpec
            {
                Name = "Trunk_SapPool", Types = RoomTypeMask.Combat,
                Background = new Color(0.17f, 0.11f, 0.05f), Wall = TrunkWall, Platform = TrunkPlatform,
                Platforms = new[]
                {
                    new Rect(4, 4, 5, 0.5f), new Rect(11, 6.5f, 5, 0.5f), new Rect(24, 6.5f, 5, 0.5f), new Rect(31, 4, 5, 0.5f),
                },
                Sap = new[] { new Rect(2, 1, 15, 0.6f), new Rect(23, 1, 15, 0.6f) },
                EnemySpawns = new[] { new Vector2(6, 5), new Vector2(13, 7.5f), new Vector2(26, 7.5f), new Vector2(33, 5) },
                Decor = FungusDecor(new(1.5f, 10), new(38, 9), new(20, 14)),
            },
            new RoomSpec
            {
                Name = "Trunk_FungusGrotto", Types = RoomTypeMask.Combat | RoomTypeMask.Treasure | RoomTypeMask.Shop,
                Background = new Color(0.08f, 0.1f, 0.1f), Wall = TrunkWall, Platform = TrunkPlatform,
                Platforms = new[] { new Rect(5, 8, 8, 0.5f), new Rect(27, 8, 8, 0.5f), new Rect(15, 12, 10, 0.5f) },
                BouncePads = new[] { new Rect(8, 1, 3, 0.6f), new Rect(29, 1, 3, 0.6f) },
                EnemySpawns = new[] { new Vector2(5, 2), new Vector2(35, 2), new Vector2(9, 9), new Vector2(31, 9), new Vector2(20, 13) },
                Decor = FungusDecor(new(2, 1), new(3, 1), new(14, 1), new(25, 1), new(36, 1), new(6, 8.5f), new(33, 8.5f),
                    new(17, 12.5f), new(22, 12.5f), new(1.5f, 15), new(38, 16)),
            },
        };

        private static RoomSpec[] TrunkOutsideSpecs() => new[]
        {
            new RoomSpec
            {
                Name = "Outcrop_Branch", Types = RoomTypeMask.Combat | RoomTypeMask.Treasure | RoomTypeMask.Shop,
                Background = OutcropBg, Wall = OutcropWall, Platform = new Color(0.3f, 0.62f, 0.28f),
                Platforms = new[]
                {
                    new Rect(6, 4, 6, 0.5f), new Rect(16, 7, 8, 0.5f), new Rect(28, 4, 6, 0.5f),
                    new Rect(10, 10.5f, 6, 0.5f), new Rect(25, 10.5f, 6, 0.5f),
                },
                EnemySpawns = new[] { new Vector2(8, 2), new Vector2(32, 2), new Vector2(18, 8), new Vector2(30, 5) },
                Decor = new (Rect, Color)[]
                {
                    (new Rect(0, 1, 40, 1.2f), Branch),                     // the thick branch you stand on
                    (new Rect(1, 17, 14, 6), LeafLight), (new Rect(26, 16, 13, 7), LeafLight),
                    (new Rect(12, 19, 14, 4), new Color(0.28f, 0.55f, 0.25f, 0.9f)),
                    (new Rect(15, 1, 4, 22), Sunbeam), (new Rect(27, 1, 3, 15), Sunbeam),
                },
            },
            new RoomSpec
            {
                Name = "Outcrop_Leafy", Types = RoomTypeMask.Combat | RoomTypeMask.Treasure | RoomTypeMask.Shop,
                Background = new Color(0.25f, 0.42f, 0.22f), Wall = OutcropWall, Platform = new Color(0.32f, 0.66f, 0.3f),
                Platforms = new[] { new Rect(3, 3.5f, 8, 0.5f), new Rect(29, 3.5f, 8, 0.5f), new Rect(13, 6.5f, 14, 0.5f) },
                EnemySpawns = new[] { new Vector2(6, 2), new Vector2(34, 2), new Vector2(20, 8) },
                Decor = new (Rect, Color)[]
                {
                    (new Rect(0, 1, 40, 1f), Branch),
                    (new Rect(0, 14, 40, 9), LeafLight),
                    (new Rect(5, 10, 8, 5), new Color(0.3f, 0.6f, 0.27f, 0.85f)),
                    (new Rect(27, 9, 10, 6), new Color(0.3f, 0.6f, 0.27f, 0.85f)),
                    (new Rect(19, 1, 3, 13), Sunbeam),
                },
            },
        };

        // ------------------------------------------------------------------ enemies (Level 1 & 2 roster)

        /// <summary>
        /// Builds the Caterpillar Crawler, Crow Bomber, Bark Beetle and Spore Puff prefabs and puts every
        /// enemy into the right floors' spawn lists. Doesn't touch the Player, rooms or scenes.
        /// The dev sandbox gives each Enemy_* prefab its own pen when rebuilt.
        /// </summary>
        [MenuItem("Raccooninja/Build Enemies")]
        public static void BuildEnemies()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Enemy_RoninRat.prefab") == null)
            {
                EditorUtility.DisplayDialog("Build Enemies", "Run Raccooninja ▸ Build Canopy Content first.", "OK");
                return;
            }
            EnsureLayers();
            EnsureFolders();
            Sprite sq = CreateSquareSprite();

            CreateCrawler(sq);
            CreateCrow(sq);
            CreateBeetle(sq);
            CreateSporePuff(sq);
            CreateQuillBrute(sq);
            CreateWeaverSpider(sq);
            CreateMantis(sq);
            CreatePillbug(sq);
            CreateWaspNest(sq); // also builds the Wasp it releases
            CreateSniperCrow(sq);
            CreateBatRoost(sq);  // also builds the Bat it releases
            CreateTongueFrog(sq);
            CreateFlyingSquirrel(sq);
            CreateHeartwoodBorer(sq); // Trunk (Dec 2)
            CreateAmberSlug(sq);
            CreateShellbackSnail(sq);
            CreateBurrHedgehog(sq); // Canopy anti-pogo (Dec 2026)
            CreateCanopyJobEnemies(sq); // Dustwing Moth, Vine Viper, Cicada Shrieker (Dec 2026)
            CreateDuelists(sq);         // Shrike, Woodpecker, Assassin Bug, Stag Gladiator, Mole Cricket (Dec 2026)
            CreateHarvestman(sq); // Nov 30
            CreateRootsEnemies(sq); // Roots (Nov 30): Rat King (+ King Rats), Cave Cricket, Giant Earthworm
            AssignEnemyPools();
            AssetDatabase.SaveAssets();
            ApplyEnemyArt();
            ApplyAIProfiles();
            Debug.Log("Enemies built and added to floor spawn lists. Rebuild the Dev Sandbox to get a pen for each.");
        }

        /// <summary>Common enemy root: solid body, health, AI component, body sprite and a contact-damage trigger.</summary>
        private static GameObject NewEnemy<T>(string name, Vector2 size, Color color, float gravity, int hp,
                                              Sprite sq, out T brain, out Transform bodyTf) where T : EnemyBase
        {
            var root = new GameObject(name) { layer = enemyLayer };
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = gravity;
            rb.freezeRotation = true;
            root.AddComponent<BoxCollider2D>().size = size;
            var health = root.AddComponent<Health>();
            Set(health, "team", p => p.enumValueIndex = (int)Team.Enemy);
            Set(health, "maxHealth", p => p.intValue = hp);
            brain = root.AddComponent<T>();

            GameObject bodyGo = Box("Body", root.transform, -size * 0.5f, size, sq, color, enemyLayer, false, 5);
            bodyTf = bodyGo.transform;

            var contact = new GameObject("ContactDamage") { layer = enemyAttackLayer };
            contact.transform.SetParent(root.transform, false);
            var contactCol = contact.AddComponent<BoxCollider2D>();
            contactCol.size = size + Vector2.one * 0.2f; // resized at runtime to body + padding
            contactCol.isTrigger = true;
            var hb = contact.AddComponent<EnemyHitbox>();
            Set(hb, "parryable", p => p.boolValue = false);

            Set(brain, "body", p => p.objectReferenceValue = bodyGo.GetComponent<SpriteRenderer>());
            Set(brain, "groundMask", p => p.intValue = 1 << groundLayer);
            return root;
        }

        private static void CreateCrawler(Sprite sq)
        {
            var size = new Vector2(1.4f, 0.6f);
            GameObject root = NewEnemy("CaterpillarCrawler", size, new Color(0.45f, 0.75f, 0.3f), 3f, 20, sq,
                out EnemyCrawler brain, out Transform _);
            var stripe = new Color(0.3f, 0.55f, 0.2f);
            Box("Stripe_1", root.transform, new Vector2(-0.45f, -0.3f), new Vector2(0.15f, 0.6f), sq, stripe, enemyLayer, false, 6);
            Box("Stripe_2", root.transform, new Vector2(-0.05f, -0.3f), new Vector2(0.15f, 0.6f), sq, stripe, enemyLayer, false, 6);
            Box("Eye", root.transform, new Vector2(0.45f, 0.0f), new Vector2(0.15f, 0.15f), sq, Color.white, enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0f);
            Set(brain, "shinyDrop", p => p.intValue = 1);
            SavePrefab(root, PrefabDir + "/Enemy_CaterpillarCrawler.prefab");
        }

        private static void CreateCrow(Sprite sq)
        {
            var size = new Vector2(0.9f, 0.6f);
            GameObject root = NewEnemy("CrowBomber", size, new Color(0.15f, 0.15f, 0.22f), 0f, 20, sq,
                out EnemyCrow brain, out Transform _);
            Box("Wing", root.transform, new Vector2(-0.35f, 0.05f), new Vector2(0.5f, 0.15f), sq, new Color(0.28f, 0.28f, 0.38f), enemyLayer, false, 6);
            Box("Beak", root.transform, new Vector2(0.45f, -0.08f), new Vector2(0.25f, 0.12f), sq, new Color(1f, 0.65f, 0.2f), enemyLayer, false, 6);
            Box("Eye", root.transform, new Vector2(0.22f, 0.08f), new Vector2(0.12f, 0.12f), sq, Color.white, enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.2f);
            Set(brain, "shinyDrop", p => p.intValue = 2);
            SavePrefab(root, PrefabDir + "/Enemy_CrowBomber.prefab");
        }

        private static void CreateBeetle(Sprite sq)
        {
            var size = new Vector2(1.3f, 0.8f);
            GameObject root = NewEnemy("BarkBeetle", size, new Color(0.38f, 0.24f, 0.12f), 3f, 50, sq,
                out EnemyBeetle brain, out Transform _);
            Box("ShellLine", root.transform, new Vector2(-0.65f, 0.05f), new Vector2(1.0f, 0.08f), sq, new Color(0.22f, 0.13f, 0.06f), enemyLayer, false, 6);
            Box("Head", root.transform, new Vector2(0.45f, -0.35f), new Vector2(0.3f, 0.5f), sq, new Color(0.2f, 0.12f, 0.06f), enemyLayer, false, 6);
            Box("Mandible", root.transform, new Vector2(0.72f, -0.3f), new Vector2(0.18f, 0.1f), sq, new Color(0.9f, 0.85f, 0.7f), enemyLayer, false, 6);

            var charge = new GameObject("ChargeHitbox") { layer = enemyAttackLayer };
            charge.transform.SetParent(root.transform, false);
            var chargeCol = charge.AddComponent<BoxCollider2D>();
            chargeCol.size = new Vector2(1.5f, 0.9f);
            chargeCol.offset = new Vector2(0.25f, 0f);
            chargeCol.isTrigger = true;
            var chargeHb = charge.AddComponent<EnemyHitbox>();
            Set(chargeHb, "parryable", p => p.boolValue = false);
            Set(chargeHb, "knockback", p => p.floatValue = 14f);

            Set(brain, "chargeHitbox", p => p.objectReferenceValue = chargeHb);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.7f);
            Set(brain, "shinyDrop", p => p.intValue = 4);
            SavePrefab(root, PrefabDir + "/Enemy_BarkBeetle.prefab");
        }

        private static void CreateSporePuff(Sprite sq)
        {
            var size = new Vector2(1.1f, 1.0f);
            GameObject root = NewEnemy("SporePuff", size, new Color(0.55f, 0.35f, 0.6f), 3f, 30, sq,
                out EnemySporePuff brain, out Transform bodyTf);
            // Spots are children of the body so they swell with it.
            var spot = new Color(0.85f, 0.7f, 0.9f);
            Box("Spot_1", bodyTf, new Vector2(-0.3f, 0.1f), new Vector2(0.18f, 0.18f), sq, spot, enemyLayer, false, 6);
            Box("Spot_2", bodyTf, new Vector2(0.1f, 0.2f), new Vector2(0.15f, 0.15f), sq, spot, enemyLayer, false, 6);
            Box("Spot_3", bodyTf, new Vector2(0.05f, -0.2f), new Vector2(0.12f, 0.12f), sq, spot, enemyLayer, false, 6);
            Set(brain, "bodyMass", p => p.floatValue = 50f);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 1f);
            Set(brain, "shinyDrop", p => p.intValue = 3);
            SavePrefab(root, PrefabDir + "/Enemy_SporePuff.prefab");
        }

        /// <summary>Porcupine tank, twice the raccoon's height. Charge/quill hitboxes are made at runtime.</summary>
        private static void CreateQuillBrute(Sprite sq)
        {
            var size = new Vector2(2.6f, 2.4f);
            GameObject root = NewEnemy("QuillBrute", size, new Color(0.37f, 0.26f, 0.19f), 3f, 160, sq,
                out EnemyQuillBrute brain, out Transform _);
            Box("Quills", root.transform, new Vector2(-1.3f, 0.6f), new Vector2(1.8f, 0.5f), sq, new Color(0.85f, 0.79f, 0.66f), enemyLayer, false, 6);
            Box("Snout", root.transform, new Vector2(1.0f, -0.3f), new Vector2(0.5f, 0.4f), sq, new Color(0.55f, 0.42f, 0.32f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.9f);
            Set(brain, "bodyMass", p => p.floatValue = 12f);
            Set(brain, "shinyDrop", p => p.intValue = 7);
            SavePrefab(root, PrefabDir + "/Enemy_QuillBrute.prefab");
        }

        /// <summary>Spider as tall as the raccoon and twice as long. Bite hitbox is made at runtime.</summary>
        private static void CreateWeaverSpider(Sprite sq)
        {
            var size = new Vector2(2.6f, 1.3f);
            GameObject root = NewEnemy("WeaverSpider", size, new Color(0.23f, 0.2f, 0.27f), 3f, 45, sq,
                out EnemyWeaverSpider brain, out Transform _);
            Box("Eyes", root.transform, new Vector2(1.0f, 0.1f), new Vector2(0.25f, 0.15f), sq, new Color(0.9f, 0.3f, 0.3f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.25f);
            Set(brain, "shinyDrop", p => p.intValue = 4);
            SavePrefab(root, PrefabDir + "/Enemy_WeaverSpider.prefab");
        }

        /// <summary>Leaf Mantis: as tall as the raccoon, thin. Slash hitbox and guard are made at runtime.</summary>
        private static void CreateMantis(Sprite sq)
        {
            var size = new Vector2(0.9f, 1.5f);
            GameObject root = NewEnemy("LeafMantis", size, new Color(0.45f, 0.7f, 0.3f), 3f, 50, sq,
                out EnemyMantis brain, out Transform _);
            Box("Claw", root.transform, new Vector2(0.3f, 0.1f), new Vector2(0.4f, 0.15f), sq, new Color(0.7f, 0.9f, 0.5f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.2f);
            Set(brain, "shinyDrop", p => p.intValue = 4);
            SavePrefab(root, PrefabDir + "/Enemy_LeafMantis.prefab");
        }

        /// <summary>Pillbug Roller: low and long, armored front.</summary>
        private static void CreatePillbug(Sprite sq)
        {
            var size = new Vector2(1.4f, 0.8f);
            GameObject root = NewEnemy("PillbugRoller", size, new Color(0.45f, 0.48f, 0.55f), 3f, 45, sq,
                out EnemyPillbug brain, out Transform _);
            Box("Plates", root.transform, new Vector2(-0.6f, 0.1f), new Vector2(1.1f, 0.12f), sq, new Color(0.3f, 0.32f, 0.38f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.5f);
            Set(brain, "bodyContactKnockback", p => p.floatValue = 12f);
            Set(brain, "shinyDrop", p => p.intValue = 3);
            SavePrefab(root, PrefabDir + "/Enemy_PillbugRoller.prefab");
        }

        /// <summary>Wasp Nest (hangs from a ceiling) and the Wasp it releases (not in any spawn list itself).</summary>
        private static void CreateWaspNest(Sprite sq)
        {
            var waspSize = new Vector2(0.55f, 0.4f);
            GameObject wroot = NewEnemy("Wasp", waspSize, new Color(0.95f, 0.8f, 0.2f), 0f, 8, sq,
                out EnemyWasp wasp, out Transform _);
            Box("Stripe", wroot.transform, new Vector2(-0.1f, -0.2f), new Vector2(0.12f, 0.4f), sq, new Color(0.15f, 0.12f, 0.1f), enemyLayer, false, 6);
            Set(wasp, "hitKnockbackResist", p => p.floatValue = 0f);
            Set(wasp, "shinyDrop", p => p.intValue = 0);
            SavePrefab(wroot, PrefabDir + "/Enemy_Wasp.prefab");
            var waspPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Enemy_Wasp.prefab");

            var size = new Vector2(1.1f, 1.4f);
            GameObject root = NewEnemy("WaspNest", size, new Color(0.7f, 0.6f, 0.4f), 0f, 40, sq,
                out EnemyWaspNest brain, out Transform _);
            Box("Hole", root.transform, new Vector2(-0.15f, -0.5f), new Vector2(0.3f, 0.25f), sq, new Color(0.15f, 0.1f, 0.08f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 1f);
            Set(brain, "shinyDrop", p => p.intValue = 4);
            Set(brain, "waspPrefab", p => p.objectReferenceValue = waspPrefab ? waspPrefab.GetComponent<EnemyWasp>() : null);
            SavePrefab(root, PrefabDir + "/Enemy_WaspNest.prefab");
        }

        /// <summary>Sniper Crow (Nov 29): a crow that perches and fires an aimed bolt. Aim line made at runtime.</summary>
        private static void CreateSniperCrow(Sprite sq)
        {
            var size = new Vector2(0.9f, 0.6f);
            GameObject root = NewEnemy("SniperCrow", size, new Color(0.2f, 0.22f, 0.28f), 0f, 25, sq,
                out EnemySniperCrow brain, out Transform _);
            Box("Scope", root.transform, new Vector2(0.18f, 0.04f), new Vector2(0.18f, 0.16f), sq, new Color(0.8f, 0.65f, 0.3f), enemyLayer, false, 6);
            Box("Beak", root.transform, new Vector2(0.45f, -0.08f), new Vector2(0.25f, 0.12f), sq, new Color(0.9f, 0.6f, 0.2f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.2f);
            Set(brain, "shinyDrop", p => p.intValue = 3);
            SavePrefab(root, PrefabDir + "/Enemy_SniperCrow.prefab");
        }

        /// <summary>Bat Roost (hangs from a ceiling, bursts into bats) and the Bat (not in any spawn list itself).</summary>
        private static void CreateBatRoost(Sprite sq)
        {
            var batSize = new Vector2(0.5f, 0.35f);
            GameObject broot = NewEnemy("Bat", batSize, new Color(0.3f, 0.26f, 0.36f), 0f, 6, sq, out EnemyBat bat, out Transform _);
            Set(bat, "hitKnockbackResist", p => p.floatValue = 0f);
            Set(bat, "shinyDrop", p => p.intValue = 1);
            SavePrefab(broot, PrefabDir + "/Enemy_Bat.prefab");
            var batPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Enemy_Bat.prefab");

            var size = new Vector2(1.0f, 0.8f);
            GameObject root = NewEnemy("BatRoost", size, new Color(0.25f, 0.22f, 0.3f), 0f, 15, sq, out EnemyBatRoost brain, out Transform _);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 1f);
            Set(brain, "shinyDrop", p => p.intValue = 0);
            Set(brain, "batPrefab", p => p.objectReferenceValue = batPrefab ? batPrefab.GetComponent<EnemyBat>() : null);
            SavePrefab(root, PrefabDir + "/Enemy_BatRoost.prefab");
        }

        /// <summary>Tongue Frog (Nov 29): sits on planks, grabs you with its tongue. Tongue made at runtime.</summary>
        private static void CreateTongueFrog(Sprite sq)
        {
            var size = new Vector2(1.1f, 0.8f);
            GameObject root = NewEnemy("TongueFrog", size, new Color(0.35f, 0.6f, 0.35f), 3f, 40, sq, out EnemyTongueFrog brain, out Transform _);
            Box("Throat", root.transform, new Vector2(0.15f, -0.3f), new Vector2(0.4f, 0.2f), sq, new Color(0.85f, 0.8f, 0.55f), enemyLayer, false, 6);
            Box("Eye", root.transform, new Vector2(0.2f, 0.2f), new Vector2(0.15f, 0.15f), sq, new Color(0.95f, 0.85f, 0.3f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.4f);
            Set(brain, "shinyDrop", p => p.intValue = 3);
            SavePrefab(root, PrefabDir + "/Enemy_TongueFrog.prefab");
        }

        /// <summary>Flying Squirrel (Nov 29): climbs walls and swoops. Swoop hitbox made at runtime.</summary>
        private static void CreateFlyingSquirrel(Sprite sq)
        {
            var size = new Vector2(1.0f, 0.7f);
            GameObject root = NewEnemy("FlyingSquirrel", size, new Color(0.55f, 0.45f, 0.38f), 3f, 35, sq, out EnemyFlyingSquirrel brain, out Transform _);
            Box("Tail", root.transform, new Vector2(-0.8f, 0f), new Vector2(0.35f, 0.3f), sq, new Color(0.7f, 0.6f, 0.5f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.2f);
            Set(brain, "shinyDrop", p => p.intValue = 4);
            SavePrefab(root, PrefabDir + "/Enemy_FlyingSquirrel.prefab");
        }

        /// <summary>Heartwood Borer (Dec 2): tunnels, pops out, spear lunges. Spear hitbox made at runtime.</summary>
        private static void CreateHeartwoodBorer(Sprite sq)
        {
            var size = new Vector2(1.1f, 0.8f);
            GameObject root = NewEnemy("HeartwoodBorer", size, new Color(0.85f, 0.75f, 0.55f), 3f, 30, sq,
                out EnemyHeartwoodBorer brain, out Transform _);
            Box("Mandible", root.transform, new Vector2(0.5f, -0.05f), new Vector2(0.5f, 0.12f), sq, new Color(0.35f, 0.22f, 0.12f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.3f);
            Set(brain, "shinyDrop", p => p.intValue = 3);
            SavePrefab(root, PrefabDir + "/Enemy_HeartwoodBorer.prefab");
        }

        /// <summary>
        /// Roots enemies (Nov 30). Rat King: a big, slow Ronin Rat clone that splits into 3 small fast King Rats at half
        /// health (RatKingSplit). Cave Cricket: leaps at you, stomps on landing. Giant Earthworm: breaches out of the floor.
        /// </summary>
        private static void CreateRootsEnemies(Sprite sq)
        {
            var ronin = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Enemy_RoninRat.prefab");
            if (ronin != null)
            {
                // the small rats it splits into (never in spawn lists)
                var small = (GameObject)Object.Instantiate(ronin);
                small.name = "KingRat";
                small.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                Set(small.GetComponent<Health>(), "maxHealth", p => p.intValue = 14);
                var sm = small.GetComponent<EnemyMelee>();
                Set(sm, "backsteps", p => p.boolValue = false);
                Set(sm, "attackCooldown", p => p.floatValue = 0f);
                Set(sm, "recoverTime", p => p.floatValue = 0.6f);
                Set(sm, "chaseSpeed", p => p.floatValue = 6f);
                Set(sm, "windupTime", p => p.floatValue = 0.35f);
                Set(sm, "shinyDrop", p => p.intValue = 2);
                Set(sm, "hitKnockbackResist", p => p.floatValue = 0f);
                GameObject smallPrefab = SavePrefab(small, PrefabDir + "/Enemy_KingRat.prefab");

                var king = (GameObject)Object.Instantiate(ronin);
                king.name = "RatKing";
                king.transform.localScale = new Vector3(1.6f, 1.5f, 1f);
                Set(king.GetComponent<Health>(), "maxHealth", p => p.intValue = 72);
                var km = king.GetComponent<EnemyMelee>();
                Set(km, "backsteps", p => p.boolValue = false);
                Set(km, "attackCooldown", p => p.floatValue = 0f);
                Set(km, "recoverTime", p => p.floatValue = 0.6f);
                Set(km, "chaseSpeed", p => p.floatValue = 2.8f);
                Set(km, "windupTime", p => p.floatValue = 0.6f);
                Set(km, "lungeSpeed", p => p.floatValue = 7f);
                Set(km, "hitKnockbackResist", p => p.floatValue = 0.6f);
                Set(km, "shinyDrop", p => p.intValue = 0); // the small rats drop them
                foreach (var sr in king.GetComponentsInChildren<SpriteRenderer>(true)) sr.color *= new Color(0.75f, 0.72f, 0.8f, 1f);
                var split = king.AddComponent<RatKingSplit>();
                Set(split, "ratPrefab", p => p.objectReferenceValue = smallPrefab);
                SavePrefab(king, PrefabDir + "/Enemy_RatKing.prefab");
            }
            else Debug.LogWarning("No Enemy_RoninRat prefab: the Rat King is a copy of it. Build the Canopy content first.");

            var cricket = NewEnemy("CaveCricket", new Vector2(1.2f, 0.9f), new Color(0.55f, 0.5f, 0.6f), 3f, 36, sq,
                out EnemyCaveCricket cb, out Transform _);
            Box("Leg", cricket.transform, new Vector2(-0.7f, -0.45f), new Vector2(0.9f, 0.18f), sq, new Color(0.4f, 0.36f, 0.45f), enemyLayer, false, 6);
            Set(cb, "hitKnockbackResist", p => p.floatValue = 0.3f);
            Set(cb, "shinyDrop", p => p.intValue = 3);
            SavePrefab(cricket, PrefabDir + "/Enemy_CaveCricket.prefab");

            var worm = NewEnemy("Earthworm", new Vector2(1.0f, 0.9f), new Color(0.85f, 0.5f, 0.5f), 0f, 50, sq,
                out EnemyEarthworm wb, out Transform _);
            Box("Mouth", worm.transform, new Vector2(0.3f, -0.15f), new Vector2(0.2f, 0.3f), sq, new Color(0.35f, 0.15f, 0.15f), enemyLayer, false, 6);
            Set(wb, "shinyDrop", p => p.intValue = 4);
            SavePrefab(worm, PrefabDir + "/Enemy_Earthworm.prefab");
        }

        /// <summary>Harvestman (Nov 30): a long-legged wall spider that crawls through every solid and follows you.</summary>
        private static void CreateHarvestman(Sprite sq)
        {
            var size = new Vector2(0.6f, 0.45f);
            GameObject root = NewEnemy("Harvestman", size, new Color(0.45f, 0.32f, 0.25f), 0f, 20, sq,
                out EnemyHarvestman brain, out Transform _);
            var leg = new Color(0.3f, 0.22f, 0.18f);
            for (int i = 0; i < 4; i++)
            {
                float y = -0.05f + i * 0.12f - 0.18f;
                Box($"LegL{i}", root.transform, new Vector2(-1.0f, y), new Vector2(0.75f, 0.05f), sq, leg, enemyLayer, false, 4);
                Box($"LegR{i}", root.transform, new Vector2(0.25f, y), new Vector2(0.75f, 0.05f), sq, leg, enemyLayer, false, 4);
            }
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0f);
            Set(brain, "shinyDrop", p => p.intValue = 1);
            SavePrefab(root, PrefabDir + "/Enemy_Harvestman.prefab");
        }

        /// <summary>Amber Slug (Dec 2): crawls leaving sap, lobs sap globs.</summary>
        private static void CreateAmberSlug(Sprite sq)
        {
            var size = new Vector2(1.6f, 0.9f);
            GameObject root = NewEnemy("AmberSlug", size, new Color(0.9f, 0.6f, 0.2f), 3f, 60, sq,
                out EnemyAmberSlug brain, out Transform _);
            Box("Eyestalk", root.transform, new Vector2(0.55f, 0.45f), new Vector2(0.12f, 0.35f), sq, new Color(0.6f, 0.35f, 0.1f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.6f);
            Set(brain, "shinyDrop", p => p.intValue = 4);
            SavePrefab(root, PrefabDir + "/Enemy_AmberSlug.prefab");
        }

        /// <summary>Burr Hedgehog (Dec 2026, Canopy anti-pogo): bristles upward when you're above it. Hitboxes made at runtime.</summary>
        private static void CreateBurrHedgehog(Sprite sq)
        {
            var size = new Vector2(1.1f, 0.8f);
            GameObject root = NewEnemy("BurrHedgehog", size, new Color(0.55f, 0.42f, 0.3f), 3f, 30, sq,
                out EnemyBurrHedgehog brain, out Transform _);
            Box("Spines", root.transform, new Vector2(-0.1f, 0.25f), new Vector2(0.9f, 0.3f), sq, new Color(0.35f, 0.25f, 0.18f), enemyLayer, false, 6);
            Box("Snout", root.transform, new Vector2(0.5f, -0.1f), new Vector2(0.25f, 0.2f), sq, new Color(0.9f, 0.8f, 0.65f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.2f);
            Set(brain, "shinyDrop", p => p.intValue = 3);
            SavePrefab(root, PrefabDir + "/Enemy_BurrHedgehog.prefab");
        }

        /// <summary>
        /// Builds only the Burr Hedgehog (plus floor pools, enemy art and AI profiles), so the other enemy prefabs keep
        /// their Inspector values.
        /// </summary>
        [MenuItem("Raccooninja/Build Burr Hedgehog")]
        public static void BuildBurrHedgehog()
        {
            EnsureLayers();
            EnsureFolders();
            CreateBurrHedgehog(CreateSquareSprite());
            AssignEnemyPools();
            AssetDatabase.SaveAssets();
            ApplyEnemyArt();
            ApplyAIProfiles();
            Debug.Log("Burr Hedgehog built (Canopy floor 3+; Shellback Snail joins the Canopy from floor 2). " +
                      "Rebuild the Dev Sandbox to get a pen for it.");
        }

        /// <summary>
        /// Canopy job enemies (Dec 2026): Dustwing Moth (must pogo), Vine Viper (spacing, hangs from a ceiling) and Cicada
        /// Shrieker (anti-stalling support). Their attack hitboxes are made at runtime.
        /// </summary>
        private static void CreateCanopyJobEnemies(Sprite sq)
        {
            var mothSize = new Vector2(1.1f, 0.9f); // tall enough that a down-slash over the wings reaches it
            GameObject moth = NewEnemy("DustwingMoth", mothSize, new Color(0.78f, 0.72f, 0.6f), 0f, 30, sq,
                out EnemyDustwingMoth mothBrain, out Transform _);
            Box("Wing", moth.transform, new Vector2(-0.45f, 0.0f), new Vector2(0.6f, 0.35f), sq, new Color(0.9f, 0.85f, 0.72f), enemyLayer, false, 6);
            Box("Eye", moth.transform, new Vector2(0.3f, 0.0f), new Vector2(0.12f, 0.12f), sq, new Color(0.15f, 0.1f, 0.1f), enemyLayer, false, 6);
            Set(mothBrain, "hitKnockbackResist", p => p.floatValue = 0.3f);
            Set(mothBrain, "shinyDrop", p => p.intValue = 3);
            SavePrefab(moth, PrefabDir + "/Enemy_DustwingMoth.prefab");

            var viperSize = new Vector2(0.8f, 0.7f);
            GameObject viper = NewEnemy("VineViper", viperSize, new Color(0.35f, 0.58f, 0.25f), 0f, 30, sq,
                out EnemyVineViper viperBrain, out Transform _);
            Box("Eye", viper.transform, new Vector2(0.15f, 0.05f), new Vector2(0.12f, 0.12f), sq, new Color(1f, 0.85f, 0.2f), enemyLayer, false, 6);
            Set(viperBrain, "hitKnockbackResist", p => p.floatValue = 1f);
            Set(viperBrain, "shinyDrop", p => p.intValue = 2);
            SavePrefab(viper, PrefabDir + "/Enemy_VineViper.prefab");

            var cicadaSize = new Vector2(0.9f, 0.8f);
            GameObject cicada = NewEnemy("CicadaShrieker", cicadaSize, new Color(0.45f, 0.55f, 0.3f), 3f, 35, sq,
                out EnemyCicadaShrieker cicadaBrain, out Transform _);
            Box("Wing", cicada.transform, new Vector2(-0.45f, 0.0f), new Vector2(0.7f, 0.3f), sq, new Color(0.75f, 0.85f, 0.8f), enemyLayer, false, 6);
            Set(cicadaBrain, "bodyMass", p => p.floatValue = 50f);
            Set(cicadaBrain, "hitKnockbackResist", p => p.floatValue = 1f);
            Set(cicadaBrain, "shinyDrop", p => p.intValue = 2);
            SavePrefab(cicada, PrefabDir + "/Enemy_CicadaShrieker.prefab");

            // Acorn Weevil (Dec 2026): a slow crawling turret (the Caterpillar's crawl, plus aimed seed shots)
            var weevilSize = new Vector2(1.0f, 0.6f);
            GameObject weevil = NewEnemy("AcornWeevil", weevilSize, new Color(0.55f, 0.38f, 0.2f), 3f, 30, sq,
                out EnemyAcornWeevil weevilBrain, out Transform _);
            Box("Snout", weevil.transform, new Vector2(0.45f, -0.1f), new Vector2(0.35f, 0.12f), sq, new Color(0.3f, 0.2f, 0.1f), enemyLayer, false, 6);
            Set(weevilBrain, "speed", p => p.floatValue = 0.8f);
            Set(weevilBrain, "hitKnockbackResist", p => p.floatValue = 0.2f);
            Set(weevilBrain, "shinyDrop", p => p.intValue = 2);
            SavePrefab(weevil, PrefabDir + "/Enemy_AcornWeevil.prefab");

            // Toad Shaman (Dec 2026): support, puts a bark shield on one ally at a time
            var toadSize = new Vector2(1.1f, 0.8f);
            GameObject toad = NewEnemy("ToadShaman", toadSize, new Color(0.45f, 0.55f, 0.35f), 3f, 25, sq,
                out EnemyToadShaman toadBrain, out Transform _);
            Box("Throat", toad.transform, new Vector2(0.15f, -0.35f), new Vector2(0.35f, 0.25f), sq, new Color(0.9f, 0.85f, 0.55f), enemyLayer, false, 6);
            Set(toadBrain, "hitKnockbackResist", p => p.floatValue = 0.3f);
            Set(toadBrain, "shinyDrop", p => p.intValue = 3);
            SavePrefab(toad, PrefabDir + "/Enemy_ToadShaman.prefab");
        }

        /// <summary>
        /// Builds only the Dustwing Moth, Vine Viper, Cicada Shrieker, Acorn Weevil and Toad Shaman (plus floor pools, enemy art and AI profiles), so
        /// the other enemy prefabs keep their Inspector values.
        /// </summary>
        [MenuItem("Raccooninja/Build Canopy Job Enemies")]
        public static void BuildCanopyJobEnemies()
        {
            EnsureLayers();
            EnsureFolders();
            CreateCanopyJobEnemies(CreateSquareSprite());
            AssignEnemyPools();
            AssetDatabase.SaveAssets();
            ApplyEnemyArt();
            ApplyAIProfiles();
            Debug.Log("Dustwing Moth (Canopy floor 2+), Vine Viper (floor 1+), Cicada Shrieker (floor 3+), Acorn Weevil and Toad Shaman (floor 2+) built. " +
                      "Rebuild the Dev Sandbox to get a pen for each.");
        }

        /// <summary>
        /// Duelists (Dec 2026, "the enemy by itself is a fight"): Shrike Duelist, Woodpecker Sentinel, Assassin Bug (Canopy),
        /// Stag Gladiator (Trunk), Mole Cricket Drummer (Roots). Attack hitboxes are made at runtime.
        /// </summary>
        private static void CreateDuelists(Sprite sq)
        {
            void Make<T>(string id, Vector2 size, Color c, float gravity, int hp, float kbResist, int shinies) where T : EnemyBase
            {
                GameObject root = NewEnemy(id, size, c, gravity, hp, sq, out T brain, out Transform _);
                Box("Eye", root.transform, new Vector2(size.x * 0.3f, size.y * 0.15f), new Vector2(0.12f, 0.12f), sq, Color.white, enemyLayer, false, 6);
                Set(brain, "hitKnockbackResist", p => p.floatValue = kbResist);
                Set(brain, "shinyDrop", p => p.intValue = shinies);
                SavePrefab(root, PrefabDir + $"/Enemy_{id}.prefab");
            }
            Make<EnemyShrike>("ShrikeDuelist", new Vector2(0.9f, 1.0f), new Color(0.55f, 0.55f, 0.6f), 3f, 60, 0.3f, 5);
            Make<EnemyWoodpecker>("WoodpeckerSentinel", new Vector2(0.8f, 1.0f), new Color(0.2f, 0.2f, 0.22f), 0f, 50, 0.3f, 5);
            Make<EnemyAssassinBug>("AssassinBug", new Vector2(0.8f, 0.9f), new Color(0.45f, 0.25f, 0.2f), 3f, 22, 0.2f, 4);
            Make<EnemyStagGladiator>("StagGladiator", new Vector2(1.6f, 1.4f), new Color(0.3f, 0.2f, 0.14f), 3f, 100, 0.8f, 8);
            Make<EnemyMoleCricket>("MoleCricket", new Vector2(1.3f, 0.9f), new Color(0.5f, 0.38f, 0.26f), 3f, 80, 0.7f, 7);
        }

        /// <summary>Builds only the five duelists (plus floor pools, enemy art and AI profiles).</summary>
        [MenuItem("Raccooninja/Build Duelist Enemies")]
        public static void BuildDuelistEnemies()
        {
            EnsureLayers();
            EnsureFolders();
            CreateDuelists(CreateSquareSprite());
            AssignEnemyPools();
            AssetDatabase.SaveAssets();
            ApplyEnemyArt();
            ApplyAIProfiles();
            Debug.Log("Duelists built: Shrike Duelist (Canopy 3+), Woodpecker Sentinel (Canopy 2+), Assassin Bug (Canopy 3+, " +
                      "Trunk 2+), Stag Gladiator (Trunk 2+), Mole Cricket Drummer (Roots 2+). Rebuild the Dev Sandbox for their pens.");
        }

        /// <summary>Shellback Snail (Dec 2): shell blocks hits from behind and above; face is the weak spot. Jab made at runtime.</summary>
        private static void CreateShellbackSnail(Sprite sq)
        {
            var size = new Vector2(1.4f, 1.0f);
            GameObject root = NewEnemy("ShellbackSnail", size, new Color(0.55f, 0.6f, 0.5f), 3f, 55, sq,
                out EnemyShellbackSnail brain, out Transform _);
            Box("Shell", root.transform, new Vector2(-0.6f, -0.1f), new Vector2(0.9f, 0.6f), sq, new Color(0.45f, 0.35f, 0.25f), enemyLayer, false, 6);
            Box("Face", root.transform, new Vector2(0.4f, -0.2f), new Vector2(0.3f, 0.3f), sq, new Color(0.85f, 0.85f, 0.7f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 0.7f);
            Set(brain, "shinyDrop", p => p.intValue = 4);
            SavePrefab(root, PrefabDir + "/Enemy_ShellbackSnail.prefab");
        }

        /// <summary>
        /// Canopy floors (unlocked floor by floor): 1 = Ronin Rat, Caterpillar, Crow, Termite Soldier, Spore Puff (Pillbug is
        /// Trunk only); 2 = + Leaf Mantis, Bark Beetle, Sniper Crow, Bat Roost, Tongue Frog, Harvestman, Shellback Snail;
        /// 3 = + Weaver Spider, Quill Brute, Wasp Nest, Flying Squirrel, Burr Hedgehog. Dec 2026: + Vine Viper (1), Dustwing
        /// Moth (2), Cicada Shrieker (3). Rooms only use unlocked types.
        /// Trunk floors (Dec 2: unlocked floor by floor): inside 1 = Termite Soldier, Bark Beetle, Spore Puff, Ronin Rat,
        ///               Amber Slug, Heartwood Borer; 2 = + Leaf Mantis, Weaver Spider, Pillbug, Shellback Snail;
        ///               3 = + Quill Brute, Wasp Nest; outside (outcrops) = Ronin Rat, Crow Bomber, Caterpillar Crawler, Weaver Spider,
        ///               Leaf Mantis. (Wasps only come from nests.)
        /// Missing prefabs are skipped, so this is safe to call from any builder.
        /// </summary>
        private static void AssignEnemyPools()
        {
            GameObject E(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Enemy_{n}.prefab");
            GameObject ronin = E("RoninRat"), termite = E("TermiteSoldier"), crawler = E("CaterpillarCrawler"),
                       crow = E("CrowBomber"), beetle = E("BarkBeetle"), puff = E("SporePuff"),
                       brute = E("QuillBrute"), spider = E("WeaverSpider"),
                       mantis = E("LeafMantis"), pillbug = E("PillbugRoller"), nest = E("WaspNest"),
                       sniper = E("SniperCrow"), roost = E("BatRoost"), frog = E("TongueFrog"), squirrel = E("FlyingSquirrel"),
                       borer = E("HeartwoodBorer"), slug = E("AmberSlug"), snail = E("ShellbackSnail"),
                       harvestman = E("Harvestman"), hedgehog = E("BurrHedgehog"),
                       moth = E("DustwingMoth"), viper = E("VineViper"), cicada = E("CicadaShrieker"), weevil = E("AcornWeevil"), toad = E("ToadShaman"),
                       shrike = E("ShrikeDuelist"), woodpecker = E("WoodpeckerSentinel"), assassin = E("AssassinBug"),
                       stag = E("StagGladiator"), moleCricket = E("MoleCricket"),
                       ratKing = E("RatKing"), cricket = E("CaveCricket"), worm = E("Earthworm");
            List<GameObject> L(params GameObject[] g) => g.Where(x => x != null).ToList();

            foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig", new[] { FloorDir }))
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (f == null) continue;
                if (f.isRoots)
                {
                    // Roots (Nov 30): Floor_7 = Roots 1 … Floor_9 = Roots 3. The three Roots enemies first, with regulars
                    // that suit dark tunnels; more mix in deeper.
                    var rm = System.Text.RegularExpressions.Regex.Match(f.name, @"Floor_(\d+)");
                    int r = rm.Success ? int.Parse(rm.Groups[1].Value) - 6 : 3;
                    var pool = L(cricket, worm, ronin, crawler, roost, harvestman);
                    if (r >= 2) pool.AddRange(L(ratKing, spider, termite, pillbug, moleCricket)); // + Mole Cricket Drummer (Dec 2026)
                    if (r >= 3) pool.AddRange(L(brute, snail, frog));
                    f.enemyPrefabs = pool;
                    f.outsideEnemyPrefabs = new List<GameObject>();
                }
                else if (f.useTrunkZones)
                {
                    // Trunk: unlocked floor by floor too (Floor_4 = Trunk 1 … Floor_6 = Trunk 3)
                    var tm = System.Text.RegularExpressions.Regex.Match(f.name, @"Floor_(\d+)");
                    int t = tm.Success ? int.Parse(tm.Groups[1].Value) - 3 : 3;
                    var inside = L(termite, beetle, puff, ronin, slug, borer, harvestman);
                    if (t >= 2) inside.AddRange(L(mantis, spider, pillbug, snail, stag, assassin)); // + Stag Gladiator, Assassin Bug (Dec 2026)
                    if (t >= 3) inside.AddRange(L(brute, nest));
                    f.enemyPrefabs = inside;
                    f.outsideEnemyPrefabs = L(ronin, crow, crawler, spider, mantis, sniper, squirrel);
                }
                else
                {
                    // Canopy: enemies unlock floor by floor (spiders last: the hardest so far)
                    var m = System.Text.RegularExpressions.Regex.Match(f.name, @"Floor_(\d+)");
                    int n = m.Success ? int.Parse(m.Groups[1].Value) : 3;
                    var pool = L(ronin, crawler, crow, termite, puff, viper);          // floor 1 (Pillbug: Trunk only; Termite + Puff moved here Nov 29; Vine Viper Dec 2026)
                    if (n >= 2) pool.AddRange(L(mantis, beetle, sniper, roost, frog, harvestman, snail, moth, weevil, toad, woodpecker)); // floor 2 (Woodpecker Sentinel Dec 2026; Toad Shaman Dec 2026: shield support; Acorn Weevil Dec 2026: crawling turret; Dustwing Moth Dec 2026: must pogo; + Sniper Crow, Bat Roost, Tongue Frog Nov 29; Harvestman Nov 30; Shellback Snail Dec 2026: must parry)
                    if (n >= 3) pool.AddRange(L(spider, brute, nest, squirrel, hedgehog, cicada, shrike, assassin)); // floor 3 (Shrike Duelist, Assassin Bug Dec 2026; + Flying Squirrel Nov 29; Burr Hedgehog Dec 2026: anti-pogo; Cicada Shrieker Dec 2026: anti-stalling)
                    f.enemyPrefabs = pool;
                }
                EditorUtility.SetDirty(f);
            }
        }

        // ------------------------------------------------------------------ pixel art pipeline

        private const string RaccoonArtPath = "Assets/_Project/Art/Characters/Raccoon.aseprite";

        /// <summary>
        /// Pixel-art setup: Pixel Perfect Camera (16 PPU, 480×270) in the Tower and Dev Sandbox scenes,
        /// and a PlayerAnimator on the Player prefab with the raccoon art plugged in.
        /// Edits the prefab with PrefabUtility.LoadPrefabContents (safe with your Inspector values).
        /// </summary>
        [MenuItem("Raccooninja/Setup Pixel Art Pipeline")]
        public static void SetupPixelArt()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ApplyPlayerArt();
            ApplyPixelCamera(ScenePath, SandboxPath);
            Debug.Log("Pixel art pipeline set up. Press Play: the raccoon art replaces the placeholder boxes.");
        }

        /// <summary>Player prefab: add PlayerAnimator, place the raccoon art, hide the placeholder boxes.</summary>
        private static void ApplyPlayerArt()
        {
            string playerPath = PrefabDir + "/Player.prefab";
            var art = AssetDatabase.LoadAssetAtPath<GameObject>(RaccoonArtPath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(playerPath) != null)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(playerPath);
                try
                {
                    var anim = root.GetComponent<PlayerAnimator>();
                    if (anim == null) anim = root.AddComponent<PlayerAnimator>();
                    Transform visual = root.transform.Find("Visual");
                    if (visual) Set(anim, "visual", p => p.objectReferenceValue = visual);
                    if (art) Set(anim, "artSource", p => p.objectReferenceValue = art);

                    // Place the art in the prefab itself (visible in the editor, not just in Play mode)
                    // and hide the placeholder boxes.
                    if (art && visual && visual.Find("Art") == null)
                    {
                        var artInstance = (GameObject)PrefabUtility.InstantiatePrefab(art, visual);
                        artInstance.name = "Art";
                        artInstance.transform.localPosition = new Vector3(0f, -0.75f, 0f);
                        artInstance.transform.localRotation = Quaternion.identity;
                        artInstance.transform.localScale = Vector3.one;
                        foreach (var sr in artInstance.GetComponentsInChildren<SpriteRenderer>(true)) sr.sortingOrder = 10;
                    }
                    if (art && visual)
                    {
                        var artTf = visual.Find("Art");
                        foreach (var sr in visual.GetComponentsInChildren<SpriteRenderer>(true))
                            if (artTf == null || !sr.transform.IsChildOf(artTf)) sr.enabled = false;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, playerPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            if (art == null)
                Debug.LogWarning($"No art at {RaccoonArtPath} yet (or it hasn't imported). Drag your .aseprite into " +
                                 "Player ▸ Player Animator ▸ Art Source later.");
        }

        /// <summary>Pixel Perfect Camera (16 PPU, 480×270, Stretch Fill) on the camera of each given scene. Saves them.</summary>
        internal static void ApplyPixelCamera(params string[] scenePaths)
        {
            foreach (string scenePath in scenePaths)
            {
                if (!File.Exists(scenePath)) continue;
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                Camera cam = Object.FindAnyObjectByType<Camera>();
                if (cam == null) continue;
                var ppc = cam.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
                if (ppc == null) ppc = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
                ppc.assetsPPU = PixelArtImportSettings.PixelsPerUnit;
                ppc.refResolutionX = 480;
                ppc.refResolutionY = 270;
                ppc.gridSnapping = UnityEngine.Rendering.Universal.PixelPerfectCamera.GridSnapping.None;
                // Always show exactly the reference resolution, scaled to fill the window (same zoom at any size).
                ppc.cropFrame = UnityEngine.Rendering.Universal.PixelPerfectCamera.CropFrame.StretchFill;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        // ------------------------------------------------------------------ enemy pixel art

        private const string EnemyArtDir = "Assets/_Project/Art/Enemies";
        private const string FlashMaterialPath = "Assets/_Project/Art/Shaders/SpriteFlash.mat";
        /// <summary>Enemy art is drawn this much bigger than its hitbox (colliders are not changed).</summary>
        private const float EnemyArtScale = 1.25f;

        private static Material GetFlashMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(FlashMaterialPath);
            if (mat != null) return mat;
            var shader = Shader.Find(EnemyBase.FlashShaderName);
            if (shader == null)
            {
                Debug.LogError($"Shader '{EnemyBase.FlashShaderName}' not found. Is Art/Shaders/SpriteFlash.shader imported without errors?");
                return null;
            }
            mat = new Material(shader) { name = "SpriteFlash" };
            AssetDatabase.CreateAsset(mat, FlashMaterialPath);
            return mat;
        }

        /// <summary>
        /// For every Enemy_X prefab with art at Art/Enemies/X.aseprite: places the art in the prefab (feet on the
        /// collider's bottom, pixel scale preserved even on scaled enemies), hides the placeholder boxes (keeps attack
        /// indicators), points the enemy's tint/flash at the art and switches the hit flash to a blink.
        /// Uses PrefabUtility.LoadPrefabContents, so your Inspector values on the enemies are kept.
        /// </summary>
        [MenuItem("Raccooninja/Setup Enemy Art")]
        public static void SetupEnemyArt() => ApplyEnemyArt();

        private static void ApplyEnemyArt()
        {
            Material flash = GetFlashMaterial();
            int done = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject Enemy_", new[] { PrefabDir }))
            {
                string prefabPath = AssetDatabase.GUIDToAssetPath(guid);
                string id = Path.GetFileNameWithoutExtension(prefabPath).Replace("Enemy_", "");
                var art = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyArtDir}/{id}.aseprite");
                if (art == null) { Debug.Log($"No art for {id} (expected {EnemyArtDir}/{id}.aseprite), skipped."); continue; }

                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    var brain = root.GetComponent<EnemyBase>();
                    if (brain == null) continue;

                    Transform artTf = root.transform.Find("Art");
                    if (artTf != null)
                    {
                        // Wrong art (e.g. the Termite was copied from the Ronin Rat prefab): replace it. The art is saved as
                        // plain objects (not a linked prefab), so check which .aseprite its animation/sprite comes from.
                        string artPath = AssetDatabase.GetAssetPath(art);
                        var oldAnim = artTf.GetComponentInChildren<Animator>(true);
                        var oldSr = artTf.GetComponentInChildren<SpriteRenderer>(true);
                        string usedPath = oldAnim && oldAnim.runtimeAnimatorController ? AssetDatabase.GetAssetPath(oldAnim.runtimeAnimatorController)
                                        : oldSr && oldSr.sprite ? AssetDatabase.GetAssetPath(oldSr.sprite) : null;
                        if (usedPath != artPath)
                        {
                            Object.DestroyImmediate(artTf.gameObject);
                            artTf = null;
                        }
                    }
                    if (artTf == null)
                    {
                        var inst = (GameObject)PrefabUtility.InstantiatePrefab(art, root.transform);
                        inst.name = "Art";
                        artTf = inst.transform;
                    }
                    var col = root.GetComponent<BoxCollider2D>();
                    float feetY = col ? col.offset.y - col.size.y * 0.5f : -0.5f;
                    Vector3 rs = root.transform.localScale;
                    artTf.localPosition = new Vector3(0f, feetY, 0f);
                    artTf.localRotation = Quaternion.identity;
                    // Art drawn a bit bigger than the hitbox; undo the root's own scale (e.g. the 1.2× Termite).
                    artTf.localScale = new Vector3(EnemyArtScale / Mathf.Abs(rs.x), EnemyArtScale / Mathf.Abs(rs.y), 1f);

                    var artRenderers = artTf.GetComponentsInChildren<SpriteRenderer>(true);
                    foreach (var sr in artRenderers)
                    {
                        sr.sortingOrder = 5;
                        if (flash) sr.sharedMaterial = flash; // solid-color flashes for hits and telegraphs
                    }
                    foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        if (System.Array.IndexOf(artRenderers, sr) >= 0) continue;
                        if (sr.GetComponent<EnemyHitbox>() != null) continue; // attack indicators stay
                        sr.enabled = false;
                    }

                    Set(brain, "body", p => p.objectReferenceValue = artRenderers.Length > 0 ? artRenderers[0] : null);
                    Set(brain, "hitFlashColor", p => p.colorValue = Color.white);
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    done++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log($"Enemy art set up on {done} enemies.");
        }

        // ------------------------------------------------------------------ level art (room skins)

        private const string CanopyArtDir = "Assets/_Project/Art/Canopy";

        /// <summary>Pixel-art sprites a room is built from. Any null entry falls back to a flat colored box.</summary>
        private class RoomSkin
        {
            public Sprite wall, ceiling, floor, platform, pillar, blocker, spikes, background;
            public Sprite[] vines;
            public Sprite sunbeam, nest;
        }

        /// <summary>
        /// Box with a tiled sprite instead of a stretched square: the art repeats at its native pixel size
        /// over the whole area, and the collider matches the area exactly.
        /// </summary>
        internal static GameObject SkinBox(string name, Transform parent, Vector2 min, Vector2 size, Sprite sprite,
                                          int layer, bool collider, int order = 0)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = min + size * 0.5f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size;
            sr.sortingOrder = order;
            if (collider) go.AddComponent<BoxCollider2D>().size = size;
            return go;
        }

        /// <summary>Configure a level-art PNG for tiling (center pivot, full-rect mesh) and load it as a sprite.</summary>
        internal static Sprite LoadLevelSprite(string path, bool repeat)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) return null;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PixelArtImportSettings.PixelsPerUnit;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.Center;
            st.spriteMeshType = SpriteMeshType.FullRect; // required for Tiled draw mode
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>The Canopy (Level 1) skin, or null if its art isn't in the project.</summary>
        private static RoomSkin LoadCanopySkin()
        {
            Sprite T(string n) => LoadLevelSprite($"{CanopyArtDir}/Tiles/Canopy_{n}.png", true);
            Sprite D(string n) => LoadLevelSprite($"{CanopyArtDir}/Decor/Canopy_{n}.png", false);
            var skin = new RoomSkin
            {
                wall = T("LeafWall"), ceiling = T("LeafCeiling"), floor = T("BranchFloor"), platform = T("LeafPlatform"),
                pillar = T("BarkPillar"), blocker = T("BrambleDoor"), spikes = T("Thorns"), background = T("Background"),
                vines = new[] { D("Vine_1"), D("Vine_2") }.Where(v => v != null).ToArray(),
                sunbeam = D("Sunbeam"), nest = D("Nest"),
            };
            return skin.wall == null ? null : skin;
        }

        /// <summary>Hanging vines, sunbeams and (sometimes) a nest. Deterministic per room so rebuilds match.</summary>
        private static void AddSkinDecor(Transform root, RoomSpec spec, RoomSkin skin)
        {
            int seed = 17;
            foreach (char ch in spec.Name) seed = unchecked(seed * 31 + ch); // stable across runs (string.GetHashCode isn't)
            var rnd = new System.Random(seed);
            var decor = new GameObject("SkinDecor").transform;
            decor.SetParent(root, false);
            float ceilingBottom = RoomSize.y - 1f;

            GameObject Place(string name, Sprite sprite, Vector2 center, int order)
            {
                var go = new GameObject(name);
                go.transform.SetParent(decor, false);
                go.transform.localPosition = center;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = order;
                return go;
            }
            // x positions away from the center ceiling hole (18..22)
            float RandomX() { float x; do x = 2f + (float)rnd.NextDouble() * 36f; while (x > 16.5f && x < 23.5f); return x; }

            if (skin.vines.Length > 0)
                for (int i = 0; i < 5; i++)
                {
                    Sprite v = skin.vines[rnd.Next(skin.vines.Length)];
                    Place($"Vine_{i}", v, new Vector2(RandomX(), ceilingBottom - v.bounds.size.y * 0.5f), -5);
                }
            if (skin.sunbeam)
                for (int i = 0; i < 2; i++)
                    Place($"Sunbeam_{i}", skin.sunbeam, new Vector2(RandomX(), ceilingBottom - skin.sunbeam.bounds.size.y * 0.5f), 15);
            if (skin.nest && spec.Platforms != null && spec.Platforms.Length > 0 && rnd.NextDouble() < 0.6)
            {
                Rect p = spec.Platforms[rnd.Next(spec.Platforms.Length)];
                Place("Nest", skin.nest, new Vector2(p.x + 1.2f, p.yMax + skin.nest.bounds.size.y * 0.5f), 3);
            }
        }

        /// <summary>Rebuilds the four Canopy (Level 1) room templates with the Canopy pixel art. Same layouts and colliders.</summary>
        // ------------------------------------------------------------------ generation v2: varied rooms

        private const string RoomV2Dir = PrefabDir + "/RoomsV2";

        private class V2Spec
        {
            public string Name;
            public Vector2Int Size;
            public int Seed;
            public RoomSkin Skin;               // Canopy art (null = flat colors below)
            public Color Background, Wall, Platform;
            public bool TrunkFeatures;          // mushrooms / sap / fungus decor
        }

        /// <summary>Intervals of [a, b] not covered by any hole.</summary>
        private static List<(float a, float b)> Subtract(float a, float b, IEnumerable<(float a, float b)> holes)
        {
            var result = new List<(float, float)>();
            float cur = a;
            foreach (var h in holes.OrderBy(h => h.a))
            {
                if (h.a > cur) result.Add((cur, Mathf.Min(h.a, b)));
                cur = Mathf.Max(cur, h.b);
            }
            if (cur < b) result.Add((cur, b));
            return result.Where(r => r.Item2 - r.Item1 > 0.01f).ToList();
        }

        private enum RoomKind { Pocket, Hall, ShortShaft, DeepShaft, Arena }

        private static RoomKind KindOf(Vector2Int size) =>
            size.x == 1 && size.y == 1 ? RoomKind.Pocket :
            size.y == 1 ? RoomKind.Hall :
            size.x == 1 && size.y == 2 ? RoomKind.ShortShaft :
            size.x == 1 ? RoomKind.DeepShaft :
            RoomKind.Arena;

        // Movement-derived limits (see the room design guide in Docs/GameDesign.md §5).
        private const float FloorTop = 1f, MaxRise = 3.4f, StepRise = 3f, Thin = 0.5f, DoorSafeRadius = 6f;

        /// <summary>
        /// Placeholder V2 room following the room design guide: per-size layout (pocket / hall / shaft / arena),
        /// clear drop lanes under ceiling openings, reachable raised doors, no enemy spawns near doors.
        /// </summary>
        private static RoomTemplate2 BuildRoomV2(V2Spec spec, Sprite sq)
        {
            var rnd = new System.Random(spec.Seed);
            Vector2 cs = DoorGeometry.CellSize;
            int cw = spec.Size.x, ch = spec.Size.y;
            float W = cw * cs.x, H = ch * cs.y, wl = DoorGeometry.Wall;
            RoomSkin skin = spec.Skin;
            RoomKind kind = KindOf(spec.Size);
            bool shaft = kind == RoomKind.ShortShaft || kind == RoomKind.DeepShaft;

            GameObject Geo(string name, Transform parent, Rect r, Sprite art, Color fallback, int layer, bool collider, int order = 0) =>
                art != null ? SkinBox(name, parent, r.position, r.size, art, layer, collider, order)
                            : Box(name, parent, r.position, r.size, sq, fallback, layer, collider, order);

            var root = new GameObject(spec.Name);
            var template = root.AddComponent<RoomTemplate2>();
            template.sizeInCells = spec.Size;
            template.allowedTypes = RoomTypeMask.All;
            template.idea = kind switch
            {
                RoomKind.Pocket => "pocket", RoomKind.Hall => "pogo pit", RoomKind.ShortShaft => "catch ledge",
                RoomKind.DeepShaft => "long fall", _ => "bridge",
            };
            var optionalPieces = new List<(string group, GameObject go, Rect rect)>(); // become Optional_ layers at the end
            Geo("Background", root.transform, new Rect(0, 0, W, H), skin?.background, spec.Background, 0, false, -20);

            // ================= doors (2 of 3 slots per edge cell, so any two rooms can connect)
            var doors = new List<RoomTemplate2.Door>();
            Rect Open(RoomTemplate2.Door d) => DoorGeometry.Opening(RoomTemplate2.ToDoorInfo(d), spec.Size);
            void Add(Vector2Int cell, Side side, IEnumerable<int> slots)
            {
                foreach (int slot in slots)
                    doors.Add(new RoomTemplate2.Door { cell = cell, side = side, slot = slot, reachable = side != Side.Up });
            }
            IEnumerable<int> TwoRandom() => new[] { 0, 1, 2 }.OrderBy(_ => rnd.Next()).Take(2).ToList();

            for (int y = 0; y < ch; y++) { Add(new Vector2Int(0, y), Side.Left, TwoRandom()); Add(new Vector2Int(cw - 1, y), Side.Right, TwoRandom()); }
            for (int x = 0; x < cw; x++) Add(new Vector2Int(x, ch - 1), Side.Down, TwoRandom());

            // Stair zones: walls that have raised side doors get a zigzag of steps next to them.
            bool Raised(RoomTemplate2.Door d) => Open(d).yMin - FloorTop > MaxRise;
            bool stairsLeft = doors.Any(d => d.side == Side.Left && Raised(d));
            bool stairsRight = doors.Any(d => d.side == Side.Right && Raised(d));
            float zoneL = wl + 7.5f, zoneR = W - wl - 7.5f; // stairs occupy [wall, wall + 7.5]
            for (int x = 0; x < cw; x++)
            {
                if (shaft) { Add(new Vector2Int(x, 0), Side.Up, new[] { 1 }); continue; } // shafts: centered drop lane
                // Pick the two ceiling slots whose drop lanes clash least with the stairs (ties random).
                var ranked = new[] { 0, 1, 2 }.OrderBy(slot =>
                {
                    Rect o = DoorGeometry.Opening(new DoorInfo { Cell = new Vector2Int(x, 0), Side = Side.Up, Slot = slot }, spec.Size);
                    int clash = 0;
                    if (stairsLeft && o.xMin - 1f < zoneL) clash++;
                    if (stairsRight && o.xMax + 1f > zoneR) clash++;
                    return clash;
                }).ThenBy(_ => rnd.Next()).Take(2);
                Add(new Vector2Int(x, 0), Side.Up, ranked);
            }

            // ================= walls with openings + blockers
            var geo = new GameObject("Geometry").transform;
            geo.SetParent(root.transform, false);
            int seg = 0;
            foreach (var (a, b) in Subtract(0, W, doors.Where(d => d.side == Side.Down).Select(d => (Open(d).xMin, Open(d).xMax))))
                Geo($"Floor_{seg++}", geo, new Rect(a, 0, b - a, wl), skin?.floor, spec.Wall, groundLayer, true);
            foreach (var (a, b) in Subtract(0, W, doors.Where(d => d.side == Side.Up).Select(d => (Open(d).xMin, Open(d).xMax))))
                Geo($"Ceiling_{seg++}", geo, new Rect(a, H - wl, b - a, wl), skin?.ceiling, spec.Wall, groundLayer, true);
            foreach (var (a, b) in Subtract(wl, H - wl, doors.Where(d => d.side == Side.Left).Select(d => (Open(d).yMin, Open(d).yMax))))
                Geo($"Wall_L_{seg++}", geo, new Rect(0, a, wl, b - a), skin?.wall, spec.Wall, groundLayer, true);
            foreach (var (a, b) in Subtract(wl, H - wl, doors.Where(d => d.side == Side.Right).Select(d => (Open(d).yMin, Open(d).yMax))))
                Geo($"Wall_R_{seg++}", geo, new Rect(W - wl, a, wl, b - a), skin?.wall, spec.Wall, groundLayer, true);

            var blockers = new GameObject("Blockers").transform;
            blockers.SetParent(root.transform, false);
            foreach (var d in doors)
                d.blocker = Geo($"Blocker_{d.side}_{d.cell.x}_{d.cell.y}_s{d.slot}", blockers, Open(d), skin?.blocker, BlockerColor, groundLayer, true);
            template.doors = doors;

            // ================= keep-clear zones
            var lanes = new List<Rect>();
            foreach (var d in doors.Where(d => d.side == Side.Up))
            {
                Rect o = Open(d);
                lanes.Add(new Rect(o.xMin - 1f, FloorTop, o.width + 2f, H - wl - FloorTop)); // drop lane to the floor
            }
            foreach (var d in doors.Where(d => d.side == Side.Down))
            {
                Rect o = Open(d);
                lanes.Add(new Rect(o.xMin - 1f, 0f, o.width + 2f, 5f)); // keep floor holes uncovered
            }
            bool InLane(Rect r) => lanes.Any(l => l.Overlaps(r));

            var interior = new GameObject("Interior").transform;
            interior.SetParent(root.transform, false);
            var platforms = new List<Rect>();
            bool Clashes(Rect r, float margin) => platforms.Any(p =>
                r.xMin < p.xMax + margin && r.xMax > p.xMin - margin && r.yMin < p.yMax + margin && r.yMax > p.yMin - margin);
            GameObject Place(Rect r)
            {
                platforms.Add(r);
                Sprite art = skin == null ? null : r.height <= 0.75f ? skin.platform : skin.pillar;
                return Geo($"Platform_{platforms.Count}", interior, r, art, spec.Platform, groundLayer, true);
            }
            bool TryPlatform(Rect r, float margin = 1.5f)
            {
                if (r.xMin < wl || r.xMax > W - wl || r.yMax > H - wl - 2.5f) return false;
                if (InLane(r) || Clashes(r, margin)) return false;
                Place(r);
                return true;
            }
            void Hazard(Rect r)
            {
                GameObject h = Geo($"Thorns_{platforms.Count}", interior, r, skin?.spikes, new Color(0.9f, 0.2f, 0.25f), enemyAttackLayer, true, 1);
                h.GetComponent<BoxCollider2D>().isTrigger = true;
                h.AddComponent<Hazard>();
            }
            void PogoTarget(Vector2 center)
            {
                GameObject t = Box($"PogoTarget_{center.x:0}_{center.y:0}", interior, center - Vector2.one * 0.5f, Vector2.one, sq,
                    new Color(0.4f, 0.8f, 1f), enemyAttackLayer, true, 1);
                t.GetComponent<BoxCollider2D>().isTrigger = true; // not solid: you fall through unless you pogo
                t.AddComponent<Pogoable>();
            }

            // ================= stairs first (mandatory): ONE zigzag per wall, through a ledge under every raised door
            // Column A hugs the wall (door ledges), column B sits just inside it. Consecutive steps always switch
            // columns, so nothing is ever stacked right above another step (which would block the jump up).
            var stairSteps = new List<Rect>();
            foreach (bool left in new[] { true, false })
            {
                Side wallSide = left ? Side.Left : Side.Right;
                var tops = doors.Where(d => d.side == wallSide && Raised(d)).Select(d => Open(d).yMin)
                                .Distinct().OrderByDescending(t => t).ToList();
                if (tops.Count == 0) continue;
                float aMin = left ? wl : W - wl - 3.5f, bMin = left ? wl + 4f : W - wl - 7.5f;
                var steps = new List<(float top, bool colA)>();
                for (int k = 0; k < tops.Count; k++)
                {
                    float hi = tops[k];
                    bool toFloor = k == tops.Count - 1;
                    float lo = toFloor ? FloorTop : tops[k + 1];
                    steps.Add((hi, true)); // door ledge, against the wall
                    int n = hi - lo <= MaxRise ? 1 : Mathf.CeilToInt((hi - lo) / StepRise - 0.001f);
                    // Between two door ledges (both column A) the step count must be even, so the last step before
                    // the next ledge is in column B, never stacked over it.
                    if (!toFloor && n % 2 == 1) n++;
                    for (int j = 1; j < n; j++) steps.Add((hi - (hi - lo) * j / n, j % 2 == 0));
                }
                foreach (var (top, colA) in steps)
                {
                    var r = new Rect(colA ? aMin : bMin, top - Thin, 3.5f, Thin);
                    Place(r);
                    stairSteps.Add(r);
                }
            }

            // Widen a stair step (both columns) into a catch / rest ledge if there's headroom.
            bool Widen(float targetHeight, bool left)
            {
                var candidates = stairSteps.Where(r => left ? r.xMin < W * 0.5f : r.xMin > W * 0.5f)
                                           .OrderBy(r => Mathf.Abs(r.yMax - targetHeight)).ToList();
                foreach (var r in candidates)
                {
                    var wide = new Rect(left ? wl : W - wl - 7.5f, r.y, 7.5f, Thin);
                    var others = platforms.Where(p => p != r).ToList();
                    bool headroomOk = others.All(p => !(p.xMin < wide.xMax && p.xMax > wide.xMin &&
                                                        Mathf.Abs(p.yMax - wide.yMax) < 2.6f));
                    if (!headroomOk || InLane(wide)) continue;
                    int idx = platforms.IndexOf(r);
                    if (idx < 0) continue; // already replaced
                    platforms[idx] = wide;
                    var go = interior.GetChild(idx).gameObject; // children are created in platform order
                    Object.DestroyImmediate(go);
                    var newGo = Geo($"Ledge_{idx}", interior, wide, skin?.platform, spec.Platform, groundLayer, true);
                    newGo.transform.SetSiblingIndex(idx);
                    return true;
                }
                return false;
            }
            bool Ledge(float top, bool left) =>
                Widen(top, left) || TryPlatform(new Rect(left ? wl : W - wl - 7.5f, top - Thin, 7.5f, Thin), 2.6f);

            // ================= per-size layout
            int halfStart = rnd.Next(2);
            switch (kind)
            {
                case RoomKind.Pocket:
                {
                    int n = rnd.Next(0, 3);
                    for (int k = 0; k < n; k++)
                        TryPlatform(new Rect(4f + (float)rnd.NextDouble() * (W - 13f), FloorTop + (k == 0 ? 3f : 6f) - Thin, 5f, Thin));
                    if (rnd.NextDouble() < 0.3) TryPlatform(new Rect(W * 0.5f - 1f, FloorTop, 2f, 2f), 2.6f);
                    break;
                }
                case RoomKind.Hall:
                {
                    for (int half = 0; half < cw; half++)
                    {
                        float left = half * cs.x, mid = left + cs.x * 0.5f;
                        bool pit = (half + halfStart) % 2 == 0;
                        if (pit)
                        {
                            // thorn strip on the floor with pogo targets above it
                            var thorns = new Rect(mid - 3f, FloorTop, 6f, 0.5f);
                            if (!InLane(thorns) && mid - 3f > DoorSafeRadius && mid + 3f < W - DoorSafeRadius)
                            {
                                Hazard(thorns);
                                PogoTarget(new Vector2(mid - 1.5f, FloorTop + 3.5f));
                                PogoTarget(new Vector2(mid + 1.5f, FloorTop + 4.5f));
                            }
                        }
                        else
                        {
                            // raised walkway + a pillar to slam beetles into
                            TryPlatform(new Rect(mid - 4f, FloorTop + 3f - Thin, 8f, Thin));
                            TryPlatform(new Rect(mid + 7f, FloorTop, 2f, 3f), 2.6f);
                        }
                    }
                    break;
                }
                case RoomKind.ShortShaft:
                {
                    // one wide catch ledge about halfway, off the central lane; a small ledge on the other side
                    bool side = rnd.Next(2) == 0;
                    Ledge(H * 0.5f, side);
                    Ledge(H * 0.25f + 2f, !side);
                    break;
                }
                case RoomKind.DeepShaft:
                {
                    // rest ledges alternating sides, pogo targets in the lane, thorns on the side walls
                    bool side = rnd.Next(2) == 0;
                    Ledge(H * 0.62f, side);
                    Ledge(H * 0.3f, !side);
                    float laneX = W * 0.5f;
                    PogoTarget(new Vector2(laneX, H * 0.5f));
                    PogoTarget(new Vector2(laneX, H * 0.78f));
                    for (int k = 0; k < 3; k++)
                    {
                        bool leftWall = k % 2 == 0;
                        float y = H * (0.2f + 0.25f * k);
                        var strip = new Rect(leftWall ? wl : W - wl - 0.6f, y, 0.6f, 3f);
                        bool nearDoor = doors.Any(d => (d.side == Side.Left) == leftWall && d.side != Side.Up && d.side != Side.Down &&
                                                       Open(d).yMin - 3f < strip.yMax && Open(d).yMax + 3f > strip.yMin);
                        if (!nearDoor && !Clashes(strip, 1.5f)) Hazard(strip);
                    }
                    break;
                }
                case RoomKind.Arena:
                {
                    // A bridge all the way across (so fights spread off the floor and enemies can cross), shaped as an
                    // arch: ends one jump off the floor (4), then 7, then 9.5 in the middle. Gaps ≤ 3 so the Ronin can
                    // jump them. Bridge platforms are ≥ 6 wide, so they're allowed in drop lanes as catch ledges.
                    float xL = stairsLeft ? zoneL + 1f : wl + 3f, xR = stairsRight ? zoneR - 1f : W - wl - 3f;
                    float span = xR - xL, w = 7f;
                    int n = Mathf.Max(2, Mathf.CeilToInt((span + 3f) / (w + 3f)));
                    float g = (span - n * w) / (n - 1);
                    if (g < 0.5f) { g = 0.5f; w = (span - g * (n - 1)) / n; }
                    float[] rise = { 3.1f, 6f, 8.5f }; // 3.1: ends stay clear of the 2.5 above floor holes
                    var bridge = new List<Rect>();
                    for (int i = 0; i < n; i++)
                    {
                        int fromEnd = Mathf.Min(i, n - 1 - i);
                        var r = new Rect(xL + i * (w + g), FloorTop + rise[Mathf.Min(fromEnd, 2)] - Thin, w, Thin);
                        if (r.yMax > H - wl - 2.5f || Clashes(r, 1f)) continue;
                        Place(r);
                        bridge.Add(r);
                    }
                    // High perches over the two ends (reachable from the 7-high bridge pieces): a third tier.
                    if (bridge.Count >= 4)
                        foreach (var end in new[] { bridge[0], bridge[bridge.Count - 1] })
                        {
                            var perch = new Rect(end.center.x - 3f, FloorTop + 9f - Thin, 6f, Thin);
                            if (!InLane(perch) && !Clashes(perch, 1f)) optionalPieces.Add(("Optional70_Perches", Place(perch), perch));
                        }

                    // Upper middle, stacked like bricks so it stays orderly: a platform over each inner gap of the
                    // bridge (one jump up from the higher neighbor), then one over each bridge piece that has upper
                    // platforms on both sides. Gives a symmetric pyramid in the middle, never a stack straight up.
                    void UpperTier(Rect r)
                    {
                        // ≥ 6 wide, so allowed over drop lanes as a catch ledge (like the bridge)
                        if (r.yMax <= H - wl - 2.5f && !Clashes(r, 1f)) optionalPieces.Add(("Optional75_Pyramid", Place(r), r));
                    }
                    if (bridge.Count == n)
                    {
                        var gapTops = new Dictionary<int, float>();
                        for (int j = 1; j <= n - 3; j++)
                        {
                            float top = Mathf.Max(bridge[j].yMax, bridge[j + 1].yMax) + 3f;
                            float cx = (bridge[j].xMax + bridge[j + 1].xMin) * 0.5f;
                            UpperTier(new Rect(cx - 3f, top - Thin, 6f, Thin));
                            gapTops[j] = top;
                        }
                        for (int i = 2; i <= n - 3; i++)
                            if (gapTops.ContainsKey(i - 1) && gapTops.ContainsKey(i))
                            {
                                float top = Mathf.Max(gapTops[i - 1], gapTops[i]) + 3f;
                                UpperTier(new Rect(bridge[i].center.x - 3f, top - Thin, 6f, Thin));
                            }
                    }
                    break;
                }
            }

            // ================= Trunk flavor (kept out of lanes and away from doors)
            if (spec.TrunkFeatures)
            {
                float x = 8.5f + rnd.Next(cw) * cs.x;
                var spot = new Rect(x - 1.2f, FloorTop, 2.5f, 0.5f);
                if (!InLane(spot) && !Clashes(spot, 1f))
                {
                    // Variant layer: each time the room is used, it gets a mushroom, a sap puddle, or nothing here.
                    var mushroomGroup = new GameObject("Variant_Feature_Mushroom").transform;
                    mushroomGroup.SetParent(interior, false);
                    GameObject pad = Box("Mushroom", mushroomGroup, spot.position, spot.size, sq, new Color(0.3f, 0.95f, 0.9f), groundLayer, true, 2);
                    pad.AddComponent<BouncePad>();
                    var sapGroup = new GameObject("Variant_Feature_Sap").transform;
                    sapGroup.SetParent(interior, false);
                    GameObject sap = Box("Sap", sapGroup, spot.position, new Vector2(2.4f, 0.6f), sq, new Color(0.75f, 0.55f, 0.2f, 0.6f), 0, true, 2);
                    sap.GetComponent<BoxCollider2D>().isTrigger = true;
                    sap.AddComponent<SapSurface>();
                    new GameObject("Variant_Feature_None").transform.SetParent(interior, false);
                }
                var decor = new GameObject("Decor").transform;
                decor.SetParent(root.transform, false);
                for (int i = 0; i < 4 * cw * ch; i++)
                    Box($"Fungus_{i}", decor, new Vector2(1.5f + (float)rnd.NextDouble() * (W - 3f), 1f + (float)rnd.NextDouble() * (H - 3f)),
                        new Vector2(0.6f, 0.6f), sq, Fungus, 0, false, -10);
            }
            // Optional layers: group the non-essential pieces so each use of the room may leave them out.
            foreach (var groupName in optionalPieces.Select(o => o.group).Distinct().ToList())
            {
                var group = new GameObject(groupName).transform;
                group.SetParent(interior, false);
                foreach (var o in optionalPieces.Where(o => o.group == groupName)) o.go.transform.SetParent(group, true);
            }
            // decor (nests) only on platforms that are always there
            platforms = platforms.Where(p => !optionalPieces.Any(o => o.rect == p)).ToList();
            if (skin != null) AddSkinDecorV2(root.transform, spec.Name, W, H, platforms,
                doors.Where(d => d.side == Side.Up).Select(Open).ToList(), skin);

            // ================= points (spawns away from doors and out of drop lanes)
            var points = new GameObject("Points").transform;
            points.SetParent(root.transform, false);
            template.playerSpawn = Point("PlayerSpawn", points, new Vector2(2f, 2.5f));
            template.rewardSpawn = Point("RewardSpawn", points, new Vector2(8.5f, 2.2f));

            var sideDoorCenters = doors.Where(d => d.side == Side.Left || d.side == Side.Right).Select(d => Open(d).center).ToList();
            var upLanes = lanes.Take(doors.Count(d => d.side == Side.Up)).ToList();
            var candidatesPts = new List<Vector2>();
            for (int cx = 0; cx < cw; cx++)
                foreach (float off in new[] { 8.5f, 15.5f, 22f })
                    candidatesPts.Add(new Vector2(cx * cs.x + off, FloorTop + 1f));
            foreach (var p in platforms.Where(p => p.height <= 0.75f && p.width >= 5f))
                candidatesPts.Add(new Vector2(p.center.x, p.yMax + 1f));
            List<Vector2> Filter(float radius) => candidatesPts.Where(pt =>
                sideDoorCenters.All(c => Vector2.Distance(c, pt) >= radius) && !upLanes.Any(l => l.Contains(pt))).ToList();
            var chosen = Filter(DoorSafeRadius);
            if (chosen.Count < 2) chosen = Filter(4f);
            template.enemySpawnPoints = chosen.Select((pt, i) => Point($"Enemy_{i}", points, pt)).ToArray();

            GameObject prefab = SavePrefab(root, $"{RoomV2Dir}/{spec.Name}.prefab");
            return prefab.GetComponent<RoomTemplate2>();
        }

        /// <summary>Canopy decor for V2 rooms of any size: vines under the ceiling, sunbeams, sometimes a nest.</summary>
        private static void AddSkinDecorV2(Transform root, string name, float W, float H, List<Rect> platforms,
                                           List<Rect> ceilingHoles, RoomSkin skin)
        {
            int seed = 17;
            foreach (char ch in name) seed = unchecked(seed * 31 + ch);
            var rnd = new System.Random(seed);
            var decor = new GameObject("SkinDecor").transform;
            decor.SetParent(root, false);
            float ceilingBottom = H - DoorGeometry.Wall;

            void Place(string n, Sprite sprite, Vector2 center, int order)
            {
                var go = new GameObject(n);
                go.transform.SetParent(decor, false);
                go.transform.localPosition = center;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = order;
            }
            float RandomX()
            {
                for (int i = 0; i < 20; i++)
                {
                    float x = 2f + (float)rnd.NextDouble() * (W - 4f);
                    if (!ceilingHoles.Any(h => x > h.xMin - 1.5f && x < h.xMax + 1.5f)) return x;
                }
                return 2f;
            }
            int cells = Mathf.Max(1, Mathf.RoundToInt(W / DoorGeometry.CellSize.x));
            if (skin.vines.Length > 0)
                for (int i = 0; i < 3 * cells; i++)
                {
                    Sprite v = skin.vines[rnd.Next(skin.vines.Length)];
                    Place($"Vine_{i}", v, new Vector2(RandomX(), ceilingBottom - v.bounds.size.y * 0.5f), -5);
                }
            if (skin.sunbeam)
                for (int i = 0; i < cells; i++)
                    Place($"Sunbeam_{i}", skin.sunbeam, new Vector2(RandomX(), ceilingBottom - skin.sunbeam.bounds.size.y * 0.5f), 15);
            var thin = platforms.Where(p => p.height <= 0.75f && p.width >= 4f).ToList();
            if (skin.nest && thin.Count > 0 && rnd.NextDouble() < 0.5)
            {
                Rect p = thin[rnd.Next(thin.Count)];
                Place("Nest", skin.nest, new Vector2(p.x + 1.4f, p.yMax + skin.nest.bounds.size.y * 0.5f), 3);
            }
        }

        /// <summary>
        /// Builds placeholder V2 rooms (Canopy with pixel art, Trunk inside, Trunk outcrops) in several sizes, and
        /// switches every floor to V2 generation. Undo with Raccooninja ▸ Use Generation V1.
        /// </summary>
        [MenuItem("Raccooninja/Build Generation V2 Content")]
        public static void BuildGenerationV2()
        {
            EnsureLayers();
            EnsureFolders();
            if (!AssetDatabase.IsValidFolder(RoomV2Dir)) AssetDatabase.CreateFolder(PrefabDir, "RoomsV2");
            Sprite sq = CreateSquareSprite();

            // (Nov 30: the generated Trunk_*/Outcrop_* greybox rooms are retired; every floor uses the hand-made + mock-up
            // rooms in Prefabs/Rooms/<area>/Finished and /Mockups, added below)
            foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig", new[] { FloorDir }))
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (f == null) continue;
                if (f.generation != GenerationVersion.V3_Corridors) f.generation = GenerationVersion.V2_VariedRooms; // keep V3 floors on V3
                if (f.useTrunkZones)
                {
                    f.v2GridSize = new Vector2Int(7, 9);
                    f.v2TrunkColumns = new Vector2Int(2, 4);
                    f.v2Templates = new List<RoomTemplate2>();
                    f.v2OutsideTemplates = new List<RoomTemplate2>();
                }
                else
                {
                    f.v2GridSize = new Vector2Int(8, 6);
                    f.v2Templates = new List<RoomTemplate2>(); // hand-made + mock-up rooms only (added below)
                    f.v2OutsideTemplates = new List<RoomTemplate2>();
                }
                RoomTools.AddHandRoomsTo(f); // keep your hand-made rooms in the mix
                EditorUtility.SetDirty(f);
            }
            AssetDatabase.SaveAssets();
            RoomValidator.ValidateAll(); // check every room against the design guide
            Debug.Log("Generation V2: every floor uses the hand-made + mock-up rooms. Press Play in the Tower scene.");
        }

        /// <summary>
        /// Switches every floor to V3 (rooms joined by corridors, Gungeon-style) and gives corridors their art.
        /// Uses the same room lists as V2 (generated + your hand-made rooms). Switch back with Use Generation V2.
        /// </summary>
        [MenuItem("Raccooninja/Use Generation V3 (corridors)")]
        public static void UseGenerationV3()
        {
            Sprite T(string n) => LoadLevelSprite($"Assets/_Project/Art/Canopy/Tiles/{n}.png", true);
            Sprite wall = T("Canopy_LeafWall"), rope = T("Room_Rope"), thorns = T("Canopy_Thorns"), orb = T("Room_PogoOrb"),
                   plank = T("Room_Plank");
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig", new[] { FloorDir }))
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (f == null || f.isBossFloor) continue;
                f.generation = GenerationVersion.V3_Corridors;
                f.corridorWall = wall;
                f.corridorRope = rope;
                f.corridorThorns = thorns;
                f.corridorOrb = orb;
                f.corridorPlank = plank;
                f.corridorWallTint = f.useTrunkZones ? new Color(0.8f, 0.62f, 0.45f) : Color.white;
                f.corridorBackdrop = f.useTrunkZones ? new Color(0.12f, 0.08f, 0.06f) : new Color(0.08f, 0.13f, 0.1f);
                EditorUtility.SetDirty(f);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{n} floors now use Generation V3 (rooms joined by corridors). Press Play in the Tower scene.");
        }

        [MenuItem("Raccooninja/Use Generation V2 (grid)")]
        public static void UseGenerationV2()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig", new[] { FloorDir }))
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (f == null || f.isBossFloor || f.v2Templates.Count == 0) continue;
                f.generation = GenerationVersion.V2_VariedRooms;
                EditorUtility.SetDirty(f);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Floors use Generation V2 (rooms on a 24×16 grid).");
        }

        // ------------------------------------------------------------------ enemy AI profiles (AI v2)

        /// <summary>Movement abilities per enemy (see the AI v2 table in Docs/GameDesign.md §4).</summary>
        private static readonly Dictionary<string, NavProfile> AIProfiles = new()
        {
            // Nov 28: walkers jump close to what the player can (≈4 up, ≈6 across) so they can follow you;
            // jumps also have to clear whatever stands in the way (NavEdge.Climb).
            ["RoninRat"] = new NavProfile { canDrop = true, maxJumpUp = 5.0f, maxJumpGap = 6.0f }, // agile duelist: follows you anywhere you can jump (Dec 2026: 4 → 5, your jump + mantle is 4.7)
            ["TermiteSoldier"] = new NavProfile { canDrop = true, maxJumpUp = 3.2f, maxJumpGap = 4.5f }, // hops cover, gaps and 3-tall stalks (Nov 29: got trapped between reeds); still mostly a moving turret
            ["BarkBeetle"] = new NavProfile { canDrop = true, maxJumpUp = 2.5f, maxJumpGap = 4.5f }, // hops low obstacles between charges
            ["QuillBrute"] = new NavProfile { canDrop = true, maxJumpUp = 2.0f, maxJumpGap = 4.0f }, // heavy hop: clears low posts, not the 3-tall stumps it slams into
            ["WeaverSpider"] = new NavProfile { canDrop = true, maxJumpUp = 5.0f, maxJumpGap = 7.0f }, // agile: out-jumps you
            ["LeafMantis"] = new NavProfile { canDrop = true, maxJumpUp = 4.5f, maxJumpGap = 6.0f }, // stalks you up ledges; clears every reed (Nov 29)
            ["PillbugRoller"] = new NavProfile { canDrop = true, maxJumpUp = 2.5f, maxJumpGap = 4.5f }, // hops low obstacles
            ["CaterpillarCrawler"] = new NavProfile(), // patrols its own surface
            ["HeartwoodBorer"] = new NavProfile(),  // tunnels to you instead of jumping (Dec 2)
            ["AmberSlug"] = new NavProfile(),       // slow crawler, stays on its floor
            ["ShellbackSnail"] = new NavProfile(),  // patrols its own ledge
            ["BurrHedgehog"] = new NavProfile { canDrop = true, maxJumpUp = 2.5f, maxJumpGap = 4.0f }, // small hops (Dec 2026)
            ["Harvestman"] = new NavProfile(),      // crawls through solids (no pathing)
            ["VineViper"] = new NavProfile(),       // hangs from its ceiling (Dec 2026)
            ["CicadaShrieker"] = new NavProfile(),  // rooted on its ledge (Dec 2026)
            ["AcornWeevil"] = new NavProfile(),     // crawls along surfaces like the Caterpillar (Dec 2026)
            ["ToadShaman"] = new NavProfile { canDrop = true, maxJumpUp = 3.0f, maxJumpGap = 4.5f }, // hops (Dec 2026)
            ["ShrikeDuelist"] = new NavProfile { canDrop = true, maxJumpUp = 4.5f, maxJumpGap = 6.0f }, // agile duelist (Dec 2026)
            ["AssassinBug"] = new NavProfile { canDrop = true, maxJumpUp = 4.0f, maxJumpGap = 6.0f },   // stalker (Dec 2026)
            ["StagGladiator"] = new NavProfile { canDrop = true, maxJumpUp = 2.0f, maxJumpGap = 4.0f }, // heavy hops (Dec 2026)
            ["MoleCricket"] = new NavProfile(),     // stays put; moves by burrowing (Dec 2026)
            ["RatKing"] = new NavProfile { canDrop = true, maxJumpUp = 2.5f, maxJumpGap = 4f },   // heavy: low hops (Roots)
            ["KingRat"] = new NavProfile { canDrop = true, maxJumpUp = 4.0f, maxJumpGap = 6.0f },  // like the Ronin Rat
            ["CaveCricket"] = new NavProfile(),     // leaps at you on its own arcs
            ["Earthworm"] = new NavProfile(),       // under the floor
        };

        [MenuItem("Raccooninja/Apply Enemy AI Profiles")]
        public static void ApplyAIProfiles()
        {
            int done = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject Enemy_", new[] { PrefabDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string id = Path.GetFileNameWithoutExtension(path).Replace("Enemy_", "");
                if (!AIProfiles.TryGetValue(id, out NavProfile prof)) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var brain = root.GetComponent<EnemyBase>();
                    if (brain == null) continue;
                    Set(brain, "navProfile", p =>
                    {
                        p.FindPropertyRelative("canDrop").boolValue = prof.canDrop;
                        p.FindPropertyRelative("maxDrop").floatValue = prof.maxDrop;
                        p.FindPropertyRelative("maxJumpUp").floatValue = prof.maxJumpUp;
                        p.FindPropertyRelative("maxJumpGap").floatValue = prof.maxJumpGap;
                    });
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    done++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log($"AI profiles applied to {done} enemies.");
        }

        // ------------------------------------------------------------------ Termite Soldier = ranged shooter

        private static readonly string[] SharedEnemyFields =
        {
            "groundMask", "hitKnockbackResist", "knockbackStunTime", "knockbackDrag", "knockbackLift", "bodyMass",
            "contactPadding", "bodyContactDamage", "bodyContactKnockback", "shinyDrop", "body", "staggerTint",
            "hitFlashColor", "tintStrength", "hitFlashStrength", "wallSlamMinSpeed", "navProfile", "jumpTelegraph",
            "repathInterval", "memoryTime",
        };

        /// <summary>Turns a melee-enemy root into a shooter, keeping all shared enemy settings (art, flash, body…).</summary>
        private static void ConvertToShooter(GameObject root)
        {
            var melee = root.GetComponent<EnemyMelee>();
            if (melee == null) return;
            var src = new SerializedObject(melee);
            var shooter = root.AddComponent<EnemyShooter>();
            var dst = new SerializedObject(shooter);
            foreach (string field in SharedEnemyFields)
            {
                SerializedProperty p = src.FindProperty(field);
                if (p != null) dst.CopyFromSerializedProperty(p);
            }
            dst.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(melee);
            Transform slash = root.transform.Find("Slash");
            if (slash) Object.DestroyImmediate(slash.gameObject); // melee attack hitbox no longer used
        }

        [MenuItem("Raccooninja/Rebuild Termite as Shooter")]
        public static void RebuildTermiteAsShooter()
        {
            string path = PrefabDir + "/Enemy_TermiteSoldier.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogWarning("No Enemy_TermiteSoldier prefab yet (run Build Trunk (Level 2) Content).");
                return;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                ConvertToShooter(root);
                var shooter = root.GetComponent<EnemyShooter>();
                if (shooter)
                {
                    Set(shooter, "fireInterval", p => p.floatValue = 1.1f); // Dec 2026: was 1.5
                    Set(shooter, "chargeCooldown", p => p.floatValue = 2f); // Dec 2026: was 3
                    Set(shooter, "aimAtPlayer", p => p.boolValue = false); // level shots
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            ApplyAIProfiles();
            Debug.Log("Termite Soldier is a ranged shooter: level bolts every 1.1 s, drops but never jumps.");
        }

        // ================================================================== Boss 1

        /// <summary>
        /// Boss 1 (Nov 30): builds Enemy_NestMother and Floor_Boss1 (a boss floor that is just the Mock_BossNest arena) and
        /// puts the floor in the Tower scene's run right after Floor_3. Build the arena first (Room Tools ▸ Build Mockup Rooms).
        /// </summary>
        [MenuItem("Raccooninja/Build Boss 1 (Nest Mother)")]
        public static void BuildBoss1()
        {
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>(RoomTools.MockupDirFor(RoomBiome.Canopy) + "/Mock_BossNest.prefab");
            if (arena == null || arena.GetComponent<RoomTemplate2>() == null)
            {
                EditorUtility.DisplayDialog("Build Boss 1", "No Mock_BossNest arena yet. Run Raccooninja ▸ Room Tools ▸ " +
                                            "Build Mockup Rooms first, then this again.", "OK");
                return;
            }
            if (!File.Exists(ScenePath)) { Debug.LogError("No Tower scene. Run Build Canopy Content first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureLayers();
            EnsureFolders();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // first: it unloads unreferenced assets
            arena = AssetDatabase.LoadAssetAtPath<GameObject>(RoomTools.MockupDirFor(RoomBiome.Canopy) + "/Mock_BossNest.prefab");
            Sprite sq = CreateSquareSprite();

            // ---- the boss
            var size = new Vector2(2.8f, 2.6f);
            GameObject root = NewEnemy("NestMother", size, new Color(0.55f, 0.42f, 0.3f), 3f, 400, sq,
                out EnemyNestMother brain, out Transform _);
            Box("Breast", root.transform, new Vector2(0.1f, -1.0f), new Vector2(1.2f, 1.4f), sq, new Color(0.85f, 0.78f, 0.62f), enemyLayer, false, 6);
            Box("Beak", root.transform, new Vector2(1.3f, 0.4f), new Vector2(0.6f, 0.3f), sq, new Color(1f, 0.75f, 0.25f), enemyLayer, false, 6);
            Box("Eye", root.transform, new Vector2(0.9f, 0.7f), new Vector2(0.2f, 0.2f), sq, Color.white, enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 1f);
            Set(brain, "bodyMass", p => p.floatValue = 60f);
            Set(brain, "shinyDrop", p => p.intValue = 25);
            Set(brain, "bodyContactKnockback", p => p.floatValue = 12f);
            GameObject boss = SavePrefab(root, PrefabDir + "/Enemy_NestMother.prefab");

            // ---- the floor
            var f = CreateOrLoad<FloorConfig>(FloorDir + "/Floor_Boss1.asset");
            var f3 = AssetDatabase.LoadAssetAtPath<FloorConfig>(FloorDir + "/Floor_3.asset");
            f.generation = GenerationVersion.V3_Corridors;
            f.isBossFloor = true;
            f.bossArena = arena.GetComponent<RoomTemplate2>();
            f.bossPrefab = boss;
            f.enemyPrefabs = new List<GameObject>();
            f.outsideEnemyPrefabs = new List<GameObject>();
            f.includeShop = false;
            f.useTrunkZones = false;
            if (f3)
            {
                f.background = f3.background;
                f.backgroundTint = f3.backgroundTint;
                f.overrideGlobalLight = f3.overrideGlobalLight;
                f.globalLightColor = f3.globalLightColor;
                f.globalLightIntensity = f3.globalLightIntensity;
            }
            EditorUtility.SetDirty(f);

            // ---- into the run, right after Floor_3
            var run = Object.FindAnyObjectByType<RunManager>();
            if (run == null) { Debug.LogError("No RunManager in the Tower scene."); return; }
            Set(run, "floors", p =>
            {
                for (int i = 0; i < p.arraySize; i++) if (p.GetArrayElementAtIndex(i).objectReferenceValue == f) return;
                int at = p.arraySize;
                for (int i = 0; i < p.arraySize; i++) if (p.GetArrayElementAtIndex(i).objectReferenceValue == f3) at = i + 1;
                p.arraySize++;
                for (int i = p.arraySize - 1; i > at; i--)
                    p.GetArrayElementAtIndex(i).objectReferenceValue = p.GetArrayElementAtIndex(i - 1).objectReferenceValue;
                p.GetArrayElementAtIndex(at).objectReferenceValue = f;
            });
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            ApplyEnemyArt();
            Debug.Log("Boss 1 built: Enemy_NestMother, Floor_Boss1 (after Floor_3 in the run). To test it straight away, set " +
                      "RunManager's Start Floor to the boss floor's index (3).");
        }

        /// <summary>
        /// Boss 2 (Nov 30): builds Enemy_TermiteQueen + Enemy_TermiteWorker and Floor_Boss2 (a boss floor that is just the
        /// Mock_QueenChamber arena) and puts the floor in the Tower scene's run right after Floor_6_Trunk. Build the arena
        /// first (Room Tools ▸ Build Mockup Rooms).
        /// </summary>
        [MenuItem("Raccooninja/Build Boss 2 (Termite Queen)")]
        public static void BuildBoss2()
        {
            string arenaPath = RoomTools.MockupDirFor(RoomBiome.TrunkInside) + "/Mock_QueenChamber.prefab";
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath);
            if (arena == null || arena.GetComponent<RoomTemplate2>() == null)
            {
                EditorUtility.DisplayDialog("Build Boss 2", "No Mock_QueenChamber arena yet. Run Raccooninja ▸ Room Tools ▸ " +
                                            "Build Mockup Rooms first, then this again.", "OK");
                return;
            }
            if (!File.Exists(ScenePath)) { Debug.LogError("No Tower scene. Run Build Canopy Content first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureLayers();
            EnsureFolders();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // first: it unloads unreferenced assets
            arena = AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath);
            Sprite sq = CreateSquareSprite();

            // ---- the worker (not in any spawn list: the Queen makes them)
            GameObject wroot = NewEnemy("TermiteWorker", new Vector2(0.8f, 0.5f), new Color(0.85f, 0.7f, 0.5f), 3f, 10, sq,
                out EnemyTermiteWorker worker, out Transform _);
            Box("Head", wroot.transform, new Vector2(0.25f, -0.1f), new Vector2(0.25f, 0.3f), sq, new Color(0.55f, 0.35f, 0.2f), enemyLayer, false, 6);
            Set(worker, "hitKnockbackResist", p => p.floatValue = 0.2f);
            Set(worker, "shinyDrop", p => p.intValue = 0);
            SavePrefab(wroot, PrefabDir + "/Enemy_TermiteWorker.prefab");
            var workerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Enemy_TermiteWorker.prefab");

            // ---- the Queen: a huge rooted abdomen with her head and crown on top
            var size = new Vector2(5f, 3f);
            GameObject root = NewEnemy("TermiteQueen", size, new Color(0.9f, 0.82f, 0.62f), 3f, 450, sq,
                out EnemyTermiteQueen brain, out Transform _);
            for (int i = -2; i <= 2; i++)
                Box($"Band{i + 2}", root.transform, new Vector2(i * 0.95f - 0.06f, -1.35f), new Vector2(0.12f, 2.7f), sq, new Color(0.7f, 0.6f, 0.42f), enemyLayer, false, 6);
            Box("Head", root.transform, new Vector2(1.0f, 1.2f), new Vector2(1.3f, 1.0f), sq, new Color(0.5f, 0.3f, 0.16f), enemyLayer, false, 6);
            Box("Crown", root.transform, new Vector2(1.2f, 2.2f), new Vector2(0.9f, 0.3f), sq, new Color(1f, 0.8f, 0.25f), enemyLayer, false, 6);
            Box("Mandible", root.transform, new Vector2(2.3f, 1.4f), new Vector2(0.45f, 0.18f), sq, new Color(0.3f, 0.18f, 0.1f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 1f);
            Set(brain, "bodyMass", p => p.floatValue = 200f);
            Set(brain, "shinyDrop", p => p.intValue = 30);
            Set(brain, "bodyContactKnockback", p => p.floatValue = 12f);
            Set(brain, "workerPrefab", p => p.objectReferenceValue = workerPrefab ? workerPrefab.GetComponent<EnemyTermiteWorker>() : null);
            GameObject boss = SavePrefab(root, PrefabDir + "/Enemy_TermiteQueen.prefab");

            // ---- the floor
            var f = CreateOrLoad<FloorConfig>(FloorDir + "/Floor_Boss2.asset");
            var f6 = AssetDatabase.LoadAssetAtPath<FloorConfig>(FloorDir + "/Floor_6_Trunk.asset");
            f.generation = GenerationVersion.V3_Corridors;
            f.isBossFloor = true;
            f.bossArena = arena.GetComponent<RoomTemplate2>();
            f.bossPrefab = boss;
            f.enemyPrefabs = new List<GameObject>();
            f.outsideEnemyPrefabs = new List<GameObject>();
            f.includeShop = false;
            f.useTrunkZones = false;
            if (f6)
            {
                f.background = f6.background;
                f.backgroundTint = f6.backgroundTint;
                f.overrideGlobalLight = f6.overrideGlobalLight;
                f.globalLightColor = f6.globalLightColor;
                f.globalLightIntensity = f6.globalLightIntensity;
            }
            EditorUtility.SetDirty(f);

            // ---- into the run, right after Floor_6_Trunk
            var run = Object.FindAnyObjectByType<RunManager>();
            if (run == null) { Debug.LogError("No RunManager in the Tower scene."); return; }
            Set(run, "floors", p =>
            {
                for (int i = 0; i < p.arraySize; i++) if (p.GetArrayElementAtIndex(i).objectReferenceValue == f) return;
                int at = p.arraySize;
                for (int i = 0; i < p.arraySize; i++) if (p.GetArrayElementAtIndex(i).objectReferenceValue == f6) at = i + 1;
                p.arraySize++;
                for (int i = p.arraySize - 1; i > at; i--)
                    p.GetArrayElementAtIndex(i).objectReferenceValue = p.GetArrayElementAtIndex(i - 1).objectReferenceValue;
                p.GetArrayElementAtIndex(at).objectReferenceValue = f;
            });
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            ApplyEnemyArt();
            Debug.Log("Boss 2 built: Enemy_TermiteQueen, Enemy_TermiteWorker, Floor_Boss2 (after Floor_6_Trunk in the run). To test " +
                      "it straight away, set RunManager's Start Floor to the boss floor's index (7).");
        }

        /// <summary>
        /// Boss 3 (Dec 2): builds Enemy_OldBrock (the badger sensei) and Floor_Boss3 (a boss floor that is just the
        /// Mock_BrockDojo arena) and puts the floor in the Tower scene's run right after Floor_9_Roots. Also gives the hub's
        /// Old Badger his meditating frames. Build the arena first (Room Tools ▸ Build Mockup Rooms).
        /// </summary>
        [MenuItem("Raccooninja/Build Boss 3 (Old Brock)")]
        public static void BuildBoss3()
        {
            string arenaPath = RoomTools.MockupDirFor(RoomBiome.Roots) + "/Mock_BrockDojo.prefab";
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath);
            if (arena == null || arena.GetComponent<RoomTemplate2>() == null)
            {
                EditorUtility.DisplayDialog("Build Boss 3", "No Mock_BrockDojo arena yet. Run Raccooninja ▸ Room Tools ▸ " +
                                            "Build Mockup Rooms first, then this again.", "OK");
                return;
            }
            if (!File.Exists(ScenePath)) { Debug.LogError("No Tower scene. Run Build Canopy Content first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureLayers();
            EnsureFolders();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // first: it unloads unreferenced assets
            arena = AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath);
            Sprite sq = CreateSquareSprite();

            // ---- the boss: a stocky upright badger (greybox until Setup Enemy Art swaps in OldBrock.aseprite)
            var size = new Vector2(1.8f, 2.5f);
            GameObject root = NewEnemy("OldBrock", size, new Color(0.42f, 0.41f, 0.43f), 3f, 500, sq,
                out EnemyOldBrock brain, out Transform _);
            Box("Face", root.transform, new Vector2(0.6f, 0.8f), new Vector2(0.9f, 0.6f), sq, new Color(0.92f, 0.9f, 0.86f), enemyLayer, false, 6);
            Box("Stripe", root.transform, new Vector2(0.6f, 0.85f), new Vector2(0.9f, 0.15f), sq, new Color(0.1f, 0.1f, 0.12f), enemyLayer, false, 7);
            Box("Sash", root.transform, new Vector2(0f, -0.3f), new Vector2(1.8f, 0.2f), sq, new Color(0.66f, 0.23f, 0.17f), enemyLayer, false, 6);
            Set(brain, "hitKnockbackResist", p => p.floatValue = 1f);
            Set(brain, "bodyMass", p => p.floatValue = 80f);
            Set(brain, "shinyDrop", p => p.intValue = 35);
            Set(brain, "bodyContactKnockback", p => p.floatValue = 12f);
            GameObject boss = SavePrefab(root, PrefabDir + "/Enemy_OldBrock.prefab");

            // ---- the floor
            var f = CreateOrLoad<FloorConfig>(FloorDir + "/Floor_Boss3.asset");
            var f9 = AssetDatabase.LoadAssetAtPath<FloorConfig>(FloorDir + "/Floor_9_Roots.asset");
            f.generation = GenerationVersion.V3_Corridors;
            f.isBossFloor = true;
            f.isRoots = true;
            f.bossArena = arena.GetComponent<RoomTemplate2>();
            f.bossPrefab = boss;
            f.enemyPrefabs = new List<GameObject>();
            f.outsideEnemyPrefabs = new List<GameObject>();
            f.includeShop = false;
            f.useTrunkZones = false;
            if (f9)
            {
                f.background = f9.background;
                f.backgroundTint = f9.backgroundTint;
                f.overrideGlobalLight = f9.overrideGlobalLight;
                f.globalLightColor = f9.globalLightColor;
                f.globalLightIntensity = f9.globalLightIntensity;
            }
            EditorUtility.SetDirty(f);

            // ---- into the run, right after Floor_9_Roots
            var run = Object.FindAnyObjectByType<RunManager>();
            if (run == null) { Debug.LogError("No RunManager in the Tower scene."); return; }
            int index = -1;
            Set(run, "floors", p =>
            {
                for (int i = 0; i < p.arraySize; i++) if (p.GetArrayElementAtIndex(i).objectReferenceValue == f) { index = i; return; }
                int at = p.arraySize;
                for (int i = 0; i < p.arraySize; i++) if (p.GetArrayElementAtIndex(i).objectReferenceValue == f9) at = i + 1;
                p.arraySize++;
                for (int i = p.arraySize - 1; i > at; i--)
                    p.GetArrayElementAtIndex(i).objectReferenceValue = p.GetArrayElementAtIndex(i - 1).objectReferenceValue;
                p.GetArrayElementAtIndex(at).objectReferenceValue = f;
                index = at;
            });
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            ApplyEnemyArt();
            HubBuilder.ApplyNpcArt();
            Debug.Log($"Boss 3 built: Enemy_OldBrock, Floor_Boss3 (after Floor_9_Roots in the run). To test it straight away, set " +
                      $"RunManager's Start Floor to the boss floor's index ({index}).");
        }

        /// <summary>
        /// The Roots (Nov 30): makes Floor_7–9_Roots (corridor floors like the Trunk's, no outcrops, a dark blue-violet
        /// backdrop, shops on Roots 2 and 3), gives them the Roots rooms already built (biome Roots) and their enemy pools,
        /// and puts them in the run after the Termite Queen (or after Trunk 3). Safe to run again.
        /// </summary>
        [MenuItem("Raccooninja/Build Roots Floors")]
        public static void BuildRootsFloors()
        {
            if (!File.Exists(ScenePath)) { Debug.LogError("No Tower scene. Run Build Canopy Content first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // first: it unloads unreferenced assets
            var template = AssetDatabase.LoadAssetAtPath<FloorConfig>(FloorDir + "/Floor_6_Trunk.asset");
            var made = new List<FloorConfig>();
            for (int i = 0; i < 3; i++)
            {
                var f = CreateOrLoad<FloorConfig>($"{FloorDir}/Floor_{7 + i}_Roots.asset");
                if (template) EditorUtility.CopySerialized(template, f);
                f.name = $"Floor_{7 + i}_Roots";
                f.generation = GenerationVersion.V3_Corridors;
                f.isBossFloor = false;
                f.bossArena = null;
                f.bossPrefab = null;
                f.isRoots = true;
                f.useTrunkZones = false;
                f.includeShop = i > 0;
                f.background = BackgroundSetup.Roots(); // null (flat tint) until deep_backgrounds.py has run
                f.backgroundTint = new Color(0.05f, 0.05f, 0.12f) * (1f - 0.12f * i); // dark blue-violet, darker deeper
                f.backgroundTint.a = 1f;
                f.v2Templates = new List<RoomTemplate2>();
                f.v2OutsideTemplates = new List<RoomTemplate2>();
                RoomTools.AddHandRoomsTo(f); // every baked Roots room
                EditorUtility.SetDirty(f);
                made.Add(f);
            }
            AssignEnemyPools();

            var run = Object.FindAnyObjectByType<RunManager>();
            if (run == null) { Debug.LogError("No RunManager in the Tower scene."); return; }
            var after = AssetDatabase.LoadAssetAtPath<FloorConfig>(FloorDir + "/Floor_Boss2.asset");
            if (after == null) after = template; // (no ?? on Unity objects)
            Set(run, "floors", p =>
            {
                var list = new List<Object>();
                for (int i = 0; i < p.arraySize; i++)
                {
                    var o = p.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (o && !made.Contains(o as FloorConfig)) list.Add(o);
                }
                int at = list.IndexOf(after);
                list.InsertRange(at >= 0 ? at + 1 : list.Count, made);
                p.arraySize = list.Count;
                for (int i = 0; i < list.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            });
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            int rooms = made.Count > 0 ? made[0].v2Templates.Count : 0;
            Debug.Log($"Roots floors built: Floor_7–9_Roots ({rooms} Roots rooms), after {(after ? after.name : "the last floor")} in the run." +
                      (rooms == 0 ? " No Roots rooms yet: run Room Tools ▸ Build Mockup Rooms (they add themselves)." : ""));
        }

        // ================================================================== full run (Dec 2)

        /// <summary>
        /// The full run (Dec 2): Canopy 1–3, the Nest Mother, then Trunk 1–3 (Floor_4–6), then victory. Puts the RunManager's
        /// floors in that order, makes Floor_4–6 corridor (V3) floors with a dark amber backdrop and shops on Trunk 2 and 3,
        /// and re-runs the enemy unlocks. The Trunk mock-up rooms add themselves to Floor_4–6 when they're built
        /// (Room Tools ▸ Build Mockup Rooms); the old greybox Trunk_*/Outcrop_* rooms stay as filler at low weight.
        /// </summary>
        [MenuItem("Raccooninja/Wire Full Run (Canopy, Boss, Trunk)")]
        public static void WireFullRun()
        {
            if (!File.Exists(ScenePath)) { Debug.LogError("No Tower scene. Run Build Canopy Content first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // first: it unloads unreferenced assets
            string[] order = { "Floor_1", "Floor_2", "Floor_3", "Floor_Boss1", "Floor_4_Trunk", "Floor_5_Trunk", "Floor_6_Trunk", "Floor_Boss2",
                               "Floor_7_Roots", "Floor_8_Roots", "Floor_9_Roots", "Floor_Boss3" };
            var floors = new List<FloorConfig>();
            foreach (string n in order)
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>($"{FloorDir}/{n}.asset");
                if (f == null) { Debug.LogWarning($"{n} is missing (boss floors: run Build Boss 1 / 2 / 3 first). Skipped."); continue; }
                floors.Add(f);
            }
            for (int i = 0; i < 3; i++)
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>($"{FloorDir}/Floor_{4 + i}_Trunk.asset");
                if (f == null) continue;
                f.generation = GenerationVersion.V3_Corridors;
                f.isBossFloor = false;
                f.includeShop = i > 0;
                f.background = BackgroundSetup.Trunk(); // null (flat tint) until deep_backgrounds.py has run
                f.backgroundTint = new Color(0.11f, 0.065f, 0.03f) * (1f - 0.12f * i); // dark amber, darker deeper down
                f.backgroundTint.a = 1f;
                EditorUtility.SetDirty(f);
            }
            AssignEnemyPools();

            var run = Object.FindAnyObjectByType<RunManager>();
            if (run == null) { Debug.LogError("No RunManager in the Tower scene."); return; }
            Set(run, "floors", p =>
            {
                p.arraySize = floors.Count;
                for (int i = 0; i < floors.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = floors[i];
            });
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Full run wired: {string.Join(" → ", floors.Select(f => f.name))} → victory.");
        }
    }
}
