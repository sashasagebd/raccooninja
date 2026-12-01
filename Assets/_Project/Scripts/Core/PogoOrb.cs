using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Pogo orb (room tile and hazard corridors), Cuphead parry-object style (decided Nov 28): while you're in the air
    /// and touching it, press JUMP to spring off it, as high as a pogo (pogo height bonuses apply). It refreshes your air jump
    /// (not your dash), and it's used before your double jump. Down-slashing it still pogos you too (<see cref="Pogoable"/>),
    /// so platforming doesn't demand the pogo, which is already strong against enemies. Not solid.
    /// Forgiving (Dec 2026 quick fixes): it glows while you're in reach in the air, Jump still counts briefly after you
    /// leave its reach (grace), and an early press fires on contact (the player's jump buffer; a double jump pressed just
    /// before reaching it turns into the bounce, see PlayerController.orbJumpBuffer).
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
        private float lastInReach = float.NegativeInfinity; // Time.time the player was last within reach, airborne
        private bool inReach;
        private SpriteRenderer glow;
        private float glowAlpha;

        private static readonly Color GlowColor = new(0.65f, 0.9f, 1f, 0.75f);

        /// <summary>Adds the jump-off behavior to every pogo orb under <paramref name="root"/> (rooms baked earlier).</summary>
        public static void AttachAll(Transform root)
        {
            foreach (var p in root.GetComponentsInChildren<Pogoable>(true))
                if (p.name.StartsWith("PogoOrb") && !(p is Hazard) && !p.GetComponent<PogoOrb>())
                    p.gameObject.AddComponent<PogoOrb>();
        }

        /// <summary>Called by the player every physics step: marks the orbs within reach of its body (airborne only).</summary>
        public static void Track(Bounds playerBody, bool airborne)
        {
            float now = Time.time;
            foreach (var orb in active)
            {
                if (orb == null || orb.col == null) continue;
                orb.inReach = false;
                if (!airborne || !orb.col.enabled) continue;
                Bounds b = orb.col.bounds;
                b.Expand(orb.reach * 2f);
                if (!b.Intersects(playerBody)) continue;
                orb.inReach = true;
                orb.lastInReach = now;
            }
        }

        /// <summary>
        /// Called by the player's jump while airborne: if an orb is within reach (per <see cref="Track"/>), or was within
        /// the last <paramref name="grace"/> seconds, it's used and the bounce speed is returned.
        /// </summary>
        public static bool TryJumpOff(float grace, out float velocity)
        {
            velocity = 0f;
            float now = Time.time;
            PogoOrb best = null;
            foreach (var orb in active)
            {
                if (orb == null || orb.col == null || !orb.col.enabled) continue;
                if (now - orb.lastInReach > grace + 0.0001f) continue;
                if (best == null || orb.lastInReach > best.lastInReach) best = orb; // the one you touched last
            }
            if (best != null)
            {
                PogoOrb orb = best;
                orb.lastInReach = float.NegativeInfinity; // one bounce per touch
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
            BuildGlow();
        }

        /// <summary>A soft halo behind the orb, shown while it's in reach (= Jump now bounces).</summary>
        private void BuildGlow()
        {
            var go = new GameObject("ReachGlow");
            go.transform.SetParent(transform, false);
            glow = go.AddComponent<SpriteRenderer>();
            glow.sprite = ProceduralSprites.SoftCircle;
            var body = GetComponent<SpriteRenderer>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null)
            {
                glow.sortingLayerID = body.sortingLayerID;
                glow.sortingOrder = body.sortingOrder - 1;
            }
            // ~2.2× the orb's size, in the orb's local space
            Vector3 world = col.bounds.size;
            Vector3 ls = transform.lossyScale;
            float d = Mathf.Max(world.x, world.y) * 2.2f;
            go.transform.localScale = new Vector3(d / Mathf.Max(0.01f, Mathf.Abs(ls.x)), d / Mathf.Max(0.01f, Mathf.Abs(ls.y)), 1f);
            go.transform.position = col.bounds.center;
            glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, 0f);
            glow.enabled = false;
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

            // In-reach glow: fades in fast, pulses while you're in reach, fades out quickly.
            if (glow == null) return;
            if (Time.time - lastInReach > 0.1f) inReach = false; // the player stopped tracking (dead, disabled) or just used it
            glowAlpha = Mathf.MoveTowards(glowAlpha, inReach ? 1f : 0f, Time.deltaTime * (inReach ? 14f : 6f));
            glow.enabled = glowAlpha > 0.01f;
            if (!glow.enabled) return;
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 18f);
            glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, GlowColor.a * glowAlpha * pulse);
        }
    }
}
