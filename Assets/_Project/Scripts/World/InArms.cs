using UnityEngine;

namespace Prehistoric
{
    /// <summary>A child held against your chest.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class InArms : MonoBehaviour
    { public Upright body, who; void LateUpdate() { var t = who.transform; transform.SetPositionAndRotation(t.position + Vector3.up * (4.6f - who.crouch * 2.5f) + t.forward * 2.0f + t.right * -.9f, t.rotation * Quaternion.Euler(0, 150, 0)); body.sit = 1; body.dangle = true; body.lookAt = t.position + t.forward * 30 + Vector3.up * 10; } }
}
