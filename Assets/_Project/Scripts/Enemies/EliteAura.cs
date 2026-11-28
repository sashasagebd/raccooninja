using UnityEngine;

namespace Raccooninja
{
    /// <summary>Enemy roles, for mixing encounters.</summary>
    public enum EnemyRole { Melee, Ranged, Filler }

    /// <summary>Pulsing golden glow behind an elite enemy.</summary>
    public class EliteAura : MonoBehaviour
    {
        private SpriteRenderer sr;

        private void Awake() => sr = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (sr == null) return;
            float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            sr.color = new Color(1f, 0.8f, 0.25f, 0.25f + 0.2f * p);
            transform.localScale = Vector3.one * (2.4f + 0.35f * p);
        }
    }
}
