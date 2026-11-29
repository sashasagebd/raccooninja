using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Mushroom cap (Hollow Trunk). Landing on top launches the player upward like a pogo and
    /// refreshes air jumps (not the dash). Gives vertical options to players without movement upgrades.
    /// Use a solid (non-trigger) collider on the Ground layer.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BouncePad : MonoBehaviour
    {
        [SerializeField] private float launchVelocity = 18f;
        [Tooltip("How far below the pad's top the player's feet may be and still count as landing on it.")]
        [SerializeField] private float topTolerance = 0.15f;
        [SerializeField] private float squashTime = 0.15f;
        [Tooltip("Walking enemies are bounced too, drifting this fast toward the player (gets them out of pits).")]
        [SerializeField] private float enemySideSpeed = 5f;

        private Collider2D col;
        private Vector3 baseScale;
        private float squashUntil;

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            baseScale = transform.localScale;
        }

        private void OnCollisionEnter2D(Collision2D collision) => TryBounce(collision);
        private void OnCollisionStay2D(Collision2D collision) => TryBounce(collision);

        private void TryBounce(Collision2D collision)
        {
            if (collision.collider.bounds.min.y < col.bounds.max.y - topTolerance) return; // hit from the side/below
            var player = collision.collider.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                if (player.Velocity.y > 0.1f) return;
                player.Pogo(launchVelocity);
                squashUntil = Time.time + squashTime;
                return;
            }
            // Walking enemies bounce too (toward the player), so one knocked into a mushroom pit isn't stuck there.
            var enemy = collision.collider.GetComponentInParent<EnemyBase>();
            if (enemy == null || !collision.rigidbody || collision.rigidbody.linearVelocity.y > 0.1f) return;
            if (!target) target = FindAnyObjectByType<PlayerController>();
            float dir = target ? Mathf.Sign(target.transform.position.x - enemy.transform.position.x) : 1f;
            enemy.Launch(new Vector2(dir * enemySideSpeed, launchVelocity));
            squashUntil = Time.time + squashTime;
        }

        private static PlayerController target;

        private void Update()
        {
            // Little squash so the bounce reads visually.
            float t = squashUntil > Time.time ? (squashUntil - Time.time) / squashTime : 0f;
            transform.localScale = new Vector3(baseScale.x * (1f + 0.2f * t), baseScale.y * (1f - 0.3f * t), baseScale.z);
        }
    }
}
