using UnityEngine;

namespace Prehistoric
{
    // The Dorudon family, seen by the one who hunts it. It wanders over the outer bank just under the surface; one half-grown whale is curious and falls behind.
    // They notice noise, and what comes along at their own height; from the dark below they see you late. Once you have caught something they stand together and ram you, one after the other.
    public sealed class GiantPod : MonoBehaviour
    {
        public enum S { Calm, Flee, Guard } public S State { get; private set; } public SeaKin[] big; public SeaKin young, small; public Vector3[] way; public float Alert { get; private set; } public Vector3 Centre { get; private set; } public bool Here { get; private set; } public int Fled; public float Calmer = 1;
        /// <summary>Who rams you now, or nobody; 0..1 how far it is from starting.</summary>
        public SeaKin Ram { get; private set; } public bool Dash { get; private set; } public int Rams { get; private set; } public int Dodged { get; private set; }
        int at, turn; float t, sway, rest; Vector3 dir = Vector3.forward; bool hit;
        public Vector3 Middle { get { Vector3 s = Vector3.zero; foreach (var b in big) s += b.Middle; return s / big.Length; } }
        static Vector3 Slot(int i) => Quaternion.Euler(0, i * 125, 0) * new Vector3(0, 0, i == 0 ? 0 : 30) + Vector3.down * (i * 4);
        public void Hide() { Here = false; foreach (var b in big) b.gameObject.SetActive(false); young.gameObject.SetActive(false); small.gameObject.SetActive(false); Ram = null; Dash = false; }
        public void Place(Vector3[] route, int from, bool withYoung) { Here = true; way = route; at = (from + 1) % way.Length; Centre = way[from]; dir = (way[at] - Centre).normalized; State = S.Calm; Alert = 0; Ram = null; Dash = false; t = 0; for (int i = 0; i < big.Length; i++) { big[i].gameObject.SetActive(true); big[i].Agile = 70; big[i].Put(Centre + Slot(i), dir); } young.gameObject.SetActive(withYoung); young.Put(Centre - dir * 62 + Vector3.down * 8, dir); small.gameObject.SetActive(!withYoung); small.Put(Centre + Vector3.down * 9, dir); }
        public void Guard() { State = S.Guard; t = 0; rest = 2.6f; Ram = null; Dash = false; Alert = 1; }
        public void Away() { if (!Here) return; State = S.Flee; t = 0; Ram = null; Dash = false; Far(); }
        void Far() { var P = Fluke.I; float b = -1; for (int i = 0; i < way.Length; i++) { float d = (way[i] - P.Eye).magnitude - (way[i] - Middle).magnitude * .4f; if (d > b) { b = d; at = i; } } }
        /// <summary>How well one of them could see you: from below hardly at all.</summary>
        float Sees(SeaKin k) { var P = Fluke.I; Vector3 d = P.Eye - k.Middle; float l = d.magnitude; if (SeaLand.I.Behind(k.HeadAt, P.Eye)) return P.Notice * .1f * Mathf.Clamp01(1.3f - l / 200); return P.Notice * Mathf.Clamp01(1.3f - l / 260) * .8f + Mathf.Clamp01(1.2f - l / 150) * (d.y < -42 ? .12f : d.y < -25 ? .45f : 1); }
        void Update()
        {
            var P = Fluke.I; if (!Here || !P || !River.I) return; float dt = Mathf.Min(Time.deltaTime, .06f), lv = River.I.level; if (dt <= 0) return; t += dt; sway += dt; Vector3 to = way[at] - Centre; if (State == S.Calm && to.magnitude < 30) at = (at + 1) % way.Length; to = way[at] - Centre; dir = Vector3.Slerp(dir, to.normalized, dt * .5f).normalized;
            if (State == S.Calm)
            {
                float see = young.gameObject.activeSelf ? Sees(young) * .6f : 0; foreach (var b in big) see = Mathf.Max(see, Sees(b)); Alert = Mathf.Clamp01(Alert + dt * (see > .07f ? see * .34f * Calmer : -.10f)); float v = Alert > .5f ? 20 : 13; Centre += dir * (v * dt); Centre = new Vector3(Centre.x, lv - 22, Centre.z);
                for (int i = 0; i < big.Length; i++) big[i].Go(Centre + Quaternion.LookRotation(dir) * Slot(i) + dir * 30, v + 6); Vector3 lag = Centre - dir * Mathf.Lerp(72, 34, Alert) + Vector3.Cross(Vector3.up, dir) * (Mathf.Sin(sway * .23f) * 34) + Vector3.down * (10 + 12 * Mathf.Sin(sway * .31f)); young.Go(lag + dir * 20, v + 9); small.Go(Centre + Vector3.down * 9 + dir * 30, v + 6);
                if (Alert >= 1) { Fled++; Sfx.At("whale_call", Middle, 1, 700); Away(); GiantRules.I.Noticed(); }
            }
            else if (State == S.Flee)
            {
                float v = Mathf.Lerp(66, 34, Mathf.InverseLerp(9, 16, t)); Centre = Vector3.MoveTowards(Centre, Middle + dir * 40, 200 * dt); Centre = new Vector3(Centre.x, lv - 24, Centre.z); for (int i = 0; i < big.Length; i++) big[i].Go(Middle + to.normalized * 90 + Quaternion.LookRotation(dir) * Slot(i) * .8f, v); young.Go(Middle + to.normalized * 62 + Vector3.down * 8, v - 3); small.Go(Middle + to.normalized * 70 + Vector3.down * 6, v); if (t > 16 || to.magnitude < 60) { State = S.Calm; Alert = .25f; t = 0; Centre = Middle; }
            }
            else
            {
                rest -= dt; for (int i = 0; i < big.Length; i++) { if (big[i] == Ram) continue; float a = sway * .28f + i * 2.1f; Vector3 q = P.Eye + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 120; q.y = Mathf.Clamp(P.Eye.y + 14, River.I.Bed(q.x, q.z) + 14, lv - 10); big[i].Agile = 70; big[i].Go(q, 58); } small.Go(Middle + Vector3.up * 5, 40);
                if (!Ram) { if (rest < 0) { turn = (turn + 1) % big.Length; var k = big[turn]; if ((k.Middle - P.Eye).magnitude < 230) { Ram = k; Dash = false; hit = false; t = 0; k.Agile = 150; Sfx.At("whale_call", k.HeadAt, 1, 500); GiantRules.I.RamComes(k); } else rest = .3f; } }
                else if (!Dash) { Ram.Go(P.Eye + (Ram.Middle - P.Eye).normalized * 80, 16); Ram.Facing = P.Eye; if (t > 1.5f) { Dash = true; t = 0; Rams++; Ram.Agile = 34; Ram.Facing = null; } }
                else
                {
                    Vector3 d = P.Eye - Ram.Middle; Ram.Go(P.Eye + P.Vel * .35f + Ram.Dir * 40, 84); float near = Mathf.Min((Ram.Mouth - P.Eye).magnitude, (Ram.Mouth - P.Body).magnitude); if (!hit && near < 13) { hit = true; GiantRules.I.Rammed(Ram); } if (hit || Vector3.Dot(d, Ram.Dir) < -6 || t > 4) { if (!hit) { Dodged++; GiantRules.I.RamMissed(); } Ram.Agile = 70; Ram = null; Dash = false; rest = Random.Range(2.2f, 3.4f); }
                }
            }
        }
    }
}
