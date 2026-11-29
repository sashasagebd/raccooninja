using UnityEngine;

namespace Raccooninja
{
    /// <summary>A rope (or vine) the player can climb: hold Up while touching it. Made by baking Rope tiles.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Climbable : MonoBehaviour
    {
        private Collider2D col;

        public Collider2D Collider => col ? col : col = GetComponent<Collider2D>();
        public float X => Collider.bounds.center.x;
        public float Top => Collider.bounds.max.y;
        public float Bottom => Collider.bounds.min.y;
    }
}
