using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>One floor of the tower. Make one asset per floor (or reuse per biome).</summary>
    public enum GenerationVersion
    {
        [Tooltip("Same-size rooms, fixed door positions (original).")] V1_SameSizeRooms,
        [Tooltip("Varied room sizes on a 24×16 cell grid, doors in slots at different heights.")] V2_VariedRooms,
        [Tooltip("Rooms of any size placed freely and joined by corridors (Gungeon-style). Uses the V2 room lists.")] V3_Corridors,
    }

    [CreateAssetMenu(menuName = "Raccooninja/Floor Config", fileName = "Floor_")]
    public class FloorConfig : ScriptableObject
    {
        [Header("Generation")]
        public GenerationVersion generation = GenerationVersion.V1_SameSizeRooms;

        [Header("V2: varied rooms")]
        [Tooltip("Grid size in 24×16 cells.")]
        public Vector2Int v2GridSize = new(8, 6);
        [Tooltip("Inclusive cell-column range inside the trunk (when Use Trunk Zones is on).")]
        public Vector2Int v2TrunkColumns = new(2, 4);
        public List<RoomTemplate2> v2Templates = new();
        [Tooltip("Templates for outside (leafy outcrop) rooms. Empty = use V2 Templates.")]
        public List<RoomTemplate2> v2OutsideTemplates = new();

        [Tooltip("V3: asymmetric rooms are also used flipped left↔right (free variety). Rooms can opt out (Allow Mirror).")]
        public bool mirrorRooms = true;

        [Header("V3: corridors (sprites are set by Raccooninja ▸ Use Generation V3)")]
        public Sprite corridorWall;
        public Sprite corridorRope;
        public Sprite corridorThorns;
        public Sprite corridorOrb;
        [Tooltip("Jump-through plank at the top of climbable corridor shafts (the rope runs up through it).")]
        public Sprite corridorPlank;
        public Color corridorWallTint = Color.white;
        public Color corridorBackdrop = new(0.08f, 0.1f, 0.09f);
        [Range(0f, 1f)] public float corridorShinyChance = 0.3f;
        [Range(0f, 1f)] public float corridorEnemyChance = 0.2f;
        [Range(0f, 1f)] public float longCorridorChance = 0.15f;
        [Tooltip("Chance a side-to-side corridor is a shaft (a big drop on the main path; a climb with a rope on branches). " +
                 "Rolled after the long hazard chance; the rest are ordinary tunnels.")]
        [Range(0f, 1f)] public float shaftChance = 0.25f;
        [Tooltip("Chance a long hazard corridor is crossed on pogo orbs instead of stepping stones (0 on floor 1: the " +
                 "first orbs a player meets shouldn't be over thorns).")]
        [Range(0f, 1f)] public float hazardOrbChance = 0.5f;

        [Header("Layout")]
        public int gridWidth = 5;
        public int gridHeight = 4;
        [Tooltip("Target room count including the critical path. Capped by grid size.")]
        public int roomCount = 9;
        [Tooltip("V3 fixed path (Dec 2026): this many fights between the start and the exit, plus a treasure and a " +
                 "challenge room; finished rooms first, mock-ups only when none fits. 0 = the older random flow (roomCount).")]
        [Min(0)] public int pathFights;
        public bool includeShop;
        public bool isBossFloor;
        [Tooltip("Boss floors: the arena room (the whole floor is just this room: you drop in, the boss drops in). " +
                 "Empty = the old V1 Start → Boss → Exit layout.")]
        public RoomTemplate2 bossArena;

        [Header("Layout shape")]
        [Tooltip("Chance per step for the main path to drop a row. Canopy ≈ 0.4 (wanders sideways), Trunk ≈ 0.6 (drops).")]
        [Range(0.05f, 1f)] public float downChance = 0.4f;
        [Tooltip("Max sideways steps per row before the main path must drop.")]
        [Min(0)] public int maxSidewaysSteps = 3;
        [Tooltip("Mark main-path rooms you fall into and out of as Shaft rooms (Trunk signature).")]
        public bool markShafts;

        [Header("The Roots (Level 3)")]
        [Tooltip("A Roots floor: uses the Roots rooms (biome Roots) and the Roots enemy pools.")]
        public bool isRoots;

        [Header("Trunk zones (Level 2)")]
        [Tooltip("Split the grid into inside-the-trunk columns and outside (leafy outcrop) columns.")]
        public bool useTrunkZones;
        [Tooltip("Inclusive column range that is inside the trunk. The main path stays in here.")]
        public Vector2Int trunkColumns = new(1, 3);
        [Tooltip("Chance a side room that would land outside the trunk is kept. Controls how leafy the floor is.")]
        [Range(0f, 1f)] public float outsideBranchChance = 0.5f;
        [Tooltip("Templates for outside rooms (branch outcrops). Empty = use the normal templates.")]
        public List<RoomTemplate> outsideTemplates = new();
        [Tooltip("Enemies for outside rooms. Empty = use the normal enemy list.")]
        public List<GameObject> outsideEnemyPrefabs = new();

        [Header("Rooms")]
        [Tooltip("All templates must share this size. Origin = bottom-left corner.")]
        public Vector2 roomSize = new(40f, 24f);
        public List<RoomTemplate> templates = new();

        [Header("Enemies")]
        public List<GameObject> enemyPrefabs = new();
        public Vector2Int enemiesPerRoom = new(1, 3);
        public GameObject bossPrefab;

        [Header("Look")]
        public Color backgroundTint = new(0.08f, 0.08f, 0.12f);
        [Tooltip("Layered parallax background for this floor (overrides Background Tint). Empty = flat color.")]
        public BiomeBackground background;
        [Tooltip("Tint the scene's Global Light 2D on this floor (e.g. warm amber in the trunk).")]
        public bool overrideGlobalLight;
        public Color globalLightColor = Color.white;
        [Min(0f)] public float globalLightIntensity = 1f;

        public LayoutSettings ToLayoutSettings() => new()
        {
            Width = gridWidth,
            Height = gridHeight,
            TargetRooms = Mathf.Min(roomCount, gridWidth * gridHeight),
            IncludeShop = includeShop,
            DownChance = downChance,
            MaxSidewaysSteps = maxSidewaysSteps,
            UseZones = useTrunkZones,
            InsideMin = trunkColumns.x,
            InsideMax = trunkColumns.y,
            OutsideBranchChance = useTrunkZones ? outsideBranchChance : 1f,
            MarkShafts = markShafts,
        };

        public bool IsOutside(RoomNode node) => useTrunkZones && node.Zone == RoomZone.Outside;
        public bool IsOutsideZone(RoomZone zone) => useTrunkZones && zone == RoomZone.Outside;

        public LayoutSettingsV3 ToLayoutSettingsV3()
        {
            var s = LayoutSettingsV3.Default(roomCount);
            s.IncludeShop = includeShop;
            s.UseZones = useTrunkZones;
            s.OutsideChance = outsideBranchChance;
            s.ShinyChance = corridorShinyChance;
            s.EnemyChance = corridorEnemyChance;
            s.LongCorridorChance = longCorridorChance;
            s.ShaftChance = shaftChance;
            s.HazardOrbChance = hazardOrbChance;
            s.PathFights = pathFights;
            return s;
        }

        public LayoutSettingsV2 ToLayoutSettingsV2() => new()
        {
            Width = v2GridSize.x,
            Height = v2GridSize.y,
            TargetRooms = roomCount,
            IncludeShop = includeShop,
            DownChance = downChance,
            MaxSidewaysSteps = maxSidewaysSteps,
            UseZones = useTrunkZones,
            InsideMin = v2TrunkColumns.x,
            InsideMax = v2TrunkColumns.y,
            OutsideBranchChance = useTrunkZones ? outsideBranchChance : 1f,
            MarkShafts = markShafts,
            ChallengeChance = 0.5f,
            SecretChance = 0.45f,
            TraversalChance = 0.6f,
        };
    }
}
