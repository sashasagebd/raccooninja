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
        public const string HandDir = "Assets/_Project/Prefabs/RoomsV2/Hand";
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
            ("Platform", "Canopy_LeafPlatform", TileKind.Platform, 0.25f),
            ("Mushroom", "Room_Mushroom", TileKind.Mushroom, 0f),
            ("Thorns", "Canopy_Thorns", TileKind.Thorns, -0.25f),
            ("Sap", "Room_Sap", TileKind.Sap, 0f),
            ("LockSpikes", "Room_LockSpikes", TileKind.Thorns, 0f),
            ("PogoOrb", "Room_PogoOrb", TileKind.PogoOrb, 0f),
            ("Rope", "Room_Rope", TileKind.Rope, 0f),
            ("Plank", "Room_Plank", TileKind.OneWay, 0f),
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
                tile.transform = Matrix4x4.Translate(new Vector3(0f, d.offsetY, 0f));
                tile.flags = TileFlags.LockTransform;
                EditorUtility.SetDirty(tile);
                tiles[d.name] = tile;
            }
            AssetDatabase.SaveAssets();
            EnsurePalette(tiles);
            return tiles;
        }

        private static void EnsurePalette(Dictionary<string, RoomTile> tiles)
        {
            string path = $"{TileDir}/{PaletteName}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                GridPaletteUtility.CreateNewPalette(TileDir, PaletteName, GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var map = root.GetComponentInChildren<Tilemap>();
                if (map == null) return;
                map.ClearAllTiles();
                int i = 0;
                foreach (var d in TileDefs) map.SetTile(new Vector3Int(i++, 0, 0), tiles[d.name]);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ================================================================== new room

        [MenuItem("Raccooninja/Room Tools/New V2 Room...", priority = 0)]
        public static void NewRoomMenu() => NewRoomWindow.Open();

        public static string CreateRoom(string name, Vector2Int size, RoomBiome biome, string idea)
        {
            var tiles = EnsureTiles();
            EnsureFolder(HandDir);
            string path = $"{HandDir}/{name}.prefab";
            if (File.Exists(path)) { Debug.LogWarning($"{path} already exists. Pick another name."); return null; }

            float W = size.x * DoorGeometry.CellSize.x, H = size.y * DoorGeometry.CellSize.y;
            var root = new GameObject(name);
            var template = root.AddComponent<RoomTemplate2>();
            template.sizeInCells = size;
            template.idea = idea;
            template.weight = 3f; // hand-made rooms show up more often than the placeholders
            template.allowedTypes = RoomTypeMask.All;
            var hand = root.AddComponent<HandRoom>();
            hand.biome = biome;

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

            // the frame: floor, ceiling, side walls
            int w = Mathf.RoundToInt(W), h = Mathf.RoundToInt(H);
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
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            AssetDatabase.OpenAsset(prefab);
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null) Selection.activeGameObject = stage.prefabContentsRoot;
            EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
            Debug.Log($"New room {path}. Paint on the Solid / Hazards / Decor tilemaps (pick the active one in the Tile " +
                      "Palette), click door markers to toggle doors, then Bake & Validate (button on the room's inspector).");
            return path;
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
            int w = Mathf.RoundToInt(size.x * DoorGeometry.CellSize.x), h = Mathf.RoundToInt(size.y * DoorGeometry.CellSize.y);

            // 1) door holes: chosen doors are open in the wall; every other door spot is solid wall
            foreach (var m in hand.doorMarkers.Where(m => m))
            {
                foreach (var cell in DoorCells(m, size))
                {
                    if (m.isDoor) { hand.solid.SetTile(cell, null); hand.hazards.SetTile(cell, null); }
                    else if (hand.solid.GetTile(cell) == null)
                        hand.solid.SetTile(cell, m.side == Side.Down ? tiles["Floor"] : m.side == Side.Up ? tiles["Ceiling"] : tiles["Wall"]);
                }
            }

            // 1b) lock spikes: their own layer, switched on only while the room is locked.
            //     Only spike tiles belong there; anything else painted on it by mistake moves to Solid.
            EnsureLockLayer(hand);
            var notes = new List<string>();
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
            // ropes: each vertical run of rope tiles is one climbable strip (trigger, so you pass through it)
            for (int x = 0; x < w; x++)
            {
                int y = 0;
                while (y < h)
                {
                    if (!kinds[TileKind.Rope][x, y]) { y++; continue; }
                    int y0 = y;
                    while (y < h && kinds[TileKind.Rope][x, y]) y++;
                    Box($"Rope_{n++}", baked, new Rect(x + 0.3f, y0, 0.4f, y - y0), 0, true).AddComponent<Climbable>();
                }
            }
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
                    Box($"PogoOrb_{n++}", baked, new Rect(x + 0.1f, y + 0.1f, 0.8f, 0.8f), enemyAttack, true).AddComponent<Pogoable>();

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
                template.doors.Add(new RoomTemplate2.Door { cell = m.cell, side = m.side, slot = m.slot, reachable = m.reachable, blocker = b });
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
            var doorCenters = template.doors.Select(d => DoorGeometry.Opening(RoomTemplate2.ToDoorInfo(d), size).center).ToList();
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
            LastIssues[assetPath] = issues;
            LastBakeTime[assetPath] = System.DateTime.Now;
            foreach (var view in SceneView.sceneViews)
                if (view is SceneView sv) sv.ShowNotification(new GUIContent(issues.Count == 0 ? "Baked ✓" : $"Baked ({issues.Count} note(s), see Inspector)"), 1.5f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            Register(prefab.GetComponent<RoomTemplate2>(), hand.biome);
            if (issues.Count == 0) Debug.Log($"{Path.GetFileNameWithoutExtension(assetPath)}: baked, passes the room guide, added to the {hand.biome} floors.", prefab);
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
        public static void Register(RoomTemplate2 room, RoomBiome biome)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:FloorConfig", new[] { GreyboxSetup.FloorDir }))
            {
                var f = AssetDatabase.LoadAssetAtPath<FloorConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (f == null) continue;
                f.v2Templates.Remove(room);
                f.v2OutsideTemplates.Remove(room);
                bool wants = biome == RoomBiome.Canopy ? !f.useTrunkZones : f.useTrunkZones;
                if (wants)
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
            if (!AssetDatabase.IsValidFolder(HandDir)) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { HandDir }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var hand = go ? go.GetComponent<HandRoom>() : null;
                var room = go ? go.GetComponent<RoomTemplate2>() : null;
                if (hand == null || room == null || !hand.baked) continue;
                bool wants = hand.biome == RoomBiome.Canopy ? !f.useTrunkZones : f.useTrunkZones;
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
            return floors.FirstOrDefault(f => biome == RoomBiome.Canopy ? !f.useTrunkZones : f.useTrunkZones) ?? floors.FirstOrDefault();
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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
