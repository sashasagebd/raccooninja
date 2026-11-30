using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A jump-through ramp (Stair tiles, Nov 30): an edge collider on the "Slope" layer with a one-way PlatformEffector2D.
    /// You walk up and down it (the controller follows its angle and doesn't slide while standing), jump up through it
    /// from below, and Down drops you through, like a plank. Enemies ignore ramps for now (their layer doesn't collide
    /// with Slope and the nav graph is built from Ground only), so put them where enemies don't need them.
    /// </summary>
    [RequireComponent(typeof(EdgeCollider2D))]
    public class OneWaySlope : MonoBehaviour
    {
        /// <summary>Lower-left and right ends in local space (set by the bake).</summary>
        public Vector2 from, to;

        public Vector2 WorldFrom => transform.TransformPoint(from);
        public Vector2 WorldTo => transform.TransformPoint(to);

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
