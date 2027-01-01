using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // The shape of an owl, yours and everybody else's: beats and glides, folds its wings on a branch, brings its feet forward to strike.
    public sealed class OwlBody : MonoBehaviour
    {
        public Transform model; public Vector3 centre; public float upright = 50; public bool own; public float beat /* 0 glide, 1 full strokes */, rate = 3, claws, reach /* legs further forward, so that you see your own feet strike */, fold, turn /* the head, degrees */, nod; float flap, b, c, f; readonly Dictionary<string, Transform> B = new Dictionary<string, Transform>(); readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>(); public float Stroke => Mathf.Sin(flap * 6.283f); public System.Action Down; bool up;
        void Awake() { foreach (var x in model.GetComponentsInChildren<Transform>()) { B[x.name] = x; rest[x] = x.localRotation; } } public Transform Bone(string n) => B.TryGetValue(n, out var x) ? x : null;
        public void Snap() { b = beat; c = claws; f = fold; }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; b = Mathf.MoveTowards(b, beat, dt * 4); c = Mathf.MoveTowards(c, claws, dt * 5); f = Mathf.MoveTowards(f, fold, dt * 2.6f); foreach (var r in rest) if (r.Key != model) r.Key.localRotation = r.Value; flap += dt * Mathf.Lerp(.5f, rate, b); float w = Stroke * Mathf.Lerp(3, 36, b) * (1 - f), lag = Mathf.Sin(flap * 6.283f - .9f) * Mathf.Lerp(3, 24, b) * (1 - f); if (Stroke > .5f) up = true; else if (up && Stroke < 0) { up = false; if (b > .3f && f < .5f) Down?.Invoke(); }
            model.localRotation = Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(upright, upright - 34, c), 0, f), 0, 0); model.localPosition = -(model.localRotation * centre); Vector3 ax = transform.forward, rt = transform.right, uy = transform.up;
            foreach (var s in new[] { ".L", ".R" })
            {
                float k = Side(s); Turn("wing1" + s, ax, k * (w + 8) * (1 - f)); Turn("wing2" + s, ax, k * lag * .5f); Turn("wing3" + s, ax, k * lag * .6f); Turn("wing4" + s, ax, k * lag * .5f);
                // folded: the arm down along the side, the hand back along the tail
                if (f > 0) { Turn("wing1" + s, ax, -k * 74 * f); Turn("wing1" + s, uy, k * 12 * f); Turn("wing2" + s, rt, 16 * f); Turn("wing3" + s, rt, 14 * f); Turn("wing4" + s, rt, 10 * f); }
                float g = 1 - f; Turn("legU" + s, rt, Mathf.Lerp(-22, -62 - reach, c) * g); Turn("legL" + s, rt, Mathf.Lerp(48, 8, c) * g); Turn("foot" + s, rt, Mathf.Lerp(20, -35, c) * g);
            }
            Turn("neck", rt, Mathf.Lerp(-20, -5, c) * (1 - f) + nod * .4f); Turn("head", rt, Mathf.Lerp(-26, -5, c) * (1 - f) + nod * .6f); Turn("neck", uy, turn * .4f); Turn("head", uy, turn * .6f); Turn("tail1", rt, Mathf.Lerp(-14, 26, c) * (1 - f) + 8 * f); if (own && B.TryGetValue("head", out var h)) h.localScale = Vector3.one * .01f;
        }
        float Side(string s) => B.TryGetValue("wing1" + s, out var x) && Vector3.Dot(x.position - transform.position, transform.right) < 0 ? -1 : 1; void Turn(string n, Vector3 axis, float deg) { if (deg != 0 && B.TryGetValue(n, out var x)) x.Rotate(axis, deg, Space.World); }
    }
}
