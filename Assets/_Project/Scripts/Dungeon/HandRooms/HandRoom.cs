using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Raccooninja
{
    /// <summary>Which floors a hand-made room is used on.</summary>
    public enum RoomBiome { Canopy, TrunkInside, TrunkOutcrop, Roots } // (append only: serialized)

    /// <summary>
    /// Marks a hand-painted room (made with Raccooninja ▸ Room Tools ▸ New V2 Room). Holds the paint layers and door
    /// markers; "Bake &amp; Validate" turns them into the colliders, blockers and door list the generator uses.
    /// </summary>
    [RequireComponent(typeof(RoomTemplate2))]
    public class HandRoom : MonoBehaviour
    {
        public RoomBiome biome = RoomBiome.Canopy;
        [Tooltip("Paint walls, floors, platforms and mushrooms here.")]
        public Tilemap solid;
        [Tooltip("Paint thorns and sap here.")]
        public Tilemap hazards;
        [Tooltip("Paint anything purely visual here (no collision).")]
        public Tilemap decor;
        [Tooltip("Spikes that pop up when the room locks for a fight and retract once it's cleared. Paint anywhere, even in doorways.")]
        public Tilemap lockSpikes;
        [Tooltip("Ropes. Their own layer, so a rope can run through planks, floors or platforms.")]
        public Tilemap ropes;
        public List<DoorMarker> doorMarkers = new();
        [Tooltip("Set by Bake & Validate; cleared when you change doors.")]
        public bool baked;
        [Tooltip("Kept in the project but not used on any floor (taken out of the rotation without deleting it).")]
        public bool shelved;
        [Tooltip("Blue design-guide overlays in the Scene view (drop lanes under ceiling doors, keep-clear over floor holes).")]
        public bool showGuides = true;
    }
}
