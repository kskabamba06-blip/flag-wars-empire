using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Wars
{
    /// <summary>
    /// One place to read controls. Works with the new Input System package (this project's setting)
    /// and with the old Input Manager, so the code compiles whichever one is turned on.
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        // ---------- Fingers (phones and tablets) ----------

        private static int frame = -1, fingers;
        private static bool byTouch, twoUsed, touched, lifted;
        private static Vector2 touchAt, touchMoved;
        private static float apart, pinch;

        /// <summary>True when the player is using fingers, not a mouse.</summary>
        public static bool ByTouch { get { Read(); return byTouch; } }
        private static int Fingers => fingers;

        // Looks at the screen once a frame. One finger is the left mouse button; two fingers move and zoom the map.
        private static void Read()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            var screen = Touchscreen.current;
            int count = 0;
            Vector2 first = Vector2.zero, second = Vector2.zero, firstMoved = Vector2.zero, secondMoved = Vector2.zero;
            if (screen != null)
                foreach (var finger in screen.touches)
                {
                    if (!finger.press.isPressed) continue;
                    if (count == 0) { first = finger.position.ReadValue(); firstMoved = finger.delta.ReadValue(); }
                    else if (count == 1) { second = finger.position.ReadValue(); secondMoved = finger.delta.ReadValue(); }
                    count++;
                }

            bool quickTap = screen != null && count == 0 && fingers == 0 && screen.primaryTouch.press.wasReleasedThisFrame;
            touched = (fingers == 0 && count > 0) || quickTap;
            lifted = ((fingers > 0 && count == 0) || quickTap) && !twoUsed;
            if (touched) { byTouch = true; twoUsed = false; }
            else if (count == 0 && fingers == 0 && Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0f && !lifted) byTouch = false;

            pinch = 0f;
            touchMoved = Vector2.zero;
            if (count >= 2)
            {
                float now = Vector2.Distance(first, second);
                if (fingers >= 2 && apart > 10f && now > 10f) pinch = Mathf.Log(now / apart) / 0.1278f; // one wheel notch zooms 12%
                apart = now;
                if (fingers >= 2) touchMoved = (firstMoved + secondMoved) / 2f;
                touchAt = (first + second) / 2f;
                twoUsed = true;
            }
            else if (count == 1)
            {
                touchAt = first;
                if (!touched) touchMoved = firstMoved;
            }
            else if (quickTap) touchAt = screen.primaryTouch.position.ReadValue();
            fingers = count;
        }
#else
        public static bool ByTouch => false;
        private static void Read() { }
#endif

        /// <summary>WASD / arrow keys, used to pan the map.</summary>
        public static Vector2 Move
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k == null) return Vector2.zero;
                float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                        - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
                float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                        - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
#else
                return Vector2.ClampMagnitude(
                    new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
#endif
            }
        }

        /// <summary>Mouse position in screen pixels (0,0 = bottom left).</summary>
        public static Vector2 PointerScreen
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Read();
                if (ByTouch) return touchAt;
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }

        /// <summary>Mouse movement this frame in pixels.</summary>
        public static Vector2 PointerDelta
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Read();
                if (ByTouch) return touchMoved;
                return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
                return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif
            }
        }

        /// <summary>Scroll wheel this frame, about +1 / -1 per notch.</summary>
        public static float Scroll
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Read();
                if (ByTouch) return Fingers == 2 ? pinch : 0f;
                if (Mouse.current == null) return 0f;
                float v = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(v) > 10f) v /= 120f; // Windows reports 120 per notch
                return Mathf.Clamp(v, -3f, 3f);
#else
                return Mathf.Clamp(Input.mouseScrollDelta.y, -3f, 3f);
#endif
            }
        }

        /// <summary>True while a text box is being typed in, so letters don't move the map.</summary>
        public static bool Typing { get; set; }

        public static bool ClickHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Read();
                if (ByTouch) return Fingers == 1 && !twoUsed;
                return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
                return Input.GetMouseButton(0);
#endif
            }
        }

        public static bool ClickReleased
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Read();
                if (ByTouch) return lifted;
                return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#else
                return Input.GetMouseButtonUp(0);
#endif
            }
        }

        public static bool ClickPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Read();
                if (ByTouch) return touched;
                return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        /// <summary>Right or middle mouse held: drag the map.</summary>
        public static bool DragHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Read();
                if (ByTouch) return Fingers >= 2;
                var m = Mouse.current;
                return m != null && (m.rightButton.isPressed || m.middleButton.isPressed);
#else
                return Input.GetMouseButton(1) || Input.GetMouseButton(2);
#endif
            }
        }

        public static bool ShiftHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed);
#else
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
            }
        }

        public static bool CtrlHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && (k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed);
#else
                return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
#endif
            }
        }

        public static bool EndTurnPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
            }
        }

        public static bool CancelPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }
    }
}
