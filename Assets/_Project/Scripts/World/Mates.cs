using UnityEngine;

namespace Prehistoric
{
    // The others of your kind: a loose group that feeds with you, rushes into the sponges when something comes, and flees with you from the mud.
    public sealed class Mates : MonoBehaviour
    {
        public Transform[] fish; public Vector3 goal; public float wide = 12, pace = 9, near = 7; public bool hide; public int lost; Vector3[] v, o; float[] s; Material[] mt; float[] ph;
        void Start() { int n = fish.Length; v = new Vector3[n]; o = new Vector3[n]; s = new float[n]; ph = new float[n]; mt = new Material[n]; for (int i = 0; i < n; i++) { o[i] = Random.insideUnitSphere; s[i] = Random.Range(.85f, 1.15f); ph[i] = i * 1.7f; mt[i] = fish[i].GetComponentInChildren<MeshRenderer>().material; } }
        public void Gather(Vector3 c) { for (int i = 0; i < fish.Length; i++) { fish[i].gameObject.SetActive(true); fish[i].position = Up(c + Vector3.Scale(Random.insideUnitSphere, new Vector3(wide, wide * .4f, wide))); } goal = c; lost = 0; }
        static Vector3 Up(Vector3 p) { p.y = Mathf.Max(p.y, River.I.Bed(p.x, p.z) + 1.2f); return p; }
        /// <summary>The one nearest to a place, for the hunter.</summary>
        public Transform Nearest(Vector3 p) { Transform b = null; float m = 1e9f; foreach (var f in fish) { if (!f.gameObject.activeSelf) continue; float d = (f.position - p).sqrMagnitude; if (d < m) { m = d; b = f; } } return b; }
        void Update()
        {
            float dt = Time.deltaTime, t = Time.time; if (dt <= 0) return; var P = Fry.I; for (int i = 0; i < fish.Length; i++)
            {
                if (!fish[i].gameObject.activeSelf) continue; Vector3 p = fish[i].position, k = o[i]; k = Quaternion.Euler(0, Mathf.Sin(t * .11f + i) * 70, 0) * k; Vector3 to = goal + Vector3.Scale(k, new Vector3(wide, wide * .35f, wide)) + new Vector3(Mathf.Sin(t * .5f + i * 2), Mathf.Sin(t * .7f + i) * .4f, Mathf.Cos(t * .43f + i * 3)) * (hide ? .6f : 3); if (hide) to.y = River.I.Bed(to.x, to.z) + 2 + (i % 5); Vector3 d = to - p; float far = d.magnitude, sp = Mathf.Min(pace * s[i] * (hide ? 2.2f : 1), far * 1.6f); Vector3 w = d / Mathf.Max(far, .1f) * sp; Vector3 a = p - P.Pos; float am = a.magnitude; if (am < near) w += a / Mathf.Max(am, .1f) * ((near - am) * 2.5f); if (!hide) w = Turn(p, w);
                v[i] = Vector3.Lerp(v[i], w, 1 - Mathf.Exp(-dt * 2.5f)); p = Up(p + v[i] * dt); fish[i].position = p; if (v[i].sqrMagnitude > .3f) { var f = v[i].normalized; f.y = Mathf.Clamp(f.y, -.6f, .6f); fish[i].rotation = Quaternion.Slerp(fish[i].rotation, Quaternion.LookRotation(f), 1 - Mathf.Exp(-dt * 5)); } float go = Mathf.Clamp01(v[i].magnitude / 14); ph[i] += dt * (4 + 15 * go); mt[i].SetVector("_Swim", new Vector4(.11f + .13f * go, 1.15f, 0, ph[i]));
            }
        }
        static Vector3 Turn(Vector3 p, Vector3 w) => DawnLand.I.Cover(p + w * .4f) > .3f ? DawnLand.I.Round(p, w.normalized, 2) * w.magnitude : w;
    }
}
