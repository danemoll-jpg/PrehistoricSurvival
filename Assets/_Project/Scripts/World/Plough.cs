using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // An Eoredlichia crossing the open mud: it digs as it goes, throws up a cloud, and stops from time to time.
    public sealed class Plough : MonoBehaviour
    {
        public float pace = 6.4f; public float Done { get; private set; } public bool Digs { get; private set; } public float Cloud { get; private set; } public bool begun; public Vector3 Fwd => transform.forward; public Vector3 At => transform.position; public Vector3 Behind => transform.position - transform.forward * 13 + Vector3.up * 2.4f; readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>(); Transform[] ant; Transform head, t1, t2; float len, at, stop, puff, ph; int stops; static readonly float[] Stop = { .22f, .48f, .74f };
        void Awake() { var l = new List<Transform>(); foreach (var x in GetComponentsInChildren<Transform>()) { if (x != transform) rest[x] = x.localRotation; if (x.name.StartsWith("ant")) l.Add(x); if (x.name == "head") head = x; if (x.name == "tail1") t1 = x; if (x.name == "tail2") t2 = x; } ant = l.ToArray(); }
        Vector3 Way(float d) { var P = DawnLand.I.plough; for (int i = 1; i < P.Length; i++) { float s = (P[i] - P[i - 1]).magnitude; if (d <= s || i == P.Length - 1) { float t = Mathf.Clamp01(d / s); Vector3 a = P[Mathf.Max(0, i - 2)], b = P[i - 1], c = P[i], e = P[Mathf.Min(P.Length - 1, i + 1)]; return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - e) * (t * t) + (3 * b - a - 3 * c + e) * (t * t * t)); } d -= s; } return P[^1]; }
        public void Begin(float from = 0) { len = 0; var P = DawnLand.I.plough; for (int i = 1; i < P.Length; i++) len += (P[i] - P[i - 1]).magnitude; at = from * len; stops = 0; while (stops < 3 && Stop[stops] < from) stops++; stop = 0; Done = from; begun = false; Cloud = 0; Vector3 p = Way(at), q = Way(at + 2); transform.SetPositionAndRotation(DawnLand.On(p), Quaternion.LookRotation(q - p)); }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; if (len == 0) Begin(); stop -= dt; Digs = begun && stop <= 0 && Done < 1; if (Digs) { at += pace * dt; Done = Mathf.Clamp01(at / len); if (stops < 3 && Done > Stop[stops]) { stops++; stop = 4.2f; } } Cloud = Mathf.MoveTowards(Cloud, Digs ? 1 : 0, dt * (Digs ? .9f : .32f)); Vector3 p = DawnLand.On(Way(at)), q = Way(at + 3) - Way(at); q.y = 0; if (q.sqrMagnitude < .01f) q = transform.forward; var n = River.I.Normal(p); transform.SetPositionAndRotation(p + n * (Mathf.Abs(Mathf.Sin(ph * 2)) * .16f - .5f), Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(q, n), n), 1 - Mathf.Exp(-dt * 2.4f))); if (Digs) { ph += dt * 3.4f; if ((puff -= dt) < 0) { puff = .09f; DawnAir.I.Mud(transform.position - transform.forward * Random.Range(-4f, 11f) + transform.right * Random.Range(-6f, 6f) + Vector3.up * .8f, Random.Range(5f, 10f), .36f, 5.5f); } }
            foreach (var r in rest) r.Key.localRotation = r.Value; Vector3 up = transform.up, rt = transform.right; for (int i = 0; i < ant.Length; i++) { ant[i].Rotate(up, Mathf.Sin(Time.time * 2.1f + i * 1.7f) * 11, Space.World); ant[i].Rotate(rt, Mathf.Sin(Time.time * 1.7f + i * 2.3f) * 7, Space.World); } float d = Digs ? 1 : 0; head.Rotate(rt, 3 + Mathf.Sin(ph * 2) * 2.5f * d, Space.World); t1.Rotate(rt, Mathf.Sin(ph * 2 + 1) * 1.6f * d, Space.World); t2.Rotate(rt, Mathf.Sin(ph * 2 + 2) * 2.2f * d, Space.World);
        }
    }
}
