using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Hidden.Game
{
    // Feeds fingers, or the editor's mouse, to the item buttons; which finger does what is KitPad's rule.
    public sealed class KitInput : MonoBehaviour
    {
        const int NoTouch = 0;
        const int Mouse = -1;

        KitPad pad;
        int heldTouch = NoTouch;
        // Finger in each touch slot at the last poll, negative once it has lifted, which tells a new touch from one already seen.
        int[] slotTouches;
        bool pointerWasDown;

        public KitPad Pad => pad ?? (pad = new KitPad());

        public void Poll(bool acceptPress)
        {
            if (Touchscreen.current != null) PollTouches(Touchscreen.current, acceptPress);
            else PollPointer(Pointer.current, acceptPress);
        }

        void PollTouches(Touchscreen screen, bool acceptPress)
        {
            int count = screen.touches.Count;
            if (slotTouches == null || slotTouches.Length != count) slotTouches = new int[count];

            bool heldIsDown = false;
            for (int i = 0; i < count && heldTouch != NoTouch; i++)
            {
                TouchControl touch = screen.touches[i];
                if (touch.touchId.ReadValue() != heldTouch) continue;
                heldIsDown = touch.press.isPressed;
                // Its last place counts too, since a finger may move and lift between two frames.
                Pad.Drag(heldTouch, PositionOf(touch.position.ReadValue()));
                if (!heldIsDown && touch.phase.ReadValue() == TouchPhase.Ended) Pad.Release(heldTouch);
                break;
            }
            if (heldTouch != NoTouch && !heldIsDown)
            {
                Pad.Cancel(heldTouch);
                heldTouch = NoTouch;
            }

            for (int i = 0; i < count; i++)
            {
                TouchControl touch = screen.touches[i];
                int id = touch.touchId.ReadValue();
                bool down = touch.press.isPressed;
                // A quick tap can land and lift between two frames, and then only its end is left to see.
                bool isNew = down ? id != slotTouches[i] : touch.phase.ReadValue() == TouchPhase.Ended && id != Math.Abs(slotTouches[i]);
                slotTouches[i] = down ? id : -Math.Abs(id != NoTouch ? id : slotTouches[i]);
                if (isNew && acceptPress) Press(id, PositionOf(touch.position.ReadValue()));
            }
        }

        void PollPointer(Pointer pointer, bool acceptPress)
        {
            bool down = pointer != null && pointer.press.isPressed;
            if (pointer != null && heldTouch == Mouse)
            {
                Pad.Drag(Mouse, PositionOf(pointer.position.ReadValue()));
                if (!down)
                {
                    Pad.Release(Mouse);
                    heldTouch = NoTouch;
                }
            }
            else if (down && !pointerWasDown && acceptPress) Press(Mouse, PositionOf(pointer.position.ReadValue()));
            pointerWasDown = down;
        }

        void Press(int id, Vec2 px)
        {
            bool free = Pad.HeldSlot < 0;
            Pad.Press(id, px);
            if (free && Pad.HeldSlot >= 0) heldTouch = id;
        }

        // A finger still down after the life ends must lift before it can press again.
        public void Cancel()
        {
            heldTouch = NoTouch;
            Pad.Cancel();
        }

        // A phone call or the home gesture must not throw the bottle.
        public void OnApplicationFocus(bool focused)
        {
            if (!focused) Cancel();
        }

        static Vec2 PositionOf(Vector2 position) => new Vec2(position.x, position.y);
    }
}
