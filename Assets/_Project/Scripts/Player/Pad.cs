using UnityEngine;
using UnityEngine.InputSystem;

namespace Prehistoric
{
    // All controls, controller first. The check (Check.cs) can press them too.
    public static class Pad
    {
        public static bool Scripted; public static Vector2 SMove, SLook; public static bool SJump, SRun, SUse, SEat, SFreeze, SSniff;
        static Gamepad G => Gamepad.current; static Keyboard K => Keyboard.current;
        public static bool UsingPad => Gamepad.all.Count > 0;
        static Vector2 Dead(Vector2 v, float d) { float m = v.magnitude; return m < d ? Vector2.zero : v / m * Mathf.Clamp01((m - d) / (.95f - d)); }
        public static Vector2 Move { get { if (Scripted) return SMove; Vector2 v = G != null ? Dead(G.leftStick.ReadValue(), .16f) : Vector2.zero; if (K != null) { v.x += (K.dKey.isPressed ? 1 : 0) - (K.aKey.isPressed ? 1 : 0); v.y += (K.wKey.isPressed ? 1 : 0) - (K.sKey.isPressed ? 1 : 0); } return Vector2.ClampMagnitude(v, 1); } }
        /// <summary>degrees this frame</summary>
        public static Vector2 Look { get { if (Scripted) return SLook * Time.deltaTime; Vector2 v = Vector2.zero; if (G != null) { var s = Dead(G.rightStick.ReadValue(), .13f); v += s * (s.magnitude * 175f * Time.deltaTime); } if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked) v += Mouse.current.delta.ReadValue() * .08f; return v; } }
        static bool Tap(ref bool s) { bool r = s; s = false; return r; }
        public static bool Jump => Scripted ? Tap(ref SJump) : (G != null && G.buttonSouth.wasPressedThisFrame) || (K != null && K.spaceKey.wasPressedThisFrame);
        public static bool Run => Scripted ? SRun : (G != null && (G.rightTrigger.ReadValue() > .35f || G.leftStickButton.isPressed)) || (K != null && K.leftShiftKey.isPressed);
        public static bool Freeze => Scripted ? SFreeze : (G != null && (G.leftTrigger.ReadValue() > .35f || G.buttonEast.isPressed)) || (K != null && K.leftCtrlKey.isPressed);
        public static bool Sniff => Scripted ? Tap(ref SSniff) : (G != null && (G.rightShoulder.wasPressedThisFrame || G.leftShoulder.wasPressedThisFrame)) || (K != null && K.rKey.wasPressedThisFrame);
        public static bool Use => Scripted ? Tap(ref SUse) : (G != null && G.buttonWest.wasPressedThisFrame) || (K != null && K.eKey.wasPressedThisFrame);
        public static bool Eat => Scripted ? Tap(ref SEat) : (G != null && G.buttonNorth.wasPressedThisFrame) || (K != null && K.qKey.wasPressedThisFrame);
        public static bool Pause => (G != null && G.startButton.wasPressedThisFrame) || (K != null && K.escapeKey.wasPressedThisFrame);
        public static bool Quit => (G != null && G.selectButton.wasPressedThisFrame) || (K != null && K.f10Key.wasPressedThisFrame);
        public static void Rumble(float low, float high) { if (Scripted || G == null) return; G.SetMotorSpeeds(low, high); }
        public static string N(string pad, string key) => UsingPad ? pad : key;
    }
}
