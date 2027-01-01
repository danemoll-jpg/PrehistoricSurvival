using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // A few small baleen whales that feed near the surface. They see what comes along with them in the light; what comes from the dark under them they see too late.
    public sealed class Baleen : MonoBehaviour
    {
        public SeaKin[] all; public enum S { Gone, Calm, Flee } public S State { get; private set; } public float Alert { get; private set; } public int Fled; Vector3 centre, away; float t, ang; public const float Deep = 130;
        public Vector3 Middle { get { Vector3 s = Vector3.zero; int n = 0; foreach (var k in all) if (k.gameObject.activeSelf) { s += k.Middle; n++; } return n > 0 ? s / n : centre; } }
        public void Place(Vector3 c) { centre = c; State = S.Calm; t = Alert = 0; for (int i = 0; i < all.Length; i++) { all[i].gameObject.SetActive(true); all[i].enabled = true; all[i].noBreath = true; all[i].Put(c + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 46 - Vector3.up * 12, Quaternion.Euler(0, i * 120 + 90, 0) * Vector3.forward); } } public void Hide() { State = S.Gone; foreach (var k in all) k.gameObject.SetActive(false); }
        public void Scare() { if (State == S.Flee) return; State = S.Flee; t = 0; Fled++; Alert = 1; var P = Fluke.I; away = Middle - P.Eye; away.y = 0; away = away.normalized; Vector3 w = MegaLand.I.whales; if (((centre + away * 300) - w).magnitude > 420) away = ((w - centre).normalized + Vector3.Cross(Vector3.up, away) * .5f).normalized; Sfx.At("kin_song", Middle, 1, 900); foreach (var k in all) k.Agile = 90; }
        /// <summary>The nearest one to a mouth, and how far its body is.</summary>
        public SeaKin Near(Vector3 m, out float off) { SeaKin b = null; off = 1e9f; foreach (var k in all) if (k.gameObject.activeSelf && k.enabled) { Vector3 a = k.HeadAt, d = k.TailAt - a; float e = (m - a - d * Mathf.Clamp01(Vector3.Dot(m - a, d) / d.sqrMagnitude)).magnitude; if (e < off) { off = e; b = k; } } return b; }
        void Update()
        {
            var P = Fluke.I; if (State == S.Gone || !P || !River.I) return; float dt = Mathf.Min(Time.deltaTime, .06f); t += dt; ang += dt * 9; Vector3 m = Middle;
            if (State == S.Flee) { centre += away * (62 * dt); if (t > 6) { State = S.Calm; Alert = .2f; t = 0; foreach (var k in all) k.Agile = 55; } }
            else { Vector3 q = P.Eye - m; float d = q.magnitude, below = m.y - P.Eye.y, dark = Mathf.InverseLerp(40, Deep, below), see = Mathf.InverseLerp(360, 130, d) * Mathf.Lerp(.55f + P.Notice, .03f, dark) * (t < 3 ? .3f : 1); if (d < 75 && P.Speed < 45) see += .8f; Alert = Mathf.Clamp01(Alert + dt * (see > .04f ? see * .55f : -.12f)); if (Alert >= 1) { Scare(); MegaRules.I.Fled(); } }
            for (int i = 0; i < all.Length; i++) if (all[i].gameObject.activeSelf && all[i].enabled) { Vector3 g = centre + Quaternion.Euler(0, ang + i * 120 + 50, 0) * Vector3.forward * 52; g.y = River.I.level - (State == S.Flee ? 26 : 9 + 5 * Mathf.Sin(t * .5f + i * 2)); all[i].Go(State == S.Flee ? g + away * 90 : g, State == S.Flee ? 74 : 15); if (State == S.Calm && Random.value < dt * .06f) all[i].Blow(); }
        }
    }
}
