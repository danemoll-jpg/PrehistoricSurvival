using UnityEngine;
using UnityEngine.InputSystem;

namespace Prehistoric
{
    // All controls, controller first. The check (Check.cs) can press them too.
    public static class Pad
    {
        public static bool Scripted; public static Vector2 SMove, SLook; public static bool SJump, SRun, SUse, SEat, SFreeze, SSniff, SHold, SJumpHold; public static int SPick;
        static Gamepad G => Gamepad.current; static Keyboard K => Keyboard.current;
        public static bool UsingPad => Gamepad.all.Count > 0;
        static Vector2 Dead(Vector2 v, float d) { float m = v.magnitude; return m < d ? Vector2.zero : v / m * Mathf.Clamp01((m - d) / (.95f - d)); }
        public static Vector2 Move { get { if (Scripted) return SMove; Vector2 v = G != null ? Dead(G.leftStick.ReadValue(), .16f) : Vector2.zero; if (K != null) { v.x += (K.dKey.isPressed ? 1 : 0) - (K.aKey.isPressed ? 1 : 0); v.y += (K.wKey.isPressed ? 1 : 0) - (K.sKey.isPressed ? 1 : 0); } return Vector2.ClampMagnitude(v, 1); } }
        /// <summary>degrees this frame</summary>
        public static Vector2 Look { get { if (Scripted) return SLook * Time.deltaTime; if (Vr.On) return Vr.Steer(); /* the head looks */ Vector2 v = Vector2.zero; if (G != null) { var s = Dead(G.rightStick.ReadValue(), .13f); v += s * (s.magnitude * 175f * Time.deltaTime); } if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked) v += Mouse.current.delta.ReadValue() * .08f; return v; } }
        /// <summary>The right stick to the sides, for turning in the headset.</summary>
        public static float Turning => G != null ? Dead(G.rightStick.ReadValue(), .2f).x : 0;
        static bool Tap(ref bool s) { bool r = s; s = false; return r; }
        public static bool Jump => Scripted ? Tap(ref SJump) : !Words.Waiting && ((G != null && G.buttonSouth.wasPressedThisFrame) || (K != null && K.spaceKey.wasPressedThisFrame));
        public static bool JumpHeld => Scripted ? SJumpHold : (G != null && G.buttonSouth.isPressed) || (K != null && K.spaceKey.isPressed);
        /// <summary>Chapters where the two triggers are the two hands: then a click on the left stick runs until you let go of it, and B alone keeps still.</summary>
        public static bool Hands; static bool runs; public static bool SLeft, SRight; public static bool Left => Scripted ? SLeft : (G != null && G.leftTrigger.ReadValue() > .3f) || (Mouse.current != null && Mouse.current.leftButton.isPressed); public static bool Right => Scripted ? SRight : (G != null && G.rightTrigger.ReadValue() > .3f) || (Mouse.current != null && Mouse.current.rightButton.isPressed);
        static bool Clicked() { if (G == null) return false; if (G.leftStickButton.wasPressedThisFrame) runs = true; if (G.leftStick.ReadValue().magnitude < .3f) runs = false; return runs; }
        public static bool Run => Scripted ? SRun : Hands ? Clicked() || (K != null && K.leftShiftKey.isPressed) : (G != null && (G.rightTrigger.ReadValue() > .35f || G.leftStickButton.isPressed)) || (K != null && K.leftShiftKey.isPressed);
        public static bool Freeze => Scripted ? SFreeze : Hands ? (G != null && G.buttonEast.isPressed) || (K != null && K.leftCtrlKey.isPressed) : (G != null && (G.leftTrigger.ReadValue() > .35f || G.buttonEast.isPressed)) || (K != null && K.leftCtrlKey.isPressed);
        public static bool Sniff => Scripted ? Tap(ref SSniff) : (G != null && (G.rightShoulder.wasPressedThisFrame || G.leftShoulder.wasPressedThisFrame)) || (K != null && K.rKey.wasPressedThisFrame);
        /// <summary>-1 / +1: choose the one before or after among what is in the cheeks</summary>
        public static int Pick { get { if (Scripted) { int v = SPick; SPick = 0; return v; } int r = 0; if (G != null) r += (G.dpad.right.wasPressedThisFrame ? 1 : 0) - (G.dpad.left.wasPressedThisFrame ? 1 : 0); if (K != null) r += (K.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (K.leftArrowKey.wasPressedThisFrame ? 1 : 0); return Mathf.Clamp(r, -1, 1); } }
        public static int SLevel; /// <summary>-1 / +1: quieter or louder</summary>
        public static int Level { get { if (Scripted) { int v = SLevel; SLevel = 0; return v; } int r = 0; if (G != null) r += (G.dpad.up.wasPressedThisFrame ? 1 : 0) - (G.dpad.down.wasPressedThisFrame ? 1 : 0); if (K != null) r += (K.upArrowKey.wasPressedThisFrame ? 1 : 0) - (K.downArrowKey.wasPressedThisFrame ? 1 : 0); return Mathf.Clamp(r, -1, 1); } }
        /// <summary>-1 / +1: quieter or louder on the first page, where up and down choose</summary>
        public static int Bump { get { if (Scripted) return 0; int r = 0; if (G != null) r += (G.rightShoulder.wasPressedThisFrame ? 1 : 0) - (G.leftShoulder.wasPressedThisFrame ? 1 : 0); if (K != null) r += (K.equalsKey.wasPressedThisFrame || K.numpadPlusKey.wasPressedThisFrame ? 1 : 0) - (K.minusKey.wasPressedThisFrame || K.numpadMinusKey.wasPressedThisFrame ? 1 : 0); return Mathf.Clamp(r, -1, 1); } }
        static float flickWas; static int flickFrame = -1, flickVal;
        /// <summary>-1 / +1 once per push of the left stick, for choosing on a card</summary>
        public static int Flick { get { if (flickFrame == Time.frameCount) return flickVal; flickFrame = Time.frameCount; float x = Move.x; flickVal = Mathf.Abs(x) > .6f && Mathf.Abs(flickWas) < .4f ? (int)Mathf.Sign(x) : 0; if (Mathf.Abs(x) < .4f || flickVal != 0) flickWas = x; return flickVal; } }
        public static bool Use => Scripted ? Tap(ref SUse) : !Words.Waiting && ((G != null && G.buttonWest.wasPressedThisFrame) || (K != null && K.eKey.wasPressedThisFrame));
        public static bool UseHeld => Scripted ? SHold : (G != null && G.buttonWest.isPressed) || (K != null && K.eKey.isPressed);
        public static bool Eat => Scripted ? Tap(ref SEat) : !Words.Waiting && ((G != null && G.buttonNorth.wasPressedThisFrame) || (K != null && K.qKey.wasPressedThisFrame));
        public static bool SBack; public static bool Back => Scripted ? Tap(ref SBack) : (G != null && G.buttonEast.wasPressedThisFrame) || (K != null && K.escapeKey.wasPressedThisFrame); public static bool SPause; public static bool Pause => Scripted ? SPause : ((G != null && G.startButton.wasPressedThisFrame) || (K != null && K.escapeKey.wasPressedThisFrame));
        public static bool Quit => !Scripted && ((G != null && G.selectButton.wasPressedThisFrame) || (K != null && K.f10Key.wasPressedThisFrame));
        public static void Rumble(float low, float high) { if (Scripted || G == null) return; G.SetMotorSpeeds(low, high); Vr.Buzz(low, high); }
        public static string N(string pad, string key) => UsingPad ? Vr.Hands ? Vr.Name(pad) : pad : key;
    }
}
