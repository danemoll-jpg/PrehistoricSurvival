using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The herd of Edmontosaurus. They see what moves in the open, not what stands among trees, and smell you when the wind blows from you to them.
    // They run away from whoever frightened them: that is what the young one is for.
    public sealed class Duckbills : MonoBehaviour
    {
        public enum S { Graze, Bolt, Walk } public S State { get; private set; } public Duckbill[] all; public Tyrant you; public Youngster young; public Vector3[] places; public int at; public float Fear { get; private set; } public bool Smells { get; private set; } public Vector3? From { get; private set; } /* what they look at */ public int Bolts { get; private set; } public static Vector3 Wind = new Vector3(.8f, 0, .6f); public System.Action<Duckbill> Swiped; public System.Action Fled; public float ease = 1; /* a little slower after every hunt that failed */ [System.NonSerialized] public float driven = -1; /* until when they flee from the young one, blindly and slower */ float t, tick, call; Vector3 way; static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        public Vector3 Centre { get { Vector3 s = Vector3.zero; int n = 0; foreach (var h in all) if (!h.Dead) { s += h.At; n++; } return n > 0 ? s / n : places[at]; } } public Duckbill Nearest(Vector3 p) => all.Where(h => !h.Dead).OrderBy(h => (h.At - p).sqrMagnitude).FirstOrDefault(); public Duckbill Hurt => all.Where(h => !h.Dead && h.Bites > 0).OrderByDescending(h => h.Bites).FirstOrDefault();
        public void PutAt(int k) { at = k; State = S.Graze; Fear = 0; From = null; t = 0; for (int i = 0; i < all.Length; i++) all[i].Put(ValleyLand.I.Keep(places[k] + Quaternion.Euler(0, i * 137.5f + 40, 0) * Vector3.forward * (i == 0 ? 4 : 22 + i * 7), 7), Random.Range(0, 360)); }
        /// <summary>Off they go, away from this place.</summary>
        public void Scare(Vector3 from) { Vector3 c = Centre; way = Flat(c - from).normalized; From = from + Vector3.up * 10; if (State != S.Bolt) { Bolts++; Sfx.At("edmonto_voice", c + Vector3.up * 14, 1, 800, .08f); Sfx.At("quake", c, .35f, 260, .1f); Fled?.Invoke(); } State = S.Bolt; t = 0; Fear = 1; }
        float Seen(Duckbill h, Vector3 at2, float speed, float shy) { Vector3 d = Flat(at2 - h.At); float m = d.magnitude; if (m > 270) return 0; float open = 1 - RexLand.I.Hidden(at2, h.Eye), face = Vector3.Angle(d, h.Fwd) < 125 ? 1 : .25f; return open * face * Mathf.Clamp01(1.25f - m / 220) * (.10f + Mathf.Clamp01(speed / 17)) * Mathf.Lerp(.5f, 1, h.Up) * shy + (m < 34 ? .8f * shy : 0); }
        void Update()
        {
            float dt = Time.deltaTime; var L = ValleyLand.I; if (dt <= 0 || !L || !you) return; t += dt; tick -= dt; call -= dt; if (call < 0) { call = Random.Range(9f, 18); var h = all[Random.Range(0, all.Length)]; if (!h.Dead && State != S.Bolt) Sfx.At("edmonto_voice", h.Eye, .4f, 420, .12f); }
            if (State != S.Bolt)
            {
                float see = 0; Smells = false; foreach (var h in all) { if (h.Dead) continue; float a = Seen(h, you.At, you.Speed, you.Ducked ? .38f : 1), b = young && young.Shown ? Seen(h, young.At, young.Speed, .28f) : 0; Vector3 d = Flat(you.At - h.At); float m = d.magnitude; if (m < 190 && Vector3.Dot(-d / Mathf.Max(m, 1), Wind) > .6f) { a += .24f * (1 - m / 210); Smells = true; } if (m < 150 && you.Speed > 30 && RexLand.I.Hidden(you.At, h.Eye) < .6f) a = 3; if (a > see) { see = a; From = you.Head; } if (b > see) { see = b; From = young.Head; } }
                Fear = Mathf.Clamp01(Fear + dt * (see > .09f ? Mathf.Min(see, 1.5f) * .6f : -.10f)); if (Fear >= 1) { Scare(From ?? you.At); return; }
            }
            if (State == S.Bolt)
            {
                foreach (var h in all) if (!h.Dead) { Vector3 g = way, y = Flat(h.At - you.At); if (y.magnitude < 62) { Vector3 s = Vector3.Cross(Vector3.up, way); if (Vector3.Dot(s, y) < 0) s = -s; g = (way * .55f + s * .9f + y.normalized * .5f).normalized; } Vector3 to = h.At + g * 90; if (!L.Free(to, 4) && (Mathf.Abs(to.x) > 700 || Mathf.Abs(to.z) > 700 || to.x < -380)) { Vector3 s = Vector3.Cross(Vector3.up, g); if (Vector3.Dot(s, Flat(places[0] - h.At)) < 0) s = -s; g = (g * .3f + s).normalized; } h.Go(L.Keep(h.At + g * 90, 7), (h.weak ? 34 : 39) * (Time.time < driven ? 1 : 1.12f) * ease * Mathf.Lerp(1, .78f, Mathf.InverseLerp(6, 14, t))); }
                if (t > 9 && Flat(Centre - you.At).magnitude > 150 || t > 19) { State = S.Walk; Fear = .25f; t = 0; Vector3 c = Centre; at = Enumerable.Range(0, places.Length).OrderBy(i => Mathf.Abs(Flat(places[i] - c).magnitude - 90) - Mathf.Min(Flat(places[i] - you.At).magnitude, 260) * .5f).First(); } return;
            }
            if (tick > 0) return; tick = 1.2f; if (State == S.Walk) { if (Flat(Centre - places[at]).magnitude < 40 || t > 50) { State = S.Graze; t = 0; } for (int i = 0; i < all.Length; i++) if (!all[i].Dead && all[i].want <= 0) all[i].Go(L.Keep(places[at] + Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 34, 7), 13); return; }
            if (Fear > .3f) { foreach (var h in all) h.want = 0; return; } foreach (var h in all) if (!h.Dead && h.want <= 0 && Random.value < .12f) h.Go(L.Keep(places[at] + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * Random.Range(10f, 58), 7), 6);
        }
    }
}
