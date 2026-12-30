using UnityEngine;
using UnityEngine.InputSystem;

namespace Garden
{
    // Координаты мыши и касаний приводятся к единой системе с началом слева сверху.
    public class Controls
    {
        public Vector2 Position { get; private set; }
        public bool Rotate, Terms, Touch;
        public bool Released { get; private set; }
        public bool Pressed { get; private set; }
        public bool Cancel { get; private set; }
        public int Number { get; private set; }
        public bool Help, Accept;
        public int PageStep;
        public float Wheel;
        public bool Tap { get; private set; }
        public Vector2 Down { get; private set; }
        bool tracking;
        // Диагностический прогон привязан к своей паре устройств даже при движении системной мыши.
        internal Mouse testMouse;
        internal Keyboard testKeyboard;

        public void Read(Vector2 offset, float scale)
        {
            var mouse = testMouse ?? Mouse.current;
            var touch = testMouse==null ? Touchscreen.current : null;
            var keyboard = testKeyboard ?? Keyboard.current;
            Help = keyboard != null && keyboard.f1Key.wasPressedThisFrame;
            Accept = keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
            PageStep = keyboard == null ? 0 : keyboard.rightArrowKey.wasPressedThisFrame ? 1 :
                keyboard.leftArrowKey.wasPressedThisFrame ? -1 : 0;
            Wheel=mouse==null?0:mouse.scroll.ReadValue().y;
            Tap = false;
            Touch = touch != null && (touch.primaryTouch.press.isPressed || touch.primaryTouch.press.wasReleasedThisFrame);
            Rotate |= keyboard != null && keyboard.rKey.wasPressedThisFrame;
            Terms = keyboard != null && (keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed);
            Pointer pointer = Touch ? (Pointer)touch : mouse;
            if (pointer != null)
            {
                var point = pointer.position.ReadValue();
                Position = (new Vector2(point.x, Screen.height - point.y) - offset) / scale;
                Released |= pointer.press.wasReleasedThisFrame;
                Pressed |= pointer.press.wasPressedThisFrame;
                if (pointer.press.wasPressedThisFrame) { tracking = true; Down = Position; }
                if (pointer.press.wasReleasedThisFrame && tracking)
                {
                    tracking = false;
                    Vector2 drag = Position - Down;
                    Tap = drag.magnitude < 28;
                    if (Mathf.Abs(drag.x) > 65 && Mathf.Abs(drag.x) > Mathf.Abs(drag.y))
                        PageStep = drag.x < 0 ? 1 : -1;
                }
            }
            Cancel = (mouse != null && mouse.rightButton.wasPressedThisFrame) ||
                (keyboard != null && keyboard.escapeKey.wasPressedThisFrame);
            Number = -1;
            if (keyboard != null)
                for (int i = 0; i < 9; i++)
                    if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Number = i;
        }
        public void ForgetGesture() { tracking = false; Consume(); }
        public void Consume() { Tap = Rotate = Released = Pressed = false; }
    }
}
