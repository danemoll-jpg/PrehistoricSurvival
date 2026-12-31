using UnityEngine;

namespace Prehistoric
{
    /// <summary>Sets your own head exactly under your eyes after the body has been posed, so that you look along your own snout.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class RexSnout : MonoBehaviour
    {
        /// <summary>Where the eyes look from in the model's own measure (size 1): just over the brow, between the eyes.</summary>
        public static readonly Vector3 Seat = new Vector3(0, 51.8f, 46.5f); public Tyrant who; Transform head, model; Quaternion rest; Vector3 seat; bool init;
        void Start() { head = GetComponent<Animal>().Bone("head"); model = transform.GetChild(0); rest = Quaternion.Inverse(transform.rotation) * head.rotation; seat = Quaternion.Inverse(transform.rotation) * (transform.TransformPoint(Seat) - head.position); init = true; }
        void LateUpdate() { if (!init || Time.deltaTime <= 0) return; var c = who.cam.transform; float p = Mathf.Clamp(who.Pitch, -34, 40); var q = Quaternion.LookRotation(who.Fwd) * Quaternion.Euler(p + (Mathf.DeltaAngle(0, c.eulerAngles.x) - p) * .75f, 0, Mathf.DeltaAngle(0, c.eulerAngles.z)); head.rotation = q * rest; model.position += c.position - (head.position + q * seat); }
    }
}
