using UnityEngine;

namespace Prehistoric
{
    /// <summary>Beside the listener in a muted run: whatever arrives, nothing leaves.</summary>
    public sealed class Silence : MonoBehaviour { void OnAudioFilterRead(float[] data, int channels) => System.Array.Clear(data, 0, data.Length); }
}
