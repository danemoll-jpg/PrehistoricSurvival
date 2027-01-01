using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // Four people who want the lions' meat. They point their spears at whoever threatens them most; from in front they are dangerous, from behind they run.
    public sealed class Takers : MonoBehaviour
    {
        public Folk[] all; public Troop troop; public enum S { Come, Cut, Flee, Gone } public sealed class One { public Folk f; public S s; public float t, throwT, stab; public bool you, bold; /* bold: comes back once */ } public One[] men; public Huntmate mate; public Vector3 meat; public bool On { get; private set; } public int Left => men?.Count(m => m.s is S.Come or S.Cut || m.s == S.Flee && m.bold) ?? 0; public int Here => men?.Count(m => m.s is S.Come or S.Cut) ?? 0; public System.Action Back; public int Cutting => men?.Count(m => m.s == S.Cut) ?? 0; public System.Action<One> Ran; public System.Action Stabbed; float loud; static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        void Awake() => men = all.Select(f => new One { f = f }).ToArray(); void Start() => troop.cat = Prowler.I;
        public void Hide() { On = false; if (men == null) return; foreach (var m in men) { m.s = S.Gone; m.f.gameObject.SetActive(false); } }
        public void Put(Vector3 from, Vector3 to) { meat = to; On = true; loud = 0; Vector3 w = Flat(to - from).normalized, r = Vector3.Cross(Vector3.up, w); for (int i = 0; i < men.Length; i++) { var m = men[i]; m.f.gameObject.SetActive(true); m.s = S.Come; m.bold = i % 2 == 0; m.t = 0; m.stab = 0; m.throwT = 4 + i * 1.1f; m.f.Put(ValleyLand.I.Keep(from + r * ((i - 1.5f) * 15) - w * (i % 2 * 9), 4), Quaternion.LookRotation(w).eulerAngles.y); m.f.spears = true; m.f.Down = false; } troop.Rally(to, 1e9f); }
        /// <summary>You roar: whoever looks at you takes care of you now; whoever has his back to you runs.</summary>
        public void Roar(Vector3 at) { loud = 3.5f; foreach (var m in men) if (m.s is S.Come or S.Cut && Flat(m.f.At - at).magnitude < 46 && Behind(m, at)) Scare(m); }
        static bool Behind(One m, Vector3 at) => Vector3.Angle(m.f.transform.forward, Flat(at - m.f.At)) > 78; void Scare(One m) { m.s = S.Flee; m.t = 0; Sfx.At("ho_alarm", m.f.Eye, 1, 340, .08f); Ran?.Invoke(m); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Prowler.I; var L = ValleyLand.I; if (dt <= 0 || !On || !P || !L) return; loud -= dt; Vector3 you = P.Feet, paw = you + P.Fwd * 9;
            for (int i = 0; i < men.Length; i++)
            {
                var m = men[i]; var f = m.f; if (m.s == S.Gone) continue; m.t += dt; m.throwT -= dt; m.stab -= dt; Vector3 me = f.At; float dy = Flat(you - me).magnitude, dm = mate.Shown ? Flat(mate.At - me).magnitude : 999;
                if (m.s == S.Flee) { f.LookAt(null); f.Go(L.Keep(me + Flat(me - meat).normalized * 60 + Flat(me - you).normalized * 30, 4), 37); if (m.bold && m.t > 5.5f) { m.bold = false; m.s = S.Come; m.t = 0; m.throwT = 3; Back?.Invoke(); continue; } if (m.t > 12 || !m.bold && Flat(me - meat).magnitude > 240 && dy > 150) { m.s = S.Gone; f.gameObject.SetActive(false); } continue; }
                if (Flat(paw - me).magnitude < (P.Leaping ? 15 : 12)) { if (Behind(m, you) || P.Leaping && !m.you) { Scare(m); continue; } if (m.stab < 0) { m.stab = 2.2f; P.Push(Flat(you - me).normalized * 46); Stabbed?.Invoke(); } }
                m.you = dy - (loud > 0 ? 45 : 0) - (P.low > .6f ? -28 : 0) < dm - (mate.Loud ? 75 : 0); float near = m.you ? dy : dm; Vector3 threat = m.you ? P.Head : mate.Head, slot = L.Keep(meat + Quaternion.Euler(0, 45 + i * 90, 0) * Vector3.forward * 14, 3), g = Flat(slot - me); bool busy = near < 64;
                if (g.magnitude > 9 && !(busy && near < 26)) { m.s = S.Come; if (f.pace <= 0 || Flat(f.goal - slot).magnitude > 4) f.Go(slot, busy ? 11 : 17); f.LookAt(null); } else { if (f.pace > 0) f.Go(me, 0); m.s = g.magnitude < 14 ? S.Cut : S.Come; f.LookAt(busy ? threat : meat + Vector3.up * 2); }
                if (near < 95 && m.throwT < 0 && g.magnitude < 60) { m.throwT = Random.Range(4.5f, 7f); f.LookAt(threat); f.Hurl(m.you ? threat - Vector3.up * 3 + P.Vel * .3f : mate.At + mate.Fwd * 22); }
            }
        }
    }
}
