using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A hand-placed enemy in a room's <b>encounter set</b> (Gungeon-style: rooms have set enemies, so they can be
    /// designed around them). Markers are grouped by <see cref="set"/> (A, B, C…): each fight picks ONE set whose
    /// enemies the floor has unlocked and spawns exactly that, wave by wave (<see cref="wave"/>). The next wave comes
    /// when the current one is down to one enemy. No random fill on top. A room with no usable set falls back to
    /// the floor's random threat-budget fill. Place it with the Move tool; add one with the room's "Add enemy spawn".
    /// </summary>
    public class EnemySpawnMarker : MonoBehaviour
    {
        [Tooltip("This exact enemy. Empty = any enemy this room can use (its enemy types, or the floor's).")]
        public GameObject enemy;
        [Tooltip("1 = always, 0.25 = one fight in four, … (optional variety inside a set; hand-crafted sets use 1)")]
        [Range(0f, 1f)] public float chance = 1f;
        [Tooltip("Fallback fill only: uses up part of the room's random enemy amount.")]
        public bool countsTowardBudget = true;
        [Tooltip("Always spawn this one as an elite (gold aura, more HP).")]
        public bool elite;
        [Tooltip("Encounter set (A, B, C…). Each fight picks one set the floor has unlocked every enemy of.")]
        public string set = "A";
        [Tooltip("Wave within the set: 1 spawns when the fight starts; the next wave comes when the current one is down to one enemy.")]
        [Range(1, 3)] public int wave = 1;

        /// <summary>The set name, trimmed and upper-case ("a " → "A"); empty counts as A.</summary>
        public string SetName => string.IsNullOrWhiteSpace(set) ? "A" : set.Trim().ToUpperInvariant();

#if UNITY_EDITOR
        /// <summary>Scene view filter from the room inspector: only this set's markers are drawn bright (null = all).</summary>
        public static string GizmoSet;

        private static readonly Color[] SetColors =
            { new(1f, 0.3f, 0.25f), new(0.3f, 0.6f, 1f), new(0.35f, 0.9f, 0.4f), new(1f, 0.85f, 0.25f), new(0.85f, 0.45f, 1f) };

        public static Color ColorOf(string set) => SetColors[Mathf.Abs((set.Length > 0 ? set[0] : 'A') - 'A') % SetColors.Length];

        private void OnDrawGizmos()
        {
            bool shown = GizmoSet == null || GizmoSet == SetName;
            Color c = ColorOf(SetName);
            Gizmos.color = shown ? new Color(c.r, c.g, c.b, 0.9f) : new Color(c.r, c.g, c.b, 0.15f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.6f, 0.6f);
            Gizmos.DrawLine(transform.position + Vector3.left * 0.6f, transform.position + Vector3.right * 0.6f);
            if (!shown) return;
            string label = $"{SetName}{wave} " + (enemy ? enemy.name.Replace("Enemy_", "") : "any") +
                           (chance < 1f ? $" {chance:P0}" : "") + (elite ? " ★" : "");
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.6f, label);
        }
#endif
    }
}
