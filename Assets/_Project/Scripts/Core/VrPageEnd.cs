using UnityEngine;

namespace Prehistoric
{
    // Last of all drawing of texts: the sheet is done (Vr.cs).
    public sealed class VrPageEnd : MonoBehaviour { void OnGUI() { GUI.depth = -10000; if (Event.current.type == EventType.Repaint && Vr.On && Vr.I) Vr.I.PageEnd(); } }
}
