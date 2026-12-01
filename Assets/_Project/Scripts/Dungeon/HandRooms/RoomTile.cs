using UnityEngine;
using UnityEngine.Tilemaps;

namespace Raccooninja
{
    /// <summary>What a painted tile becomes when a hand-made room is baked.</summary>
    public enum TileKind
    {
        Solid,     // full block: walls, floors, ledges (Ground)
        Platform,  // top half of the cell (Ground), drawn as a thin leaf platform
        Thorns,    // bottom half, hurts (Hazard)
        Sap,       // bottom of the cell, slows you (SapSurface)
        Mushroom,  // full block that bounces you (BouncePad)
        PogoOrb,   // not solid: in the air, touch it and press Jump to spring off (PogoOrb), or down-slash it (Pogoable). One per tile.
        Rope,      // climbable (hold Up to grab); a column of rope tiles becomes one rope
        OneWay,    // jump-through plank: solid only from above, Down drops through (top half of the cell)
        WindUp,    // air currents (not solid): lift you / push you down / push you sideways
        WindDown,
        WindLeft,
        WindRight,
        SpikeTrap, // solid floor block; step on it and spikes shoot up a second later
        StairUp,   // jump-through ramp rising to the right along the cell's diagonal (OneWaySlope); Down drops through
        StairDown, // the same, rising to the left
        RampUp,    // solid ramp (Dec 2026): a full wedge under the cell's diagonal, rising to the right; walk it like a stair,
                   // but you can't jump up through it or drop through it (leafy and bark art, same kind)
        RampDown,  // the same, rising to the left
        CrumbleBark,   // Dec 2026: solid until you stand on it; shakes, falls away, grows back (CrumbleBlock)
        FlipLeaf,      // Dec 2026: leaf platform (top half); a slash or pogo flips it edge-on for a while (FlipLeaf)
        ConveyorLeft,  // Dec 2026: solid sap floor that carries you (and walkers) left / right (Conveyor)
        ConveyorRight,
        ThornBud,      // Dec 2026: hurts to touch, pogo off it; withers after 3 pogos, grows back (ThornBud). One per tile.
        // (append new kinds at the end: tile assets store these as numbers)
    }

    /// <summary>A paintable room tile. Painting is visual; "Bake &amp; Validate" turns tiles into colliders.</summary>
    [CreateAssetMenu(menuName = "Raccooninja/Room Tile", fileName = "RoomTile_")]
    public class RoomTile : Tile
    {
        public TileKind kind;
    }
}
