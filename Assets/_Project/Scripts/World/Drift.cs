using UnityEngine;

namespace Prehistoric
{
    // Something that drifts slowly through the water and turns as it goes.
    public sealed class Drift : MonoBehaviour { public float wide = 9, pace = .12f, phase; Vector3 at; Quaternion q; void Start() { at = transform.position; q = transform.rotation; } void Update() { float t = Time.time * pace + phase; transform.SetPositionAndRotation(at + new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.7f) * .35f, Mathf.Cos(t * .8f)) * wide, q * Quaternion.Euler(Mathf.Sin(t * 1.3f) * 22, t * 40, Mathf.Cos(t) * 18)); } }
}
