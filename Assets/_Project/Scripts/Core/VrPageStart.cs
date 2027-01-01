using UnityEngine;

namespace Prehistoric
{
    // First of all drawing of texts: from here on it goes onto the sheet (Vr.cs).
    public sealed class VrPageStart : MonoBehaviour { void OnGUI() { GUI.depth = 10000; if (Event.current.type == EventType.Repaint && Vr.On && Vr.I) Vr.I.PageStart(); } }
}
