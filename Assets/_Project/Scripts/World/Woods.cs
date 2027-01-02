using UnityEngine;

namespace Prehistoric
{
    // What the ape's forest knows about itself: the places on every tree, which trees touch, the thin branches between them.
    public sealed class Woods : MonoBehaviour
    {
        public static Woods I { get; private set; } public Vector3[] place, up, trunk; public byte[] kind; /* 0 on a limb, 1 on a trunk, 2 a crown */ public int[] first; public Vector2Int[] walk; /* places next to each other */ public Vector4[] link; /* place, place, tree, tree */ public Limber[] limbers; public int home;
        void Awake() { I = this; for (int t = 0; t < trunk.Length; t++) { /* a leaning tree does not stand where its middle is: what counts is where the wood meets the ground */ var l = new System.Collections.Generic.List<int>(); for (int i = first[t]; i < first[t + 1]; i++) if (kind[i] == 1) l.Add(i); if (l.Count < 6) continue; l.Sort((a, b) => place[a].y.CompareTo(place[b].y)); Vector3 m = Vector3.zero; for (int i = 0; i < 6; i++) m += place[l[i]] / 6; m.y = trunk[t].y; if ((m - trunk[t]).magnitude > 12) trunk[t] = m; } } void OnEnable() => I = this;
        System.Collections.Generic.List<int>[] near; public Limber Thin(int l) { Vector3 a = place[(int)link[l].x], b = place[(int)link[l].y]; Limber o = null; float d = 15; foreach (var x in limbers) { float e = Mathf.Min((x.transform.position - a).magnitude + Vector3.Angle(x.transform.forward, b - a) * .2f, (x.transform.position - b).magnitude + Vector3.Angle(x.transform.forward, a - b) * .2f); if (e < d) { d = e; o = x; } } return o; }
        /// <summary>The way on the bark of one tree, from place to place.</summary>
        public System.Collections.Generic.List<int> Path(int a, int b)
        {
            if (near == null) { near = new System.Collections.Generic.List<int>[place.Length]; foreach (var e in walk) { (near[e.x] ??= new System.Collections.Generic.List<int>()).Add(e.y); (near[e.y] ??= new System.Collections.Generic.List<int>()).Add(e.x); } }
            var o = new System.Collections.Generic.List<int>(); var cost = new System.Collections.Generic.Dictionary<int, float> { [a] = 0 }; var from = new System.Collections.Generic.Dictionary<int, int>(); var open = new System.Collections.Generic.List<int> { a }; while (open.Count > 0) { int k = 0; for (int i = 1; i < open.Count; i++) if (cost[open[i]] < cost[open[k]]) k = i; int p = open[k]; open.RemoveAt(k); if (p == b) { while (p != a) { o.Insert(0, p); p = from[p]; } o.Insert(0, a); return o; } if (near[p] == null) continue; foreach (int q in near[p]) { float c = cost[p] + (place[q] - place[p]).magnitude; if (!cost.TryGetValue(q, out float w) || c < w) { cost[q] = c; from[q] = p; if (!open.Contains(q)) open.Add(q); } } } return o;
        }
        int limbAt = -1; Vector3 limbBy = Vector3.one * 1e6f;
        /// <summary>The limb under somebody at p: its middle line on top, which way it runs and which way is its top. false on a trunk, in a crown, or where a limb begins.</summary>
        public bool Limb(Vector3 p, out Vector3 on, out Vector3 axis, out Vector3 top)
        {
            on = axis = top = default; if ((p - limbBy).sqrMagnitude > 1) { limbBy = p; limbAt = Nearest(p); } int i = limbAt; if (i < 0 || kind[i] != 0) return false; int a = -1, b = -1; foreach (int j in new[] { i - 1, i + 1 }) if (j >= 0 && j < place.Length && kind[j] == 0 && (place[j] - place[i]).sqrMagnitude < 144) { if (j < i) a = j; else b = j; } if (a < 0 && b < 0) return false;
            Vector3 A = place[a < 0 ? i : a], B = place[b < 0 ? i : b]; axis = (B - A).normalized; if (Mathf.Abs(axis.y) > .72f) return false; on = place[i] + axis * Vector3.Dot(p - place[i], axis); if ((p - on).sqrMagnitude > 196) return false; top = Vector3.ProjectOnPlane(Vector3.up, axis).normalized; return true;
        }
        /// <summary>From tree to tree over the links: the links to take, in order.</summary>
        public System.Collections.Generic.List<int> Trees(int a, int b)
        {
            var from = new System.Collections.Generic.Dictionary<int, int> { [a] = -1 }; var q = new System.Collections.Generic.Queue<int>(); q.Enqueue(a); while (q.Count > 0) { int t = q.Dequeue(); if (t == b) break; for (int l = 0; l < link.Length; l++) { int x = (int)link[l].z, y = (int)link[l].w, o = x == t ? y : y == t ? x : -1; if (o < 0 || from.ContainsKey(o)) continue; from[o] = l; q.Enqueue(o); } } var r = new System.Collections.Generic.List<int>(); if (!from.ContainsKey(b)) return r; for (int t = b; t != a;) { int l = from[t]; r.Insert(0, l); t = (int)link[l].z == t ? (int)link[l].w : (int)link[l].z; } return r;
        }
        static readonly RaycastHit[] hits = new RaycastHit[24]; /// <summary>The forest floor under a point.</summary>
        public static Vector3 Floor(Vector3 p) { int n = Physics.RaycastNonAlloc(new Vector3(p.x, 90, p.z), Vector3.down, hits, 160, ~(1 << 2), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var q = hits[i].collider.transform.parent; if (q && q.name == "Ground") return hits[i].point; } return new Vector3(p.x, 6, p.z); }
        public int NearestTree(Vector3 p, bool high = true) { int b = 0; float d = 1e9f; for (int i = 0; i < trunk.Length; i++) { float e = (new Vector2(trunk[i].x - p.x, trunk[i].z - p.z)).sqrMagnitude; if (e < d) { d = e; b = i; } } return b; }
        /// <summary>Places on the limbs of a tree, well apart, those nearest to a point first.</summary>
        public System.Collections.Generic.List<int> Seats(int tree, Vector3 by, float apart, float lo = 85, float hi = 215)
        { var c = new System.Collections.Generic.List<int>(); for (int i = first[tree]; i < first[tree + 1]; i++) if (kind[i] == 0 && up[i].y > .6f && place[i].y > lo && place[i].y < hi) c.Add(i); c.Sort((x, y) => (place[x] - by).sqrMagnitude.CompareTo((place[y] - by).sqrMagnitude)); var o = new System.Collections.Generic.List<int>(); foreach (int i in c) { bool ok = true; foreach (int j in o) if ((place[i] - place[j]).magnitude < apart) ok = false; if (ok) o.Add(i); } return o; }
        public int Tree(int p) { int t = 0; while (t + 2 < first.Length && first[t + 1] <= p) t++; return t; }
        public int Nearest(Vector3 q, int k = -1) { int b = -1; float d = 1e9f; for (int i = 0; i < place.Length; i++) if (k < 0 || kind[i] == k) { float e = (place[i] - q).sqrMagnitude; if (e < d) { d = e; b = i; } } return b; }
    }
}
