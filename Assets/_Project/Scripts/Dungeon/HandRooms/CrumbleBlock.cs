using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CRUMBLING BARK (made by baking Crumbling Bark tiles, Dec 2026). Solid, until you stand on it: it shakes for
    /// <see cref="shakeTime"/>, falls away, and grows back <see cref="regrowTime"/> later (once you're not in the way).
    /// A row of these tiles is one block: it all goes at once.
    /// </summary>
    public class CrumbleBlock : LiveBlock
    {
        public float shakeTime = 0.5f;
        public float regrowTime = 3f;
        [Tooltip("The solid collider (off while it's gone).")]
        public Collider2D solid;

        private enum State { Solid, Shaking, Gone, Regrowing }
        private State state = State.Solid;
        private float stateAt;
        private static readonly Color DustColor = new(0.55f, 0.4f, 0.28f, 0.7f);

        /// <summary>Something smashed it (the Woodpecker's drill): it gives way at once and grows back as usual.</summary>
        public void Smash()
        {
            if (state == State.Gone) return;
            state = State.Shaking;
            stateAt = Time.time - shakeTime; // falls away on the next step
        }

        private void FixedUpdate()
        {
            float now = Time.time;
            switch (state)
            {
                case State.Solid:
                    if (PlayerOnTop()) { state = State.Shaking; stateAt = now; Sound("bonk", 0.4f, 0.6f); }
                    break;
                case State.Shaking:
                    if (now - stateAt >= shakeTime)
                    {
                        state = State.Gone;
                        stateAt = now;
                        if (solid) solid.enabled = false;
                        if (art) art.enabled = false;
                        Dust(DustColor, 6);
                        Sound("bonk", 0.7f, 0.45f);
                    }
                    break;
                case State.Gone:
                    if (now - stateAt >= regrowTime && !PlayerIn(WorldArea))
                    {
                        state = State.Regrowing;
                        stateAt = now;
                        if (solid) solid.enabled = true;
                        ResetArt();
                    }
                    break;
                case State.Regrowing:
                    if (now - stateAt >= 0.25f) state = State.Solid;
                    break;
            }
        }

        private void Update()
        {
            if (!art) return;
            if (state == State.Shaking) Shake(0.06f);
            else if (state == State.Regrowing)
            {
                float t = Mathf.Clamp01((Time.time - stateAt) / 0.25f);
                art.transform.localPosition = artBasePos;
                art.color = new Color(artBaseColor.r, artBaseColor.g, artBaseColor.b, artBaseColor.a * t);
            }
            else if (state == State.Solid) art.transform.localPosition = artBasePos;
        }

        /// <summary>The player is standing on its top (a thin strip just above it).</summary>
        private bool PlayerOnTop()
        {
            Bounds b = WorldArea;
            var strip = new Bounds(new Vector3(b.center.x, b.max.y + 0.15f), new Vector3(b.size.x - 0.1f, 0.3f, 1f));
            return PlayerIn(strip);
        }
    }
}
