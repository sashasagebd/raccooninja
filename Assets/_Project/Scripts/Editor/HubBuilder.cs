using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// *Raccooninja ▸ Build Hub (Crown Nest)*: makes the greybox lobby (GameDesign §3 "The hub") as a hand-painted room
    /// prefab (Prefabs/Hub/Hub_CrownNest), bakes it, and sets it on the Tower scene's RunManager.
    /// It's an ordinary HandRoom (shelved, so it's never on a floor): repaint it like any room, then Bake &amp; Validate.
    /// Rebuilding overwrites your painting (you're asked first).
    /// </summary>
    public static class HubBuilder
    {
        public const string HubDir = "Assets/_Project/Prefabs/Hub";
        public const string HubPath = HubDir + "/Hub_CrownNest.prefab";
        private const string ScenePath = "Assets/Scenes/Tower.unity";
        private const string BirdPath = "Assets/_Project/Prefabs/Enemy_NestMother.prefab";

        // layout, in tiles (x right, y up from the bottom row)
        private const int W = 48, H = 22;
        private const int HoleX0 = 42, HoleX1 = 46; // the drop-off hole, against the right wall

        [MenuItem("Raccooninja/Build Hub (Crown Nest)")]
        public static void BuildHub()
        {
            if (!File.Exists(ScenePath)) { Debug.LogError("No Tower scene. Run Build Canopy Content first."); return; }
            bool rebuild = true;
            if (File.Exists(HubPath))
            {
                int choice = EditorUtility.DisplayDialogComplex("Build Hub",
                    "Hub_CrownNest already exists. Rebuild it from scratch (your painting in it is lost), or only set it on the " +
                    "Tower scene's RunManager?", "Rebuild", "Cancel", "Only set it");
                if (choice == 1) return;
                rebuild = choice == 0;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // first: it unloads unreferenced assets

            if (rebuild)
            {
                if (File.Exists(HubPath)) AssetDatabase.DeleteAsset(HubPath);
                string path = RoomTools.CreateRoom("Hub_CrownNest", Vector2Int.one, RoomBiome.Canopy,
                    "The lobby: walk off the drop-off edge to start a run.", new Vector2Int(W, H), HubDir, open: false);
                if (path == null) return;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Paint(root);
                    RoomTools.Bake(root, path, saveFromStage: false); // saves the prefab
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            EnsureNpcDefs();
            ApplyNpcArt();
            var hub = AssetDatabase.LoadAssetAtPath<GameObject>(HubPath);
            var run = Object.FindAnyObjectByType<RunManager>();
            if (hub == null || run == null) { Debug.LogError(hub == null ? "Hub prefab missing." : "No RunManager in the Tower scene."); return; }
            var so = new SerializedObject(run);
            so.FindProperty("hubPrefab").objectReferenceValue = hub.GetComponent<Hub>();
            var bird = AssetDatabase.LoadAssetAtPath<GameObject>(BirdPath); // the cold open's bird (only its Art is used)
            if (bird == null) Debug.LogWarning($"No {BirdPath}: the cold open uses a placeholder bird.");
            so.FindProperty("coldOpenBird").objectReferenceValue = bird;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Hub built ({HubPath}) and set on the RunManager. Press Play: you start in the nest; walk off the " +
                      "right-hand edge to start the run. (RunManager ▸ Skip Hub goes straight into a run for testing.)", hub);
        }

        private static void Paint(GameObject root)
        {
            var hand = root.GetComponent<HandRoom>();
            var template = root.GetComponent<RoomTemplate2>();
            var tiles = RoomTools.EnsureTiles();
            hand.shelved = true; // never on a floor
            hand.showGuides = false;

            // no doors: the only way out is the hole (door spots would be walled over by the bake)
            hand.doorMarkers.Clear();
            var doors = root.transform.Find("Doors");
            if (doors) Object.DestroyImmediate(doors.gameObject);

            Tilemap solid = hand.solid, decor = hand.decor;
            void Set(Tilemap map, int x, int y, string tile) => map.SetTile(new Vector3Int(x, y, 0), tile == null ? null : tiles[tile]);
            void Fill(Tilemap map, int x0, int x1, int y0, int y1, string tile)
            {
                for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) Set(map, x, y, tile);
            }

            // open sky: no ceiling (nothing standable is near the top, so you can't climb out)
            Fill(solid, 1, W - 2, H - 1, H - 1, null);
            // the nest floor: two tiles thick, the bowl's left lip a little higher
            Fill(solid, 1, W - 2, 0, 0, "Wood");
            Fill(solid, 1, W - 2, 1, 1, "Floor");
            Fill(solid, 1, 3, 2, 2, "Wood");
            Fill(solid, 1, 2, 3, 3, "Floor");
            // the drop-off hole against the right wall
            Fill(solid, HoleX0, HoleX1, 0, 1, null);

            // the den: a hollow log in the middle (decor, so you walk in front of it), its roof a plank you can stand on
            Fill(decor, 19, 28, 2, 4, "Bark");
            Fill(decor, 22, 25, 2, 3, "LogEnd");
            Fill(solid, 18, 29, 4, 4, "Plank");
            Fill(solid, 21, 26, 7, 7, "Platform"); // a high branch over the den (trophy shelf)
            // side ledges for more NPC spots
            Fill(solid, 4, 10, 4, 4, "Plank");
            Fill(solid, 7, 12, 7, 7, "Platform"); // the hammock branch
            Fill(solid, 32, 37, 4, 4, "Plank");
            // a little brush on the hole's lip so the edge reads
            Set(decor, HoleX0 - 1, 2, "Wall");

            // player spawn: in front of the den
            if (template.playerSpawn) template.playerSpawn.localPosition = new Vector3(24.5f, 2.2f, 0f);

            // slots: feet positions
            var slots = new GameObject("Slots").transform;
            slots.SetParent(root.transform, false);
            Slot(slots, "BadgerSensei", HubSlotKind.Npc, new Vector2(6.5f, 2f), "Combat + build fundamentals; later ascension");
            Slot(slots, "TrainingDummy", HubSlotKind.Station, new Vector2(11.5f, 2f), "Sensei's dummy");
            Slot(slots, "HoardChest", HubSlotKind.Station, new Vector2(15.5f, 2f), "Stats: runs, kills, best floor");
            Slot(slots, "MaskRack", HubSlotKind.Station, new Vector2(20.5f, 2f), "Cosmetics (after the raccoon rework)");
            Slot(slots, "Workbench", HubSlotKind.Station, new Vector2(31.5f, 2f), "Meta unlocks, paid in Trash Tokens");
            Slot(slots, "TinkerSquirrel", HubSlotKind.Npc, new Vector2(35f, 2f), "Runs the workbench (rescued on the Trunk)");
            Slot(slots, "CrowFence", HubSlotKind.Npc, new Vector2(7f, 5f), "Starting kits");
            Slot(slots, "MoleArchivist", HubSlotKind.Npc, new Vector2(35f, 5f), "Bestiary + item log (reach the Roots)");
            Slot(slots, "ItemShrine", HubSlotKind.Station, new Vector2(25.5f, 5f), "Wall of found items");
            Slot(slots, "Hammock", HubSlotKind.Station, new Vector2(9.5f, 8f), "Settings");
            Slot(slots, "TrophyShelf", HubSlotKind.Station, new Vector2(23.5f, 8f), "Boss trophies");

            // the drop: a trigger under the hole
            var drop = new GameObject("HubDrop");
            drop.transform.SetParent(root.transform, false);
            drop.transform.localPosition = new Vector3((HoleX0 + HoleX1 + 1) * 0.5f, -2f, 0f);
            var col = drop.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(HoleX1 - HoleX0 + 3, 2.5f);
            drop.AddComponent<HubDrop>();

            root.AddComponent<Hub>();
        }

        // ================================================================== NPC lines

        public const string NpcDir = "Assets/_Project/Data/Resources/HubNpcs";

        /// <summary>Makes the hub NPC assets (Data/Resources/HubNpcs) that are missing. Existing ones are left alone, so
        /// edit their lines freely.</summary>
        private static void EnsureNpcDefs()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/Resources")) AssetDatabase.CreateFolder("Assets/_Project/Data", "Resources");
            if (!AssetDatabase.IsValidFolder(NpcDir)) AssetDatabase.CreateFolder("Assets/_Project/Data/Resources", "HubNpcs");

            MakeNpc("BadgerSensei", "Old Brock", new Color(0.38f, 0.37f, 0.36f), new Color(0.92f, 0.9f, 0.86f),
                    new Vector2(1.5f, 1.7f), bushyTail: false, faceLeft: false, new[]
            {
                Talk(NpcMoment.FirstMeeting,
                     "Hrmph. Another one who thought the canopy was a shortcut.",
                     "I watched you fall. Clumsy. But you got up, and that's the first lesson.",
                     "I'm Old Brock. I taught half this tree to fight, back when there were students. Come see me after every fall, and I'll make something of you.",
                     "Hit the dummy whenever you like. It doesn't hit back."),
                Talk(NpcMoment.AfterDeath,
                     "Down again. Good. Every fall teaches you where the branch isn't.",
                     "What got you? No, don't tell me. Next time, watch its shoulders before it moves."),
                Talk(NpcMoment.AfterDeath,
                     "Surrounded, were you?",
                     "Your parry covers you on every side. When they come from both ways, don't swing. Parry."),
                Talk(NpcMoment.AfterDeath,
                     "Did you die with shinies in your pocket? The firefly doesn't sell to ghosts. Spend them."),
                Talk(NpcMoment.AfterBoss,
                     "So you've met the mother bird, and she's met your claws.",
                     "Her feathers and her red orbs can't be parried, so get out of the way. Everything else, parry."),
                Talk(NpcMoment.AfterWin,
                     "You reached the bottom? Hrmph. Fine. I may have taught you one or two things.",
                     "Now do it again. Faster."),
                Talk(NpcMoment.Tip,
                     "A parry covers you on every side, and it stops arrows and spit dead.",
                     "Time it as the hit lands, not before. A good parry fills your Ki."),
                Talk(NpcMoment.Tip,
                     "Ki comes from hitting and parrying. When the bar fills, it heals a mask on its own.",
                     "Fill it while you're unhurt and it waits: the next mask you lose comes right back."),
                Talk(NpcMoment.Tip,
                     "Slash downward at anything under you to bounce off it: enemies, orbs, even spikes.",
                     "A raccoon in the air is a raccoon not being bitten."),
                Talk(NpcMoment.Tip,
                     "Now, items. Most of them belong to a school: Shadow for the dash, Pogo for the air, Riposte for the parry.",
                     "Take items from the same school and they start feeding each other. That's a build."),
                Talk(NpcMoment.Tip,
                     "The totems notice what you carry. Carry Shadow, and they'll offer you more Shadow.",
                     "But the last card is always a stranger, from a school you don't have yet. Sometimes the stranger is the answer."),
                Talk(NpcMoment.Tip,
                     "Commons are bread. Uncommons are butter. Legendaries, you'll know when you see one.",
                     "The deeper you go, the rarer the offers. Challenge rooms and secret rooms pay best."),
                Talk(NpcMoment.Tip,
                     "You only get one of each thing, so don't wait for a second copy. Build with what the tree gives you.",
                     "Steer early. By the third floor you should know what kind of fighter you are."),
            });

            MakeNpc("TinkerSquirrel", "Tinker", new Color(0.72f, 0.42f, 0.2f), new Color(0.95f, 0.85f, 0.7f),
                    new Vector2(1f, 1.2f), bushyTail: true, faceLeft: true, new[]
            {
                Talk(NpcMoment.FirstMeeting,
                     "You! The cage-opener! I'd have chewed through those bars eventually. Probably.",
                     "Name's Tinker. I fix things. Build things. Sometimes explode things.",
                     "This workbench needs parts. Bosses hoard Trash Tokens. Bring me some and I'll build you something nice."),
                Talk(NpcMoment.AfterDeath,
                     "Ouch. You look like a dropped acorn.",
                     "If you find any good junk down there, bring it up. Everything's useful to somebody."),
                Talk(NpcMoment.AfterBoss,
                     "You beat a boss? Did it drop anything shiny? Anything token-y?"),
                Talk(NpcMoment.AfterWin,
                     "All the way down and back up! I'm putting that on a plaque. Once I build a plaque."),
                Talk(NpcMoment.Tip,
                     "Bring me Trash Tokens and I'll smith you something to start your next run with. One at a time, mind!"),
                Talk(NpcMoment.Tip,
                     "The old badger says I talk too much. I say he naps too much."),
                Talk(NpcMoment.Tip,
                     "Down in the Trunk the borers chew through everything. Some of those walls are hollow, you know."),
            });
            AssetDatabase.SaveAssets();
        }

        /// <summary>Pixel-art idle frames for the hub NPCs that have some (Art/Hub/&lt;art&gt;_Hub_0..3.png, made by the art
        /// generators in Tools/Art). Old Badger = Old Brock meditating on his cushion (Tools/Art/Enemies/old_brock.py).
        /// Only fills the frames: lines and names stay as you edited them.</summary>
        [MenuItem("Raccooninja/Apply Hub NPC Art")]
        public static void ApplyNpcArt()
        {
            int done = 0;
            foreach (var (id, art, fps) in new[] { ("BadgerSensei", "OldBrock", 2.5f) })
            {
                var def = AssetDatabase.LoadAssetAtPath<HubNpcDef>($"{NpcDir}/Npc_{id}.asset");
                if (def == null) continue;
                var frames = new System.Collections.Generic.List<Sprite>();
                for (int i = 0; i < 8; i++)
                {
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/Hub/{art}_Hub_{i}.png");
                    if (sprite == null) break;
                    frames.Add(sprite);
                }
                if (frames.Count == 0) { Debug.Log($"No hub art for {id} (Art/Hub/{art}_Hub_0.png), skipped."); continue; }
                def.idleFrames = frames.ToArray();
                def.idleFps = fps;
                EditorUtility.SetDirty(def);
                done++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Hub NPC art set on {done} NPC(s).");
        }

        private static NpcTalk Talk(NpcMoment when, params string[] bubbles) =>
            new() { when = when, bubbles = new System.Collections.Generic.List<string>(bubbles) };

        private static void MakeNpc(string id, string name, Color body, Color accent, Vector2 size, bool bushyTail, bool faceLeft, NpcTalk[] talks)
        {
            string path = $"{NpcDir}/Npc_{id}.asset";
            if (File.Exists(path)) return;
            var def = ScriptableObject.CreateInstance<HubNpcDef>();
            def.id = id;
            def.displayName = name;
            def.bodyColor = body;
            def.accentColor = accent;
            def.size = size;
            def.bushyTail = bushyTail;
            def.faceLeft = faceLeft;
            def.talks.AddRange(talks);
            AssetDatabase.CreateAsset(def, path);
            Debug.Log($"Made {path} (edit its lines there).", def);
        }

        private static void Slot(Transform parent, string id, HubSlotKind kind, Vector2 feet, string note)
        {
            var go = new GameObject($"Slot_{id}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
            var s = go.AddComponent<HubSlot>();
            s.id = id;
            s.kind = kind;
            s.note = note;
        }
    }
}
