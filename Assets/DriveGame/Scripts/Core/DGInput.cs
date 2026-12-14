using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DriveGame
{
    /// <summary>
    /// One place for all driving input: keyboard (WASD / arrows), gamepad, the on-screen touch controls and
    /// injected input (used by the automated tests). Works with the new Input System or the old Input Manager.
    /// </summary>
    public static class DGInput
    {
        // on-screen controls write these
        public static float TouchSteer;
        public static bool TouchGas, TouchBrake;

        // injected input for automated play tests
        static float injGas, injBrake, injSteer, injUntil = -1f;
        static bool injHandbrake;

        public static void Inject(float gas, float brake, float steer, float seconds, bool handbrake = false)
        {
            injGas = Mathf.Clamp01(gas); injBrake = Mathf.Clamp01(brake); injSteer = Mathf.Clamp(steer, -1f, 1f);
            injHandbrake = handbrake;
            injUntil = Time.unscaledTime + Mathf.Max(0f, seconds);
        }

        public static bool Injecting { get { return Time.unscaledTime < injUntil; } }

        public static void ClearTouch() { TouchSteer = 0f; TouchGas = false; TouchBrake = false; }

        enum K { Up, Down, Left, Right, W, A, S, D, Space, Escape, P, C, H, M, F3, F11, Enter, Backspace, R, Q, E }

        // ------------------------------------------------------------------ rebindable keys (arrows always work too)
        public static readonly string[] ActionNames = { "Gas", "Brake", "Steer left", "Steer right", "Handbrake", "Camera", "Horn", "Reset car", "Gear up", "Gear down" };
        static readonly K[] DefaultKeys = { K.W, K.S, K.A, K.D, K.Space, K.C, K.H, K.R, K.E, K.Q };

#if ENABLE_INPUT_SYSTEM
        static Key Map(K k)
        {
            switch (k)
            {
                case K.Up: return Key.UpArrow;
                case K.Down: return Key.DownArrow;
                case K.Left: return Key.LeftArrow;
                case K.Right: return Key.RightArrow;
                case K.W: return Key.W;
                case K.A: return Key.A;
                case K.S: return Key.S;
                case K.D: return Key.D;
                case K.Space: return Key.Space;
                case K.Escape: return Key.Escape;
                case K.P: return Key.P;
                case K.C: return Key.C;
                case K.H: return Key.H;
                case K.M: return Key.M;
                case K.F3: return Key.F3;
                case K.F11: return Key.F11;
                case K.Enter: return Key.Enter;
                case K.R: return Key.R;
                case K.Q: return Key.Q;
                case K.E: return Key.E;
                default: return Key.Backspace;
            }
        }

        static bool Held(K k) { var kb = Keyboard.current; return kb != null && kb[Map(k)].isPressed; }
        static bool Down(K k) { var kb = Keyboard.current; return kb != null && kb[Map(k)].wasPressedThisFrame; }

        static float PadGas { get { var g = Gamepad.current; return g == null ? 0f : Mathf.Max(g.rightTrigger.ReadValue(), g.buttonSouth.isPressed ? 1f : 0f); } }
        static float PadBrake { get { var g = Gamepad.current; return g == null ? 0f : Mathf.Max(g.leftTrigger.ReadValue(), g.buttonWest.isPressed ? 1f : 0f); } }
        static float PadSteer { get { var g = Gamepad.current; if (g == null) return 0f; float x = g.leftStick.ReadValue().x; return Mathf.Abs(x) < 0.15f ? 0f : x; } }
        static bool PadHandbrake { get { var g = Gamepad.current; return g != null && g.buttonEast.isPressed; } }
        static bool PadPause { get { var g = Gamepad.current; return g != null && g.startButton.wasPressedThisFrame; } }
        static bool PadCamera { get { var g = Gamepad.current; return g != null && g.buttonNorth.wasPressedThisFrame; } }
        static bool PadReset { get { var g = Gamepad.current; return g != null && g.selectButton.wasPressedThisFrame; } }

        static bool PadShiftUp { get { var g = Gamepad.current; return g != null && g.rightShoulder.wasPressedThisFrame; } }
        static bool PadShiftDown { get { var g = Gamepad.current; return g != null && g.leftShoulder.wasPressedThisFrame; } }

        static Key Bound(int action)
        {
            var keys = Save.D.keys;
            return keys != null && action < keys.Length && keys[action] > 0 ? (Key)keys[action] : Map(DefaultKeys[action]);
        }
        static bool ActionHeld(int a) { var kb = Keyboard.current; return kb != null && kb[Bound(a)].isPressed; }
        static bool ActionDown(int a) { var kb = Keyboard.current; return kb != null && kb[Bound(a)].wasPressedThisFrame; }
        public static string KeyName(int action) { return Bound(action).ToString(); }

        /// <summary>Binds the next pressed key to an action. Returns true when done (Esc cancels).</summary>
        public static bool TryRebind(int action)
        {
            var kb = Keyboard.current;
            if (kb == null) return true;
            if (kb.escapeKey.wasPressedThisFrame) return true;
            foreach (var k in kb.allKeys)
            {
                if (k == null || !k.wasPressedThisFrame) continue;
                var code = k.keyCode;
                // keys with a fixed meaning cannot be taken
                if (code == Key.M || code == Key.P || code == Key.F3 || code == Key.F11 || code == Key.Enter) return false;
                var keys = Save.D.keys;
                if (keys == null || keys.Length != ActionNames.Length) { var n = new int[ActionNames.Length]; if (keys != null) System.Array.Copy(keys, n, Mathf.Min(keys.Length, n.Length)); keys = n; }
                Key old = Bound(action);
                for (int i = 0; i < ActionNames.Length; i++) if (i != action && Bound(i) == code) keys[i] = (int)old;   // swap
                keys[action] = (int)code;
                Save.D.keys = keys;
                Save.Flush();
                return true;
            }
            return false;
        }

        public static bool NavigatePressed
        {
            get
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame ||
                                   kb.rightArrowKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame ||
                                   kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)) return true;
                var g = Gamepad.current;
                return g != null && (g.dpad.up.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame || g.dpad.left.wasPressedThisFrame ||
                                     g.dpad.right.wasPressedThisFrame || g.leftStick.ReadValue().sqrMagnitude > 0.5f);
            }
        }
        public static bool PointerUsed { get { var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; } }
        public static bool KeyboardDriving
        {
            get
            {
                for (int i = 0; i < 4; i++) if (ActionHeld(i)) return true;
                var kb = Keyboard.current;
                return kb != null && (kb.upArrowKey.isPressed || kb.downArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed);
            }
        }
        public static bool TouchUsed { get { var t = Touchscreen.current; return t != null && t.primaryTouch.press.wasPressedThisFrame; } }
#else
        static KeyCode Map(K k)
        {
            switch (k)
            {
                case K.Up: return KeyCode.UpArrow;
                case K.Down: return KeyCode.DownArrow;
                case K.Left: return KeyCode.LeftArrow;
                case K.Right: return KeyCode.RightArrow;
                case K.W: return KeyCode.W;
                case K.A: return KeyCode.A;
                case K.S: return KeyCode.S;
                case K.D: return KeyCode.D;
                case K.Space: return KeyCode.Space;
                case K.Escape: return KeyCode.Escape;
                case K.P: return KeyCode.P;
                case K.C: return KeyCode.C;
                case K.H: return KeyCode.H;
                case K.M: return KeyCode.M;
                case K.F3: return KeyCode.F3;
                case K.F11: return KeyCode.F11;
                case K.Enter: return KeyCode.Return;
                default: return KeyCode.Backspace;
            }
        }

        static bool Held(K k) { return Input.GetKey(Map(k)); }
        static bool Down(K k) { return Input.GetKeyDown(Map(k)); }
        static float PadGas { get { return 0f; } }
        static float PadBrake { get { return 0f; } }
        static float PadSteer { get { return 0f; } }
        static bool PadHandbrake { get { return false; } }
        static bool PadPause { get { return false; } }
        static bool PadCamera { get { return false; } }
        static bool PadReset { get { return false; } }
        static bool PadShiftUp { get { return false; } }
        static bool PadShiftDown { get { return false; } }
        static bool ActionHeld(int a) { return Held(DefaultKeys[a]); }
        static bool ActionDown(int a) { return Down(DefaultKeys[a]); }
        public static string KeyName(int action) { return DefaultKeys[action].ToString(); }
        public static bool TryRebind(int action) { return true; }
        public static bool NavigatePressed { get { return Down(K.Up) || Down(K.Down) || Down(K.Left) || Down(K.Right); } }
        public static bool PointerUsed { get { return Input.GetMouseButtonDown(0); } }
        public static bool KeyboardDriving { get { return Held(K.W) || Held(K.S) || Held(K.A) || Held(K.D) || Held(K.Up) || Held(K.Down); } }
        public static bool TouchUsed { get { return Input.touchCount > 0; } }
#endif

        // ------------------------------------------------------------------ driving axes
        /// <summary>Keyboard / gamepad / injected "forward" (W, Up arrow, right trigger).</summary>
        public static float KeyGas
        {
            get
            {
                float v = (ActionHeld(0) || Held(K.Up)) ? 1f : 0f;
                v = Mathf.Max(v, PadGas);
                if (Injecting) v = Mathf.Max(v, injGas);
                return v;
            }
        }

        /// <summary>Keyboard / gamepad / injected "back" (S, Down arrow, left trigger).</summary>
        public static float KeyBrake
        {
            get
            {
                float v = (ActionHeld(1) || Held(K.Down)) ? 1f : 0f;
                v = Mathf.Max(v, PadBrake);
                if (Injecting) v = Mathf.Max(v, injBrake);
                return v;
            }
        }

        public static float Gas { get { return Mathf.Max(KeyGas, TouchGas ? 1f : 0f); } }
        public static float Brake { get { return Mathf.Max(KeyBrake, TouchBrake ? 1f : 0f); } }

        public static float Steer
        {
            get
            {
                float k = 0f;
                if (ActionHeld(2) || Held(K.Left)) k -= 1f;
                if (ActionHeld(3) || Held(K.Right)) k += 1f;
                float v = k + PadSteer + TouchSteer;
                if (Injecting) v += injSteer;
                return Mathf.Clamp(v, -1f, 1f);
            }
        }

        public static bool Handbrake { get { return ActionHeld(4) || PadHandbrake || (Injecting && injHandbrake); } }

        // ------------------------------------------------------------------ buttons
        public static bool PausePressed { get { return Down(K.Escape) || Down(K.P) || PadPause; } }
        public static bool CameraPressed { get { return ActionDown(5) || PadCamera; } }
        public static bool HornPressed { get { return ActionDown(6); } }
        public static bool ResetPressed { get { return ActionDown(7) || PadReset; } }
        public static bool ShiftUpPressed { get { return ActionDown(8) || PadShiftUp; } }
        public static bool ShiftDownPressed { get { return ActionDown(9) || PadShiftDown; } }
        public static bool MutePressed { get { return Down(K.M); } }
        public static bool FpsPressed { get { return Down(K.F3); } }
        public static bool FullscreenPressed { get { return Down(K.F11); } }
        public static bool ConfirmPressed { get { return Down(K.Enter) || Down(K.Space); } }
    }
}
