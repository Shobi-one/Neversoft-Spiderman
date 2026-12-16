using UnityEngine;
using UnityEngine.InputSystem;

namespace Nightline.Gameplay
{
    /// <summary>Polled bindings for keyboard+mouse and gamepad. See CONTROLS.md.</summary>
    static class GameInput
    {
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad P => Gamepad.current;

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (K != null)
                {
                    if (K.wKey.isPressed || K.upArrowKey.isPressed) v.y += 1f;
                    if (K.sKey.isPressed || K.downArrowKey.isPressed) v.y -= 1f;
                    if (K.dKey.isPressed || K.rightArrowKey.isPressed) v.x += 1f;
                    if (K.aKey.isPressed || K.leftArrowKey.isPressed) v.x -= 1f;
                }
                if (P != null) v += P.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        /// <summary>Degrees to turn the camera this frame (x = yaw, y = pitch up).</summary>
        public static Vector2 LookDelta
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (M != null && Cursor.lockState == CursorLockMode.Locked) v += M.delta.ReadValue() * Tuning.MouseSensitivity;
                if (P != null) v += P.rightStick.ReadValue() * (Tuning.StickLookSpeed * Time.deltaTime);
                return v;
            }
        }

        public static bool Sprint => (K != null && K.leftShiftKey.isPressed) || (P != null && (P.leftShoulder.isPressed || P.leftStickButton.isPressed));
        public static bool JumpPressed => (K != null && K.spaceKey.wasPressedThisFrame) || (P != null && P.buttonSouth.wasPressedThisFrame);
        public static bool SwingPressed => (M != null && M.rightButton.wasPressedThisFrame) || (P != null && P.rightTrigger.wasPressedThisFrame);
        public static bool SwingHeld => (M != null && M.rightButton.isPressed) || (P != null && P.rightTrigger.isPressed);
        public static bool ZipPressed => (K != null && K.fKey.wasPressedThisFrame) || (P != null && P.leftTrigger.wasPressedThisFrame);
        public static bool MeleePressed => (M != null && M.leftButton.wasPressedThisFrame) || (P != null && P.buttonWest.wasPressedThisFrame);
        public static bool ShotPressed => (K != null && K.qKey.wasPressedThisFrame) || (P != null && P.rightShoulder.wasPressedThisFrame);
        public static bool InteractPressed => (K != null && K.eKey.wasPressedThisFrame) || (P != null && P.buttonNorth.wasPressedThisFrame);
        public static bool DropPressed => (K != null && K.cKey.wasPressedThisFrame) || (P != null && P.buttonEast.wasPressedThisFrame);
    }
}
