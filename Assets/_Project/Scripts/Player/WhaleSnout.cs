using UnityEngine;

namespace Prehistoric
{
    /// <summary>Sets the head of your whale exactly under your eyes after the body has been posed, so that you look along your own snout.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class WhaleSnout : MonoBehaviour
    {
        /// <summary>Where the eyes look from in the model's own measure (size 1): just over the brow.</summary>
        public static readonly Vector3 Seat = new Vector3(0, 11.15f, 15.2f);
        public Fluke who; Transform head, model; Quaternion rest; Vector3 seat; bool init; void Start() { head = GetComponent<Animal>().Bone("head"); model = transform.GetChild(0); rest = Quaternion.Inverse(transform.rotation) * head.rotation; seat = Quaternion.Inverse(transform.rotation) * (transform.TransformPoint(who.seat) - head.position) / transform.lossyScale.x; init = true; }
        void LateUpdate() { if (!init || Time.deltaTime <= 0) return; var c = who.cam.transform; var q = Quaternion.LookRotation(who.Look) * Quaternion.Euler(0, 0, who.Roll); head.rotation = q * rest; model.position += c.position - (head.position + q * seat * transform.lossyScale.x); }
    }
}
