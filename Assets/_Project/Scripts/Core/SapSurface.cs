using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Sticky sap (Hollow Trunk). A trigger area that slows the player's running and weakens their
    /// jump while they stand in it. Pushes players to stay airborne or fight from platforms.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class SapSurface : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 1f)] private float speedMultiplier = 0.45f;
        [Tooltip("Jump speed multiplier. Height scales with the square, so 0.75 ≈ 56% height.")]
        [SerializeField, Range(0.1f, 1f)] private float jumpMultiplier = 0.75f;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerStay2D(Collider2D other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player) player.ApplySurface(speedMultiplier, jumpMultiplier);
        }
    }
}
