using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // A Hallucigenia: walks slowly on seven pairs of soft legs, its spines upright. After it has pricked somebody it creeps away.
    public sealed class Stilts : MonoBehaviour
    {
        public float pace = 1.1f, phase; readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>(); readonly Transform[,] leg = new Transform[14, 2]; readonly List<Transform> back = new List<Transform>(); Transform head; float ph, turn, jolt; Vector3 home; float way;
        public void Jolt() => jolt = 1;
        void Awake() { var t = new Dictionary<string, Transform>(); foreach (var x in GetComponentsInChildren<Transform>()) { t[x.name] = x; if (x != transform) rest[x] = x.localRotation; } for (int i = 0; i < 14; i++) { string e = i % 2 == 0 ? ".L" : ".R"; leg[i, 0] = t[$"leg{i / 2}U{e}"]; leg[i, 1] = t[$"leg{i / 2}L{e}"]; } foreach (var n in new[] { "spine", "chest", "neck", "tail1", "tail2" }) back.Add(t[n]); head = t["head"]; }
        void Start() { home = transform.position; way = transform.eulerAngles.y; }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; jolt = Mathf.MoveTowards(jolt, 0, dt * .8f); Vector3 p = transform.position, o = home - p; o.y = 0; float go = pace * (1 + jolt * 2); turn = Mathf.Sin(Time.time * .23f + phase) * 9; if (o.magnitude > 7) turn = Mathf.Clamp(Vector3.SignedAngle(transform.forward, o, Vector3.up), -40, 40); way += turn * dt; Vector3 f = Quaternion.Euler(0, way, 0) * Vector3.forward; p += f * (go * dt); p = DawnLand.On(p); transform.SetPositionAndRotation(p, Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(f, River.I.Normal(p)), River.I.Normal(p)), 1 - Mathf.Exp(-dt * 3))); ph += go * dt * 1.9f;
            foreach (var r in rest) r.Key.localRotation = r.Value; Vector3 rt = transform.right, up = transform.up; for (int i = 0; i < 14; i++) { float a = ph * 2.2f - (i / 2) * .85f + (i % 2) * 3.14f, s = Mathf.Sin(a), l = Mathf.Max(0, Mathf.Cos(a)); leg[i, 0].Rotate(rt, -s * 13, Space.World); leg[i, 1].Rotate(rt, s * 5 + l * 22, Space.World); } for (int i = 0; i < back.Count; i++) { back[i].Rotate(up, Mathf.Sin(ph * .5f + i) * 2.5f, Space.World); back[i].Rotate(rt, Mathf.Sin(Time.time * .8f + i * 1.2f + phase) * 1.2f - jolt * 3, Space.World); } head.Rotate(rt, Mathf.Sin(Time.time * .7f + phase) * 9 + 4, Space.World); head.Rotate(up, Mathf.Sin(Time.time * .5f + phase * 2) * 12, Space.World);
        }
    }
}
