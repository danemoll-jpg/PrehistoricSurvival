using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    /// <summary>Sets your own head exactly under your eyes after the body has been posed, so that you look along your own snout.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class Snout : MonoBehaviour
    {
        public Lurker who; Transform head, model; Quaternion rest; Vector3 seat; bool init; void Start() { head = GetComponent<Animal>().Bone("head"); model = transform.GetChild(0); rest = Quaternion.Inverse(transform.rotation) * head.rotation; seat = Quaternion.Inverse(transform.rotation) * (transform.TransformPoint(new Vector3(0, 7.95f, 10.55f)) - head.position); init = true; }
        void LateUpdate() { if (!init || Time.deltaTime <= 0) return; var c = who.cam.transform; float p = Mathf.Clamp(who.Pitch, -40, 35); var q = Quaternion.LookRotation(who.Fwd) * Quaternion.Euler(p + (who.Pitch - p) * .6f, 0, Mathf.DeltaAngle(0, c.eulerAngles.z)); head.rotation = q * rest; model.position += c.position - (head.position + q * seat); }
    }
}
