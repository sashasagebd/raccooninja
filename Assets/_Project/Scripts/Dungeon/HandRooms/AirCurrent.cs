using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A wind area (made by baking Wind tiles): up-currents lift the player, down-currents push them down, side
    /// currents push them sideways. The player's controller reads it each physics step (see PlayerController.ApplyWind).
    /// Shows drifting streaks so you can see which way it blows.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class AirCurrent : MonoBehaviour
    {
        [Tooltip("Direction the wind blows.")]
        public Vector2 direction = Vector2.up;
        [Tooltip("Up-currents: the rising speed they carry you toward. Down: falling speed. Sides: added to your run speed.")]
        public float speed = 9f;

        private BoxCollider2D box;
        private readonly List<SpriteRenderer> streaks = new();
        private float spawnAt;

        public Bounds Area => (box ? box : box = GetComponent<BoxCollider2D>()).bounds;

        private void Update()
        {
            if (!EnemyBase.IsOnScreen(transform.position, 0.6f)) return;
            Bounds b = Area;
            // spawn streaks at the upwind edge; they drift across and fade at the far side
            if (Time.time >= spawnAt && streaks.Count < Mathf.Clamp((int)(b.size.x * b.size.y / 3f), 3, 24))
            {
                spawnAt = Time.time + 0.08f;
                var go = new GameObject("Streak");
                go.transform.SetParent(transform, true);
                Vector2 d = direction.normalized;
                Vector2 start = (Vector2)b.center - Vector2.Scale(d, b.extents) +
                                Vector2.Scale(new Vector2(Mathf.Abs(d.y), Mathf.Abs(d.x)),
                                              new Vector2(Random.Range(-b.extents.x, b.extents.x), Random.Range(-b.extents.y, b.extents.y)));
                go.transform.position = start;
                go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                go.transform.localScale = new Vector3(0.9f, 0.08f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.Square;
                sr.sortingOrder = 8;
                sr.color = new Color(0.85f, 0.95f, 1f, 0f);
                streaks.Add(sr);
            }
            for (int i = streaks.Count - 1; i >= 0; i--)
            {
                var sr = streaks[i];
                if (sr == null) { streaks.RemoveAt(i); continue; }
                sr.transform.position += (Vector3)(direction.normalized * (speed * 1.2f * Time.deltaTime));
                Vector3 p = sr.transform.position;
                bool inside = b.Contains(new Vector3(p.x, p.y, b.center.z));
                float a = sr.color.a;
                a = inside ? Mathf.MoveTowards(a, 0.45f, Time.deltaTime * 3f) : Mathf.MoveTowards(a, 0f, Time.deltaTime * 6f);
                sr.color = new Color(0.85f, 0.95f, 1f, a);
                if (!inside && a <= 0.01f) { Destroy(sr.gameObject); streaks.RemoveAt(i); }
            }
        }
    }
}
