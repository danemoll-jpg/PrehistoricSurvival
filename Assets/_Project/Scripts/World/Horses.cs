using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // A few horses together. They see what moves over the grass, and smell a cat when the wind blows from it to them.
    public sealed class Horses : MonoBehaviour
    {
        public enum S { Graze, Bolt, Walk } public S State { get; private set; } public Horse[] all; public ICat cat; public Vector3[] places; public int at; public float Fear { get; private set; } public bool Smells { get; private set; } public static Vector3 Wind = new Vector3(.8f, 0, .6f); public System.Action Fled; float t, tick, gone; Vector3 way; public int Bolts;
        public Vector3 Centre { get { Vector3 s = Vector3.zero; int n = 0; foreach (var h in all) if (!h.Dead && h.gameObject.activeSelf) { s += h.At; n++; } return n > 0 ? s / n : places[at]; } } public Horse Nearest(Vector3 p) => all.Where(h => !h.Dead && h.gameObject.activeSelf).OrderBy(h => (h.At - p).sqrMagnitude).FirstOrDefault();
        void Start() { PutAt(at); } public void PutAt(int k) { at = k; State = S.Graze; Fear = 0; for (int i = 0; i < all.Length; i++) all[i].Put(ValleyLand.I.Keep(places[k] + Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * (10 + i * 5), 4), Random.Range(0, 360)); }
        public void Scare() { if (State == S.Bolt) return; State = S.Bolt; t = 0; Bolts++; Fear = 1; way = cat != null ? Flat(Centre - cat.At).normalized : Vector3.forward; if ((Vector3.Dot(way, Centre) > 0 && !ValleyLand.I.Free(Centre + way * 150, 4))) way = Quaternion.Euler(0, Random.value < .5f ? 65 : -65, 0) * way; Sfx.At("grass_rush", Centre, .9f, 320); Fled?.Invoke(); } static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        void Update()
        {
            float dt = Time.deltaTime; var L = ValleyLand.I; if (dt <= 0 || !L) return; t += dt; tick -= dt; if (cat != null && cat.Here && State != S.Bolt)
            { float see = 0; Smells = false; foreach (var h in all) { if (h.Dead || !h.gameObject.activeSelf) continue; Vector3 d = Flat(cat.At - h.At); float m = d.magnitude; if (m > 230) continue; float open = Mathf.Clamp01((1 - L.Hidden(cat.At, cat.Tall, h.Eye)) * 1.3f - .1f), face = Vector3.Angle(d, h.transform.forward) < 115 ? 1 : .15f; float s = open * face * Mathf.Clamp01(1.2f - m / 190) * (.12f + Mathf.Clamp01(cat.Speed / 15)) * Mathf.Lerp(.45f, 1, h.Up); if (m < 130 && Vector3.Dot(-d / Mathf.Max(m, 1), Wind) > .55f) { s += .30f * (1 - m / 150); Smells = true; } if (m < 16) s += .5f; see = Mathf.Max(see, s); if (cat.Speed > 34 && open > .2f && m < 150) see = 3; } Fear = Mathf.Clamp01(Fear + dt * (see > .10f ? see * .75f : -.12f)); if (Fear >= 1) { Scare(); return; } }
            else if (State != S.Bolt) Fear = Mathf.MoveTowards(Fear, 0, dt * .2f);
            if (State == S.Bolt) { foreach (var h in all) if (!h.Dead && !h.Held) { Vector3 g = way; if (cat != null && cat.Here && Flat(h.At - cat.At).magnitude < 90) g = (way + Flat(h.At - cat.At).normalized * 1.2f).normalized; float tired = Mathf.InverseLerp(5, 13, t); h.Go(L.Keep(h.At + g * 60, 4), (h.weak ? 45 : 54) * Mathf.Lerp(1, .8f, tired)); } if (t > 11 && (cat == null || !cat.Here || Flat(Centre - cat.At).magnitude > 130) || t > 24) { State = S.Walk; Vector3 c = Centre; at = Enumerable.Range(0, places.Length).OrderBy(i => Mathf.Abs(Flat(places[i] - c).magnitude - 90) - (cat != null && cat.Here ? Flat(places[i] - cat.At).magnitude * .3f : 0)).First(); t = 0; } return; }
            if (tick > 0) return; tick = 1.1f; if (State == S.Walk) { if (Flat(Centre - places[at]).magnitude < 34 || t > 45) { State = S.Graze; t = 0; } foreach (var h in all) if (!h.Dead && !h.Held && h.want <= 0) h.Go(L.Keep(places[at] + Random.insideUnitSphere * 26, 4), 13); return; }
            if (Fear > .3f) { foreach (var h in all) if (!h.Held) h.want = 0; return; } if (t > 90) { t = 0; at = (at + 1) % places.Length; State = S.Walk; } foreach (var h in all) if (!h.Dead && !h.Held && h.want <= 0 && Random.value < .16f) h.Go(L.Keep(places[at] + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * Random.Range(6f, 34), 4), 6);
        }
    }
}
