using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A hand-placed enemy spawn in a room. When the room's fight starts it rolls <see cref="chance"/>; if it hits, the
    /// enemy appears right here (feet on the marker for walkers), with the normal spawn warning. It uses up the room's
    /// threat budget like any other enemy (unless <see cref="countsTowardBudget"/> is off), and the rest of the budget
    /// is filled as usual. Place it with the Move tool; add one with the room's "Add enemy spawn" button.
    /// </summary>
    public class EnemySpawnMarker : MonoBehaviour
    {
        [Tooltip("This exact enemy. Empty = any enemy this room can use (its enemy types, or the floor's).")]
        public GameObject enemy;
        [Tooltip("1 = always, 0.25 = one fight in four, …")]
        [Range(0f, 1f)] public float chance = 1f;
        [Tooltip("Uses up part of the room's normal enemy amount (so the room doesn't get extra enemies).")]
        public bool countsTowardBudget = true;
        [Tooltip("Always spawn this one as an elite (gold aura, more HP).")]
        public bool elite;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.25f, 0.9f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.6f, 0.6f);
            Gizmos.DrawLine(transform.position + Vector3.left * 0.6f, transform.position + Vector3.right * 0.6f);
#if UNITY_EDITOR
            string label = (enemy ? enemy.name.Replace("Enemy_", "") : "any") + (chance < 1f ? $" {chance:P0}" : "") + (elite ? " ★" : "");
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.6f, label);
#endif
        }
    }
}
