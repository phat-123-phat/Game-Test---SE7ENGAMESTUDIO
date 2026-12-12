using UnityEngine;
using UnityEngine.InputSystem;

namespace SevenGame.Player
{
    /// <summary>
    /// Đọc input từ Input System (bàn phím + chuột) ở một chỗ duy nhất,
    /// các script khác chỉ hỏi lại giá trị ở đây.
    /// </summary>
    public static class PlayerInputReader
    {
        public static Vector2 Move
        {
            get
            {
                var kb = Keyboard.current;
                if (kb == null) return Vector2.zero;
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }

        public static bool JumpPressed => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        public static bool LookHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool LookPressedThisFrame => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        public static Vector2 LookDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;

        public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
    }
}
