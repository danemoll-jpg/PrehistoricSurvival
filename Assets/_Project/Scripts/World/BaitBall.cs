using UnityEngine;

namespace Prehistoric
{
    // A shoal of silver fish in the open sea. Swim round it, and from below, and it draws together into a tight ball against the surface; then one bite takes many. Left alone, it spreads again.
    public sealed class BaitBall : MonoBehaviour
    {
        public int count = 170, water; public float scale = 2.7f; public Mesh mesh; public Material mat; public Vector3 home; public float Tight { get; private set; } public Vector3 Centre { get; private set; } public int Left { get; private set; } public bool Away => away > 0; public float Radius => Mathf.Lerp(42, 12.5f, Tight) * Mathf.Sqrt(Mathf.Clamp(Left / (float)count, .3f, 1)); /// <summary>Whales that help to drive it.</summary>
        public int Helpers; public bool Lesson; Vector3[] p, v, unit; float[] gone, rad; Matrix4x4[] m; MaterialPropertyBlock pb; float spin, burst, away, seed, wander; Vector3 goal; float goalT; System.Random r;
        void Start() { r = new System.Random(name.GetHashCode()); seed = (float)r.NextDouble() * 100; Centre = home; goal = home; p = new Vector3[count]; v = new Vector3[count]; unit = new Vector3[count]; gone = new float[count]; rad = new float[count]; m = new Matrix4x4[count]; pb = new MaterialPropertyBlock(); for (int i = 0; i < count; i++) { float y = 1 - 2 * (i + .5f) / count, a = i * 2.39996f, q = Mathf.Sqrt(1 - y * y); unit[i] = new Vector3(Mathf.Cos(a) * q, y * .72f, Mathf.Sin(a) * q); rad[i] = Mathf.Pow((float)r.NextDouble(), .4f); p[i] = Centre + unit[i] * rad[i] * 40; v[i] = Vector3.forward; } Left = count; }
        public void Restart(Vector3 at) { Centre = home = goal = at; Tight = 0; away = 0; for (int i = 0; i < count; i++) { gone[i] = 0; p[i] = at + unit[i] * rad[i] * 40; } Left = count; }
        public void Press(float t) => Tight = Mathf.Max(Tight, t);
        /// <summary>A mouth goes through: how many fish are in it.</summary>
        public int Take(Vector3 a, Vector3 b, float wide) { if (p == null || away > 0) return 0; int n = 0, most = 1 + Mathf.RoundToInt(Tight * 9); Vector3 ab = b - a; float l = Mathf.Max(ab.sqrMagnitude, .01f); for (int i = 0; i < count && n < most; i++) { if (gone[i] > 0) continue; Vector3 q = p[i] - a; if ((q - ab * Mathf.Clamp01(Vector3.Dot(q, ab) / l)).sqrMagnitude < wide * wide) { gone[i] = 120; n++; } } if (n > 0) { burst = 1; Tight = Mathf.Max(0, Tight - .16f); } return n; }
        void Update()
        {
            var P = Fluke.I; var R = River.I; if (!P || !R || p == null) return; float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return; Vector3 you = P.transform.position; float d = (you - Centre).magnitude; if (away > 0) { away -= dt; if (away <= 0 && d < 500) away = 5; else if (away <= 0) Restart(home); return; }
            float lv = R.level, rr = Radius; if (d > 620) return; Vector3 to = (Centre - you) / Mathf.Max(d, .1f); bool drive = d < rr + 78 && P.Speed > 14 && !P.Flying; float round = drive ? Mathf.Clamp01(1.25f - Mathf.Abs(Vector3.Dot(P.Vel.normalized, to))) : 0, below = you.y < Centre.y - 2 ? 1.5f : 1; Tight = Mathf.Clamp01(Tight + dt * (round * .135f * below + Mathf.Min(Helpers, 4) * .022f + (drive || Helpers > 0 ? 0 : -.028f))); if (Lesson) Tight = Mathf.Max(Tight, .25f);
            goalT -= dt; if (goalT < 0) { goalT = 20 + 15 * (float)r.NextDouble(); float a = (float)r.NextDouble() * 6.283f, q = (float)r.NextDouble() * 110; goal = home + new Vector3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q); goal.y = home.y; } Vector3 go = Vector3.ClampMagnitude(goal - Centre, 1) * 5; if (d < rr + 60 && !P.Quiet) go += to * (P.Under ? 9 : 3); go.y += Tight * 5; Vector3 c = Centre + go * dt; float b2 = R.Bed(c.x, c.z); if (lv - b2 < rr * 1.6f + 6) c += R.Deeper(c, 40) * (16 * dt); c.y = Mathf.Clamp(c.y, Mathf.Min(b2 + rr * .7f + 3, lv - 6), lv - rr * .62f - 2); foreach (var k in SeaLand.I.rocks) { Vector3 o = c - new Vector3(k.x, k.y, k.z); float need = k.w + rr * .8f; if (o.magnitude < need) c += o.normalized * ((need - o.magnitude) * dt); } Centre = c;
            spin += dt * Mathf.Lerp(.22f, 1.15f, Tight); burst = Mathf.Max(0, burst - dt * .55f); float ca = Mathf.Cos(spin), sa = Mathf.Sin(spin), fear = 9 + P.Speed * .16f + (P.Strike > 0 ? 7 : 0), t = Time.time; int left = 0, n = 0; var T = SeaRules.I ? SeaRules.I.titan : null; Vector3 th = T && T.Here ? T.HeadAt : Vector3.one * 1e6f; bool near = d < 420;
            for (int i = 0; i < count; i++)
            {
                if (gone[i] > 0) { gone[i] -= dt; if (gone[i] <= 0) p[i] = Centre + unit[i] * rr; continue; } left++; if (!near && (i + Time.frameCount) % 4 != 0) { p[i] += v[i] * dt; } else
                {
                    var u = unit[i]; Vector3 w = new Vector3(u.x * ca - u.z * sa, u.y + .10f * Mathf.Sin(t * .7f + i), u.x * sa + u.z * ca), at = c + w * (rr * rad[i] * (1 + burst * .55f)), want = (at - p[i]) * 1.8f + new Vector3(-w.z, 0, w.x) * Mathf.Lerp(5, 15, Tight); want = Vector3.ClampMagnitude(want, Mathf.Lerp(15, 30, Tight)); Vector3 e = p[i] - you; float q = e.magnitude, k = 3; if (q < fear) { want = (e / Mathf.Max(q, .1f) + new Vector3(w.x, 0, w.z) * .5f) * 52; k = 9; } Vector3 e2 = p[i] - th; if (e2.sqrMagnitude < 900) { want = e2.normalized * 60; k = 9; } float ddt = near ? dt : dt * 1; v[i] = Vector3.Lerp(v[i], want, 1 - Mathf.Exp(-ddt * k)); p[i] += v[i] * dt;
                }
                if (p[i].y > lv - .8f) { p[i].y = lv - .8f; v[i].y = Mathf.Min(v[i].y, 0); } if (v[i].sqrMagnitude > .01f) { float s = .86f + .3f * rad[i]; m[n++] = Matrix4x4.TRS(p[i], Quaternion.LookRotation(v[i]), Vector3.one * (s * scale)); }
            }
            Left = left; if (left < count * .22f) { away = 70; return; } if (n > 0) Graphics.RenderMeshInstanced(new RenderParams(mat) { worldBounds = new Bounds(c, Vector3.one * (rr * 3 + 60)), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = true }, mesh, 0, m, n);
        }
        public Vector3 Fish(int i) => p[i % count];
    }
}
