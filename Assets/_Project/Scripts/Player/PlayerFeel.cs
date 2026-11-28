using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Squash & stretch on the player's sprite: stretch on jumps/pogos/dashes, squash on landing
    /// (harder landings squash more). Purely visual; it never touches physics.
    /// Scales from the feet, so landing squash looks grounded instead of floating.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerFeel : MonoBehaviour
    {
        [Tooltip("The sprite root ('Visual' child). Its children are moved under a feet-level pivot at startup.")]
        [SerializeField] private Transform visual;
        [Tooltip("Local Y of the feet relative to the player's center.")]
        [SerializeField] private float feetOffset = -0.75f;

        [Header("Shapes (x = width, y = height)")]
        [SerializeField] private Vector2 jumpStretch = new(0.75f, 1.3f);
        [SerializeField] private Vector2 landSquash = new(1.35f, 0.7f);
        [SerializeField] private Vector2 dashStretch = new(1.35f, 0.78f);

        [Header("Tuning")]
        [Tooltip("Fall speed below which landings don't squash at all.")]
        [SerializeField] private float landMinFallSpeed = 5f;
        [Tooltip("Fall speed for a full-strength squash.")]
        [SerializeField] private float landFullFallSpeed = 20f;
        [Tooltip("A sudden upward velocity change this big in the air counts as a jump (air jump, pogo).")]
        [SerializeField] private float airLaunchThreshold = 8f;
        [Tooltip("How fast the shape springs back to normal.")]
        [SerializeField] private float returnSpeed = 14f;

        [Header("Invulnerability look")]
        [Tooltip("Tint while dashing with Shadow Dash (invulnerable).")]
        [SerializeField] private Color shadowDashTint = new(0.55f, 0.45f, 0.95f, 0.55f);
        [Tooltip("Other i-frames (after a hit, parry, dash grace) blink the sprite.")]
        [SerializeField] private float iFrameBlinkRate = 14f;

        private PlayerController controller;
        private Health health;
        private SpriteRenderer[] art;
        private Transform pivot;
        private Vector2 shape = Vector2.one;
        private bool wasGrounded = true;
        private bool wasDashing;
        private float lastVy;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<Health>();
            if (visual == null) visual = transform.Find("Visual");
            if (visual == null)
            {
                enabled = false;
                return;
            }

            pivot = new GameObject("SquashPivot").transform;
            pivot.SetParent(visual, false);
            pivot.localPosition = new Vector3(0f, feetOffset, 0f);
            for (int i = visual.childCount - 1; i >= 0; i--)
            {
                Transform child = visual.GetChild(i);
                if (child != pivot) child.SetParent(pivot, true);
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime; // freezes during hit-stop, which holds the pose
            bool grounded = controller.IsGrounded;
            float vy = controller.Velocity.y;

            if (grounded && !wasGrounded)
            {
                float t = Mathf.InverseLerp(landMinFallSpeed, landFullFallSpeed, -lastVy);
                if (t > 0f) shape = Vector2.Lerp(Vector2.one, landSquash, Mathf.Lerp(0.4f, 1f, t));
            }
            else if (!grounded && wasGrounded && vy > 1f)
            {
                shape = jumpStretch;
            }
            else if (!grounded && vy - lastVy > airLaunchThreshold)
            {
                shape = jumpStretch; // air jump or pogo
            }

            if (controller.IsDashing && !wasDashing) shape = dashStretch;

            shape = Vector2.Lerp(shape, Vector2.one, 1f - Mathf.Exp(-returnSpeed * dt));
            pivot.localScale = new Vector3(shape.x, shape.y, 1f);

            wasGrounded = grounded;
            wasDashing = controller.IsDashing;
            lastVy = vy;
            UpdateInvulnerabilityLook();
        }

        /// <summary>Shadow-colored while Shadow Dashing; blinking during any other i-frames.</summary>
        private void UpdateInvulnerabilityLook()
        {
            if (art == null || art.Length == 0)
            {
                Transform artRoot = FindChild(visual, "Art");
                art = artRoot ? artRoot.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
                if (art.Length == 0) return;
            }
            Color c = Color.white;
            if (health && !health.IsDead)
            {
                if (controller.IsShadowDashing) c = shadowDashTint;
                else if (health.HasIFrames && Mathf.Repeat(Time.time * iFrameBlinkRate, 1f) < 0.5f) c = new Color(1f, 1f, 1f, 0.35f);
            }
            foreach (var sr in art) if (sr) sr.color = c;
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name == name) return child;
                Transform found = FindChild(child, name);
                if (found) return found;
            }
            return null;
        }
    }
}
