using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// One pointer (first touch, or the mouse in the editor) plus desktop keys.
    /// Works with the new Input System, the legacy Input Manager, or both.
    /// </summary>
    public static class InputShim
    {
        public struct Pointer
        {
            public bool active;   // pressed this frame, or released this frame
            public bool began;
            public bool ended;
            public Vector2 position; // screen pixels, bottom-left origin
        }

        static readonly System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> uiHits =
            new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();

        /// <summary>True if a screen position (bottom-left origin) is over a UI element, so taps on buttons don't grab glassware.</summary>
        public static bool IsOverUI(Vector2 screenPos)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return false;
            var data = new UnityEngine.EventSystems.PointerEventData(es) { position = screenPos };
            uiHits.Clear();
            es.RaycastAll(data, uiHits);
            return uiHits.Count > 0;
        }

        /// <summary>Screen-size factor for pixel thresholds.</summary>
        public static float Scale => Mathf.Max(1f, Screen.height / 1000f);

        /// <summary>Extra roll (degrees) applied in desktop mode, driven by Q/E, to simulate tilting the phone.</summary>
        public static float SimulatedRoll;

        public static Pointer GetPointer()
        {
#if ENABLE_INPUT_SYSTEM
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null)
            {
                var t = ts.primaryTouch;
                bool pressed = t.press.isPressed, released = t.press.wasReleasedThisFrame;
                if (pressed || released)
                    return new Pointer { active = true, began = t.press.wasPressedThisFrame, ended = released, position = t.position.ReadValue() };
            }
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null)
            {
                var b = m.leftButton;
                bool pressed = b.isPressed, released = b.wasReleasedThisFrame;
                return new Pointer { active = pressed || released, began = b.wasPressedThisFrame, ended = released, position = m.position.ReadValue() };
            }
            return default;
#else
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                bool end = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                return new Pointer { active = true, began = t.phase == TouchPhase.Began, ended = end, position = t.position };
            }
            bool up = Input.GetMouseButtonUp(0);
            return new Pointer { active = Input.GetMouseButton(0) || up, began = Input.GetMouseButtonDown(0), ended = up, position = Input.mousePosition };
#endif
        }

        // ---------- desktop / editor controls ----------

        /// <summary>E tilts one way, Q the other.</summary>
        public static float TiltAxis() => (Key('e') ? 1f : 0f) - (Key('q') ? 1f : 0f);

        /// <summary>WASD + R/F (up/down).</summary>
        public static Vector3 MoveAxes()
        {
            return new Vector3((Key('d') ? 1 : 0) - (Key('a') ? 1 : 0),
                               (Key('r') ? 1 : 0) - (Key('f') ? 1 : 0),
                               (Key('w') ? 1 : 0) - (Key('s') ? 1 : 0));
        }

        /// <summary>Mouse wheel in notches this frame (+ = away from you).</summary>
        public static float Scroll()
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m == null) return 0f;
            float v = m.scroll.ReadValue().y;
            // Older Input System versions report 120 per notch on Windows, newer ones report 1.
            return Mathf.Abs(v) > 10f ? v / 120f : v;
#else
            return Input.mouseScrollDelta.y;
#endif
        }

        public static bool LookHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            return m != null && m.rightButton.isPressed;
#else
            return Input.GetMouseButton(1);
#endif
        }

        public static Vector2 LookDelta()
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            return m != null ? m.delta.ReadValue() : Vector2.zero;
#else
            return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif
        }

        static bool Key(char c)
        {
#if ENABLE_INPUT_SYSTEM
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k == null) return false;
            switch (c)
            {
                case 'q': return k.qKey.isPressed;
                case 'e': return k.eKey.isPressed;
                case 'w': return k.wKey.isPressed;
                case 'a': return k.aKey.isPressed;
                case 's': return k.sKey.isPressed;
                case 'd': return k.dKey.isPressed;
                case 'r': return k.rKey.isPressed;
                case 'f': return k.fKey.isPressed;
            }
            return false;
#else
            return Input.GetKey(c.ToString());
#endif
        }
    }
}
