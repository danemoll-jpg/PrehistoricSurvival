using UnityEngine;

namespace Prehistoric
{
    /// <summary>A child held against your chest.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class InArms : MonoBehaviour
    { public Upright body, who; void LateUpdate() { var t = who.transform; transform.SetPositionAndRotation(t.position + Vector3.up * (Mathf.Lerp(4.9f, .7f, who.sit) - who.crouch * 2.5f) + t.forward * 4.2f + t.right * -.5f, t.rotation * Quaternion.Euler(0, 150, 0)); body.sit = 1; body.dangle = true; body.lookAt = t.position + t.forward * 30 + Vector3.up * 10; } }
}
