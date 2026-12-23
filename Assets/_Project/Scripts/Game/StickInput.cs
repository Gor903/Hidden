using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hidden.Game
{
    // Feeds the pointer's position into the Core stick; the thumb-zone and push rules live in Core.
    public sealed class StickInput : MonoBehaviour
    {
        [SerializeField] HiddenConfig config;

        FloatingStick stick;
        bool wasDown;

        public FloatingStick Stick => stick ?? (stick = new FloatingStick(config.stealth.stick));

        public Vec2 Poll(int screenWidth, int screenHeight)
        {
            Pointer pointer = Pointer.current;
            bool down = pointer != null && pointer.press.isPressed;
            if (down)
            {
                Vector2 position = pointer.position.ReadValue();
                var px = new Vec2(position.x, position.y);
                if (!wasDown) Stick.Press(px, new Vec2(screenWidth, screenHeight));
                else Stick.Drag(px);
            }
            else if (wasDown) Stick.Release();

            wasDown = down;
            return Stick.Value;
        }

        // A finger still down after the attempt ends must lift before it can press again.
        public void Cancel() => Stick.Release();
    }
}
