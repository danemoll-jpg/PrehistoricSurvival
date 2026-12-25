using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Every place in the treetops where feet can hold, and the ways between them: along the bark (gap 0) or through the air (gap = how far). Made by CanopyBuilder.
    public sealed class PerchData : ScriptableObject
    {
        public Vector3[] p, n; public byte[] kind; /* 0 limb, 1 trunk, 2 palm crown, 3 vine */ public int[] tree, start, to; public float[] gap;
        const float Cell = 16; Dictionary<Vector3Int, List<int>> grid; float[] cost; int[] from, mark; int stamp; readonly List<(float f, int i)> heap = new List<(float, int)>();
        void Build() { grid = new Dictionary<Vector3Int, List<int>>(); for (int i = 0; i < p.Length; i++) { var k = Vector3Int.FloorToInt(p[i] / Cell); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(i); } cost = new float[p.Length]; from = new int[p.Length]; mark = new int[p.Length]; }
        /// <summary>All perches within r of a place are handed to f.</summary>
        public void Each(Vector3 at, float r, System.Action<int> f) { if (grid == null) Build(); Vector3Int a = Vector3Int.FloorToInt((at - Vector3.one * r) / Cell), b = Vector3Int.FloorToInt((at + Vector3.one * r) / Cell); for (int x = a.x; x <= b.x; x++) for (int y = a.y; y <= b.y; y++) for (int z = a.z; z <= b.z; z++) if (grid.TryGetValue(new Vector3Int(x, y, z), out var l)) foreach (int i in l) if ((p[i] - at).sqrMagnitude < r * r) f(i); }
        public int Nearest(Vector3 at, float r = 30, int skipKind = -1) { int best = -1; float bd = 1e9f; Each(at, r, i => { if (kind[i] == skipKind) return; float d = (p[i] - at).sqrMagnitude; if (d < bd) { bd = d; best = i; } }); return best; }
        void Push(float f, int i) { heap.Add((f, i)); int c = heap.Count - 1; while (c > 0) { int q = (c - 1) / 2; if (heap[q].f <= heap[c].f) break; (heap[q], heap[c]) = (heap[c], heap[q]); c = q; } }
        (float f, int i) Pop() { var r = heap[0]; int e = heap.Count - 1; heap[0] = heap[e]; heap.RemoveAt(e); int c = 0; while (true) { int l = 2 * c + 1, m = c; if (l < e && heap[l].f < heap[m].f) m = l; if (l + 1 < e && heap[l + 1].f < heap[m].f) m = l + 1; if (m == c) break; (heap[m], heap[c]) = (heap[c], heap[m]); c = m; } return r; }
        /// <summary>The way from one perch to another with no jump wider than maxGap; leapCost makes jumps dearer or cheaper than walking. Empty if there is none (or none within the given number of steps).</summary>
        public List<int> Path(int a, int b, float maxGap, float leapCost = 1.2f, int limit = 60000)
        {
            var o = new List<int>(); if (a < 0 || b < 0) return o; if (grid == null) Build(); stamp++; heap.Clear(); cost[a] = 0; from[a] = -1; mark[a] = stamp; Push((p[a] - p[b]).magnitude, a); int steps = 0; bool ok = a == b;
            while (heap.Count > 0 && steps++ < limit) { var (f, i) = Pop(); if (i == b) { ok = true; break; } if (f > cost[i] + (p[i] - p[b]).magnitude + .01f) continue; for (int e = start[i]; e < start[i + 1]; e++) { float g = gap[e]; if (g > maxGap) continue; int j = to[e]; float c = cost[i] + (g > 0 ? 3 + g * leapCost : (p[i] - p[j]).magnitude); if (mark[j] == stamp && cost[j] <= c) continue; mark[j] = stamp; cost[j] = c; from[j] = i; Push(c + (p[j] - p[b]).magnitude, j); } }
            if (ok) { for (int i = b; i >= 0; i = from[i]) o.Add(i); o.Reverse(); } return o;
        }
        public float Gap(int a, int b) { for (int e = start[a]; e < start[a + 1]; e++) if (to[e] == b) return gap[e]; return -1; }
    }
}
