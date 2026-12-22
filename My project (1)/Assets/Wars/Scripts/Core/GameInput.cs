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
        private static float apart, pinch, angle, twist, together;
        private static readonly System.Collections.Generic.List<Finger> touches = new System.Collections.Generic.List<Finger>();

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
            touches.Clear();
            Vector2 first = Vector2.zero, second = Vector2.zero, firstMoved = Vector2.zero, secondMoved = Vector2.zero;
            if (screen != null)
                foreach (var finger in screen.touches)
                {
                    if (!finger.press.isPressed) continue;
                    touches.Add(new Finger { Id = finger.touchId.ReadValue(), At = finger.position.ReadValue(), Moved = finger.press.wasPressedThisFrame ? Vector2.zero : finger.delta.ReadValue(), Fresh = finger.press.wasPressedThisFrame });
                    if (count == 0) { first = finger.position.ReadValue(); firstMoved = finger.delta.ReadValue(); }
                    else if (count == 1) { second = finger.position.ReadValue(); secondMoved = finger.delta.ReadValue(); }
                    count++;
                }

            bool quickTap = screen != null && count == 0 && fingers == 0 && screen.primaryTouch.press.wasReleasedThisFrame;
            touched = (fingers == 0 && count > 0) || quickTap;
            lifted = fingers > 0 && count == 0 && !twoUsed || quickTap; // a quick tap is new: two fingers used before it don't matter
            if (touched) { byTouch = true; twoUsed = false; }
            else if (count == 0 && fingers == 0 && Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0f && !lifted) byTouch = false;

            pinch = twist = together = 0f;
            touchMoved = Vector2.zero;
            if (count >= 2)
            {
                float now = Vector2.Distance(first, second);
                if (fingers >= 2 && apart > 10f && now > 10f) pinch = Mathf.Log(now / apart) / 0.1278f; // one wheel notch zooms 12%
                apart = now;
                float turned = Mathf.Atan2(second.y - first.y, second.x - first.x) * Mathf.Rad2Deg;
                if (fingers >= 2 && now > 60f) twist = Mathf.Clamp(Mathf.DeltaAngle(angle, turned), -20f, 20f);
                angle = turned;
                if (fingers >= 2) touchMoved = (firstMoved + secondMoved) / 2f;
                if (fingers >= 2 && firstMoved.y * secondMoved.y > 0f && Mathf.Abs(touchMoved.y) > Mathf.Abs(touchMoved.x) * 2f && Mathf.Abs(pinch) < 0.12f) together = touchMoved.y;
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
        private static float twist = 0f, together = 0f;
        private static readonly System.Collections.Generic.List<Finger> touches = new System.Collections.Generic.List<Finger>();
        private static void Read() { }
#endif

        /// <summary>One finger on the screen, in pixels from the bottom left.</summary>
        public struct Finger { public int Id; public Vector2 At, Moved; public bool Fresh; }

        /// <summary>All the fingers, for a stick under one thumb while the other looks around.</summary>
        public static System.Collections.Generic.List<Finger> Touches { get { Read(); return touches; } }

        /// <summary>Shift: run.</summary>
        public static bool Fast
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
#else
                return Input.GetKey(KeyCode.LeftShift);
#endif
            }
        }

        /// <summary>The space bar.</summary>
        public static bool JumpPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Space);
#endif
            }
        }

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

        /// <summary>How far two fingers turned around each other this frame, in degrees.</summary>
        public static float Twist { get { Read(); return twist; } }

        /// <summary>How far two fingers moved up or down side by side this frame, in pixels: that leans the camera.</summary>
        public static float Together { get { Read(); return together; } }

        /// <summary>Right mouse button held: turn and lean the map.</summary>
        public static bool TurnHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Read();
                return !ByTouch && Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
                return Input.GetMouseButton(1);
#endif
            }
        }

        /// <summary>Q and E turn the map, R and F lean it.</summary>
        public static Vector2 TurnKeys
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k == null || Typing) return Vector2.zero;
                return new Vector2((k.eKey.isPressed ? 1f : 0f) - (k.qKey.isPressed ? 1f : 0f), (k.rKey.isPressed ? 1f : 0f) - (k.fKey.isPressed ? 1f : 0f));
#else
                return Vector2.zero;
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
