using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// "Webbed" status (Weaver Spider): the player runs at half speed and jumps lower for a moment.
    /// Dashing tears the web off at once. Added to the player the first time a web hits; reused after that.
    /// </summary>
    public class PlayerWebbed : MonoBehaviour
    {
        public const float SpeedMultiplier = 0.5f;
        public const float JumpMultiplier = 0.7f;

        private PlayerController player;
        private float until;
        private SpriteRenderer strands;

        /// <summary>True while the player is stuck in a web (spiders always pounce on a webbed player).</summary>
        public static bool IsWebbed(Transform player) =>
            player && player.TryGetComponent(out PlayerWebbed w) && w.Active;

        public bool Active => Time.time < until;

        public static void Apply(GameObject target, float seconds)
        {
            var pc = target.GetComponentInParent<PlayerController>();
            if (pc == null) return;
            if (!pc.TryGetComponent(out PlayerWebbed w)) w = pc.gameObject.AddComponent<PlayerWebbed>();
            w.until = Mathf.Max(w.until, Time.time + seconds);
            if (EnemyBase.IsOnScreen(pc.transform.position)) Sfx.Play("projectile_pop", 0.7f, 0.1f, 0.6f);
        }

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            var go = new GameObject("WebStrands");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            go.transform.localScale = new Vector3(1.3f, 1.7f, 1f);
            strands = go.AddComponent<SpriteRenderer>();
            strands.sprite = ProceduralSprites.SoftCircle;
            strands.sortingOrder = 20;
            strands.enabled = false;
        }

        private void FixedUpdate()
        {
            if (!Active) return;
            if (player.State == MoveState.Dash) { BreakFree(); return; }
            player.ApplySurface(SpeedMultiplier, JumpMultiplier);
        }

        private void Update()
        {
            bool on = Active;
            strands.enabled = on;
            if (on) strands.color = new Color(0.92f, 0.92f, 1f, 0.35f + 0.1f * Mathf.Sin(Time.time * 12f));
        }

        private void BreakFree()
        {
            until = 0f;
            FxSprite.Ring(transform.position, 1f, new Color(0.92f, 0.92f, 1f, 0.8f), 0.15f);
        }
    }
}
