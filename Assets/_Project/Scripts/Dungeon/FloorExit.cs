using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Trigger below the exit room's floor hole. Dropping through it starts the next floor.
    /// The boss arena's exit (<see cref="SpawnDescent"/>) is a glowing spot on the floor instead: stand in it and press Up,
    /// so walking past it on the way to the reward totem doesn't end the floor.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class FloorExit : MonoBehaviour
    {
        private bool used, needsUp, inside, upWasHeld;
        private PlayerInputReader input;
        private Transform ring;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        /// <summary>A press-Up exit standing on the floor at <paramref name="feet"/> (boss arenas, once the boss is down).</summary>
        public static FloorExit SpawnDescent(Transform parent, Vector2 feet)
        {
            var go = new GameObject("FloorExit (descent)");
            go.transform.SetParent(parent, false);
            go.transform.position = feet;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.6f, 2f);
            col.offset = new Vector2(0f, 1f);
            var exit = go.AddComponent<FloorExit>();
            exit.needsUp = true;

            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            glow.transform.localScale = new Vector3(2.4f, 2.8f, 1f);
            var gsr = glow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.SoftCircle;
            gsr.color = new Color(0.4f, 1f, 0.55f, 0.45f);
            gsr.sortingOrder = -1;

            var ring = new GameObject("Ring");
            ring.transform.SetParent(go.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.Ring;
            rsr.color = new Color(0.6f, 1f, 0.7f, 0.95f);
            rsr.sortingOrder = 2;
            exit.ring = ring.transform;
            FxSprite.Ring(feet + Vector2.up, 2f, new Color(0.6f, 1f, 0.7f, 0.9f), 0.4f);
            return exit;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (used || other.GetComponentInParent<PlayerController>() == null) return;
            if (!needsUp) { Use(); return; }
            input = other.GetComponentInParent<PlayerInputReader>();
            inside = true;
            upWasHeld = input && input.Move.y > 0f; // press Up after stepping in
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null) inside = false;
        }

        private void Update()
        {
            if (!needsUp) return;
            if (ring) ring.localScale = new Vector3(1.6f + 0.1f * Mathf.Sin(Time.time * 4f), 1.9f + 0.1f * Mathf.Cos(Time.time * 3.3f), 1f);
            if (used || !inside || input == null || !input.enabled || CardPicker.IsOpen || GameMenus.IsOpen) return;
            bool up = input.Move.y > 0f;
            if (up && !upWasHeld) Use();
            upWasHeld = up;
        }

        private void Use()
        {
            used = true;
            Sfx.Play("floor_exit", 1f, 0f);
            if (RunManager.Instance) RunManager.Instance.GoToNextFloor();
        }
    }
}
