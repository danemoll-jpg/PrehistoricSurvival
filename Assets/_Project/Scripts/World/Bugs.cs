using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Bacteria, in loose clouds round you: they run straight, tumble, and run again. A quick swimmer coming close makes them scatter. The red ones (kind 2) are few and lively.
    public sealed class Bugs : MonoBehaviour
    {
        public sealed class Bug { public Transform t; public int kind; public Vector3 pos, dir; public float run, scare, inT = -1; public int cloud; public Vector3 from; public float size; }
        public static Bugs I { get; private set; } public GameObject[] models; public int clouds = 12, each = 7; public readonly List<Bug> all = new List<Bug>(); Vector3[] mid; public bool red; readonly List<Bug> reds = new List<Bug>(); public System.Action<int> Swallowed;
        void Awake() => I = this;
        void Start()
        {
            mid = new Vector3[clouds]; for (int c = 0; c < clouds; c++) { mid[c] = Drop.I.Somewhere(Floater.I.transform.position, c < 2 ? 9 : 16, 46); for (int i = 0; i < each; i++) Make(c % 4 == 3 ? 1 : 0, c); } for (int i = 0; i < 4; i++) reds.Add(Make(2, -1)); foreach (var r in reds) r.t.gameObject.SetActive(false);
        }
        Bug Make(int kind, int cloud) { var g = Instantiate(models[kind], transform); g.SetActive(true); var b = new Bug { t = g.transform, kind = kind, cloud = cloud, size = Random.Range(.8f, 1.15f) * (kind == 2 ? 1.25f : 1), dir = Random.onUnitSphere }; b.pos = cloud < 0 ? Vector3.zero : mid[cloud] + Random.insideUnitSphere * 6; g.transform.localScale = Vector3.one * b.size; all.Add(b); return b; }
        public void Red(bool on) { if (red == on) return; red = on; foreach (var r in reds) { r.pos = Drop.I.Somewhere(Floater.I.transform.position, 14, 26); r.t.gameObject.SetActive(on); r.inT = -1; } }
        public Bug Nearest(Vector3 p, int kind = -1) { Bug b = null; float bd = 1e9f; foreach (var q in all) { if (q.inT >= 0 || !q.t.gameObject.activeSelf || kind >= 0 && q.kind != kind) continue; float d = (q.pos - p).sqrMagnitude; if (d < bd) { bd = d; b = q; } } return b; }
        public Vector3 Cloud(int i) => mid[i];
        void Update()
        {
            float dt = Time.deltaTime; var P = Floater.I; if (dt <= 0 || !P) return; Vector3 me = P.transform.position;
            for (int c = 0; c < clouds; c++) if ((mid[c] - me).magnitude > 58) { mid[c] = Drop.I.Somewhere(me, 34, 48); foreach (var b in all) if (b.cloud == c && b.inT < 0) b.pos = mid[c] + Random.insideUnitSphere * 6; }
            foreach (var b in all)
            {
                if (!b.t.gameObject.activeSelf) continue; if (b.inT >= 0)
                {   // taken in: through the skin and into a bubble
                    b.inT += dt * 2.4f; Vector3 to = P.MouthAt; b.t.position = Vector3.Lerp(b.from, to, b.inT); b.t.localScale = Vector3.one * (b.size * Mathf.Lerp(1, .3f, b.inT)); if (b.inT >= 1) { int k = b.kind; b.inT = -1; b.t.localScale = Vector3.one * b.size; if (k == 2) { b.t.gameObject.SetActive(false); b.pos = me + Vector3.up * 300; } else b.pos = Drop.I.Somewhere(mid[b.cloud], 1, 7); if ((b.pos - me).magnitude < 14 && k != 2) b.pos = Drop.I.Somewhere(me, 30, 44); Swallowed?.Invoke(k); } continue;
                }
                float d = (b.pos - me).magnitude, v = b.kind == 2 ? 3.4f : b.kind == 1 ? 2.2f : 1.3f; b.run -= dt; b.scare -= dt; if (d < 6.5f && b.scare < -1.6f && P.Speed > 3.5f) { b.scare = b.kind == 2 ? .8f : .55f; b.dir = ((b.pos - me).normalized + Random.onUnitSphere * .9f).normalized; b.run = 1; }
                if (b.run < 0) { b.run = Random.Range(.6f, 2.2f); Vector3 home = b.cloud < 0 ? (d > 24 ? (me - b.pos).normalized : Vector3.zero) : (mid[b.cloud] - b.pos) / 9; b.dir = (Random.onUnitSphere + home).normalized; } b.pos += b.dir * ((b.scare > 0 ? v * 3.2f : v) * dt); b.pos = Drop.I.Keep(b.pos, .4f);
                b.t.position = b.pos; b.t.rotation = Quaternion.Slerp(b.t.rotation, Quaternion.LookRotation(b.dir) * Quaternion.Euler(0, 0, Time.time * 200), 1 - Mathf.Exp(-dt * 8)); if (!P.Locked && !P.Held && P.Takes(b.pos)) { b.inT = 0; b.from = b.pos; P.Bulge(b.pos); }
            }
        }
    }
}
