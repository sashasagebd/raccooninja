using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Pressure spike trap (made by baking Spike Trap tiles): step on it and, after <see cref="armDelay"/>, spikes shoot
    /// up whether or not you're still there. They stay up while you're on it and retract <see cref="retractDelay"/>
    /// after you step off. A little peek + click warns you while it's arming. Raised spikes can be pogoed off.
    /// </summary>
    public class SpikeTrap : MonoBehaviour
    {
        public float armDelay = 1f;
        public float retractDelay = 1f;
        [Tooltip("Pivot at the trap's surface; the spike art is its child (scaled up from the floor).")]
        public Transform spikes;
        [Tooltip("The damaging trigger (on while the spikes are up).")]
        public Collider2D hurtBox;
        [Tooltip("Where the player is detected (just above the trap's surface).")]
        public BoxCollider2D sensor;

        private enum State { Down, Arming, Up }
        private State state = State.Down;
        private float stateAt, lastOnAt = float.NegativeInfinity;
        private static int playerMask = -1;

        private void Awake()
        {
            if (hurtBox) hurtBox.enabled = false;
            SetHeight(0f);
        }

        private void FixedUpdate()
        {
            if (playerMask < 0) playerMask = LayerMask.GetMask("Player");
            float now = Time.time;
            bool playerOn = false;
            if (sensor)
            {
                Bounds b = sensor.bounds;
                playerOn = Physics2D.OverlapBox(b.center, b.size, 0f, playerMask) != null;
            }
            if (playerOn) lastOnAt = now;

            switch (state)
            {
                case State.Down:
                    if (playerOn) { state = State.Arming; stateAt = now; Sound("telegraph", 0.6f, 1.6f); }
                    break;
                case State.Arming:
                    // goes off once armed, whether you're still on it or not
                    if (now - stateAt >= armDelay)
                    {
                        state = State.Up;
                        stateAt = now;
                        if (hurtBox) hurtBox.enabled = true;
                        Sound("thorns", 1f, 1.1f);
                    }
                    break;
                case State.Up:
                    if (now - lastOnAt >= retractDelay && now - stateAt >= retractDelay)
                    {
                        state = State.Down;
                        stateAt = now;
                        if (hurtBox) hurtBox.enabled = false;
                    }
                    break;
            }
        }

        private void Update()
        {
            float t = Time.time - stateAt;
            float h = state switch
            {
                State.Arming => 0.18f + 0.04f * Mathf.Sin(Time.time * 40f), // tips peek out and rattle
                State.Up => Mathf.Clamp01(t / 0.06f),                       // snap up
                _ => Mathf.Clamp01(1f - t / 0.25f) * (stateAt > 0f ? 1f : 0f), // slide back down
            };
            SetHeight(h);
        }

        private void SetHeight(float h)
        {
            if (spikes == null) return;
            spikes.localScale = new Vector3(1f, Mathf.Max(0.001f, h), 1f);
            spikes.gameObject.SetActive(h > 0.002f);
        }

        private void Sound(string name, float volume, float pitch)
        {
            if (EnemyBase.IsOnScreen(transform.position)) Sfx.Play(name, volume, 0.05f, pitch);
        }
    }
}
