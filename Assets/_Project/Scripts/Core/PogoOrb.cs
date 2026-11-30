using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Pogo orb (room tile and hazard corridors), Cuphead parry-object style (decided Nov 28): while you're in the air
    /// and touching it, press JUMP to spring off it, as high as a pogo (pogo height bonuses apply). It refreshes your air jump
    /// (not your dash), and it's used before your double jump. Down-slashing it still pogos you too (<see cref="Pogoable"/>),
    /// so platforming doesn't demand the pogo, which is already strong against enemies. Not solid.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PogoOrb : MonoBehaviour
    {
        [Tooltip("Same as a pogo bounce (PlayerCombat.pogoVelocity).")]
        [SerializeField] private float bounceVelocity = 12.5f;
        [Tooltip("How close (beyond touching) still counts, so it isn't fiddly.")]
        [SerializeField] private float reach = 0.35f;

        private static readonly List<PogoOrb> active = new();

        /// <summary>Someone jumped off it (the Nest Mother's red orbs pop).</summary>
        public event System.Action Used;
        /// <summary>How close (beyond touching) still counts.</summary>
        public float Reach { get => reach; set => reach = value; }
        private Collider2D col;
        private float squashUntil;
        private Vector3 baseScale;

        /// <summary>Adds the jump-off behavior to every pogo orb under <paramref name="root"/> (rooms baked earlier).</summary>
        public static void AttachAll(Transform root)
        {
            foreach (var p in root.GetComponentsInChildren<Pogoable>(true))
                if (p.name.StartsWith("PogoOrb") && !(p is Hazard) && !p.GetComponent<PogoOrb>())
                    p.gameObject.AddComponent<PogoOrb>();
        }

        /// <summary>
        /// Called by the player's jump while airborne: if an orb is within reach of the player's body, it's used and
        /// the bounce speed is returned.
        /// </summary>
        public static bool TryJumpOff(Bounds playerBody, out float velocity)
        {
            velocity = 0f;
            foreach (var orb in active)
            {
                if (orb == null || orb.col == null || !orb.col.enabled) continue;
                Bounds b = orb.col.bounds;
                b.Expand(orb.reach * 2f);
                if (!b.Intersects(playerBody)) continue;
                velocity = orb.bounceVelocity;
                orb.Feedback();
                orb.Used?.Invoke();
                return true;
            }
            return false;
        }

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            baseScale = transform.localScale;
        }

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        private void Feedback()
        {
            squashUntil = Time.time + 0.15f;
            Sfx.Play("pogo", 0.7f, 0.1f);
            FxSprite.Ring(col.bounds.center, 0.7f, new Color(0.6f, 0.85f, 1f, 0.8f), 0.12f);
        }

        private void Update()
        {
            float t = squashUntil > Time.time ? (squashUntil - Time.time) / 0.15f : 0f;
            transform.localScale = new Vector3(baseScale.x * (1f + 0.2f * t), baseScale.y * (1f - 0.3f * t), baseScale.z);
        }
    }
}
