using UnityEngine;

namespace Prehistoric
{
    /// <summary>Your own body without its head, so that your eyes do not look at the inside of it.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class Headless : MonoBehaviour { public Animal body; void LateUpdate() { foreach (var n in new[] { "head", "neck2" }) { var b = body.Bone(n); if (b) b.localScale = Vector3.one * .001f; } } }
}
