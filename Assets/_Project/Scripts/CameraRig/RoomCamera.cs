using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Follows the player, clamped to the current room's bounds.
    /// - Tight horizontal follow so the player doesn't drift around the screen.
    /// - Look-ahead eases in slowly based on movement (not facing), so turning around
    ///   doesn't whip the whole world sideways.
    /// - Looser vertical follow so small hops don't bob the camera, but it catches up fast when falling.
    /// Crossing into a new room slides the camera over (snaps on a new floor).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class RoomCamera : MonoBehaviour
    {
        [SerializeField] private PlayerController target;
        [SerializeField] private FloorGenerator generator;

        [Header("Follow")]
        [SerializeField] private float smoothTimeX = 0.06f;
        [SerializeField] private float smoothTimeY = 0.18f;
        [Tooltip("Vertical smoothing while falling fast, so you can see where you're landing.")]
        [SerializeField] private float fallingSmoothTimeY = 0.05f;
        [SerializeField] private float fastFallSpeed = 12f;
        [SerializeField] private float verticalOffset = 1f;

        [Header("Look-ahead")]
        [SerializeField] private float lookAhead = 1.5f;
        [Tooltip("How slowly the look-ahead swings to the other side. Higher = calmer turns.")]
        [SerializeField] private float lookAheadSmoothTime = 0.5f;
        [Tooltip("Only look ahead while moving faster than this (holds the last side when idle).")]
        [SerializeField] private float lookAheadMinSpeed = 2f;

        private Camera cam;
        private Vector3 basePosition;
        private float velX, velY;
        private float lookCurrent, lookVel;
        private Rect? fixedBounds;

        /// <summary>Keep the camera inside these bounds instead of the current room's (the lobby). Snaps there.</summary>
        public void SetFixedBounds(Rect bounds)
        {
            fixedBounds = bounds;
            if (target == null || cam == null) return;
            lookCurrent = lookVel = velX = velY = 0f;
            basePosition = Clamp(Desired(), bounds);
            transform.position = basePosition;
        }

        public void ClearFixedBounds() => fixedBounds = null;

        /// <summary>Carry on from wherever the camera is now (something else moved it, e.g. the cold open), smoothly.</summary>
        public void SyncToCurrent()
        {
            lookCurrent = lookVel = velX = velY = 0f;
            basePosition = transform.position;
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (target == null) target = FindAnyObjectByType<PlayerController>();
            if (generator == null) generator = FindAnyObjectByType<FloorGenerator>();
            basePosition = transform.position;
        }

        private void OnEnable() { if (generator) generator.RoomChanged += OnRoomChanged; }
        private void OnDisable() { if (generator) generator.RoomChanged -= OnRoomChanged; }

        private void OnRoomChanged(Room room, bool newFloor)
        {
            if (!newFloor) return;
            lookCurrent = lookVel = velX = velY = 0f;
            basePosition = Clamp(Desired(), room);
        }

        /// <summary>Jump straight to the player in <paramref name="room"/> (after a portal), no smoothing.</summary>
        public void SnapTo(Room room)
        {
            if (target == null || cam == null) return;
            lookCurrent = lookVel = velX = velY = 0f;
            basePosition = Clamp(Desired(), room);
            transform.position = basePosition;
        }

        private Vector3 Desired()
        {
            Vector3 p = target.transform.position;
            return new Vector3(p.x + lookCurrent, p.y + verticalOffset, transform.position.z);
        }

        private Vector3 Clamp(Vector3 p, Room room) => room == null ? p : Clamp(p, room.Bounds);

        private Vector3 Clamp(Vector3 p, Rect b)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            p.x = b.width <= halfW * 2f ? b.center.x : Mathf.Clamp(p.x, b.xMin + halfW, b.xMax - halfW);
            p.y = b.height <= halfH * 2f ? b.center.y : Mathf.Clamp(p.y, b.yMin + halfH, b.yMax - halfH);
            return p;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector2 v = target.Velocity;

            float lookTarget = Mathf.Abs(v.x) > lookAheadMinSpeed ? Mathf.Sign(v.x) * lookAhead : lookCurrent;
            lookCurrent = Mathf.SmoothDamp(lookCurrent, lookTarget, ref lookVel, lookAheadSmoothTime);

            Vector3 goal = fixedBounds.HasValue ? Clamp(Desired(), fixedBounds.Value)
                : Clamp(Desired(), generator ? generator.CurrentRoom : null);
            float ySmooth = v.y < -fastFallSpeed ? fallingSmoothTimeY : smoothTimeY;
            basePosition.x = Mathf.SmoothDamp(basePosition.x, goal.x, ref velX, smoothTimeX);
            basePosition.y = Mathf.SmoothDamp(basePosition.y, goal.y, ref velY, ySmooth);
            basePosition.z = goal.z;

            Vector2 shake = CameraShake.Tick(Time.unscaledDeltaTime);
            transform.position = basePosition + (Vector3)shake;
        }
    }
}
