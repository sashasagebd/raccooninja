using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Raccooninja
{
    /// <summary>Where an enemy type likes to start.</summary>
    public enum SpawnSpot { Anywhere, Floor, Platform, Air }

    /// <summary>
    /// Picks enemy spawn positions from a room's real walkable surfaces (the AI's NavGraph), so enemies fill the
    /// whole room instead of lining up on the floor:
    /// <list type="bullet">
    /// <item>each enemy type has a preference (Caterpillar → platforms, Beetle → long floor lanes, Crow → mid-air,
    ///   Spore Puff → platforms, others anywhere, leaning toward platforms);</item>
    /// <item>spots spread out: each pick maximizes distance to the ones already taken and favors new heights;</item>
    /// <item>never near the player (they just walked in), open side doors, or under ceiling openings (drop lanes).</item>
    /// </list>
    /// Pure logic (no physics), so it can be tested outside Unity; Room supplies the surfaces and blocked zones.
    /// </summary>
    public class SpawnPlanner
    {
        public struct Surface
        {
            public float xMin, xMax, y;
            public float Width => xMax - xMin;
        }

        public struct Spot
        {
            public Vector2 Position;   // feet position (on the surface), or the air point for flyers
            public float SurfaceWidth;
            public bool OnFloor;
            public bool InAir;
        }

        public float MinPlayerDistance = 7f;
        public float MinDoorDistance = 5f;
        public float SpotSpacing = 3f;          // samples along a surface
        public float MinSpotSeparation = 2.5f;  // two enemies never start closer than this
        public float AirHeight = 4f;            // flyers start this far above a surface
        public float CeilingMargin = 2.5f;

        private readonly List<Spot> spots = new();
        private readonly List<Vector2> taken = new();
        private readonly Random rng;

        /// <param name="surfaces">Walkable tops in the room (world space).</param>
        /// <param name="roomBounds">The room's world rect.</param>
        /// <param name="doorCenters">Open side-door centers (world).</param>
        /// <param name="dropLanes">Rects under open ceiling doors (world): no spawns inside.</param>
        /// <param name="isBlocked">Extra test per spot (hazards, bounce pads, solid at an air point). May be null.</param>
        public SpawnPlanner(IEnumerable<Surface> surfaces, Rect roomBounds, Vector2 player,
                            IList<Vector2> doorCenters, IList<Rect> dropLanes, System.Func<Vector2, bool, bool> isBlocked, Random rng)
        {
            this.rng = rng;
            float floorY = float.MaxValue;
            var list = new List<Surface>(surfaces);
            foreach (var s in list) floorY = Mathf.Min(floorY, s.y);

            foreach (var s in list)
            {
                if (s.Width < 2f || s.y > roomBounds.yMax - CeilingMargin || s.y < roomBounds.yMin - 0.01f) continue;
                bool onFloor = s.y < floorY + 0.5f;
                // sample along the surface, keeping 1 unit from each edge
                float a = s.xMin + 1f, b = s.xMax - 1f;
                int n = Mathf.Max(1, Mathf.FloorToInt((b - a) / SpotSpacing) + 1);
                for (int i = 0; i < n; i++)
                {
                    float x = n == 1 ? (a + b) * 0.5f : Mathf.Lerp(a, b, i / (float)(n - 1));
                    AddIfValid(new Vector2(x, s.y), s.Width, onFloor, false);
                    // a flyer's point above it
                    float airY = Mathf.Min(s.y + AirHeight, roomBounds.yMax - CeilingMargin);
                    if (airY > s.y + 2f) AddIfValid(new Vector2(x, airY), s.Width, false, true);
                }
            }

            void AddIfValid(Vector2 p, float width, bool onFloor, bool air)
            {
                if (Vector2.Distance(p, player) < MinPlayerDistance) return;
                foreach (var d in doorCenters) if (Vector2.Distance(p, d) < MinDoorDistance) return;
                foreach (var lane in dropLanes) if (lane.Contains(p) || lane.Contains(p + Vector2.up * 0.5f)) return;
                if (isBlocked != null && isBlocked(p, air)) return;
                spots.Add(new Spot { Position = p, SurfaceWidth = width, OnFloor = onFloor, InAir = air });
            }
        }

        public int SpotCount => spots.Count;

        /// <summary>Mark a position as occupied (e.g. an enemy still alive when a second wave arrives).</summary>
        public void Reserve(Vector2 p) => taken.Add(p);

        /// <summary>Best free spot for this enemy type, or null if the room has none left.</summary>
        /// <param name="fits">Optional extra test per spot for this enemy (e.g. headroom for tall bodies).</param>
        public Spot? Take(SpawnSpot preference, float minWidth, System.Func<Spot, bool> fits = null)
        {
            Spot? best = null;
            float bestScore = float.MinValue;
            // Strict preference first; if nothing fits, relax (any ground spot wide enough, then anything).
            for (int pass = 0; pass < 3 && best == null; pass++)
            {
                foreach (var s in spots)
                {
                    if (!Free(s.Position)) continue;
                    if (!Fits(s, preference, minWidth, pass)) continue;
                    if (fits != null && !fits(s)) continue;
                    float score = Score(s, preference);
                    if (score > bestScore) { bestScore = score; best = s; }
                }
            }
            if (best is Spot chosen) taken.Add(chosen.Position);
            return best;
        }

        private bool Free(Vector2 p)
        {
            foreach (var t in taken) if (Vector2.Distance(p, t) < MinSpotSeparation) return false;
            return true;
        }

        private static bool Fits(Spot s, SpawnSpot pref, float minWidth, int pass)
        {
            if (pass == 2) return pref == SpawnSpot.Air || !s.InAir; // last resort: anywhere free (walkers stay grounded)
            bool wantsAir = pref == SpawnSpot.Air;
            if (s.InAir != wantsAir) return pass == 1 && !s.InAir;   // relaxed: a ground spot for a flyer is fine
            if (s.InAir) return true;
            if (s.SurfaceWidth < minWidth) return false;
            if (pass == 1) return true;                              // relaxed: floor or platform
            return pref switch
            {
                SpawnSpot.Floor => s.OnFloor,
                SpawnSpot.Platform => !s.OnFloor,
                _ => true,
            };
        }

        private float Score(Spot s, SpawnSpot pref)
        {
            // Spread out: distance to the nearest enemy already placed (capped, so huge rooms don't over-favor corners).
            float nearest = 14f;
            bool newHeight = true;
            foreach (var t in taken)
            {
                nearest = Mathf.Min(nearest, Vector2.Distance(s.Position, t));
                if (Mathf.Abs(t.y - s.Position.y) < 2f) newHeight = false;
            }
            float score = nearest;
            if (newHeight) score += 3f;                               // fill different levels of the room
            if (pref == SpawnSpot.Anywhere && !s.OnFloor && !s.InAir) score += 2f; // lean off the floor
            return score + (float)rng.NextDouble() * 3f;             // variety between rooms
        }
    }
}
