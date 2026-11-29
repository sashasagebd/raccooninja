using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Raccooninja.EditorTools
{
    /// <summary>
    /// Builds the mock-up rooms (menu: Raccooninja ▸ Room Tools ▸ Build Mockup Rooms) into RoomsV2/Mockups, in the style of
    /// the hand-made rooms: one idea each, built for specific enemies, ropes/traps/wind where they help. They're ordinary
    /// hand rooms afterwards: open, repaint, re-bake. Existing mock-ups are never overwritten (delete one to rebuild it).
    /// Layouts are drawn top row first. Legend:
    ///   # wall  = floor  ^ ceiling  B bark  W wood  L log end  - leaf platform  _ plank (drop-through)  + plank with a rope through it
    ///   | rope  X thorns  ~ sap  ! lock spikes  O pogo orb  T spike trap  M mushroom  A/V/&lt;/&gt; wind up/down/left/right
    ///   P player spawn  R reward spot
    ///   enemy spawn markers (feet on the cell's bottom): q Quill Brute  w Weaver Spider  r Ronin Rat  c Caterpillar
    ///   k Crow Bomber  e Termite Soldier  p Spore Puff  b Bark Beetle  m Leaf Mantis  u Pillbug Roller
    ///   n Wasp Nest (placed in the air; it snaps up to the ceiling above)
    /// </summary>
    public static class RoomMockups
    {
        private class Spec
        {
            public string Name, Idea;
            public Vector2Int Cells;
            public RoomBiome Biome;
            public string[] EnemyTypes;
            public (Side side, int cx, int cy, int slot)[] Doors;
            public (char letter, float chance)[] Chances; // one per enemy marker, in reading order (top row first, left to right)
            public string[] Rows;
        }

        private static readonly Dictionary<char, string> EnemyLetters = new()
        {
            ['q'] = "QuillBrute", ['w'] = "WeaverSpider", ['r'] = "RoninRat", ['c'] = "CaterpillarCrawler",
            ['k'] = "CrowBomber", ['e'] = "TermiteSoldier", ['p'] = "SporePuff", ['b'] = "BarkBeetle",
            ['m'] = "LeafMantis", ['u'] = "PillbugRoller", ['n'] = "WaspNest",
        };
        private const string EnemyPrefabDir = "Assets/_Project/Prefabs";

        private static readonly Spec[] Specs =
        {
            new Spec
            {
                Name = "Mock_StampedeLane", Cells = new Vector2Int(2, 1), Biome = RoomBiome.Canopy,
                Idea = "stampede lane: bait the Quill Brute into the center stump, ropes up to perches to dodge",
                EnemyTypes = new[] { "QuillBrute", "CrowBomber", "CaterpillarCrawler" },
                Doors = new[] { (Side.Left, 0, 0, 0), (Side.Right, 1, 0, 0), (Side.Up, 0, 0, 1), (Side.Up, 1, 0, 1) },
                Chances = new[] { ('k', 0.5f), ('c', 0.5f), ('q', 1.0f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#           k                                  #",
                    "#                                              #",
                    "#                       c                      #",
                    "#                 ------------                 #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#     ___+___          R           ___+___     #",
                    "#        |             BB             |        #",
                    "#        |             BB             |        #",
                    "# P      |             BB       q     |        #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_WebShaft", Cells = new Vector2Int(1, 2), Biome = RoomBiome.Canopy,
                Idea = "spider shaft: plank shelves strung on one rope, an updraft to the first shelf",
                EnemyTypes = new[] { "WeaverSpider", "CaterpillarCrawler" },
                Doors = new[] { (Side.Up, 0, 0, 2), (Side.Left, 0, 1, 0), (Side.Right, 0, 1, 0), (Side.Left, 0, 0, 0), (Side.Right, 0, 0, 1) },
                Chances = new[] { ('w', 1.0f), ('w', 0.6f), ('c', 0.5f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#          +___________#",
                    "#          |           #",
                    "#          |           #",
                    "#          |           #",
                    "#    w     |           #",
                    "#__________+           #",
                    "#          |           #",
                    "#          |           #",
                    "#          |           #",
                    "#          |     w     #",
                    "#          +___________#",
                    "#          |           #",
                    "#          |         AA#",
                    "#          |         AA#",
                    "#   c      |         AA#",
                    "#__________+         AA#",
                    "#          |         AA#",
                    "#          |         AA#",
                    "#          |         AA#",
                    "#          |         AA#",
                    "# P        |         AA#",
                    "========================",
                },
            },
            new Spec
            {
                Name = "Mock_RatDojo", Cells = new Vector2Int(1, 1), Biome = RoomBiome.Canopy,
                Idea = "ronin dojo: drop into a sunken ring with a spike-trap center, rats leap between ledges",
                EnemyTypes = new[] { "RoninRat" },
                Doors = new[] { (Side.Left, 0, 0, 1), (Side.Right, 0, 0, 1), (Side.Up, 0, 0, 1) },
                Chances = new[] { ('r', 0.5f), ('r', 1.0f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#          R           #",
                    "#        ------        #",
                    "#WW                  WW#",
                    "#WWPr              r WW#",
                    "#WWWWWW          WWWWWW#",
                    "#WWWWWW          WWWWWW#",
                    "==========TTTT==========",
                },
            },
            new Spec
            {
                Name = "Mock_ThornGarden", Cells = new Vector2Int(2, 2), Biome = RoomBiome.Canopy,
                Idea = "thorn garden: hop crawler platforms over a thorn floor, ropes to the upper ledges, pogo orbs as a shortcut",
                EnemyTypes = new[] { "CaterpillarCrawler", "CrowBomber" },
                Doors = new[] { (Side.Left, 0, 1, 0), (Side.Right, 1, 1, 0), (Side.Left, 0, 0, 1), (Side.Right, 1, 0, 1), (Side.Up, 0, 0, 0), (Side.Up, 1, 0, 2) },
                Chances = new[] { ('c', 0.5f), ('k', 1.0f), ('c', 1.0f), ('c', 0.7f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#____+_____                          _____+____#",
                    "#    |         O                O         |    #",
                    "#    |                                    |    #",
                    "#    |                                    |    #",
                    "#    |                    c               |    #",
                    "#    |             ____+_____             |    #",
                    "#    |                 |                  |    #",
                    "#    |                 |                  |    #",
                    "#    |                 |                  |    #",
                    "#    |                 |k                 |    #",
                    "#    |                 |                  |    #",
                    "#    |                 |                  |    #",
                    "#    |                 |                  |    #",
                    "#    |                 |                  |    #",
                    "#    |                 |R                 |    #",
                    "#    |               ------               |    #",
                    "#    |        c                  c        |    #",
                    "#    |      -----              -----      |    #",
                    "#    |                                    |    #",
                    "#    |                                    |    #",
                    "#  P |    XXXXXXXXXXXXXXXXXXXXXXXXXXXX    |    #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_TermiteDescent", Cells = new Vector2Int(1, 3), Biome = RoomBiome.TrunkInside,
                Idea = "termite descent: zig-zag landings with bark cover; termites follow you down, ropes lead back up",
                EnemyTypes = new[] { "TermiteSoldier", "SporePuff", "BarkBeetle" },
                Doors = new[] { (Side.Up, 0, 0, 1), (Side.Right, 0, 0, 0), (Side.Left, 0, 1, 1), (Side.Left, 0, 2, 0), (Side.Right, 0, 2, 0), (Side.Down, 0, 2, 2) },
                Chances = new[] { ('e', 1.0f), ('e', 0.7f), ('p', 0.5f), ('b', 0.6f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#              BB      #",
                    "#           P  BB   e  #",
                    "#       __+____________#",
                    "#         |            #",
                    "#         |            #",
                    "#         |            #",
                    "#         |            #",
                    "#         |            #",
                    "#         |            #",
                    "#         |            #",
                    "#         |            #",
                    "#       B |            #",
                    "#  e    B |            #",
                    "#___+__________        #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |        BB        #",
                    "#   |        BB     p  #",
                    "#   |    TTWWWWWWWWWWWW#",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |                  #",
                    "#   |   R   b          #",
                    "========================",
                },
            },
            new Spec
            {
                Name = "Mock_MantisGrove", Cells = new Vector2Int(1, 1), Biome = RoomBiome.Canopy,
                Idea = "mantis grove: leaf perches at three heights where mantises wait; drop onto their heads to break a guard",
                EnemyTypes = new[] { "LeafMantis", "SporePuff", "CaterpillarCrawler" },
                Doors = new[] { (Side.Left, 0, 0, 0), (Side.Right, 0, 0, 0), (Side.Up, 0, 0, 1), (Side.Down, 0, 0, 1) },
                Chances = new[] { ('p', 0.5f), ('m', 1.0f), ('m', 0.5f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                      #",
                    "#                      #",
                    "#                  p   #",
                    "#  ---            ---  #",
                    "#                      #",
                    "#                      #",
                    "#        ------        #",
                    "#                      #",
                    "#                      #",
                    "#     m          m     #",
                    "#   -----      -----   #",
                    "#                      #",
                    "#                      #",
                    "# P        R           #",
                    "========================",
                },
            },
            new Spec
            {
                Name = "Mock_PillbugRamp", Cells = new Vector2Int(2, 1), Biome = RoomBiome.Canopy,
                Idea = "pinball steps: pillbugs roll down a stepped floor and bounce off the far wall; dodge up onto the planks",
                EnemyTypes = new[] { "PillbugRoller", "RoninRat" },
                Doors = new[] { (Side.Left, 0, 0, 1), (Side.Right, 1, 0, 0), (Side.Up, 0, 0, 1), (Side.Up, 1, 0, 2) },
                Chances = new[] { ('r', 0.5f), ('u', 1.0f), ('u', 0.6f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                 r                            #",
                    "#             _________                        #",
                    "#                                              #",
                    "#  P                                           #",
                    "#WWWWWWWWWW                      ____+____     #",
                    "#WWWWWWWWWW    u                     |         #",
                    "#WWWWWWWWWWWWWWWWWWWW                |         #",
                    "#WWWWWWWWWWWWWWWWWWWW                |         #",
                    "#WWWWWWWWWWWWWWWWWWWWWWWWWWWWWW      |  R  u   #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_NestHollow", Cells = new Vector2Int(1, 1), Biome = RoomBiome.Canopy,
                Idea = "wasp hollow: a nest under the central beam; jump-slash it from the side planks while a beetle patrols the floor",
                EnemyTypes = new[] { "WaspNest", "BarkBeetle" },
                Doors = new[] { (Side.Left, 0, 0, 0), (Side.Right, 0, 0, 0), (Side.Up, 0, 0, 0) },
                Chances = new[] { ('n', 1.0f), ('b', 0.6f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#       WWWWWWWW       #",
                    "#       WWWWWWWW       #",
                    "#                      #",
                    "#                      #",
                    "#           n          #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#______          ______#",
                    "#                      #",
                    "# P        R      b    #",
                    "========================",
                },
            },
            new Spec
            {
                Name = "Mock_SporeGallery", Cells = new Vector2Int(2, 1), Biome = RoomBiome.Canopy,
                Idea = "spore gallery: puffs on high perches rain spores; advance from bark cover to cover, hop up to pop them",
                EnemyTypes = new[] { "SporePuff", "RoninRat", "LeafMantis" },
                Doors = new[] { (Side.Left, 0, 0, 0), (Side.Right, 1, 0, 0), (Side.Up, 0, 0, 2), (Side.Up, 1, 0, 1), (Side.Down, 1, 0, 0) },
                Chances = new[] { ('p', 1.0f), ('p', 0.6f), ('m', 0.5f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#             p                            p   #",
                    "#  -----    ------        ------        ------ #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#        BB            BB            BB        #",
                    "# P      BB         R  BB        m   BB        #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_BeetleBridge", Cells = new Vector2Int(2, 1), Biome = RoomBiome.Canopy,
                Idea = "beetle bridge: a long plank bridge over thorns; beetles charge along it, so jump them or climb to the perches",
                EnemyTypes = new[] { "BarkBeetle", "CrowBomber", "WeaverSpider" },
                Doors = new[] { (Side.Left, 0, 0, 1), (Side.Right, 1, 0, 1), (Side.Left, 0, 0, 0), (Side.Right, 1, 0, 0), (Side.Up, 0, 0, 1), (Side.Up, 1, 0, 1) },
                Chances = new[] { ('k', 0.5f), ('b', 1.0f), ('b', 0.5f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                       k                      #",
                    "#                                              #",
                    "#                                              #",
                    "#           ------            ------           #",
                    "#                                              #",
                    "#                                              #",
                    "#                   b   R          b           #",
                    "#____+____________________________________+____#",
                    "#    |                                    |    #",
                    "#    |                                    |    #",
                    "#    |                                    |    #",
                    "# P  |    XXXXXXXXXXXXXXXXXXXXXXXXXXXX    |    #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_TermiteTowers", Cells = new Vector2Int(2, 2), Biome = RoomBiome.Canopy,
                Idea = "termite towers: termites hold two bark towers; climb the ropes and cross the plank bridge under fire, using the middle cover",
                EnemyTypes = new[] { "TermiteSoldier", "LeafMantis", "BarkBeetle" },
                Doors = new[] { (Side.Left, 0, 1, 0), (Side.Right, 1, 1, 0), (Side.Left, 0, 0, 0), (Side.Right, 1, 0, 0), (Side.Up, 0, 0, 1), (Side.Up, 1, 0, 1), (Side.Down, 0, 1, 2) },
                Chances = new[] { ('m', 0.5f), ('e', 1.0f), ('e', 0.7f), ('b', 0.6f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#   m                                          #",
                    "#WWWWWWWW                              WWWWWWWW#",
                    "#                                              #",
                    "#                      BB                      #",
                    "#        |  e          BB          e  |        #",
                    "#        |BBBBBB________________BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#        |BBBBBB                BBBBBB|        #",
                    "#  P     |BBBBBB         R  b   BBBBBB|        #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_RatRooftops", Cells = new Vector2Int(2, 1), Biome = RoomBiome.Canopy,
                Idea = "rooftop chase: broken wood rooftops with mushroom-bounce gaps; rats leap gap to gap",
                EnemyTypes = new[] { "RoninRat", "WeaverSpider", "WaspNest" },
                Doors = new[] { (Side.Left, 0, 0, 1), (Side.Right, 1, 0, 1), (Side.Up, 0, 0, 2), (Side.Up, 1, 0, 1) },
                Chances = new[] { ('r', 0.5f), ('r', 1.0f), ('w', 0.5f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                 r            #",
                    "#              r               WWWWWWW         #",
                    "#           WWWWWWW            WWWWWWW         #",
                    "#  P        WWWWWWW     R      WWWWWWW      w  #",
                    "#WWWWWWWW   WWWWWWW   WWWWWW   WWWWWWW   WWWWWW#",
                    "#WWWWWWWW   WWWWWWW   WWWWWW   WWWWWWW   WWWWWW#",
                    "#WWWWWWWW   WWWWWWW   WWWWWW   WWWWWWW   WWWWWW#",
                    "#WWWWWWWW   WWWWWWW   WWWWWW   WWWWWWW   WWWWWW#",
                    "#WWWWWWWW   WWWWWWW   WWWWWW   WWWWWWW   WWWWWW#",
                    "=========MMM=======MMM======MMM=======MMM=======",
                },
            },
            new Spec
            {
                Name = "Mock_SpiderLattice", Cells = new Vector2Int(2, 2), Biome = RoomBiome.Canopy,
                Idea = "spider lattice: a loose diamond of leaf branches up the middle; spiders leap across it, a nest hangs from the top, ropes on the walls",
                EnemyTypes = new[] { "WeaverSpider", "WaspNest", "CaterpillarCrawler" },
                Doors = new[] { (Side.Left, 0, 1, 0), (Side.Right, 1, 1, 0), (Side.Left, 0, 0, 0), (Side.Right, 1, 0, 0), (Side.Up, 0, 0, 1), (Side.Up, 1, 0, 1), (Side.Down, 1, 1, 0) },
                Chances = new[] { ('n', 0.7f), ('w', 0.6f), ('w', 1.0f), ('c', 0.5f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                       n                      #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                      w                       #",
                    "#                    ------                    #",
                    "#                                              #",
                    "#__+___                                  ___+__#",
                    "#  |           ----          ----           |  #",
                    "#  |                                        |  #",
                    "#  |                                        |  #",
                    "#  |                                        |  #",
                    "#  |    ----                        ----    |  #",
                    "#  |                   w                    |  #",
                    "#  |                 ------                 |  #",
                    "#  |                                        |  #",
                    "#  |         ----              ----         |  #",
                    "#  |                                        |  #",
                    "#  |  c                                     |  #",
                    "#  | ----                              ---- |  #",
                    "#  |                                        |  #",
                    "#  |                                        |  #",
                    "# P|                                        |  #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_BrutePit", Cells = new Vector2Int(2, 2), Biome = RoomBiome.Canopy,
                Idea = "brute pit: a wide floor with two bark stumps to slam the brute into; ropes up to plank tiers when it stampedes",
                EnemyTypes = new[] { "QuillBrute", "PillbugRoller", "CrowBomber" },
                Doors = new[] { (Side.Left, 0, 1, 0), (Side.Right, 1, 1, 0), (Side.Left, 0, 0, 0), (Side.Right, 1, 0, 0), (Side.Up, 0, 0, 1), (Side.Up, 1, 0, 1) },
                Chances = new[] { ('k', 0.5f), ('u', 0.6f), ('q', 1.0f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                       k                      #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#___+____                              ____+___#",
                    "#   |                                      |   #",
                    "#   |                                      |   #",
                    "#   |                   R                  |   #",
                    "#   |             ------------             |   #",
                    "#   |                                      |   #",
                    "#   |                                      |   #",
                    "#   |    u                                 |   #",
                    "#_____+______                      ______+_____#",
                    "#     |                                  |     #",
                    "#     |                                  |     #",
                    "#     |                                  |     #",
                    "#     |                                  |     #",
                    "#     |        BB              BB        |     #",
                    "#     |        BB              BB        |     #",
                    "# P   |        BB       q      BB        |     #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_CrowCliffs", Cells = new Vector2Int(1, 2), Biome = RoomBiome.Canopy,
                Idea = "crow cliffs: drop down wide wood ledges under crow bombs; log stubs zig-zag back up",
                EnemyTypes = new[] { "CrowBomber", "PillbugRoller", "LeafMantis" },
                Doors = new[] { (Side.Up, 0, 0, 1), (Side.Right, 0, 0, 1), (Side.Left, 0, 0, 0), (Side.Left, 0, 1, 0), (Side.Right, 0, 1, 0), (Side.Down, 0, 1, 1) },
                Chances = new[] { ('k', 1.0f), ('m', 0.6f), ('u', 0.6f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#WWWWWWWWWWWWW         #",
                    "#                 L    #",
                    "#                      #",
                    "#     k                #",
                    "#                      #",
                    "#          WWWWWWWWWWWW#",
                    "#    L                 #",
                    "#                      #",
                    "#                      #",
                    "#   m                  #",
                    "#WWWWWWWWWWWW          #",
                    "#                      #",
                    "#                L     #",
                    "#                      #",
                    "#                      #",
                    "#                 u    #",
                    "#          WWWWWWWWWWWW#",
                    "#                      #",
                    "#                      #",
                    "#       L              #",
                    "#                      #",
                    "#                      #",
                    "#   L                  #",
                    "#                      #",
                    "#                      #",
                    "# P              R     #",
                    "========================",
                },
            },
            new Spec
            {
                Name = "Mock_TermiteBunker", Cells = new Vector2Int(1, 1), Biome = RoomBiome.Canopy,
                Idea = "termite bunker: termites on ledges either side, a sunken middle with cover and an escape hole; a pillbug bounces between the walls",
                EnemyTypes = new[] { "TermiteSoldier", "PillbugRoller" },
                Doors = new[] { (Side.Left, 0, 0, 1), (Side.Right, 0, 0, 1), (Side.Up, 0, 0, 0), (Side.Down, 0, 0, 1) },
                Chances = new[] { ('e', 1.0f), ('e', 0.6f), ('u', 0.6f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#          R           #",
                    "# e      ------      e #",
                    "#WWWW              WWWW#",
                    "#WWWW              WWWW#",
                    "#WWWW              WWWW#",
                    "#WWWW   B      B   WWWW#",
                    "#WWWW P B      B u WWWW#",
                    "========================",
                },
            },
            new Spec
            {
                Name = "Mock_WaspChimney", Cells = new Vector2Int(1, 3), Biome = RoomBiome.Canopy,
                Idea = "wasp chimney: a tall climb by updrafts and a rope between ledges; a nest hangs under the middle ledge",
                EnemyTypes = new[] { "WaspNest", "WeaverSpider", "SporePuff" },
                Doors = new[] { (Side.Up, 0, 0, 2), (Side.Left, 0, 0, 1), (Side.Right, 0, 1, 1), (Side.Left, 0, 2, 0), (Side.Right, 0, 2, 0), (Side.Down, 0, 2, 2) },
                Chances = new[] { ('p', 0.5f), ('n', 1.0f), ('w', 0.7f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#    p                 #",
                    "#WWWWWWWWW             #",
                    "#                      #",
                    "#                      #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          AA          #",
                    "#          |           #",
                    "#          |  WWWWWWWWW#",
                    "#          |           #",
                    "#          |           #",
                    "#          |      n    #",
                    "#          |           #",
                    "#          |           #",
                    "#          |           #",
                    "#          |           #",
                    "#          |           #",
                    "#    w     |           #",
                    "#WWWWWWWWW |           #",
                    "#         AA           #",
                    "#         AA           #",
                    "#         AA           #",
                    "#         AA           #",
                    "#         AA           #",
                    "#         AA           #",
                    "#         AA           #",
                    "#         AA           #",
                    "#         AA           #",
                    "#  P      AA  R        #",
                    "========================",
                },
            },
            new Spec
            {
                Name = "Mock_MantisReeds", Cells = new Vector2Int(2, 1), Biome = RoomBiome.Canopy,
                Idea = "reed field: bark stalks of different heights to weave over; mantises hide between them, and a charger rams the stalks",
                EnemyTypes = new[] { "LeafMantis", "QuillBrute", "TermiteSoldier" },
                Doors = new[] { (Side.Left, 0, 0, 0), (Side.Right, 1, 0, 0), (Side.Up, 0, 0, 1), (Side.Up, 1, 0, 1), (Side.Down, 1, 0, 0) },
                Chances = new[] { ('e', 0.6f), ('m', 1.0f), ('q', 0.5f), ('m', 0.5f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                    R                  e      #",
                    "#                 -------             ------   #",
                    "#       ------              -------            #",
                    "#                                              #",
                    "#                                              #",
                    "#          B         B         B               #",
                    "#     B    B         B    B    B         B     #",
                    "#     B    B    B    B    B    B    B    B     #",
                    "# P   B    B  m B    B  q B    B  m B    B     #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_BruteGauntlet", Cells = new Vector2Int(2, 1), Biome = RoomBiome.Canopy,
                Idea = "brute gauntlet: the brute owns the floor lane while a termite snipes from a high shelf; climb the rope to silence it",
                EnemyTypes = new[] { "QuillBrute", "TermiteSoldier", "RoninRat" },
                Doors = new[] { (Side.Left, 0, 0, 0), (Side.Right, 1, 0, 0), (Side.Right, 1, 0, 2), (Side.Up, 0, 0, 1) },
                Chances = new[] { ('e', 1.0f), ('r', 0.5f), ('q', 1.0f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                                              #",
                    "#                                              #",
                    "#                                              #",
                    "#                                |        e    #",
                    "#                                |WWWWWWWWWWWWW#",
                    "#                                |WWWWWWWWWWWWW#",
                    "#                                |             #",
                    "#                                |             #",
                    "#                                |             #",
                    "#         R           r          |             #",
                    "#       ------      ------       |             #",
                    "#                                |             #",
                    "#                                |             #",
                    "# P               q              |             #",
                    "================================================",
                },
            },
            new Spec
            {
                Name = "Mock_SporeSpring", Cells = new Vector2Int(1, 2), Biome = RoomBiome.Canopy,
                Idea = "spore spring: mushroom pads bounce you up four tiers past puff-guarded shelves; a nest hangs under the top shelf",
                EnemyTypes = new[] { "SporePuff", "PillbugRoller", "WaspNest" },
                Doors = new[] { (Side.Left, 0, 1, 0), (Side.Right, 0, 1, 0), (Side.Left, 0, 0, 0), (Side.Right, 0, 0, 0), (Side.Up, 0, 0, 1), (Side.Down, 0, 1, 1) },
                Chances = new[] { ('n', 0.6f), ('p', 0.5f), ('p', 1.0f), ('u', 0.6f) },
                Rows = new[]
                {
                    "^^^^^^^^^^^^^^^^^^^^^^^^",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#          R           #",
                    "#       WWWWWWWW       #",
                    "#                      #",
                    "#                      #",
                    "#           n          #",
                    "#                      #",
                    "#WWWWM            MWWWW#",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#       WMWWWWMW       #",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "#  p               p   #",
                    "#WWWWWM          MWWWWW#",
                    "#                      #",
                    "#                      #",
                    "#                      #",
                    "# P                 u  #",
                    "========M======M========",
                },
            },
        };

        [MenuItem("Raccooninja/Room Tools/Build Mockup Rooms", priority = 4)]
        public static void BuildMenu() => Build(overwrite: false);

        [MenuItem("Raccooninja/Room Tools/Rebuild All Mockup Rooms (overwrites edits)", priority = 5)]
        public static void RebuildMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild mock-up rooms",
                    $"Delete and rebuild every mock-up room in {RoomTools.MockupDir}? Any changes you made to them are lost.",
                    "Rebuild", "Cancel"))
                Build(overwrite: true);
        }

        public static void Build(bool overwrite)
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) StageUtility.GoToMainStage();
            var tiles = RoomTools.EnsureTiles();
            int made = 0;
            foreach (var spec in Specs)
            {
                string path = $"{RoomTools.MockupDir}/{spec.Name}.prefab";
                if (File.Exists(path))
                {
                    if (!overwrite) { Debug.Log($"{spec.Name} already exists (delete it, or use Rebuild All Mockup Rooms)."); continue; }
                    AssetDatabase.DeleteAsset(path);
                }
                if (RoomTools.CreateRoom(spec.Name, spec.Cells, spec.Biome, spec.Idea, default, RoomTools.MockupDir, open: false) == null) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try { Fill(root, spec, tiles); PrefabUtility.SaveAsPrefabAsset(root, path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                var notes = RoomTools.BakeAsset(path);
                Debug.Log($"Built {spec.Name}" + (notes.Count > 0 ? $" ({notes.Count} note(s), see above)." : "."));
                made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Mock-up rooms: built {made}. They're in {RoomTools.MockupDir} and already added to their floors.");
        }

        private static void Fill(GameObject root, Spec spec, Dictionary<string, RoomTile> tiles)
        {
            var hand = root.GetComponent<HandRoom>();
            var template = root.GetComponent<RoomTemplate2>();
            int h = spec.Rows.Length, w = spec.Rows[0].Length;
            foreach (var map in new[] { hand.solid, hand.hazards, hand.decor, hand.lockSpikes, hand.ropes })
                if (map) map.ClearAllTiles();

            Transform points = root.transform.Find("Points");
            int spawnIndex = 0;
            for (int row = 0; row < h; row++)
            for (int x = 0; x < w; x++)
            {
                char c = spec.Rows[row][x];
                int y = h - 1 - row;
                var cell = new Vector3Int(x, y, 0);
                void Paint(Tilemap map, string tile) { if (map) map.SetTile(cell, tiles[tile]); }
                switch (c)
                {
                    case '#': Paint(hand.solid, "Wall"); break;
                    case '=': Paint(hand.solid, "Floor"); break;
                    case '^': Paint(hand.solid, "Ceiling"); break;
                    case 'B': Paint(hand.solid, "Bark"); break;
                    case 'W': Paint(hand.solid, "Wood"); break;
                    case 'L': Paint(hand.solid, "LogEnd"); break;
                    case '-': Paint(hand.solid, "Platform"); break;
                    case 'M': Paint(hand.solid, "Mushroom"); break;
                    case '_': Paint(hand.solid, "Plank"); break;
                    case '+': Paint(hand.solid, "Plank"); Paint(hand.ropes, "Rope"); break;
                    case '|': Paint(hand.ropes, "Rope"); break;
                    case 'O': Paint(hand.solid, "PogoOrb"); break;
                    case 'T': Paint(hand.solid, "SpikeTrap"); break;
                    case 'X': Paint(hand.hazards, "Thorns"); break;
                    case '~': Paint(hand.hazards, "Sap"); break;
                    case 'A': Paint(hand.hazards, "WindUp"); break;
                    case 'V': Paint(hand.hazards, "WindDown"); break;
                    case '<': Paint(hand.hazards, "WindLeft"); break;
                    case '>': Paint(hand.hazards, "WindRight"); break;
                    case '!': Paint(hand.lockSpikes, "LockSpikes"); break;
                    case 'P': if (template.playerSpawn) template.playerSpawn.localPosition = new Vector3(x + 0.5f, y + 1f, 0f); break;
                    case 'R': if (template.rewardSpawn) template.rewardSpawn.localPosition = new Vector3(x + 0.5f, y + 1.2f, 0f); break;
                    default:
                        if (!EnemyLetters.TryGetValue(c, out string enemy)) break;
                        var go = new GameObject($"EnemySpawn_{++spawnIndex}_{enemy}");
                        go.transform.SetParent(points, false);
                        bool air = c == 'k' || c == 'n';
                        go.transform.localPosition = new Vector3(x + 0.5f, air ? y + 0.5f : y, 0f); // walkers: feet on the surface
                        var marker = go.AddComponent<EnemySpawnMarker>();
                        marker.enemy = LoadEnemy(enemy);
                        marker.chance = ChanceFor(spec, c, spawnIndex);
                        break;
                }
            }

            foreach (var m in hand.doorMarkers.Where(m => m))
                m.isDoor = spec.Doors.Any(d => d.side == m.side && d.cx == m.cell.x && d.cy == m.cell.y && d.slot == m.slot);

            template.enemyTypes = spec.EnemyTypes.Select(LoadEnemy).Where(p => p != null).ToList();
        }

        /// <summary>The chance listed for the n-th marker of this letter (markers are read top row first).</summary>
        private static float ChanceFor(Spec spec, char letter, int spawnIndex) =>
            spawnIndex - 1 < spec.Chances.Length ? spec.Chances[spawnIndex - 1].chance : 1f;

        private static GameObject LoadEnemy(string id)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyPrefabDir}/Enemy_{id}.prefab");
            if (prefab == null) Debug.LogWarning($"Enemy_{id} not found: run Raccooninja ▸ Build Enemies first, then delete and rebuild this mock-up.");
            return prefab;
        }
    }
}
