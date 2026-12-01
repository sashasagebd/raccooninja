using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// An area enemies navigate in (a room, or a sandbox pen). Builds a NavGraph from the solid Ground colliders
    /// inside its bounds (clipped to them, so enemies never path outside), rebuilt lazily when marked dirty
    /// (e.g. when a room's doors open/close).
    /// </summary>
    public class NavArea : MonoBehaviour
    {
        [SerializeField] private Rect bounds = new(0, 0, 24, 16);

        private static readonly List<NavArea> all = new();
        private NavGraph graph;
        private bool dirty = true;
        private readonly List<Collider2D> overlap = new();
        /// <summary>Solid boxes from the last rebuild (no jump-through platforms): what flyers path around.</summary>
        private readonly List<(float x0, float y0, float x1, float y1)> flySolids = new();
        private readonly Dictionary<int, FlyGrid> flyGrids = new();

        public Rect Bounds
        {
            get => bounds;
            set { bounds = value; dirty = true; }
        }

        public NavGraph Graph
        {
            get
            {
                if (dirty || graph == null) Rebuild();
                return graph;
            }
        }

        public void MarkDirty() => dirty = true;

        /// <summary>The flyer grid for a body of this radius (cached per quarter tile; rebuilt with the area).</summary>
        public FlyGrid FlyGridFor(float radius)
        {
            if (dirty || graph == null) Rebuild();
            int key = Mathf.Max(1, Mathf.CeilToInt(radius * 4f));
            if (!flyGrids.TryGetValue(key, out FlyGrid g))
            {
                g = FlyGrid.Build(bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax, flySolids, key / 4f);
                flyGrids[key] = g;
            }
            return g;
        }

        /// <summary>The area containing a world point (for enemies that aren't children of a room).</summary>
        public static NavArea Find(Vector2 p)
        {
            foreach (var a in all) if (a && a.bounds.Contains(p)) return a;
            return null;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Rebuild()
        {
            dirty = false;
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = LayerMask.GetMask("Ground") };
            Physics2D.OverlapBox(bounds.center, bounds.size, 0f, filter, overlap);
            var solids = new List<NavBox>();
            flySolids.Clear();
            flyGrids.Clear();
            foreach (var c in overlap)
            {
                if (!c || c.isTrigger || !c.enabled) continue;
                Bounds b = c.bounds;
                // clip to the area
                float x0 = Mathf.Max(b.min.x, bounds.xMin), x1 = Mathf.Min(b.max.x, bounds.xMax);
                float y0 = Mathf.Max(b.min.y, bounds.yMin), y1 = Mathf.Min(b.max.y, bounds.yMax);
                // jump-through planks: the jump planner lets arcs rise through them, and enemies can drop through them
                bool oneWay = c.usedByEffector && c.TryGetComponent(out PlatformEffector2D eff) && eff.useOneWay;
                if (x1 - x0 > 0.01f && y1 - y0 > 0.01f)
                {
                    solids.Add(new NavBox(x0, y0, x1, y1, oneWay));
                    if (!oneWay) flySolids.Add((x0, y0, x1, y1)); // flyers pass through jump-through platforms
                }
            }
            // stair ramps (Slope layer): walk edges between the surfaces at their two ends
            var ramps = new List<NavRamp>();
            int slopeLayer = LayerMask.NameToLayer("Slope");
            if (slopeLayer >= 0)
            {
                var slopeFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = 1 << slopeLayer };
                Physics2D.OverlapBox(bounds.center, bounds.size, 0f, slopeFilter, overlap);
                foreach (var c in overlap)
                {
                    if (!c || !c.enabled || !c.TryGetComponent(out OneWaySlope ramp)) continue;
                    Vector2 a = ramp.WorldFrom, b = ramp.WorldTo;
                    if (bounds.Contains(a) && bounds.Contains(b)) ramps.Add(new NavRamp(a.x, a.y, b.x, b.y));
                }
            }
            graph = NavGraph.Build(solids, bounds.yMax - 1.5f, ramps);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.25f);
            Gizmos.DrawWireCube(bounds.center, bounds.size);
            if (graph == null) return;
            Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.9f);
            foreach (var s in graph.Surfaces)
                Gizmos.DrawLine(new Vector3(s.xMin, s.y), new Vector3(s.xMax, s.y));
            foreach (var e in graph.Edges)
            {
                var a = new Vector3(e.TakeoffX, graph.Surfaces[e.From].y + 0.2f);
                var b = new Vector3(e.LandingX, graph.Surfaces[e.To].y + 0.2f);
                Gizmos.color = e.Kind == NavEdgeKind.Drop ? new Color(0.4f, 0.7f, 1f, 0.6f) : new Color(1f, 0.9f, 0.3f, 0.6f);
                Gizmos.DrawLine(a, b);
            }
        }
    }
}
