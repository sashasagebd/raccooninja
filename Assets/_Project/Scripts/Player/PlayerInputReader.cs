using UnityEngine;
using UnityEngine.InputSystem;

namespace Raccooninja
{
    /// <summary>
    /// Builds its own InputActions in code so there's no asset wiring needed.
    /// Presses are timestamped so movement/combat can buffer them (press slightly early = still works).
    /// Move to an .inputactions asset later if you want in-game rebinding.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        private InputAction move, jump, attack, dash, parry, focus, item;
        private float jumpPressed = float.NegativeInfinity;
        private float attackPressed = float.NegativeInfinity;
        private float dashPressed = float.NegativeInfinity;
        private float parryPressed = float.NegativeInfinity;
        private float focusPressed = float.NegativeInfinity;
        private float itemPressed = float.NegativeInfinity;

        public Vector2 Move { get; private set; }
        public bool JumpHeld => jump.IsPressed();
        public bool AttackHeld => attack.IsPressed();
        public bool FocusHeld => focus.IsPressed();
        public bool ParryHeld => parry.IsPressed();
        /// <summary>Dash held down (keep holding after a dash to sprint).</summary>
        public bool DashHeld => dash.IsPressed();

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            move.AddBinding("<Gamepad>/dpad");

            jump = Button("Jump", "<Keyboard>/space", "<Keyboard>/z", "<Gamepad>/buttonSouth");
            attack = Button("Attack", "<Keyboard>/j", "<Keyboard>/x", "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            dash = Button("Dash", "<Keyboard>/leftShift", "<Keyboard>/c", "<Gamepad>/rightTrigger");
            parry = Button("Parry", "<Keyboard>/k", "<Keyboard>/v", "<Mouse>/rightButton", "<Gamepad>/rightShoulder");
            focus = Button("Focus", "<Keyboard>/f", "<Keyboard>/q", "<Gamepad>/buttonNorth");
            item = Button("Item", "<Keyboard>/e", "<Keyboard>/b", "<Gamepad>/leftShoulder"); // active item
        }

        private static InputAction Button(string name, params string[] paths)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var p in paths) action.AddBinding(p);
            return action;
        }

        private void OnEnable()
        {
            move.Enable(); jump.Enable(); attack.Enable(); dash.Enable(); parry.Enable(); focus.Enable(); item.Enable();
        }

        private void OnDisable()
        {
            Move = Vector2.zero;
            jumpPressed = attackPressed = dashPressed = parryPressed = focusPressed = itemPressed = float.NegativeInfinity;
            move.Disable(); jump.Disable(); attack.Disable(); dash.Disable(); parry.Disable(); focus.Disable(); item.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose(); jump.Dispose(); attack.Dispose(); dash.Dispose(); parry.Dispose(); focus.Dispose(); item.Dispose();
        }

        private void Update()
        {
            Vector2 raw = move.ReadValue<Vector2>();
            // Snap to 8 directions with a deadzone so stick drift doesn't trigger up/down attacks.
            Move = new Vector2(Mathf.Abs(raw.x) > 0.3f ? Mathf.Sign(raw.x) : 0f,
                               Mathf.Abs(raw.y) > 0.5f ? Mathf.Sign(raw.y) : 0f);

            float now = Time.unscaledTime;
            if (jump.WasPressedThisFrame()) jumpPressed = now;
            if (attack.WasPressedThisFrame()) attackPressed = now;
            if (dash.WasPressedThisFrame()) dashPressed = now;
            if (parry.WasPressedThisFrame()) parryPressed = now;
            if (focus.WasPressedThisFrame()) focusPressed = now;
            if (item.WasPressedThisFrame()) itemPressed = now;
        }

        public bool JumpBuffered(float buffer) => Time.unscaledTime - jumpPressed <= buffer;
        public bool DashBuffered(float buffer) => Time.unscaledTime - dashPressed <= buffer;
        public void ClearJump() => jumpPressed = float.NegativeInfinity;
        public void ClearDash() => dashPressed = float.NegativeInfinity;

        public bool ConsumeAttack(float buffer) => Consume(ref attackPressed, buffer);
        public bool ConsumeParry(float buffer) => Consume(ref parryPressed, buffer);
        /// <summary>A fresh press of Focus (Ki Burst uses it; since the Dec 2026 auto-heal, Focus no longer heals).</summary>
        public bool ConsumeFocusPress(float buffer) => Consume(ref focusPressed, buffer);
        /// <summary>The active-item button (E / B / left shoulder).</summary>
        public bool ConsumeItem(float buffer) => Consume(ref itemPressed, buffer);

        private static bool Consume(ref float pressedAt, float buffer)
        {
            if (Time.unscaledTime - pressedAt > buffer) return false;
            pressedAt = float.NegativeInfinity;
            return true;
        }
    }
}
