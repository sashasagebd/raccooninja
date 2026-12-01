using System;

namespace Raccooninja
{
    /// <summary>
    /// What a gated door needs to be reached (any one of the set). A gated door has reachable = false and needs != None:
    /// the generator only leads secret rooms through it (never the main path or a required room). Skill = clever base-kit
    /// tricks (enemy / thorn pogos, dash-jumps) the reach checker can't prove. Serialized: only append new values.
    /// </summary>
    [Flags]
    public enum MoveNeed
    {
        None = 0,
        Skill = 1,
        DoubleJump = 2,
        WallClimb = 4,   // Wall Runner's Wraps or Wall Cling Claws
        AirDash = 8,
        Glide = 16,
    }

    public static class MoveNeeds
    {
        /// <summary>"Reachable with items" (the HandRoom checkbox): any ability or a clever pogo.</summary>
        public const MoveNeed AnyItem = MoveNeed.Skill | MoveNeed.DoubleJump | MoveNeed.WallClimb | MoveNeed.AirDash | MoveNeed.Glide;
    }
}
