using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Wings on any of the small flyers: beats, glides, or folds them. Works after the legs have been set.
    [DefaultExecutionOrder(60)]
    public sealed class Flutter : MonoBehaviour
    {
        public float beat, fold = 1, rate = 5, wide = 38, down = 60 /* how far they hang when folded, degrees */, back = 30; float b, f = 1, ph; readonly List<(Transform t, int n, Quaternion r)> w = new List<(Transform, int, Quaternion)>();
        void Awake() { foreach (var x in GetComponentsInChildren<Transform>()) if (x.name.StartsWith("wing") && x.name.Length > 5) w.Add((x, x.name[4] - '0', x.localRotation)); }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; b = Mathf.MoveTowards(b, beat, dt * 4); f = Mathf.MoveTowards(f, fold, dt * 4); ph += dt * Mathf.Lerp(.4f, rate, b) * 6.283f; foreach (var (t, _, r) in w) t.localRotation = r; Vector3 fw = transform.forward, up = transform.up, rt = transform.right;
            foreach (var (t, n, _) in w) { float k = t.name.EndsWith(".L") ? Left : -Left, a = n == 1 ? Mathf.Sin(ph) * Mathf.Lerp(3, wide, b) * (1 - f) + 6 * (1 - f) : Mathf.Sin(ph - .6f * n) * Mathf.Lerp(2, wide * .5f, b) * (1 - f); t.Rotate(fw, k * (a - (n == 1 ? down * f : 0)), Space.World); if (f > 0 && n < 3) t.Rotate(up, k * (n == 1 ? back : 0) * f, Space.World); }
        }
        float left; float Left { get { if (left == 0) { left = 1; foreach (var (t, n, _) in w) if (n == 1 && t.name.EndsWith(".L")) left = Vector3.Dot(t.position - transform.position, transform.right) < 0 ? -1 : 1; } return left; } }
    }
}
