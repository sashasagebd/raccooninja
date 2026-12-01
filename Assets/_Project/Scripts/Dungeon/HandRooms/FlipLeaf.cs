using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// FLIP-LEAF (made by baking Flip-Leaf tiles, Dec 2026). A broad leaf platform (top half of the cell). Slash it, or
    /// pogo off it, and it flips edge-on: you (and anyone on it) fall through for <see cref="flippedTime"/>, then it
    /// shakes and flips back. A side slash while you're standing on it doesn't flip it (so fighting on one is safe).
    /// A row of these tiles is one leaf.
    /// </summary>
    public class FlipLeaf : LiveBlock, ISlashable
    {
        public float flipDelay = 0.12f;
        public float flippedTime = 2f;
        [Tooltip("Shakes this long before flipping back.")]
        public float warnTime = 0.35f;
        [Tooltip("The solid collider (off while it's flipped).")]
        public Collider2D solid;
        [Tooltip("The trigger the slash hits (with a Pogoable on it).")]
        public Collider2D hitBox;

        private enum State { Flat, Flipping, Flipped, Warning }
        private State state = State.Flat;
        private float stateAt;
        private static readonly Color LeafDust = new(0.9f, 0.8f, 0.35f, 0.6f);

        protected override void Awake()
        {
            base.Awake();
            if (hitBox && hitBox.TryGetComponent(out Pogoable p)) p.Pogoed += () => Flip();
        }

        public void OnSlashed(AttackDirection direction, Vector2 attackerPosition)
        {
            if (direction == AttackDirection.Side && StandingOnIt(attackerPosition)) return;
            Flip();
        }

        private bool StandingOnIt(Vector2 p)
        {
            Bounds b = WorldArea;
            return p.x >= b.min.x - 0.3f && p.x <= b.max.x + 0.3f && p.y >= b.max.y - 0.1f && p.y <= b.max.y + 1.6f;
        }

        /// <summary>Flip it now (a slash, a pogo, or the Woodpecker's drill).</summary>
        public void Flip()
        {
            if (state != State.Flat) return;
            state = State.Flipping;
            stateAt = Time.time;
            Sound("slash", 0.4f, 1.8f);
        }

        private void FixedUpdate()
        {
            float now = Time.time;
            switch (state)
            {
                case State.Flipping:
                    if (now - stateAt >= flipDelay)
                    {
                        state = State.Flipped;
                        stateAt = now;
                        if (solid) solid.enabled = false;
                        if (hitBox) hitBox.enabled = false;
                        Dust(LeafDust, 3);
                    }
                    break;
                case State.Flipped:
                    if (now - stateAt >= flippedTime) { state = State.Warning; stateAt = now; }
                    break;
                case State.Warning:
                    if (now - stateAt >= warnTime && !PlayerIn(WorldArea))
                    {
                        state = State.Flat;
                        stateAt = now;
                        if (solid) solid.enabled = true;
                        if (hitBox) hitBox.enabled = true;
                        Sound("slash", 0.3f, 2.2f);
                    }
                    break;
            }
        }

        private void Update()
        {
            if (!art) return;
            float now = Time.time;
            // flat → edge-on: squash the art to a sliver (and darken it, the leaf's underside)
            float edge = state switch
            {
                State.Flipping => Mathf.Clamp01((now - stateAt) / flipDelay),
                State.Flipped or State.Warning => 1f,
                _ => 1f - Mathf.Clamp01((now - stateAt) / 0.1f),
            };
            art.transform.localScale = new Vector3(artBaseScale.x, artBaseScale.y * Mathf.Lerp(1f, 0.2f, edge), artBaseScale.z);
            float shade = Mathf.Lerp(1f, 0.6f, edge);
            art.color = new Color(artBaseColor.r * shade, artBaseColor.g * shade, artBaseColor.b * shade, artBaseColor.a);
            if (state == State.Warning) Shake(0.05f);
            else art.transform.localPosition = artBasePos;
        }
    }
}
