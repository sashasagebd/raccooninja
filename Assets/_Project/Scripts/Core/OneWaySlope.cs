using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A jump-through ramp (Stair tiles, Nov 30): an edge collider on the "Slope" layer with a one-way PlatformEffector2D.
    /// You walk up and down it (the controller follows its angle and doesn't slide while standing), jump up through it
    /// from below, and Down drops you through, like a plank. Enemies walk them too (Nov 30): they follow the slope
    /// (EnemyBase.FollowSlope), charges and rolls carry up and down them, and the nav graph links the surfaces at a
    /// ramp's two ends (NavGraph ramp edges).
    /// Solid ramps (Ramp tiles, Dec 2026) use it too: a closed wedge outline with no effector, so they're walked the same
    /// way but can't be jumped up through or dropped through.
    /// </summary>
    [RequireComponent(typeof(EdgeCollider2D))]
    public class OneWaySlope : MonoBehaviour
    {
        /// <summary>Lower-left and right ends in local space (set by the bake).</summary>
        public Vector2 from, to;

        public Vector2 WorldFrom => transform.TransformPoint(from);
        public Vector2 WorldTo => transform.TransformPoint(to);

        private void Awake()
        {
            // ramps baked before enemies used them only let the player collide: let enemies on too
            if (TryGetComponent(out PlatformEffector2D eff)) eff.colliderMask |= LayerMask.GetMask("Enemy");
        }

        /// <summary>Rise per unit of x (+1 = up to the right at 45°, −1 = down to the right).</summary>
        public float Gradient
        {
            get
            {
                Vector2 a = WorldFrom, b = WorldTo;
                return Mathf.Abs(b.x - a.x) < 0.001f ? 0f : (b.y - a.y) / (b.x - a.x);
            }
        }

        public bool SpansX(float x, float pad = 0f)
        {
            Vector2 a = WorldFrom, b = WorldTo;
            return x >= Mathf.Min(a.x, b.x) - pad && x <= Mathf.Max(a.x, b.x) + pad;
        }

        /// <summary>The ramp's surface height at x (clamped to its ends).</summary>
        public float SurfaceY(float x)
        {
            Vector2 a = WorldFrom, b = WorldTo;
            if (Mathf.Abs(b.x - a.x) < 0.001f) return Mathf.Max(a.y, b.y);
            float t = Mathf.Clamp01((x - a.x) / (b.x - a.x));
            return Mathf.Lerp(a.y, b.y, t);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.75f, 0.4f, 0.8f);
            Gizmos.DrawLine(WorldFrom, WorldTo);
        }
    }
}
