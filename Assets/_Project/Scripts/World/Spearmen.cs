using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The hunters in your way. Three stand before you, two go round to the calf. They are small and quick, and they fear a charge; whoever has been run at twice goes home.
    public sealed class Spearmen : MonoBehaviour
    {
        public Folk[] all; public Troop troop; public enum S { Wait, Line, Round, Calf, Flee, Gone } public sealed class One { public Folk f; public S s; public float t, throwT, nerve; public bool sneaks; public Vector3 goal; } public One[] men; public Vector3 mid, way; /* where your herd stands, and the way they bar */ public bool On; public float T { get; private set; } public System.Action<One> Ran; public System.Action Sneak; public int Left => men?.Count(m => m.s is not (S.Gone or S.Flee) || m.nerve > 0) ?? 0; public Calf calf; static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); bool told;
        void Awake() { men = all.Select((f, i) => new One { f = f, sneaks = i > 2 }).ToArray(); } void Start() { troop.cat = Matriarch.I; }
        public void Hide() { On = false; if (men == null) return; foreach (var m in men) { m.s = S.Gone; m.nerve = 0; m.f.gameObject.SetActive(false); } }
        public void Put(Vector3 at, Vector3 herd) { mid = herd; way = Flat(at - herd).normalized; On = true; T = 0; told = false; Vector3 sd = Vector3.Cross(Vector3.up, way); for (int i = 0; i < men.Length; i++) { var m = men[i]; m.f.gameObject.SetActive(true); m.s = S.Wait; m.t = 0; m.throwT = 2 + i * 1.3f; m.nerve = m.sneaks ? 1 : 2; m.goal = Home(i, at, sd); m.f.Put(ValleyLand.I.Keep(m.goal, 4), 0); m.f.spears = true; m.f.LookAt(herd); m.f.Down = false; } troop.Rally(herd, 1e9f); }
        static Vector3 Home(int i, Vector3 at, Vector3 sd) => at + sd * (i switch { 0 => 0, 1 => 24, 2 => -24, 3 => 40, _ => -40 }) + Vector3.Cross(sd, Vector3.up) * (i > 2 ? -14 : 0);
        /// <summary>A call from close by makes them step back, and whoever was about to throw does not.</summary>
        public void Called(Vector3 from, Vector3 fwd) { foreach (var m in men) if (m.s is S.Line or S.Calf && Flat(m.f.At - from).magnitude < 120 && Vector3.Angle(fwd, Flat(m.f.At - from)) < 50) { m.throwT = Mathf.Max(m.throwT, 3.2f); m.f.Go(ValleyLand.I.Keep(m.f.At + Flat(m.f.At - from).normalized * 22, 4), 26); m.t = 0; } }
        void Scare(One m, bool hit) { m.nerve -= 1; m.s = S.Flee; m.t = 0; if (hit) m.f.Down = true; Sfx.At(hit ? "ho_hurt" : "ho_alarm", m.f.Eye, 1, 320, .08f); Ran?.Invoke(m); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Matriarch.I; var L = ValleyLand.I; if (dt <= 0 || !On || !P || !L) return; T += dt; Vector3 you = P.Feet, sd = Vector3.Cross(Vector3.up, way); if (T > 15 && !told && men.Any(m => m.sneaks && m.nerve > 0)) { told = true; foreach (var m in men) if (m.sneaks && m.s is S.Line or S.Wait && m.sneaks) { m.s = S.Round; m.t = 0; } Sneak?.Invoke(); }
            for (int i = 0; i < men.Length; i++)
            {
                var m = men[i]; var f = m.f; if (m.s == S.Gone) continue; m.t += dt; m.throwT -= dt; Vector3 me = f.At, d = Flat(me - (you + P.Fwd * 12)); float r = d.magnitude; bool run = P.Speed > 24 && r < 46 && Vector3.Angle(P.Fwd, d) < 48; if (m.s != S.Flee) { if (r < 15 && P.Speed > 20 || r < 20 && P.Swinging) { Scare(m, true); continue; } if (run || r < 17) { Scare(m, false); continue; } }
                switch (m.s)
                {
                    case S.Wait: f.LookAt(P.Head); if (Flat(me - you).magnitude < 190 || m.t > 30) { m.s = S.Line; m.t = 0; } break;
                    case S.Line: { Vector3 h = L.Keep(m.goal, 4); if (Flat(h - me).magnitude > 8 && m.t > 3) { if (f.pace <= 0) f.Go(h, 24); break; } f.LookAt(P.Head - Vector3.up * 4); if (m.throwT < 0 && Flat(me - you).magnitude < 165) { m.throwT = Random.Range(4.2f, 6.5f); f.Hurl(P.Head - Vector3.up * 6 - P.Fwd * 4); } break; }
                    case S.Round: { Vector3 c = Flat(me - mid); float a = Vector3.SignedAngle(way, c, Vector3.up), s = i % 2 == 0 ? -1 : 1, g = s * 150; if (Mathf.Abs(Mathf.DeltaAngle(a, g)) < 22 || m.t > 24) { m.s = S.Calf; m.t = 0; m.throwT = 2.5f; f.Go(me, 0); break; } Vector3 q = mid + Quaternion.Euler(0, a + Mathf.Clamp(Mathf.DeltaAngle(a, g), -26, 26), 0) * way * 120; f.Go(L.Keep(q, 4), 31); break; }
                    case S.Calf: { float e = Flat(me - calf.At).magnitude; if (e > 78 && m.t > 1) { f.Go(L.Keep(calf.At + Flat(me - calf.At).normalized * 66, 4), 20); } f.LookAt(calf.Head); if (m.throwT < 0 && e < 100) { m.throwT = Random.Range(5f, 7f); f.Hurl(calf.At + Vector3.up * 6); } break; }
                    case S.Flee: if (f.Down && m.t > 1.6f) f.Down = false; if (f.Down) break; { Vector3 o = Flat(me - mid).normalized; if (m.nerve > 0 && m.t > 5) { m.s = m.sneaks ? S.Calf : S.Line; m.t = 0; m.throwT = 2.5f; break; } f.LookAt(null); f.Go(L.Keep(me + (d.normalized + o * .6f).normalized * 60, 4), 38); if (m.nerve <= 0 && (r > 230 || m.t > 11)) { m.s = S.Gone; f.gameObject.SetActive(false); } } break;
                }
            }
        }
    }
}
