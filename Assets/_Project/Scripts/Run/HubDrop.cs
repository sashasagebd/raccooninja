using UnityEngine;

namespace Raccooninja
{
    /// <summary>Trigger under the lobby's drop-off hole: falling into it starts the run (GameDesign §3 "The hub").</summary>
    [RequireComponent(typeof(Collider2D))]
    public class HubDrop : MonoBehaviour
    {
        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            if (RunManager.Instance) RunManager.Instance.LeaveHub();
        }
    }
}
