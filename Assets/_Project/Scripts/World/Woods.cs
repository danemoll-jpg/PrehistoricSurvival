using UnityEngine;

namespace Prehistoric
{
    // What the ape's forest knows about itself: the places on every tree, which trees touch, the thin branches between them.
    public sealed class Woods : MonoBehaviour
    {
        public static Woods I { get; private set; } public Vector3[] place, up, trunk; public byte[] kind; /* 0 on a limb, 1 on a trunk, 2 a crown */ public int[] first; public Vector2Int[] walk; /* places next to each other */ public Vector4[] link; /* place, place, tree, tree */ public Limber[] limbers; public int home;
        void Awake() => I = this; void OnEnable() => I = this;
        System.Collections.Generic.List<int>[] near; public Limber Thin(int l) { Vector3 a = place[(int)link[l].x], b = place[(int)link[l].y]; Limber o = null; float d = 15; foreach (var x in limbers) { float e = Mathf.Min((x.transform.position - a).magnitude + Vector3.Angle(x.transform.forward, b - a) * .2f, (x.transform.position - b).magnitude + Vector3.Angle(x.transform.forward, a - b) * .2f); if (e < d) { d = e; o = x; } } return o; }
        /// <summary>The way on the bark of one tree, from place to place.</summary>
        public System.Collections.Generic.List<int> Path(int a, int b)
        {
            if (near == null) { near = new System.Collections.Generic.List<int>[place.Length]; foreach (var e in walk) { (near[e.x] ??= new System.Collections.Generic.List<int>()).Add(e.y); (near[e.y] ??= new System.Collections.Generic.List<int>()).Add(e.x); } }
            var o = new System.Collections.Generic.List<int>(); var cost = new System.Collections.Generic.Dictionary<int, float> { [a] = 0 }; var from = new System.Collections.Generic.Dictionary<int, int>(); var open = new System.Collections.Generic.List<int> { a }; while (open.Count > 0) { int k = 0; for (int i = 1; i < open.Count; i++) if (cost[open[i]] < cost[open[k]]) k = i; int p = open[k]; open.RemoveAt(k); if (p == b) { while (p != a) { o.Insert(0, p); p = from[p]; } o.Insert(0, a); return o; } if (near[p] == null) continue; foreach (int q in near[p]) { float c = cost[p] + (place[q] - place[p]).magnitude; if (!cost.TryGetValue(q, out float w) || c < w) { cost[q] = c; from[q] = p; if (!open.Contains(q)) open.Add(q); } } } return o;
        }
        /// <summary>From tree to tree over the links: the links to take, in order.</summary>
        public System.Collections.Generic.List<int> Trees(int a, int b)
        {
            var from = new System.Collections.Generic.Dictionary<int, int> { [a] = -1 }; var q = new System.Collections.Generic.Queue<int>(); q.Enqueue(a); while (q.Count > 0) { int t = q.Dequeue(); if (t == b) break; for (int l = 0; l < link.Length; l++) { int x = (int)link[l].z, y = (int)link[l].w, o = x == t ? y : y == t ? x : -1; if (o < 0 || from.ContainsKey(o)) continue; from[o] = l; q.Enqueue(o); } } var r = new System.Collections.Generic.List<int>(); if (!from.ContainsKey(b)) return r; for (int t = b; t != a;) { int l = from[t]; r.Insert(0, l); t = (int)link[l].z == t ? (int)link[l].w : (int)link[l].z; } return r;
        }
        public int Tree(int p) { int t = 0; while (t + 2 < first.Length && first[t + 1] <= p) t++; return t; }
        public int Nearest(Vector3 q, int k = -1) { int b = -1; float d = 1e9f; for (int i = 0; i < place.Length; i++) if (k < 0 || kind[i] == k) { float e = (place[i] - q).sqrMagnitude; if (e < d) { d = e; b = i; } } return b; }
    }
}
