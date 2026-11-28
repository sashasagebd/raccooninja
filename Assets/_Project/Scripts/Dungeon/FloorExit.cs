using UnityEngine;

namespace Raccooninja
{
    /// <summary>Trigger below the exit room's floor hole. Dropping through it starts the next floor.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class FloorExit : MonoBehaviour
    {
        private bool used;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (used || other.GetComponentInParent<PlayerController>() == null) return;
            used = true;
            Sfx.Play("floor_exit", 1f, 0f);
            if (RunManager.Instance) RunManager.Instance.GoToNextFloor();
        }
    }
}
