using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SAP CONVEYOR (made by baking Sap Conveyor tiles, Dec 2026): a trigger strip on top of a solid sap floor. You, and
    /// walking enemies, are carried along at <see cref="speed"/> (negative = left) while standing on it. Your own running
    /// adds to it, so you can walk against it, slowly. Mirrored rooms flip it (RoomMirror).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Conveyor : MonoBehaviour
    {
        public float speed = 3.5f;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerStay2D(Collider2D other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player) { player.ApplyConveyor(speed); return; }
            var enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy && other.attachedRigidbody && other.attachedRigidbody.gameObject == enemy.gameObject) enemy.ApplyConveyor(speed);
        }
    }
}
