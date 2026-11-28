using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Authoring component on a room prefab root. Build the room with its bottom-left corner at the
    /// prefab origin, with openings at the standard positions (see Docs/GameDesign.md §5), and a
    /// blocker object filling each opening. The generator toggles blockers per connection and while
    /// the room is locked for combat.
    /// </summary>
    public class RoomTemplate : MonoBehaviour
    {
        [Tooltip("Which room types may use this layout.")]
        public RoomTypeMask allowedTypes = RoomTypeMask.All;
        [Tooltip("Sides that have an opening. Leave a side out for rooms that are solid there.")]
        public Side supportedSides = Side.All;
        [Tooltip("Relative pick weight among valid templates.")]
        [Min(0.01f)] public float weight = 1f;

        [Header("Blockers (fill each opening)")]
        public GameObject blockerUp;
        public GameObject blockerDown;
        public GameObject blockerLeft;
        public GameObject blockerRight;

        [Header("Points")]
        public Transform playerSpawn;
        public Transform rewardSpawn;
        public Transform[] enemySpawnPoints = Array.Empty<Transform>();

        public bool Allows(RoomType type) =>
            (allowedTypes & (RoomTypeMask)(1 << (int)(type == RoomType.Bath ? RoomType.Shop : type))) != 0;
        public bool Supports(Side required) => (supportedSides & required) == required;

        public GameObject Blocker(Side s) => s switch
        {
            Side.Up => blockerUp,
            Side.Down => blockerDown,
            Side.Left => blockerLeft,
            Side.Right => blockerRight,
            _ => null,
        };
    }
}
