using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Moves a rigged fish without recorded animations: one wave runs from head to tail, the body bends into turns, the fins row and steer.
    public sealed class Fish : MonoBehaviour
    {
        public float propIn = 28, propFwd = 10; public float speed, turn, strike; public float raise; public float length = 30, amp = 1, fins = 1; float ph; readonly List<Transform> back = new List<Transform>(), tail = new List<Transform>(), fin = new List<Transform>(); readonly Dictionary<Transform, (Vector3 p, Quaternion q)> rest = new Dictionary<Transform, (Vector3, Quaternion)>(); Transform hips; float bend;
        public Transform Head { get; private set; }
        void Awake()
        {
            var t = new Dictionary<string, Transform>(); foreach (var x in GetComponentsInChildren<Transform>()) { t[x.name] = x; if (x != transform) rest[x] = (x.localPosition, x.localRotation); }
            hips = t["hips"]; Head = t["head"]; foreach (var n in new[] { "spine", "chest", "neck", "head" }) if (t.ContainsKey(n)) back.Add(t[n]); for (int i = 1; i < 6; i++) if (t.ContainsKey("tail" + i)) tail.Add(t["tail" + i]); foreach (var n in new[] { "armU", "legU" }) foreach (var s in new[] { ".L", ".R" }) if (t.ContainsKey(n + s)) fin.Add(t[n + s]); ph = Random.Range(0, 6f);
        }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; foreach (var r in rest) { r.Key.localPosition = r.Value.p; r.Key.localRotation = r.Value.q; } Vector3 up = transform.up, right = transform.right, f = transform.forward; float go = Mathf.Clamp01(speed / (length * .55f)), sc = length / 30;
            ph += dt * (1.6f + 9.5f * Mathf.Clamp01(speed / (length * .9f))) / Mathf.Sqrt(Mathf.Max(.3f, sc)); bend = Mathf.Lerp(bend, Mathf.Clamp(turn, -1, 1), 1 - Mathf.Exp(-dt * 4)); float a = amp * (3.2f + 9 * go);
            hips.Rotate(up, Mathf.Sin(ph) * a * .35f, Space.World); for (int i = 0; i < back.Count; i++) back[i].Rotate(up, Mathf.Sin(ph + (i + 1) * .75f) * a * Mathf.Lerp(.45f, .16f, i / 3f) + bend * 7, Space.World);
            for (int i = 0; i < tail.Count; i++) tail[i].Rotate(up, Mathf.Sin(ph - (i + 1) * .8f) * a * (1 + i * .35f) - bend * 9, Space.World);
            for (int i = 0; i < fin.Count; i++) { float s = i % 2 == 0 ? 1 : -1; fin[i].Rotate(f, s * fins * (8 * Mathf.Sin(ph * .7f + i) + 10 * (1 - go)), Space.World); fin[i].Rotate(right, fins * (6 * Mathf.Sin(ph * .7f + i * 1.3f) + strike * 20), Space.World); }
            if (raise > 0)
            {   // propped up on its fins, looking about
                hips.Rotate(right, -raise * 5, Space.World); for (int i = 0; i < back.Count; i++) back[i].Rotate(right, -raise * (i < 2 ? 5 : 2), Space.World); Head.Rotate(up, Mathf.Sin(Time.time * .5f) * 14 * raise, Space.World); for (int i = 0; i < 2 && i < fin.Count; i++) { float s = i == 0 ? 1 : -1; fin[i].Rotate(f, s * raise * propIn, Space.World); fin[i].Rotate(right, raise * propFwd, Space.World); }
            }
            if (strike > 0) Head.Rotate(right, -strike * 16, Space.World);
        }
    }
}
