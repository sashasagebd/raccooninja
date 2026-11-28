using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CATERPILLAR CRAWLER (Canopy). Slowly patrols a platform, turning at edges and walls. No attack:
    /// it only hurts on contact. Teaches the pogo (hit it from above with a down-slash).
    /// </summary>
    public class EnemyCrawler : EnemyBase
    {
        [Header("Crawler")]
        [SerializeField] private float speed = 1.6f;
        [Tooltip("How far ahead to check for a ledge.")]
        [SerializeField] private float edgeCheckAhead = 0.8f;

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (!GroundAhead(edgeCheckAhead) || WallAhead(0.9f)) Face(-facing);
            v.x = facing * speed;
            return v;
        }
    }
}
