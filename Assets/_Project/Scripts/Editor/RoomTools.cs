using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Hand-made room workflow (menu: Raccooninja ▸ Room Tools):
    /// 1. New V2 Room… — makes a room prefab of the chosen size with the outer walls painted and every possible door spot
    ///    marked, opens it, and opens the Tile Palette ("Raccooninja Rooms").
    /// 2. Paint walls/floors/platforms/mushrooms on "Solid", thorns/sap on "Hazards", looks on "Decor". Click door
    ///    markers in the Scene view (room root selected) to turn doors on/off.
    /// 3. Bake &amp; Validate — turns tiles into box colliders (what physics, enemy AI and the validator use), opens the
    ///    chosen doors with blockers, checks the room design guide, and adds the room to its floors.
    /// 4. Play This Room — runs just this room with a fight (RoomTest scene). R = new fight.
    /// </summary>
    public static class RoomTools
    {
        /// <summary>Rooms by area (Nov 30): Rooms/&lt;Canopy|Trunk|Roots&gt;/Finished (your rooms) and /Mockups
        /// (generated placeholders from Build Mockup Rooms; edit them like your own).</summary>
        public const string RoomsRoot = "Assets/_Project/Prefabs/Rooms";
        public static readonly string[] Areas = { "Canopy", "Trunk", "Roots" };
        public static string AreaOf(RoomBiome b) => b switch { RoomBiome.Canopy => "Canopy", RoomBiome.Roots => "Roots", _ => "Trunk" };
        /// <summary>Does this floor use rooms of this biome? (Roots floors: Roots rooms; Trunk floors: Trunk inside/outcrop.)</summary>
        public static bool FloorWants(FloorConfig f, RoomBiome b) =>
            b == RoomBiome.Roots ? f.isRoots : !f.isRoots && (b == RoomBiome.Canopy ? !f.useTrunkZones : f.useTrunkZones);
        public static string FinishedDir(RoomBiome b) => $"{RoomsRoot}/{AreaOf(b)}/Finished";
        public static string MockupDirFor(RoomBiome b) => $"{RoomsRoot}/{AreaOf(b)}/Mockups";
        /// <summary>Dec 2026: <c>Finished/Side</c> holds side rooms (start, treasure, shop, bath, secret, boss arenas): only
        /// tidier, their Types still decide where they go. <c>Finished/Unused</c> rooms are shelved (off every floor), set
        /// from the folder by <see cref="FinishedRoomSync"/>.</summary>
        public static string SideDir(RoomBiome b) => $"{FinishedDir(b)}/Side";
        public static string UnusedDir(RoomBiome b) => $"{FinishedDir(b)}/Unused";
        public static bool IsFinishedPath(string path) => path.Contains("/Finished/") || path.StartsWith(OldHandDir + "/");
        public static bool IsUnusedPath(string path) => path.Contains("/Finished/Unused/");
        public static bool IsSidePath(string path) => path.Contains("/Finished/Side/");
        private const RoomTypeMask SideTypes = RoomTypeMask.Start | RoomTypeMask.Treasure | RoomTypeMask.Shop |
                                               RoomTypeMask.Bath | RoomTypeMask.Secret | RoomTypeMask.Boss;
        /// <summary>Only ever a start, treasure, shop, bath, secret or boss room (never a fight or the exit).</summary>
        public static bool IsSideRoom(RoomTemplate2 room) =>
            room && room.allowedTypes != RoomTypeMask.None && (room.allowedTypes & ~SideTypes) == 0;
        /// <summary>Boss arenas stay shelved wherever they are: the boss floors use them through their Boss Arena field.</summary>
        public static bool IsBossOnly(RoomTemplate2 room) => room && room.allowedTypes == RoomTypeMask.Boss;
        /// <summary>Where a finished room lives when it's in use: Side for side rooms, else Finished.</summary>
        public static string InUseDirFor(RoomTemplate2 room, RoomBiome b) => IsSideRoom(room) ? SideDir(b) : FinishedDir(b);
        /// <summary>Is there a room with this name anywhere under the area's Finished folder (subfolders too)?</summary>
        public static bool FinishedRoomExists(string name, RoomBiome b)
        {
            string dir = FinishedDir(b);
            return Directory.Exists(dir) && Directory.GetFiles(dir, name + ".prefab", SearchOption.AllDirectories).Length > 0;
        }
        /// <summary>Move a room prefab into a folder (made if missing), keeping its ID so floors keep their references.</summary>
        public static bool MoveRoom(string path, string toDir)
        {
            EnsureFolder(toDir);
            string to = $"{toDir}/{Path.GetFileName(path)}";
            if (to == path) return false;
            string err = AssetDatabase.MoveAsset(path, to);
            if (!string.IsNullOrEmpty(err)) { Debug.LogWarning($"Couldn't move {path}: {err}"); return false; }
            return true;
        }
        /// <summary>Before Reorganize Room Folders (still searched so nothing goes missing).</summary>
        public const string OldHandDir = "Assets/_Project/Prefabs/RoomsV2/Hand", OldMockupDir = "Assets/_Project/Prefabs/RoomsV2/Mockups";
        /// <summary>Every folder holding hand-made-style rooms (baked, registered and tested the same way).</summary>
        public static readonly string[] HandDirs = Areas.SelectMany(a => new[] { $"{RoomsRoot}/{a}/Finished", $"{RoomsRoot}/{a}/Mockups" })
                                                        .Concat(new[] { OldHandDir, OldMockupDir }).ToArray();
        internal static string[] ExistingHandDirs => HandDirs.Where(AssetDatabase.IsValidFolder).ToArray();
        private const string TileDir = "Assets/_Project/Art/Canopy/RoomTiles";
        private const string ArtTiles = "Assets/_Project/Art/Canopy/Tiles";
        private const string PaletteName = "Raccooninja Rooms";
        public const string TestScenePath = "Assets/Scenes/RoomTest.unity";

        /// <summary>Issues from the last bake, shown in the room's inspector.</summary>
        public static readonly Dictionary<string, List<string>> LastIssues = new();
        /// <summary>When each room was last baked (shown in its inspector).</summary>
        public static readonly Dictionary<string, System.DateTime> LastBakeTime = new();

        // ================================================================== tiles & palette

        private static readonly (string name, string sprite, TileKind kind, float offsetY)[] TileDefs =
        {
            ("Wall", "Canopy_LeafWall", TileKind.Solid, 0f),
            ("Floor", "Canopy_BranchFloor", TileKind.Solid, 0f),
            ("Ceiling", "Canopy_LeafCeiling", TileKind.Solid, 0f),
            ("Bark", "Canopy_BarkPillar", TileKind.Solid, 0f),
            ("Wood", "Room_Wood", TileKind.Solid, 0f),       // the Floor tile's wood, no grass
            ("LogEnd", "Room_LogEnd", TileKind.Solid, 0f),   // a log seen end-on (facing the player)
            ("Platform", "Canopy_LeafPlatform", TileKind.Platform, 0.25f),
            ("Mushroom", "Room_Mushroom", TileKind.Mushroom, 0f),
            ("Thorns", "Canopy_Thorns", TileKind.Thorns, -0.25f),
            ("Sap", "Room_Sap", TileKind.Sap, 0f),
            ("LockSpikes", "Room_LockSpikes", TileKind.Thorns, 0f),
            ("PogoOrb", "Room_PogoOrb", TileKind.PogoOrb, 0f),
            ("Rope", "Room_Rope", TileKind.Rope, 0f),
            ("Plank", "Room_Plank", TileKind.OneWay, 0f),
            ("SpikeTrap", "Room_SpikeTrap", TileKind.SpikeTrap, 0f),
            ("WindUp", "Room_Wind", TileKind.WindUp, 0f),
            ("WindDown", "Room_Wind", TileKind.WindDown, 0f),
            ("WindLeft", "Room_Wind", TileKind.WindLeft, 0f),
            ("WindRight", "Room_Wind", TileKind.WindRight, 0f),
            ("StairUp", "Room_StairUp", TileKind.StairUp, 0f),     // jump-through ramp, rises to the right
            ("StairDown", "Room_StairDown", TileKind.StairDown, 0f), // rises to the left
            ("LeafRampUp", "Room_LeafRampUp", TileKind.RampUp, 0f),       // solid ramps (Dec 2026), rise to the right
            ("LeafRampDown", "Room_LeafRampDown", TileKind.RampDown, 0f), // ... and to the left
            ("BarkRampUp", "Room_BarkRampUp", TileKind.RampUp, 0f),
            ("BarkRampDown", "Room_BarkRampDown", TileKind.RampDown, 0f),
            ("Lantern", "Room_Lantern", TileKind.Solid, 0f), // Dec 2026: hanging firefly lantern. Paint it on Decor (no collision)
            ("CrumbleBark", "Room_CrumbleBark", TileKind.CrumbleBark, 0f),       // Dec 2026 blocks: falls away when stood on
            ("FlipLeaf", "Room_FlipLeaf", TileKind.FlipLeaf, 0.25f),            // flips edge-on when slashed / pogoed
            ("ConveyorLeft", "Room_ConveyorLeft", TileKind.ConveyorLeft, 0f),   // sap floor that carries you left
            ("ConveyorRight", "Room_ConveyorRight", TileKind.ConveyorRight, 0f), // ... and right
            ("ThornBud", "Room_ThornBud", TileKind.ThornBud, 0f),               // pogo off it 3 times, then it withers
        };

        [MenuItem("Raccooninja/Room Tools/Create Tiles && Palette")]
        public static void CreateTilesMenu()
        {
            EnsureTiles();
            Debug.Log($"Room tiles and the \"{PaletteName}\" palette are in {TileDir}. Window ▸ 2D ▸ Tile Palette.");
        }

        public static Dictionary<string, RoomTile> EnsureTiles()
        {
            EnsureFolder(TileDir);
            var tiles = new Dictionary<string, RoomTile>();
            foreach (var d in TileDefs)
            {
                string path = $"{TileDir}/Tile_{d.name}.asset";
                var tile = AssetDatabase.LoadAssetAtPath<RoomTile>(path);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<RoomTile>();
                    AssetDatabase.CreateAsset(tile, path);
                }
                tile.sprite = GreyboxSetup.LoadLevelSprite($"{ArtTiles}/{d.sprite}.png", true); // same import as the generated rooms use
                tile.kind = d.kind;
                tile.colliderType = Tile.ColliderType.None; // collisions come from baking
                float spin = d.kind switch { TileKind.WindDown => 180f, TileKind.WindLeft => 90f, TileKind.WindRight => -90f, _ => 0f };
                tile.transform = Matrix4x4.TRS(new Vector3(0f, d.offsetY, 0f), Quaternion.Euler(0f, 0f, spin), Vector3.one);
                tile.flags = TileFlags.LockTransform;
                EditorUtility.SetDirty(tile);
                tiles[d.name] = tile;
            }
            AssetDatabase.SaveAssets();
            EnsurePalette(tiles);
            return tiles;
        }

        /// <summary>
        /// Smaller palettes, one per kind of tile (Dec 2026): pick them from the Tile Palette window's palette dropdown so it
        /// only shows that category. The full "Raccooninja Rooms" palette stays too. A tile can be in more than one.
        /// </summary>
        private static readonly (string palette, string[] tiles)[] PaletteCategories =
        {
            ("Rooms 1 - Solid", new[] { "Wall", "Floor", "Ceiling", "Bark", "Wood", "LogEnd", "LeafRampUp", "LeafRampDown",
                                        "BarkRampUp", "BarkRampDown", "CrumbleBark" }),
            ("Rooms 2 - Platforms", new[] { "Platform", "Plank", "StairUp", "StairDown", "FlipLeaf", "Rope" }),
            ("Rooms 3 - Hazards", new[] { "Thorns", "Sap", "SpikeTrap", "LockSpikes", "ThornBud" }),
            ("Rooms 4 - Movement", new[] { "Mushroom", "PogoOrb", "ThornBud", "WindUp", "WindDown", "WindLeft", "WindRight",
                                           "ConveyorLeft", "ConveyorRight", "Rope" }),
            ("Rooms 5 - Decor", new[] { "Lantern" }),
        };

        private static void EnsurePalette(Dictionary<string, RoomTile> tiles)
        {
            FillPalette(PaletteName, TileDefs.Select(d => d.name), tiles);
            foreach (var (palette, names) in PaletteCategories) FillPalette(palette, names, tiles);
            var missing = TileDefs.Select(d => d.name).Where(nm => !PaletteCategories.Any(c => c.tiles.Contains(nm))).ToList();
            if (missing.Count > 0) Debug.LogWarning("Tiles in no category palette (only in the full one): " + string.Join(", ", missing));
        }

        private static void FillPalette(string paletteName, IEnumerable<string> names, Dictionary<string, RoomTile> tiles)
        {
            string path = $"{TileDir}/{paletteName}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                GridPaletteUtility.CreateNewPalette(TileDir, paletteName, GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var map = root.GetComponentInChildren<Tilemap>();
                if (map == null) return;
                map.ClearAllTiles();
                int i = 0;
                foreach (string nm in names)
                    if (tiles.TryGetValue(nm, out RoomTile t)) { map.SetTile(new Vector3Int(i % 6 * 2, -(i / 6) * 2, 0), t); i++; } // a gap around each tile
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ================================================================== new room

        [MenuItem("Raccooninja/Room Tools/New V2 Room...", priority = 0)]
        public static void NewRoomMenu() => NewRoomWindow.Open();

        /// <param name="size">Size in 24×16 cells (grid rooms).</param>
        /// <param name="customTiles">Non-zero: any size in tiles (e.g. 16×24), V3 only; doors are free openings.</param>
        /// <param name="dir">Folder for the prefab (default: the area's Finished folder).</param>
        /// <param name="open">Open it in prefab mode with the Tile Palette (off for batch builders).</param>
        public static string CreateRoom(string name, Vector2Int size, RoomBiome biome, string idea, Vector2Int customTiles = default,
                                        string dir = null, bool open = true)
        {
            dir ??= FinishedDir(biome);
            bool custom = customTiles != Vector2Int.zero;
            if (custom) size = new Vector2Int(Mathf.Max(1, Mathf.RoundToInt(customTiles.x / 24f)), Mathf.Max(1, Mathf.RoundToInt(customTiles.y / 16f)));
            var tiles = EnsureTiles();
            EnsureFolder(dir);
            string path = $"{dir}/{name}.prefab";
            if (File.Exists(path)) { Debug.LogWarning($"{path} already exists. Pick another name."); return null; }

            float W = custom ? customTiles.x : size.x * DoorGeometry.CellSize.x, H = custom ? customTiles.y : size.y * DoorGeometry.CellSize.y;
            var root = new GameObject(name);
            var template = root.AddComponent<RoomTemplate2>();
            template.sizeInCells = size;           // (custom rooms: a rough size for encounter budgets)
            if (custom) template.customSize = customTiles;
            template.idea = idea;
            template.weight = 3f; // hand-made rooms show up more often than the placeholders
            template.allowedTypes = RoomTypeMask.All;
            var hand = root.AddComponent<HandRoom>();
            hand.biome = biome;

            int w = Mathf.RoundToInt(W), h = Mathf.RoundToInt(H);
            // background
            Color tint = BiomeTint(biome);
            var bgSprite = GreyboxSetup.LoadLevelSprite($"{ArtTiles}/Canopy_Background.png", true);
            GameObject bg = bgSprite
                ? GreyboxSetup.SkinBox("Background", root.transform, Vector2.zero, new Vector2(W, H), bgSprite, 0, false, -20)
                : null;
            if (bg) bg.GetComponent<SpriteRenderer>().color = tint;

            // paint layers
            var gridGo = new GameObject("Grid", typeof(Grid));
            gridGo.transform.SetParent(root.transform, false);
            hand.solid = MakeTilemap(gridGo.transform, "Solid", 0, tint);
            hand.hazards = MakeTilemap(gridGo.transform, "Hazards", 1, Color.white);
            hand.decor = MakeTilemap(gridGo.transform, "Decor", -5, tint);
            EnsureLockLayer(hand);
            EnsureRopeLayer(hand);

            // the frame: floor, ceiling, side walls
            for (int x = 0; x < w; x++)
            {
                hand.solid.SetTile(new Vector3Int(x, 0, 0), tiles["Floor"]);
                hand.solid.SetTile(new Vector3Int(x, h - 1, 0), tiles["Ceiling"]);
            }
            for (int y = 1; y < h - 1; y++)
            {
                hand.solid.SetTile(new Vector3Int(0, y, 0), tiles["Wall"]);
                hand.solid.SetTile(new Vector3Int(w - 1, y, 0), tiles["Wall"]);
            }

            // points
            var points = new GameObject("Points").transform;
            points.SetParent(root.transform, false);
            template.playerSpawn = Point("PlayerSpawn", points, new Vector2(2.5f, 2.5f));
            template.rewardSpawn = Point("RewardSpawn", points, new Vector2(8.5f, 2.2f));

            // every possible door spot, with sensible defaults switched on
            var doorsRoot = new GameObject("Doors").transform;
            doorsRoot.SetParent(root.transform, false);
            if (custom)
            {
                // free door spots spaced along every wall: side doors every 5 tiles up, top/bottom every 7 across
                var sideBottoms = new List<int>();
                for (int yb = 1; yb + 3 <= h - 1; yb += 5) sideBottoms.Add(yb);
                var lefts = new List<int>();
                for (int xl = 2; xl + 4 <= w - 2; xl += 7) lefts.Add(xl);
                if (lefts.Count == 0) lefts.Add(Mathf.Max(1, w / 2 - 2));
                int midX = lefts[lefts.Count / 2];
                foreach (int yb in sideBottoms)
                {
                    hand.doorMarkers.Add(FreeMarker(doorsRoot, Side.Left, new Rect(0, yb, 1, 3.5f), yb == 1));
                    hand.doorMarkers.Add(FreeMarker(doorsRoot, Side.Right, new Rect(w - 1, yb, 1, 3.5f), yb == 1));
                }
                foreach (int xl in lefts)
                {
                    var up = FreeMarker(doorsRoot, Side.Up, new Rect(xl, h - 1, 4, 1), xl == midX);
                    up.reachable = false;
                    hand.doorMarkers.Add(up);
                    hand.doorMarkers.Add(FreeMarker(doorsRoot, Side.Down, new Rect(xl, 0, 4, 1), xl == midX));
                }
            }
            else
            for (int cy = 0; cy < size.y; cy++)
            for (int slot = 0; slot < 3; slot++)
            {
                bool bottomRow = cy == size.y - 1;
                hand.doorMarkers.Add(Marker(doorsRoot, new Vector2Int(0, cy), Side.Left, slot, bottomRow && slot == 0));
                hand.doorMarkers.Add(Marker(doorsRoot, new Vector2Int(size.x - 1, cy), Side.Right, slot, bottomRow && slot == 0));
            }
            for (int cx = 0; cx < size.x; cx++)
            for (int slot = 0; slot < 3; slot++)
            {
                var up = Marker(doorsRoot, new Vector2Int(cx, 0), Side.Up, slot, cx == 0 && slot == 1);
                up.reachable = false; // you drop in through the ceiling; you don't need to climb back out
                hand.doorMarkers.Add(up);
                hand.doorMarkers.Add(Marker(doorsRoot, new Vector2Int(cx, size.y - 1), Side.Down, slot, cx == size.x - 1 && slot == 1));
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            if (!open) return path;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            AssetDatabase.OpenAsset(prefab);
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null) Selection.activeGameObject = stage.prefabContentsRoot;
            EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
            Debug.Log($"New room {path}. Paint on the Solid / Hazards / Decor tilemaps (pick the active one in the Tile " +
                      "Palette), click door markers to toggle doors, then Bake & Validate (button on the room's inspector).");
            return path;
        }

        /// <summary>The Ropes layer (older rooms get it on their next bake).</summary>
        private static void EnsureRopeLayer(HandRoom hand)
        {
            if (hand.ropes != null) return;
            Transform grid = hand.solid ? hand.solid.transform.parent : hand.transform;
            hand.ropes = MakeTilemap(grid, "Ropes", 1, Color.white); // drawn over Solid, so a rope shows through planks
        }

        /// <summary>Ropes belong on the Ropes layer: move any painted on another layer (so they can overlap other tiles).</summary>
        private static int MoveRopesToRopeLayer(HandRoom hand, int w, int h)
        {
            int moved = 0;
            foreach (var map in new[] { hand.solid, hand.hazards, hand.lockSpikes, hand.decor })
            {
                if (map == null || map == hand.ropes) continue;
                for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (!(map.GetTile(cell) is RoomTile rt) || rt.kind != TileKind.Rope) continue;
                    if (hand.ropes.GetTile(cell) == null) hand.ropes.SetTile(cell, rt);
                    map.SetTile(cell, null);
                    moved++;
                }
            }
            return moved;
        }

        /// <summary>Older hand rooms don't have the Lock Spikes layer yet; add it.</summary>
        private static void EnsureLockLayer(HandRoom hand)
        {
            if (hand.lockSpikes != null) return;
            Transform grid = hand.solid ? hand.solid.transform.parent : hand.transform;
            hand.lockSpikes = MakeTilemap(grid, "LockSpikes", 2, Color.white);
            hand.lockSpikes.gameObject.AddComponent<LockedOnly>(); // the Room shows it only while locked
        }

        private static Color BiomeTint(RoomBiome b) => b switch
        {
            RoomBiome.TrunkInside => new Color(0.8f, 0.62f, 0.45f),
            RoomBiome.TrunkOutcrop => new Color(0.85f, 1f, 0.8f),
            RoomBiome.Roots => new Color(0.55f, 0.6f, 0.95f), // (placeholder) blue-violet, underground
            _ => Color.white,
        };

        private static Tilemap MakeTilemap(Transform grid, string name, int order, Color color)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(grid, false);
            go.GetComponent<TilemapRenderer>().sortingOrder = order;
            var map = go.GetComponent<Tilemap>();
            map.color = color;
            return map;
        }

        private static Transform Point(string name, Transform parent, Vector2 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        private static DoorMarker FreeMarker(Transform parent, Side side, Rect opening, bool on)
        {
            var go = new GameObject($"Door_{side}_{opening.x:0}_{opening.y:0}");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<DoorMarker>();
            m.side = side;
            m.free = true;
            m.opening = opening;
            m.isDoor = on;
            m.reachable = side != Side.Up;
            return m;
        }

        private static DoorMarker Marker(Transform parent, Vector2Int cell, Side side, int slot, bool on)
        {
            var go = new GameObject($"Door_{side}_{cell.x}_{cell.y}_s{slot}");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<DoorMarker>();
            m.cell = cell;
            m.side = side;
            m.slot = slot;
            m.isDoor = on;
            m.reachable = side != Side.Up;
            return m;
        }

        // ================================================================== bake

        [MenuItem("Raccooninja/Room Tools/Bake && Validate Open Room", priority = 1)]
        public static void BakeMenu()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot.GetComponent<HandRoom>())
            {
                Bake(stage.prefabContentsRoot, stage.assetPath, saveFromStage: true);
                return;
            }
            var sel = Selection.activeGameObject;
            string path = sel ? AssetDatabase.GetAssetPath(sel) : null;
            if (string.IsNullOrEmpty(path) || sel.GetComponent<HandRoom>() == null)
            {
                Debug.LogWarning("Open a hand-made room (double-click its prefab) or select its prefab, then Bake & Validate.");
                return;
            }
            BakeAsset(path);
        }

        [MenuItem("Raccooninja/Room Tools/Bake All Hand Rooms", priority = 3)]
        public static void BakeAllMenu()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null) StageUtility.GoToMainStage(); // close an open room first (it's auto-saved)
            FinishedRoomSync.Sync(log: false); // shelved from the folders first, so Unused rooms stay off the floors
            int rooms = 0, notes = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", ExistingHandDirs))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null || go.GetComponent<HandRoom>() == null) continue;
                notes += BakeAsset(path).Count;
                rooms++;
            }
            Debug.Log($"Baked {rooms} hand-made room(s) ({notes} note(s) in total; see the warnings above).");
        }

        public static List<string> BakeAsset(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try { return Bake(root, path, saveFromStage: false); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Tiles → colliders, doors → openings + blockers, spawn points, then validate and register.</summary>
        public static List<string> Bake(GameObject root, string assetPath, bool saveFromStage)
        {
            var template = root.GetComponent<RoomTemplate2>();
            var hand = root.GetComponent<HandRoom>();
            var tiles = EnsureTiles();
            Vector2Int size = template.sizeInCells;
            int w = Mathf.RoundToInt(template.SizeInUnits.x), h = Mathf.RoundToInt(template.SizeInUnits.y);

            // 1) door holes: chosen doors are open in the wall; every other door spot is solid wall
            foreach (var m in hand.doorMarkers.Where(m => m))
            {
                foreach (var cell in DoorCells(m, size))
                {
                    if (m.isDoor) { hand.solid.SetTile(cell, null); hand.hazards.SetTile(cell, null); if (hand.ropes) hand.ropes.SetTile(cell, null); }
                    else if (hand.solid.GetTile(cell) == null)
                        hand.solid.SetTile(cell, m.side == Side.Down ? tiles["Floor"] : m.side == Side.Up ? tiles["Ceiling"] : tiles["Wall"]);
                }
            }

            // 1b) lock spikes: their own layer, switched on only while the room is locked.
            //     Only spike tiles belong there; anything else painted on it by mistake moves to Solid.
            EnsureLockLayer(hand);
            EnsureRopeLayer(hand);
            var notes = new List<string>();
            int ropesMoved = MoveRopesToRopeLayer(hand, w, h);
            if (ropesMoved > 0) notes.Add($"Moved {ropesMoved} rope tile(s) to the Ropes layer (ropes can overlap other tiles there).");
            int moved = 0;
            for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                TileBase t = hand.lockSpikes.GetTile(cell);
                if (t == null || (t is RoomTile rt && rt.kind == TileKind.Thorns)) continue;
                if (hand.solid.GetTile(cell) == null) hand.solid.SetTile(cell, t);
                hand.lockSpikes.SetTile(cell, null);
                moved++;
            }
            if (moved > 0) notes.Add($"Moved {moved} non-spike tile(s) from the LockSpikes layer to Solid (everything on LockSpikes hurts).");
            int decorSolid = 0;
            if (hand.decor != null)
                for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    if (hand.decor.GetTile(new Vector3Int(x, y, 0)) is RoomTile dt && dt.kind != TileKind.Solid) decorSolid++;
            if (decorSolid > 0) notes.Add($"{decorSolid} hazard/platform tile(s) on the Decor layer: they're only pictures there (no collision, no damage).");
            Transform oldSpikes = hand.lockSpikes.transform.Find("BakedSpikes");
            if (oldSpikes) Object.DestroyImmediate(oldSpikes.gameObject);
            var spikeRoot = new GameObject("BakedSpikes").transform;
            spikeRoot.SetParent(hand.lockSpikes.transform, false);
            var lockCells = new bool[w, h];
            for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                lockCells[x, y] = hand.lockSpikes.GetTile(new Vector3Int(x, y, 0)) != null;
            int spikeCount = 0;
            foreach (var r in Merge(lockCells, w, h, rowsOnly: false))
                Box($"LockSpikes_{spikeCount++}", spikeRoot, r, LayerMask.NameToLayer("EnemyAttack"), true).AddComponent<Hazard>();

            // 2) fresh baked children
            Transform old = root.transform.Find("Baked");
            if (old) Object.DestroyImmediate(old.gameObject);
            var baked = new GameObject("Baked").transform;
            baked.SetParent(root.transform, false);
            int ground = LayerMask.NameToLayer("Ground"), enemyAttack = LayerMask.NameToLayer("EnemyAttack");

            // 3) tiles → boxes
            var kinds = new Dictionary<TileKind, bool[,]>();
            foreach (TileKind k in System.Enum.GetValues(typeof(TileKind))) kinds[k] = new bool[w, h];
            void Collect(Tilemap map)
            {
                if (map == null) return;
                for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    TileBase t = map.GetTile(new Vector3Int(x, y, 0));
                    if (t == null) continue;
                    TileKind kind = t is RoomTile rt ? rt.kind : TileKind.Solid; // any other tile counts as solid
                    kinds[kind][x, y] = true;
                }
            }
            Collect(hand.solid);
            Collect(hand.hazards);
            Collect(hand.ropes);

            var surfaces = new List<Rect>();
            int n = 0;
            foreach (var r in Merge(kinds[TileKind.Solid], w, h, rowsOnly: false))
            {
                Box($"Solid_{n++}", baked, r, ground, false);
                surfaces.Add(r);
            }
            foreach (var r in Merge(kinds[TileKind.Platform], w, h, rowsOnly: true))
            {
                var top = new Rect(r.x, r.y + 0.5f, r.width, 0.5f);
                Box($"Platform_{n++}", baked, top, ground, false);
                surfaces.Add(top);
            }
            foreach (var r in Merge(kinds[TileKind.Mushroom], w, h, rowsOnly: true))
                Box($"Mushroom_{n++}", baked, r, ground, false).AddComponent<BouncePad>();
            foreach (var r in Merge(kinds[TileKind.Thorns], w, h, rowsOnly: true))
                Box($"Thorns_{n++}", baked, new Rect(r.x, r.y, r.width, 0.5f), enemyAttack, true).AddComponent<Hazard>();
            foreach (var r in Merge(kinds[TileKind.Sap], w, h, rowsOnly: true))
                Box($"Sap_{n++}", baked, new Rect(r.x, r.y, r.width, 0.6f), 0, true).AddComponent<SapSurface>();
            // ropes: each vertical run of rope tiles is one climbable strip (trigger, so you pass through it).
            // A rope continues through jump-through planks: rope above and below a plank is one rope (a ladder through it).
            // A plank right on top of a rope is part of it (the rope leads up through the plank you climb onto).
            bool RopeAt(int x, int y) => kinds[TileKind.Rope][x, y] ||
                (kinds[TileKind.OneWay][x, y] && y > 0 && (kinds[TileKind.Rope][x, y - 1] || kinds[TileKind.OneWay][x, y - 1] && RopeAt(x, y - 1)));
            bool RopeAbove(int x, int y)
            {
                // skip any planks stacked here; true if rope carries on above them
                int k = y + 1;
                while (k < h && kinds[TileKind.OneWay][x, k]) k++;
                return k < h && kinds[TileKind.Rope][x, k];
            }
            for (int x = 0; x < w; x++)
            {
                int y = 0;
                while (y < h)
                {
                    if (!kinds[TileKind.Rope][x, y]) { y++; continue; }
                    int y0 = y;
                    while (y < h && RopeAt(x, y)) y++;
                    Box($"Rope_{n++}", baked, new Rect(x + 0.3f, y0, 0.4f, y - y0), 0, true).AddComponent<Climbable>();
                }
            }
            // spike traps: solid floor, plus a pressure trap on top of each row of trap tiles
            var trapSpikes = GreyboxSetup.LoadLevelSprite($"{ArtTiles}/Room_TrapSpikes.png", true);
            foreach (var r in Merge(kinds[TileKind.SpikeTrap], w, h, rowsOnly: true))
            {
                Box($"TrapBase_{n++}", baked, r, ground, false);
                surfaces.Add(r);
                var trapGo = new GameObject($"SpikeTrap_{n++}");
                trapGo.transform.SetParent(baked, false);
                trapGo.transform.localPosition = new Vector3(r.center.x, r.yMax, 0f); // on the surface
                var sensor = trapGo.AddComponent<BoxCollider2D>();
                sensor.isTrigger = true;
                sensor.size = new Vector2(r.width - 0.2f, 0.6f);
                sensor.offset = new Vector2(0f, 0.3f);
                var pivot = new GameObject("Spikes").transform;               // scaled up from the floor line
                pivot.SetParent(trapGo.transform, false);
                var art = new GameObject("Art");
                art.transform.SetParent(pivot, false);
                art.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                var sr = art.AddComponent<SpriteRenderer>();
                sr.sprite = trapSpikes;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(r.width, 1f);
                sr.sortingOrder = 1;
                var hurtGo = new GameObject("Hurt") { layer = enemyAttack };
                hurtGo.transform.SetParent(trapGo.transform, false);
                var hurt = hurtGo.AddComponent<BoxCollider2D>();
                hurt.isTrigger = true;
                hurt.size = new Vector2(r.width - 0.1f, 0.7f);
                hurt.offset = new Vector2(0f, 0.35f);
                hurtGo.AddComponent<Hazard>();
                var trap = trapGo.AddComponent<SpikeTrap>();
                trap.spikes = pivot;
                trap.hurtBox = hurt;
                trap.sensor = sensor;
            }
            // air currents: each merged block of wind tiles becomes one wind area
            foreach (var (kind, dir, speed) in new[] { (TileKind.WindUp, Vector2.up, 9f), (TileKind.WindDown, Vector2.down, 9f),
                                                       (TileKind.WindLeft, Vector2.left, 6f), (TileKind.WindRight, Vector2.right, 6f) })
                foreach (var r in Merge(kinds[kind], w, h, rowsOnly: false))
                {
                    var air = Box($"Wind_{kind}_{n++}", baked, r, 0, true).AddComponent<AirCurrent>();
                    air.direction = dir;
                    air.speed = speed;
                }
            // stair ramps: each diagonal run of stair tiles becomes one jump-through slope along the cells' diagonals
            BakeStairs(kinds[TileKind.StairUp], kinds[TileKind.StairDown], w, h, baked, ref n);
            BakeStairs(kinds[TileKind.RampUp], kinds[TileKind.RampDown], w, h, baked, ref n, solid: true);
            // jump-through planks: solid only from above (PlatformEffector2D); Down drops you through
            foreach (var r in Merge(kinds[TileKind.OneWay], w, h, rowsOnly: true))
            {
                var plank = Box($"Plank_{n++}", baked, new Rect(r.x, r.y + 0.5f, r.width, 0.5f), ground, false);
                plank.GetComponent<BoxCollider2D>().usedByEffector = true;
                var eff = plank.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 160f;
                surfaces.Add(new Rect(r.x, r.y + 0.5f, r.width, 0.5f));
            }
            // pogo orbs: one target per painted tile (not merged), a trigger the down-slash can bounce off
            for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (kinds[TileKind.PogoOrb][x, y])
                {
                    var orb = Box($"PogoOrb_{n++}", baked, new Rect(x + 0.1f, y + 0.1f, 0.8f, 0.8f), enemyAttack, true);
                    orb.AddComponent<Pogoable>();
                    orb.AddComponent<PogoOrb>(); // landing on it bounces you too
                }

            // live blocks (Dec 2026): crumbling bark, flip-leaves, sap conveyors, thorn buds
            BakeLiveBlocks(hand, kinds, w, h, baked, surfaces, ref n);

            // 4) doors: blockers + the door list the generator reads
            var blockerSprite = GreyboxSetup.LoadLevelSprite($"{ArtTiles}/Canopy_BrambleDoor.png", true);
            var blockers = new GameObject("Blockers").transform;
            blockers.SetParent(baked, false);
            template.doors = new List<RoomTemplate2.Door>();
            foreach (var m in hand.doorMarkers.Where(m => m && m.isDoor))
            {
                Rect o = DoorRect(m, size);
                GameObject b = blockerSprite
                    ? GreyboxSetup.SkinBox($"Blocker_{m.side}_{m.cell.x}_{m.cell.y}_s{m.slot}", blockers, o.position, o.size, blockerSprite, ground, true, 1)
                    : Box($"Blocker_{m.side}", blockers, o, ground, false);
                template.doors.Add(new RoomTemplate2.Door { cell = m.cell, side = m.side, slot = m.slot, reachable = m.reachable, blocker = b,
                                                            free = m.free, opening = m.free ? m.opening : default,
                                                            needs = m.reachable ? MoveNeed.None : m.needs, role = m.role });
            }

            // overlapping doors on one side: a closed one's blocker would cover the open one (Nov 29: a 1-tile exit hole)
            var openDoors = hand.doorMarkers.Where(m => m && m.isDoor).ToList();
            for (int i = 0; i < openDoors.Count; i++)
            for (int j = i + 1; j < openDoors.Count; j++)
            {
                DoorMarker a = openDoors[i], b = openDoors[j];
                if (a.side != b.side) continue;
                Rect ra = DoorRect(a, size), rb = DoorRect(b, size);
                if (ra.Overlaps(rb))
                    notes.Add($"Doors {a.name} and {b.name} overlap ({a.side}): when one is used, the other's blocker covers part " +
                              "of it. Turn one of them off.");
            }

            // 5) fallback enemy spawn points (rooms normally spawn on their real surfaces)
            Transform points = root.transform.Find("Points");
            if (points == null)
            {
                points = new GameObject("Points").transform;
                points.SetParent(root.transform, false);
            }
            foreach (Transform t in points.Cast<Transform>().Where(t => t.name.StartsWith("Enemy_")).ToList())
                Object.DestroyImmediate(t.gameObject);
            var doorCenters = template.doors.Select(d => template.OpeningOf(d).center).ToList();
            var chosen = new List<Vector2>();
            foreach (var s in surfaces.Where(s => s.width >= 3f && s.yMax < h - 3f).OrderBy(s => s.y))
            {
                var p = new Vector2(s.center.x, s.yMax + 1f);
                if (doorCenters.Any(c => Vector2.Distance(c, p) < 6f) || chosen.Any(c => Vector2.Distance(c, p) < 4f)) continue;
                chosen.Add(p);
                if (chosen.Count >= 6) break;
            }
            template.enemySpawnPoints = chosen.Select((p, i) => Point($"Enemy_{i}", points, p)).ToArray();

            // 6) save, validate, register
            hand.baked = true;
            EditorUtility.SetDirty(template);
            EditorUtility.SetDirty(hand);
            PrefabUtility.SaveAsPrefabAsset(root, assetPath);
            if (saveFromStage && PrefabStageUtility.GetCurrentPrefabStage() is var st && st != null)
                st.ClearDirtiness();

            var issues = RoomValidator.Validate(template);
            issues.InsertRange(0, notes);
            if (template.doors.Count < 2) issues.Add("Fewer than 2 doors: the generator can only use it as a dead end.");
            // door roles (Dec 2026): the main path only goes sideways or down
            foreach (var d in template.doors)
            {
                if (d.role == DoorRole.Out && d.side == Side.Up) issues.Add("An Out door on the top: the main path never goes up, so it's never used.");
                if (d.role == DoorRole.In && d.side == Side.Down) issues.Add("An In door on the bottom: the main path never comes up into a room.");
                if (d.role == DoorRole.Out && !d.reachable) issues.Add("An Out door you can't reach: you couldn't leave the room.");
            }
            LastIssues[assetPath] = issues;
            LastBakeTime[assetPath] = System.DateTime.Now;
            foreach (var view in SceneView.sceneViews)
                if (view is SceneView sv) sv.ShowNotification(new GUIContent(issues.Count == 0 ? "Baked ✓" : $"Baked ({issues.Count} note(s), see Inspector)"), 1.5f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            Register(prefab.GetComponent<RoomTemplate2>(), hand.biome);
            if (hand.shelved) Debug.Log($"{Path.GetFileNameWithoutExtension(assetPath)}: baked; shelved, so it's not on any floor.", prefab);
            else if (issues.Count == 0) Debug.Log($"{Path.GetFileNameWithoutExtension(assetPath)}: baked, passes the room guide, added to the {hand.biome} floors.", prefab);
            else Debug.LogWarning($"{Path.GetFileNameWithoutExtension(assetPath)}: baked with {issues.Count} issue(s) (still added to the floors):\n• " +
                                  string.Join("\n• ", issues), prefab);
            return issues;
        }

        /// <summary>Tile cells a door spot occupies in the outer wall (3 tall on the sides, 4 wide top/bottom).</summary>
        private static IEnumerable<Vector3Int> DoorCells(DoorMarker m, Vector2Int size)
        {
            Rect r = DoorRect(m, size);
            for (int x = Mathf.RoundToInt(r.xMin); x < Mathf.RoundToInt(r.xMax); x++)
            for (int y = Mathf.RoundToInt(r.yMin); y < Mathf.RoundToInt(r.yMax); y++)
                yield return new Vector3Int(x, y, 0);
        }

        /// <summary>The door's opening snapped to whole tiles (side doors 1×3, top/bottom 4×1).</summary>
        private static Rect DoorRect(DoorMarker m, Vector2Int size)
        {
            Rect o = m.Opening(size);
            return m.side is Side.Left or Side.Right
                ? new Rect(o.xMin, o.yMin, 1f, 3f)
                : new Rect(o.xMin, o.yMin, 4f, 1f);
        }

        private static GameObject Box(string name, Transform parent, Rect r, int layer, bool trigger)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = r.center;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = r.size;
            col.isTrigger = trigger;
            return go;
        }

        /// <summary>
        /// Crumbling Bark, Flip-Leaf, Sap Conveyor and Thorn Bud tiles (Dec 2026). Each row of crumble/leaf/conveyor tiles is
        /// one block; each bud is its own. The changing ones get their own copy of the tile art (the painted tiles are
        /// cleared at runtime, see <see cref="LiveBlock"/>).
        /// </summary>
        private static void BakeLiveBlocks(HandRoom hand, Dictionary<TileKind, bool[,]> kinds, int w, int h, Transform baked,
                                           List<Rect> surfaces, ref int n)
        {
            int ground = LayerMask.NameToLayer("Ground"), enemyAttack = LayerMask.NameToLayer("EnemyAttack");

            foreach (var r in Merge(kinds[TileKind.CrumbleBark], w, h, rowsOnly: true))
            {
                var go = Box($"Crumble_{n++}", baked, r, ground, false);
                surfaces.Add(r);
                var block = go.AddComponent<CrumbleBlock>();
                block.solid = go.GetComponent<BoxCollider2D>();
                SetupLive(block, hand, TileKind.CrumbleBark, r, r);
            }
            foreach (var r in Merge(kinds[TileKind.FlipLeaf], w, h, rowsOnly: true))
            {
                var top = new Rect(r.x, r.y + 0.5f, r.width, 0.5f);
                var go = Box($"FlipLeaf_{n++}", baked, top, ground, false);
                surfaces.Add(top);
                var hit = new GameObject("HitBox") { layer = enemyAttack };
                hit.transform.SetParent(go.transform, false);
                var hitCol = hit.AddComponent<BoxCollider2D>();
                hitCol.isTrigger = true;
                hitCol.size = top.size + new Vector2(0.1f, 0.1f);
                hit.AddComponent<Pogoable>();
                var leaf = go.AddComponent<FlipLeaf>();
                leaf.solid = go.GetComponent<BoxCollider2D>();
                leaf.hitBox = hitCol;
                SetupLive(leaf, hand, TileKind.FlipLeaf, r, top);
            }
            foreach (var (kind, speed) in new[] { (TileKind.ConveyorLeft, -3.5f), (TileKind.ConveyorRight, 3.5f) })
                foreach (var r in Merge(kinds[kind], w, h, rowsOnly: true))
                {
                    Box($"ConveyorBase_{n++}", baked, r, ground, false);
                    surfaces.Add(r);
                    var belt = Box($"Conveyor_{n++}", baked, new Rect(r.x, r.yMax, r.width, 0.35f), 0, true).AddComponent<Conveyor>();
                    belt.speed = speed;
                }
            for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                if (!kinds[TileKind.ThornBud][x, y]) continue;
                var cell = new Rect(x, y, 1f, 1f);
                var go = Box($"ThornBud_{n++}", baked, new Rect(x + 0.15f, y + 0.15f, 0.7f, 0.7f), enemyAttack, true);
                go.AddComponent<Hazard>(); // hurts to touch; a Pogoable, so the down-slash bounces off it
                var bud = go.AddComponent<ThornBud>();
                bud.hitBox = go.GetComponent<BoxCollider2D>();
                SetupLive(bud, hand, TileKind.ThornBud, cell, cell);
            }
        }

        /// <summary>The painted cells (and which layer), the block's own art over <paramref name="artRect"/>, its area.</summary>
        private static void SetupLive(LiveBlock block, HandRoom hand, TileKind kind, Rect cellsRect, Rect artRect)
        {
            Tilemap map = null;
            Sprite sprite = null;
            var cells = new List<Vector3Int>();
            for (int x = (int)cellsRect.xMin; x < (int)cellsRect.xMax; x++)
            for (int y = (int)cellsRect.yMin; y < (int)cellsRect.yMax; y++)
                foreach (var m in new[] { hand.solid, hand.hazards })
                {
                    if (m == null || !(m.GetTile(new Vector3Int(x, y, 0)) is RoomTile rt) || rt.kind != kind) continue;
                    map = m;
                    sprite = rt.sprite;
                    cells.Add(new Vector3Int(x, y, 0));
                    break;
                }
            block.paintedOn = map;
            block.cells = cells.ToArray();
            block.area = artRect;
            var artGo = new GameObject("Art");
            artGo.transform.SetParent(block.transform, false);
            artGo.transform.position = block.transform.parent.TransformPoint(artRect.center);
            var sr = artGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = artRect.size;
            var tr = map ? map.GetComponent<TilemapRenderer>() : null;
            if (tr)
            {
                sr.sortingLayerID = tr.sortingLayerID;
                sr.sortingOrder = tr.sortingOrder;
                sr.sharedMaterial = tr.sharedMaterial;
            }
            block.art = sr;
        }

        /// <summary>
        /// Stair tiles → OneWaySlope ramps. A StairUp run continues up-right (x+1, y+1) and goes from its first cell's
        /// bottom-left corner to its last cell's top-right corner; a StairDown run continues down-right (x+1, y−1) from
        /// the first cell's top-left corner to the last cell's bottom-right corner. "Slope" layer (the player
        /// and enemies collide with it), one-way effector like the planks.
        /// <paramref name="solid"/> (Ramp tiles, Dec 2026): a closed wedge outline instead (diagonal, upright side, bottom),
        /// no effector, so you can't jump up through it or drop through it; walking it works the same (OneWaySlope).
        /// </summary>
        private static void BakeStairs(bool[,] up, bool[,] down, int w, int h, Transform parent, ref int n, bool solid = false)
        {
            int layer = LayerMask.NameToLayer("Slope");
            if (layer < 0) { Debug.LogWarning("No \"Slope\" layer: stair tiles need it (Project Settings ▸ Tags and Layers)."); return; }
            foreach (int dir in new[] { 1, -1 })
            {
                bool[,] cells = dir > 0 ? up : down;
                var used = new bool[w, h];
                for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (!cells[x, y] || used[x, y]) continue;
                    // start of a run: nothing continues into it from the left
                    int px = x - 1, py = y - dir;
                    if (px >= 0 && py >= 0 && py < h && cells[px, py]) continue;
                    int x1 = x, y1 = y;
                    used[x, y] = true;
                    while (x1 + 1 < w && y1 + dir >= 0 && y1 + dir < h && cells[x1 + 1, y1 + dir]) { x1++; y1 += dir; used[x1, y1] = true; }
                    Vector2 a = dir > 0 ? new Vector2(x, y) : new Vector2(x, y + 1);
                    Vector2 b = dir > 0 ? new Vector2(x1 + 1, y1 + 1) : new Vector2(x1 + 1, y1);
                    var go = new GameObject($"{(solid ? "Ramp" : "Stair")}_{n++}") { layer = layer };
                    go.transform.SetParent(parent, false);
                    var edge = go.AddComponent<EdgeCollider2D>();
                    if (solid)
                    {
                        // the wedge's outline: diagonal, the upright side under its high end, the bottom, closed
                        Vector2 corner = dir > 0 ? new Vector2(b.x, a.y) : new Vector2(a.x, b.y);
                        edge.points = new[] { a, b, corner, a };
                    }
                    else
                    {
                        edge.points = new[] { a, b };
                        edge.usedByEffector = true;
                        var eff = go.AddComponent<PlatformEffector2D>();
                        eff.useOneWay = true;
                        eff.surfaceArc = 160f;
                        eff.useColliderMask = true;
                        eff.colliderMask = LayerMask.GetMask("Player", "Enemy");
                    }
                    var slope = go.AddComponent<OneWaySlope>();
                    slope.from = a;
                    slope.to = b;
                }
            }
        }

        /// <summary>Greedy rectangle merge of filled cells (rows first, so floors and ledge tops are long strips).</summary>
        private static List<Rect> Merge(bool[,] filled, int w, int h, bool rowsOnly)
        {
            var used = new bool[w, h];
            var result = new List<Rect>();
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!filled[x, y] || used[x, y]) continue;
                int x1 = x;
                while (x1 + 1 < w && filled[x1 + 1, y] && !used[x1 + 1, y]) x1++;
                int y1 = y;
                if (!rowsOnly)
                    while (y1 + 1 < h && Enumerable.Range(x, x1 - x + 1).All(i => filled[i, y1 + 1] && !used[i, y1 + 1])) y1++;
                for (int i = x; i <= x1; i++)
                for (int j = y; j <= y1; j++) used[i, j] = true;
                result.Add(new Rect(x, y, x1 - x + 1, y1 - y + 1));
            }
            return result;
        }

        // ================================================================== floors

        /// <summary>Put a baked room in its biome's floor lists (and take it out of the others).</summary>
        /// <summary>A shelved room stays in the project but is left off every floor.</summary>
        public static bool IsShelved(RoomTemplate2 room) => room && room.GetComponent<HandRoom>() is HandRoom h && h.shelved;

        /// <summary>Puts the room on the floors of its biome (or takes it off them all if it's shelved).</summary>
        public static void Register(RoomTemplate2 room, RoomBiome biome)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig", new[] { GreyboxSetup.FloorDir }))
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (f == null) continue;
                f.v2Templates.Remove(room);
                f.v2OutsideTemplates.Remove(room);
                f.v2Templates.RemoveAll(t => t == null);        // rooms deleted or rebuilt since
                f.v2OutsideTemplates.RemoveAll(t => t == null);
                bool wants = FloorWants(f, biome);
                if (wants && !IsShelved(room))
                {
                    var list = biome == RoomBiome.TrunkOutcrop ? f.v2OutsideTemplates : f.v2Templates;
                    if (!list.Contains(room)) list.Add(room);
                }
                EditorUtility.SetDirty(f);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Used by Build Generation V2 Content, so rebuilding the placeholders keeps your rooms.</summary>
        public static void AddHandRoomsTo(FloorConfig f)
        {
            if (ExistingHandDirs.Length == 0) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", ExistingHandDirs))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var hand = go ? go.GetComponent<HandRoom>() : null;
                var room = go ? go.GetComponent<RoomTemplate2>() : null;
                if (hand == null || room == null || !hand.baked) continue;
                if (hand.shelved) { f.v2Templates.Remove(room); f.v2OutsideTemplates.Remove(room); continue; }
                bool wants = FloorWants(f, hand.biome);
                if (!wants) continue;
                var list = hand.biome == RoomBiome.TrunkOutcrop ? f.v2OutsideTemplates : f.v2Templates;
                if (!list.Contains(room)) list.Add(room);
            }
        }

        // ================================================================== play this room

        [MenuItem("Raccooninja/Room Tools/Play This Room", priority = 2)]
        public static void PlayMenu()
        {
            string path = null;
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot.GetComponent<HandRoom>()) path = stage.assetPath;
            else if (Selection.activeGameObject && Selection.activeGameObject.GetComponent<RoomTemplate2>())
                path = AssetDatabase.GetAssetPath(Selection.activeGameObject);
            if (string.IsNullOrEmpty(path)) { Debug.LogWarning("Open or select a room prefab first."); return; }
            PlayRoom(path);
        }

        public static void PlayRoom(string roomPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(roomPath);
            if (prefab == null) return;
            if (prefab.GetComponent<HandRoom>() is HandRoom hand)
            {
                // bake first, from the open prefab if it's the one being edited
                var stage = PrefabStageUtility.GetCurrentPrefabStage();
                if (stage != null && stage.assetPath == roomPath) Bake(stage.prefabContentsRoot, roomPath, saveFromStage: true);
                else BakeAsset(roomPath);
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(roomPath);
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            StageUtility.GoToMainStage();
            EnsureTestScene();
            EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            var tester = Object.FindAnyObjectByType<RoomTester>();
            tester.roomPrefab = prefab;
            var handRoom = prefab.GetComponent<HandRoom>();
            tester.floor = FloorFor(handRoom != null ? handRoom.biome : RoomBiome.Canopy);
            EditorUtility.SetDirty(tester);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorApplication.EnterPlaymode();
        }

        private static FloorConfig FloorFor(RoomBiome biome)
        {
            var floors = AssetDatabase.FindAssets("t:FloorConfig", new[] { GreyboxSetup.FloorDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(f => f).OrderBy(f => f.name).ToList();
            return floors.FirstOrDefault(f => FloorWants(f, biome)) ?? floors.FirstOrDefault();
        }

        private static void EnsureTestScene()
        {
            if (File.Exists(TestScenePath)) return;
            if (File.Exists(GreyboxSetup.TemplateScene)) AssetDatabase.CopyAsset(GreyboxSetup.TemplateScene, TestScenePath);
            else EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects), TestScenePath);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GreyboxSetup.PrefabDir + "/Player.prefab");
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.name = "Player";
            var testerGo = new GameObject("RoomTester");
            testerGo.AddComponent<RoomTester>();
            testerGo.AddComponent<DebugHUD>();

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
            if (rc == null) rc = cam.gameObject.AddComponent<RoomCamera>(); // (no ?? : Unity fake-null)
            var so = new SerializedObject(rc);
            so.FindProperty("target").objectReferenceValue = player.GetComponent<PlayerController>();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
            GreyboxSetup.ApplyPixelCamera(TestScenePath);
        }

        /// <summary>
        /// Nov 30: moves every room into Rooms/&lt;area&gt;/Finished (hand-made) or /Mockups (generated placeholders), deletes
        /// the old generated greybox rooms (RoomsV2/Trunk_*, Outcrop_*) and drops them from the floors. Moving keeps every
        /// reference (floors, scenes). Safe to run again.
        /// </summary>
        [MenuItem("Raccooninja/Room Tools/Reorganize Room Folders", priority = 20)]
        public static void ReorganizeFolders()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) StageUtility.GoToMainStage();
            foreach (string a in Areas) { EnsureFolder($"{RoomsRoot}/{a}/Finished"); EnsureFolder($"{RoomsRoot}/{a}/Mockups"); }
            int moved = 0, deleted = 0;
            foreach (var (from, mockups) in new[] { (OldHandDir, false), (OldMockupDir, true) })
            {
                if (!AssetDatabase.IsValidFolder(from)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { from }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var hand = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<HandRoom>();
                    RoomBiome biome = hand != null ? hand.biome : RoomBiome.Canopy;
                    string to = $"{(mockups ? MockupDirFor(biome) : FinishedDir(biome))}/{Path.GetFileName(path)}";
                    string err = AssetDatabase.MoveAsset(path, to);
                    if (string.IsNullOrEmpty(err)) moved++; else Debug.LogWarning($"Couldn't move {path}: {err}");
                }
            }
            const string oldRoot = "Assets/_Project/Prefabs/RoomsV2";
            if (AssetDatabase.IsValidFolder(oldRoot))
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { oldRoot }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string file = Path.GetFileName(path);
                    if (Path.GetDirectoryName(path).Replace('\\', '/') != oldRoot) continue;
                    if (!file.StartsWith("Trunk_") && !file.StartsWith("Outcrop_")) continue;
                    if (AssetDatabase.DeleteAsset(path)) deleted++;
                }
            foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig"))
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (f == null) continue;
                f.v2Templates.RemoveAll(t => t == null);
                f.v2OutsideTemplates.RemoveAll(t => t == null);
                EditorUtility.SetDirty(f);
            }
            foreach (string dir in new[] { OldHandDir, OldMockupDir, oldRoot })
                if (AssetDatabase.IsValidFolder(dir) && AssetDatabase.FindAssets("", new[] { dir }).Length == 0) AssetDatabase.DeleteAsset(dir);
            AssetDatabase.SaveAssets();
            Debug.Log($"Room folders: moved {moved} rooms into {RoomsRoot}/<area>/Finished|Mockups, deleted {deleted} old greybox rooms.");
        }

        /// <summary>
        /// Dec 2026, one-time tidy (safe to run again): makes <c>Finished/Side</c> and <c>Finished/Unused</c> in every area,
        /// moves finished rooms that are shelved into Unused (boss arenas excepted) and side-only rooms into Side, and
        /// offers to delete mock-ups that also exist under Finished (they'd be on the floors twice).
        /// </summary>
        [MenuItem("Raccooninja/Room Tools/Sort Room Folders", priority = 22)]
        public static void SortRoomFolders()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) StageUtility.GoToMainStage();
            foreach (string a in Areas)
            {
                EnsureFolder($"{RoomsRoot}/{a}/Finished/Side");
                EnsureFolder($"{RoomsRoot}/{a}/Finished/Unused");
            }
            int toUnused = 0, toSide = 0;
            var dupes = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", ExistingHandDirs))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var hand = go ? go.GetComponent<HandRoom>() : null;
                var room = go ? go.GetComponent<RoomTemplate2>() : null;
                if (hand == null || room == null) continue;
                if (!IsFinishedPath(path))
                {
                    if (path.StartsWith(MockupDirFor(hand.biome) + "/") && FinishedRoomExists(go.name, hand.biome)) dupes.Add(path);
                    continue;
                }
                if (IsUnusedPath(path)) continue;
                if (hand.shelved && !IsBossOnly(room)) { if (MoveRoom(path, UnusedDir(hand.biome))) toUnused++; }
                else if (IsSideRoom(room) && !IsSidePath(path)) { if (MoveRoom(path, SideDir(hand.biome))) toSide++; }
            }
            int deleted = 0;
            if (dupes.Count > 0 && EditorUtility.DisplayDialog("Mock-ups already finished",
                    "These mock-ups also exist under Finished, so they're on the floors twice. Delete the mock-up copies?\n\n" +
                    string.Join("\n", dupes.Select(Path.GetFileNameWithoutExtension)), "Delete mock-up copies", "Keep"))
                foreach (string d in dupes) if (AssetDatabase.DeleteAsset(d)) deleted++;
            AssetDatabase.SaveAssets();
            FinishedRoomSync.Sync(log: true);
            Debug.Log($"Room folders sorted: {toUnused} shelved room(s) → Unused, {toSide} side room(s) → Side, " +
                      $"{deleted} duplicate mock-up(s) deleted.");
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
