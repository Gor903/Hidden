using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Hidden.Game
{
    // Follows the one finger that started the stick; the thumb-zone and push rules live in Core.
    public sealed class StickInput : MonoBehaviour
    {
        const int NoTouch = 0;

        [SerializeField] HiddenConfig config;

        FloatingStick stick;
        int heldTouch = NoTouch;
        // Finger in each touch slot at the last poll, which tells a new touch from one that was already down.
        int[] slotTouches;
        bool pointerWasDown;

        public FloatingStick Stick => stick ?? (stick = new FloatingStick(config.stealth.stick));

        // A touch that starts on an item button belongs to the pad.
        public Vec2 Poll(int screenWidth, int screenHeight, bool acceptPress = true, KitPad pad = null)
        {
            var size = new Vec2(screenWidth, screenHeight);
            if (Touchscreen.current != null) PollTouches(Touchscreen.current, size, acceptPress, pad);
            else PollPointer(Pointer.current, size, acceptPress, pad);
            return Stick.Value;
        }

        // Not Pointer.current: its press stays on until every finger is up, so a second finger would keep the player running.
        void PollTouches(Touchscreen screen, Vec2 size, bool acceptPress, KitPad pad)
        {
            int count = screen.touches.Count;
            if (slotTouches == null || slotTouches.Length != count) slotTouches = new int[count];

            bool heldIsDown = false;
            for (int i = 0; i < count; i++)
            {
                TouchControl touch = screen.touches[i];
                int id = touch.press.isPressed ? touch.touchId.ReadValue() : NoTouch;
                if (id == NoTouch || id != heldTouch) continue;
                heldIsDown = true;
                Stick.Drag(PositionOf(touch));
            }
            if (heldTouch != NoTouch && !heldIsDown) Cancel();

            for (int i = 0; i < count; i++)
            {
                TouchControl touch = screen.touches[i];
                int id = touch.press.isPressed ? touch.touchId.ReadValue() : NoTouch;
                bool isNew = id != NoTouch && id != slotTouches[i];
                slotTouches[i] = id;
                if (isNew && acceptPress && !OnButton(pad, PositionOf(touch)) && Stick.Press(PositionOf(touch), size)) heldTouch = id;
            }
        }

        // The editor's mouse.
        void PollPointer(Pointer pointer, Vec2 size, bool acceptPress, KitPad pad)
        {
            bool down = pointer != null && pointer.press.isPressed;
            if (!down) Stick.Release();
            else if (pointerWasDown) Stick.Drag(PositionOf(pointer));
            else if (acceptPress && !OnButton(pad, PositionOf(pointer))) Stick.Press(PositionOf(pointer), size);
            pointerWasDown = down;
        }

        static bool OnButton(KitPad pad, Vec2 px) => pad != null && pad.Covers(px);

        static Vec2 PositionOf(Pointer pointer)
        {
            Vector2 position = pointer.position.ReadValue();
            return new Vec2(position.x, position.y);
        }

        static Vec2 PositionOf(TouchControl touch)
        {
            Vector2 position = touch.position.ReadValue();
            return new Vec2(position.x, position.y);
        }

        // A finger still down after the attempt ends must lift before it can press again.
        public void Cancel()
        {
            heldTouch = NoTouch;
            Stick.Release();
        }
    }
}
