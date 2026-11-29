using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Objects that exist only while their room is locked for a fight (e.g. the Lock Spikes layer of a hand-made
    /// room): they pop up when the room seals and retract once it's cleared. The Room switches them.
    /// </summary>
    public class LockedOnly : MonoBehaviour
    {
        /// <summary>Called by Room.</summary>
        public void SetShown(bool shown)
        {
            if (shown == gameObject.activeSelf) return;
            gameObject.SetActive(shown);
            if (shown && EnemyBase.IsOnScreen(transform.position)) Sfx.Play("thorns", 0.6f, 0.05f, 1.2f);
        }
    }
}
