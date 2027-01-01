using UnityEngine;

namespace Prehistoric
{
    /// <summary>Sets your own head under your eyes after the body has been posed, swings the tusks, and moves your trunk.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class TuskHead : MonoBehaviour
    {
        /// <summary>Where the eyes look from in the model's own measure: before the brow, over the root of the trunk.</summary>
        public static readonly Vector3 Seat = new Vector3(0, 26.5f, 19.5f); public const float Chin = -13; public Matriarch who; Transform head, model; Quaternion rest; Vector3 seat; Trunk trunk; bool init; public Vector3 Tip => trunk.Tip;
        void Start() { var a = GetComponent<Animal>(); head = a.Bone("head"); model = transform.GetChild(0); rest = Quaternion.Inverse(transform.rotation) * head.rotation; seat = Quaternion.Inverse(transform.rotation) * (transform.TransformPoint(Seat) - head.position); trunk = new Trunk(a); init = true; }
        void LateUpdate() { if (!init || Time.deltaTime <= 0 || !who.enabled) return; var c = who.cam.transform; float p = Mathf.Clamp(who.Pitch, -30, 34) * .8f; var q = Quaternion.LookRotation(who.Fwd) * Quaternion.Euler(p + Chin, who.Sweep, Mathf.DeltaAngle(0, c.eulerAngles.z) - who.Sweep * .25f); head.rotation = q * rest; model.position += c.position - (head.position + q * seat); trunk.Pose(Time.deltaTime, who.Raised * 1.1f + (who.Running ? -.3f : 0) + who.Tuck, who.Grab, who.Speed, .8f); }
    }
}
