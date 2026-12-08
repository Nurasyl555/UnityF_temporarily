using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SunfallHaven.UI
{
    /// <summary>
    /// Input abstraction so UI scripts work with both the new Input System
    /// (this project's default) and the legacy Input Manager.
    /// </summary>
    public static class UIInput
    {
        public static bool CancelPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            bool keyboard = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool gamepad = Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
            return keyboard || gamepad;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        /// <summary>-1 / +1 when the player asks for the previous / next tab (Q/E, PgUp/PgDn, LB/RB), else 0.</summary>
        public static int TabStepThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool previous = keyboard != null && (keyboard.qKey.wasPressedThisFrame || keyboard.pageUpKey.wasPressedThisFrame);
            bool next = keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.pageDownKey.wasPressedThisFrame);
            if (gamepad != null)
            {
                previous |= gamepad.leftShoulder.wasPressedThisFrame;
                next |= gamepad.rightShoulder.wasPressedThisFrame;
            }
#else
            bool previous = Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.JoystickButton4);
            bool next = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.JoystickButton5);
#endif
            if (previous == next) return 0;
            return previous ? -1 : 1;
        }

        /// <summary>Pointer position normalised to -1..1 (0 = screen centre).</summary>
        public static Vector2 NormalizedPointer()
        {
            Vector2 position;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current == null) return Vector2.zero;
            position = Mouse.current.position.ReadValue();
#else
            position = Input.mousePosition;
#endif
            if (Screen.width <= 0 || Screen.height <= 0) return Vector2.zero;

            float x = position.x / Screen.width * 2f - 1f;
            float y = position.y / Screen.height * 2f - 1f;
            return new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f));
        }
    }
}
