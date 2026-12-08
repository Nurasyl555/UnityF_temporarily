using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SunfallHaven.Core
{
    /// <summary>Keys the game (and the Controls tab keycaps) care about.</summary>
    public enum GameKey { W, A, S, D, Q, E, Space, LeftShift, Escape, MouseMove, MouseLeft, MouseRight }

    /// <summary>
    /// Gameplay input facade that works with the new Input System (the project's active
    /// handler) and with the legacy Input Manager. Gameplay scripts must use this instead
    /// of UnityEngine.Input, which throws when only the Input System is enabled.
    /// </summary>
    public static class GameInput
    {
        /// <summary>Legacy "Mouse X/Y" axes are pixel delta * 0.1 (InputManager sensitivity).</summary>
        private const float MouseDeltaToAxis = 0.1f;
        private const float GamepadLookSpeed = 12f;

        /// <summary>WASD / left stick, magnitude clamped to 1 (diagonals are not faster).</summary>
        public static Vector2 Move
        {
            get
            {
                Vector2 move = Vector2.zero;
                if (IsHeld(GameKey.W)) move.y += 1f;
                if (IsHeld(GameKey.S)) move.y -= 1f;
                if (IsHeld(GameKey.D)) move.x += 1f;
                if (IsHeld(GameKey.A)) move.x -= 1f;
#if ENABLE_INPUT_SYSTEM
                if (Gamepad.current != null) move += Gamepad.current.leftStick.ReadValue();
#endif
                return Vector2.ClampMagnitude(move, 1f);
            }
        }

        /// <summary>
        /// Look delta for this frame in legacy "Mouse X / Mouse Y" axis units,
        /// already multiplied by the player's Camera Sensitivity setting.
        /// </summary>
        public static Vector2 Look
        {
            get
            {
                Vector2 look = RawMouseLook;
#if ENABLE_INPUT_SYSTEM
                if (Gamepad.current != null) look += Gamepad.current.rightStick.ReadValue() * (GamepadLookSpeed * Time.deltaTime);
#endif
                return look * SettingsManager.Current.mouseSensitivity;
            }
        }

        public static bool JumpPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                bool pad = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
                return pad || WasPressed(GameKey.Space);
#else
                return WasPressed(GameKey.Space);
#endif
            }
        }

        public static bool SprintHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                bool pad = Gamepad.current != null && Gamepad.current.leftStickButton.isPressed;
                return pad || IsHeld(GameKey.LeftShift);
#else
                return IsHeld(GameKey.LeftShift);
#endif
            }
        }

        private static Vector2 RawMouseLook
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.delta.ReadValue() * MouseDeltaToAxis : Vector2.zero;
#else
                return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
            }
        }

        public static bool IsHeld(GameKey key)
        {
            if (key == GameKey.MouseMove) return RawMouseLook.sqrMagnitude > 0.04f;
#if ENABLE_INPUT_SYSTEM
            switch (key)
            {
                case GameKey.MouseLeft: return Mouse.current != null && Mouse.current.leftButton.isPressed;
                case GameKey.MouseRight: return Mouse.current != null && Mouse.current.rightButton.isPressed;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;
            return keyboard[ToKey(key)].isPressed;
#else
            return Input.GetKey(ToKeyCode(key));
#endif
        }

        public static bool WasPressed(GameKey key)
        {
            if (key == GameKey.MouseMove) return false;
#if ENABLE_INPUT_SYSTEM
            switch (key)
            {
                case GameKey.MouseLeft: return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
                case GameKey.MouseRight: return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;
            return keyboard[ToKey(key)].wasPressedThisFrame;
#else
            return Input.GetKeyDown(ToKeyCode(key));
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static Key ToKey(GameKey key)
        {
            switch (key)
            {
                case GameKey.W: return Key.W;
                case GameKey.A: return Key.A;
                case GameKey.S: return Key.S;
                case GameKey.D: return Key.D;
                case GameKey.Q: return Key.Q;
                case GameKey.E: return Key.E;
                case GameKey.Space: return Key.Space;
                case GameKey.LeftShift: return Key.LeftShift;
                default: return Key.Escape;
            }
        }
#else
        private static KeyCode ToKeyCode(GameKey key)
        {
            switch (key)
            {
                case GameKey.W: return KeyCode.W;
                case GameKey.A: return KeyCode.A;
                case GameKey.S: return KeyCode.S;
                case GameKey.D: return KeyCode.D;
                case GameKey.Q: return KeyCode.Q;
                case GameKey.E: return KeyCode.E;
                case GameKey.Space: return KeyCode.Space;
                case GameKey.LeftShift: return KeyCode.LeftShift;
                case GameKey.MouseLeft: return KeyCode.Mouse0;
                case GameKey.MouseRight: return KeyCode.Mouse1;
                default: return KeyCode.Escape;
            }
        }
#endif
    }
}
