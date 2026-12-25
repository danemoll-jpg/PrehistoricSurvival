using UnityEngine;

namespace Prehistoric
{
    // A small shoal of young lobe-finned fish. They keep together over the shallows, dart away from anything big that moves, and tire after a few darts.
    public sealed class Shoal : MonoBehaviour
    {
        public int pool, count = 9; public float scale = 1; public GameObject model; public Vector3 centre; sealed class One { public Transform t; public Material[] m; public Vector3 v, off; public float tired, gone, size; } One[] all; Vector3 goal; float goalT; System.Random r; static readonly int Swim = Shader.PropertyToID("_Swim");
        public int Left { get { int n = 0; if (all != null) foreach (var o in all) if (o.gone <= 0) n++; return n; } }
        void Start()
        {
            r = new System.Random(name.GetHashCode()); centre = Place(); goal = centre; all = new One[count];
            for (int i = 0; i < count; i++) { var g = Instantiate(model, transform); g.SetActive(true); float s = Random.Range(.85f, 1.35f); g.transform.localScale *= s; var o = all[i] = new One { t = g.transform, size = s, off = new Vector3(Random.Range(-5f, 5), Random.Range(-1.2f, 1.2f), Random.Range(-5f, 5)) * Mathf.Sqrt(scale) }; var rs = g.GetComponentsInChildren<Renderer>(); o.m = System.Array.ConvertAll(rs, q => q.material); foreach (var m in o.m) { m.SetVector(Swim, new Vector4(.10f, 3.4f, 15, i * 1.7f)); float c = Random.Range(.8f, 1.25f); m.SetColor("_Tint", new Color(1.15f * c, 1.12f * c, .92f * c)); } o.t.position = centre + o.off; o.v = Random.onUnitSphere; }
        }
        Vector3 Place() { var R = River.I; for (int i = 0; i < 60; i++) { var p = R.In(pool, r, .25f, .98f); float d = R.Depth(p); if (d > 2.2f && d < 9) return new Vector3(p.x, R.level - Mathf.Min(d * .5f, 3), p.z); } var q = R.In(pool, r, 0, .3f); q.y = R.level - 2; return q; }
        /// <summary>The nearest fish in front of a mouth.</summary>
        public bool Near(Vector3 eye, Vector3 f, float reach, float angle, out int k, out float d) { k = -1; d = reach; if (all == null || (centre - eye).sqrMagnitude > 900) return false; for (int i = 0; i < all.Length; i++) { if (all[i].gone > 0) continue; Vector3 q = all[i].t.position - eye; float m = q.magnitude; if (m < d && (Vector3.Angle(f, q) < angle || m < 1.2f)) { d = m; k = i; } } return k >= 0; }
        public Vector3 At(int k) => all[k].t.position; public void Take(int k) { all[k].gone = 80; all[k].t.gameObject.SetActive(false); }
        void Update()
        {
            var R = River.I; if (!Diver.Here || all == null) return; Vector3 eye = Diver.Eye; bool dry = Diver.Dry; float dt = Mathf.Min(Time.deltaTime, .05f); foreach (var o in all) if (o.gone > 0 && (o.gone -= dt) <= 0) { if ((centre - eye).magnitude < 45) { o.gone = 5; continue; } o.t.position = centre + o.off; o.t.gameObject.SetActive(true); }
            bool far = (centre - eye).sqrMagnitude > 130 * 130; if (far && Time.frameCount % 6 != 0) return; if (far) dt *= 6; goalT -= dt; if (goalT < 0 || (goal - centre).magnitude < 3) { goal = Place(); goalT = Random.Range(12, 26); } Vector3 c = centre; float cd = R.Depth(c); Vector3 dir = (goal - c); dir.y = 0; dir = Vector3.ClampMagnitude(dir, 1); if (cd < 2) dir = R.Deeper(c); c += dir * (2.6f * dt); c.y = Mathf.Lerp(c.y, R.level - Mathf.Clamp(R.Depth(c) * .5f, .7f, 3.2f), dt); 
            float fear = (2.0f + Diver.Notice * 4.6f) * (scale > 1 ? 2.2f : 1); var big = BigFish.Nearest(c); centre = c; Vector3 mean = Vector3.zero; int n = 0;
            foreach (var o in all)
            {
                if (o.gone > 0) continue; Vector3 p = o.t.position, want = (c + o.off - p) * .9f; float d = (p - eye).magnitude; bool flee = false; if (d < fear && !dry) { want = (p - eye).normalized * 12.5f; flee = true; } if (big && (big.HeadAt - p).magnitude < 13) { want = (p - big.HeadAt).normalized * 17; flee = true; }
                o.tired = Mathf.Clamp01(o.tired + dt * (flee ? .65f : -.10f)); if (flee) want *= Mathf.Lerp(1, .34f, o.tired); else want = Vector3.ClampMagnitude(want, 4.5f); want += new Vector3(Mathf.PerlinNoise(Time.time * .8f, o.off.x) - .5f, (Mathf.PerlinNoise(o.off.z, Time.time * .6f) - .5f) * .5f, Mathf.PerlinNoise(o.off.y + 9, Time.time * .8f) - .5f) * 3;
                float bed = R.Bed(p.x, p.z), room = R.level - bed; if (room < 1.7f) want += R.Deeper(p, 3) * 8; if (p.y < bed + .7f) want.y = Mathf.Max(want.y, 3); if (p.y > R.level - .45f) want.y = Mathf.Min(want.y, -3); o.v = Vector3.Lerp(o.v, want, 1 - Mathf.Exp(-dt * (flee ? 9 : 2.2f))); p += o.v * dt; p.y = Mathf.Clamp(p.y, bed + .3f, Mathf.Max(bed + .3f, R.level - .3f)); if (o.v.sqrMagnitude > .04f) o.t.rotation = Quaternion.Slerp(o.t.rotation, Quaternion.LookRotation(Vector3.Scale(o.v, new Vector3(1, .6f, 1)).normalized), 1 - Mathf.Exp(-dt * 9)); o.t.position = p; mean += p; n++;
            }
            if (n > 0) centre = Vector3.Lerp(centre, mean / n, dt * .3f);
        }
    }
}
