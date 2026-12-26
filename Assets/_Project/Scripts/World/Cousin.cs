using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // One of the group: walks on the bark from place to place, crosses on the thin branches, jumps the last bit.
    public sealed class Cousin : MonoBehaviour
    {
        public Animal body; public float size = 1, pace = 15; public bool child; struct Bit { public Vector3 a, b, ua, ub; public Limber l; public float u0, u1; public int kind; /* 0 walk, 1 thin branch, 2 leap, 3 ground */ public float len; }
        readonly List<Bit> way = new List<Bit>(); int at; float s, idle, turn; public int Node { get; private set; } = -1; public bool Moving => at < way.Count; public Vector3 At => transform.position; public Vector3 Up { get; private set; } = Vector3.up; public bool Wait; public Vector3? Look; Vector3 fwd = Vector3.forward; bool snapped; public int Leaps; const int Mask = ~(1 << 2);
        void Awake() { idle = Random.Range(0, 9f); }
        public void Put(int node) { way.Clear(); at = 0; Node = node; Up = Woods.I.up[node]; transform.position = Woods.I.place[node]; Snap(); Stand(); } public void PutAt(Vector3 p) { way.Clear(); at = 0; Node = -1; Up = Vector3.up; transform.position = Woods.Floor(p); Stand(); }
        void Stand() => transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, Up).sqrMagnitude > .01f ? Vector3.ProjectOnPlane(fwd, Up) : Vector3.Cross(Up, Vector3.right), Up);
        void Add(Vector3 a, Vector3 b, Vector3 ua, Vector3 ub, int kind) => way.Add(new Bit { a = a, b = b, ua = ua, ub = ub, kind = kind, len = Mathf.Max(.5f, (b - a).magnitude) });
        void Walk(int from, int to) { var W = Woods.I; var p = W.Path(from, to); if (p.Count == 0) { Add(W.place[from], W.place[to], W.up[from], W.up[to], 2); return; } for (int i = 1; i < p.Count; i++) Add(W.place[p[i - 1]], W.place[p[i]], W.up[p[i - 1]], W.up[p[i]], (W.place[p[i]] - W.place[p[i - 1]]).magnitude > 22 ? 2 : 0); }
        /// <summary>To a place on any tree, over the thin branches.</summary>
        public void GoTo(int node)
        {
            var W = Woods.I; way.Clear(); at = 0; s = 0; int cur = Node; if (cur < 0) { cur = W.Nearest(At, 0); Add(At, W.place[cur], Up, W.up[cur], 2); } int t = W.Tree(cur); foreach (int k in W.Trees(t, W.Tree(node))) { var e = W.link[k]; int a = (int)e.x, b = (int)e.y; if ((int)e.z != t) (a, b) = (b, a); Walk(cur, a); Cross(k, a, b); cur = b; t = W.Tree(b); } Walk(cur, node); Node = node;
        }
        public void Cross(int k, int a, int b)
        {
            var W = Woods.I; var l = W.Thin(k); if (!l || (W.place[a] - W.place[b]).magnitude < 14) { Add(W.place[a], W.place[b], W.up[a], W.up[b], 2); return; } bool own = (l.transform.position - W.place[a]).sqrMagnitude < (l.transform.position - W.place[b]).sqrMagnitude; float u0 = own ? .04f : .86f, u1 = own ? .86f : .04f; Vector3 p0 = l.At(u0), p1 = l.At(u1);
            Add(W.place[a], p0, W.up[a], Vector3.up, own ? 0 : 2); way.Add(new Bit { l = l, u0 = u0, u1 = u1, kind = 1, len = (p1 - p0).magnitude, ua = Vector3.up, ub = Vector3.up }); Add(p1, W.place[b], Vector3.up, W.up[b], own ? 2 : 0);
        }
        /// <summary>Only over the gap: for the child on the bridge.</summary>
        public void OnlyCross(int k, int a, int b) { way.Clear(); at = 0; s = 0; Cross(k, a, b); Node = b; }
        /// <summary>Over the ground, and up a tree.</summary>
        public void Dash(Vector3 to, int node) { way.Clear(); at = 0; s = 0; Vector3 a = At, g = Woods.Floor(a); if (a.y - g.y > 8) { Vector3 foot = Woods.Floor(W0(a, to)); Add(a, foot + Vector3.up * 14, Up, (foot - Woods.I.trunk[Woods.I.NearestTree(a)]).normalized, 2); Add(foot + Vector3.up * 14, foot, Vector3.up, Vector3.up, 2); a = foot; } Add(a, to, Vector3.up, Vector3.up, 3); Add(to, Woods.I.place[node], Vector3.up, Woods.I.up[node], 2); Node = node; }
        static Vector3 W0(Vector3 a, Vector3 to) { Vector3 t = Woods.I.trunk[Woods.I.NearestTree(a)], d = to - t; d.y = 0; return t + d.normalized * 24; }
        void Snap() { if (Physics.SphereCast(transform.position + Up * 4, .4f, -Up, out var h, 7, Mask, QueryTriggerInteraction.Ignore)) { transform.position = Vector3.Lerp(transform.position, h.point, snapped ? .35f : 1); snapped = true; } }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return; idle += dt; Vector3 was = transform.position; bool fly = false; float sp = 0;
            if (Moving && !(Wait && way[at].kind != 2))
            {
                var b = way[at]; float v = b.kind switch { 2 => 30, 3 => 40, 1 => pace * .85f, _ => pace }; s += v * dt / b.len; float k = Mathf.Clamp01(s); Vector3 p = b.kind == 1 ? b.l.At(Mathf.Lerp(b.u0, b.u1, k)) + Vector3.up * .5f : Vector3.Lerp(b.a, b.b, k); if (b.kind == 1) b.l.Load(p, .5f * size); if (b.kind == 2) { fly = b.len > 5; p += Vector3.up * (Mathf.Sin(k * Mathf.PI) * Mathf.Min(b.len * .14f, 9)); } Up = Vector3.Slerp(b.ua, b.ub, k).normalized; if (Up.sqrMagnitude < .5f) Up = Vector3.up; transform.position = p; if (b.kind == 0) Snap(); else if (b.kind == 3) transform.position = Woods.Floor(p); else snapped = false;
                sp = b.kind == 2 ? 0 : v; Vector3 d = transform.position - was; d = Vector3.ProjectOnPlane(d, Up); if (d.sqrMagnitude > 1e-5f) fwd = Vector3.Slerp(fwd, d.normalized, 1 - Mathf.Exp(-dt * 8)); if (s >= 1) { s = 0; at++; if (b.kind == 2 && b.len > 9) { Leaps++; Sfx.At("land", transform.position, .5f, 90); } }
            }
            else if (Look.HasValue && (Look.Value - At).magnitude < 60) { Vector3 d = Vector3.ProjectOnPlane(Look.Value - At, Up).normalized; if (Vector3.Angle(fwd, d) > 70) fwd = Vector3.Slerp(fwd, d, 1 - Mathf.Exp(-dt * 2)); }
            Stand(); body.airborne = fly; body.speed = sp * .6f; body.stride += sp * dt / (body.strideLength * 2 * size); body.lookAt = Look; body.crouch = Moving ? 0 : .6f + .2f * Mathf.Sin(idle * .3f);
        }
    }
}
