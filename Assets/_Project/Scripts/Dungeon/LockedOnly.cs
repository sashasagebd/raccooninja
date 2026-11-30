using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Objects that exist only while their room is locked for a fight (e.g. the Lock Spikes layer of a hand-made
    /// room): they pop up when the room seals and retract once it's cleared. The Room switches them.
    /// Dec 2: the Room splits a room's Lock Spikes in two. The spikes by an open (connected) door stay like this; the
    /// rest are <see cref="AlwaysShown"/> (there from the start, so they never pop up under you).
    /// </summary>
    public class LockedOnly : MonoBehaviour
    {
        /// <summary>Always there (not just while locked). Set by the Room.</summary>
        public bool AlwaysShown { get; set; }

        /// <summary>Called by Room.</summary>
        public void SetShown(bool shown)
        {
            if (AlwaysShown) shown = true;
            if (shown == gameObject.activeSelf) return;
            gameObject.SetActive(shown);
            if (shown && !AlwaysShown && EnemyBase.IsOnScreen(transform.position)) Sfx.Play("thorns", 0.6f, 0.05f, 1.2f);
        }

        /// <summary>
        /// True if the collider overlaps any of these spikes' boxes. Works while they're hidden (inactive colliders
        /// have no bounds, so the boxes are measured from their transforms).
        /// </summary>
        public bool Overlaps(Collider2D other)
        {
            if (other == null) return false;
            Bounds b = other.bounds;
            foreach (var box in GetComponentsInChildren<BoxCollider2D>(true))
            {
                Vector2 c = box.transform.TransformPoint(box.offset);
                Vector2 s = Vector2.Scale(box.size, box.transform.lossyScale);
                s = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y));
                if (Mathf.Abs(c.x - b.center.x) < (s.x + b.size.x) * 0.5f && Mathf.Abs(c.y - b.center.y) < (s.y + b.size.y) * 0.5f)
                    return true;
            }
            return false;
        }
    }
}
