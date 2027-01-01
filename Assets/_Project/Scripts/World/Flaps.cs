using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // Moves the Innovatiocaris model without recorded animations: a wave runs along the flaps on both sides, the two arms in front of the mouth open and close.
    public sealed class Flaps : MonoBehaviour
    {
        public float speed, turn, grab; /* -1 arms spread, 1 closed */ public Transform Head { get; private set; } readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>(); readonly List<Transform> back = new List<Transform>(), tail = new List<Transform>(); Transform[,] flap = new Transform[2, 10], arm = new Transform[2, 3]; float ph, bend, hold;
        void Awake() { var t = new Dictionary<string, Transform>(); foreach (var x in GetComponentsInChildren<Transform>()) { t[x.name] = x; if (x != transform) rest[x] = x.localRotation; } Head = t["head"]; foreach (var n in new[] { "spine", "chest", "neck", "head" }) back.Add(t[n]); for (int i = 1; i < 6; i++) tail.Add(t["tail" + i]); for (int s = 0; s < 2; s++) { string e = s == 0 ? ".L" : ".R"; for (int i = 0; i < 10; i++) flap[s, i] = t["flap" + i + e]; arm[s, 0] = t["armU" + e]; arm[s, 1] = t["armL" + e]; arm[s, 2] = t["hand" + e]; } ph = Random.Range(0, 6f); }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; foreach (var r in rest) r.Key.localRotation = r.Value; Vector3 up = transform.up, f = transform.forward, rt = transform.right; float go = Mathf.Clamp01(speed / 22); ph += dt * (3.2f + 9 * go); bend = Mathf.Lerp(bend, Mathf.Clamp(turn, -1, 1), 1 - Mathf.Exp(-dt * 3)); hold = Mathf.MoveTowards(hold, grab, dt * 5);
            foreach (var b in back) b.Rotate(up, bend * 5, Space.World); for (int i = 0; i < tail.Count; i++) { tail[i].Rotate(up, -bend * 6, Space.World); tail[i].Rotate(rt, Mathf.Sin(ph * .5f - i * .7f) * 2.2f, Space.World); }
            for (int s = 0; s < 2; s++) { float m = s == 0 ? 1 : -1; if (Vector3.Dot(flap[s, 5].position - transform.position, rt) > 0 == (s == 0)) m = -m; for (int i = 0; i < 10; i++) { float a = Mathf.Sin(ph + i * .78f); flap[s, i].Rotate(f, m * (a * (15 + 11 * go) - 4), Space.World); flap[s, i].Rotate(up, m * Mathf.Cos(ph + i * .78f) * 7, Space.World); }
                for (int k = 0; k < 3; k++) { arm[s, k].Rotate(up, m * (-hold * (k == 0 ? 9 : 15) + Mathf.Sin(Time.time * 1.3f + s * 2 + k) * 2), Space.World); arm[s, k].Rotate(rt, hold < 0 ? hold * 13 : hold * 10, Space.World); } }
        }
    }
}
