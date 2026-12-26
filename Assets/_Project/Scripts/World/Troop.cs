using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The group: where it is going, who digs and who keeps watch, and what it does when somebody has seen the cat.
    public sealed class Troop : MonoBehaviour
    {
        public static Troop I { get; private set; } public Folk[] all; public Folk child; public Vector3 site; public float spread = 30; public ICat cat; /* where you stand if you are one of them */ public Vector3? You; public bool Rallied => rally > 0; public float Alarm { get; private set; } public Vector3 Danger { get; private set; } public bool Asleep { get; private set; } public System.Action Spotted, Calmed; float rally, tick, shout; Vector3 lead; public bool Moving { get; private set; } public bool Waits; public float walk = 12; public int Mobs; /* the fire they sit round */ public Vector3? hearth; /* they walk behind you wherever you go */ public bool Follow; public int row; public string voice = "ape_";
        void Awake() => I = this; public Vector3 Centre { get { Vector3 s = Vector3.zero; int n = 0; foreach (var f in all) if (f.role != 9 && f.gameObject.activeSelf) { s += f.At; n++; } return n > 0 ? s / n : site; } }
        public int Near(Vector3 p, float r) => all.Count(f => f.role != 9 && !f.InTree && !f.Down && f.gameObject.activeSelf && (f.At - p).magnitude < r);
        public void PutAt(Vector3 p) { site = p; rally = 0; Alarm = 0; Asleep = false; foreach (var f in all) { if (f == child && childOff) continue; f.Put(ValleyLand.I.Keep(p + Ring(f.role), 3), Random.Range(0, 360)); } Moving = false; } static Vector3 Ring(int r) => Quaternion.Euler(0, r * 137.5f, 0) * Vector3.forward * (7 + r % 4 * 6); public bool childOff; /* the rules move the child themselves */
        public void GoTo(Vector3 p) { site = p; Moving = true; foreach (var f in all) f.LookAt(null); }
        /// <summary>Somebody has called: they come together and face the danger.</summary>
        public void Rally(Vector3 at, float secs = 9) { bool was = Rallied; foreach (var f in all) f.Seated = false; Danger = at; rally = Mathf.Max(rally, secs); if (!was) { Mobs++; Sfx.At(voice + "mob", Centre + Vector3.up * 10, 1, 420); shout = 2.2f; Spotted?.Invoke(); } }
        public void LookAll(Vector3 p) { foreach (var f in all) f.LookAt(p); } public float hearthTurn, hearthArc = 224; public void Calm() { rally = 0; Alarm = 0; }
        /// <summary>Into the trees for the night.</summary>
        public void ToBed(int notThis) { Asleep = true; var P = ValleyLand.I.perches; var free = Enumerable.Range(0, P.Length).Where(i => i != notThis && P[i].home).ToList(); foreach (var f in all) if (f.InTree) { free.Remove(f.perch); bed[f] = f.perch; } foreach (var f in all) { if (f.InTree || f == child && childOff || free.Count == 0) continue; int k = free.OrderBy(i => (P[i].foot - f.At).sqrMagnitude).First(); free.Remove(k); f.perch = -1; bed[f] = k; f.Go(P[k].foot, 13); } } readonly Dictionary<Folk, int> bed = new Dictionary<Folk, int>();
        public void InBed() { foreach (var kv in bed) if (!kv.Key.InTree) kv.Key.Sit(kv.Value); } public void Wake() { Asleep = false; bed.Clear(); foreach (var f in all) if (f.InTree) f.ClimbDown(); }
        void Update()
        {
            float dt = Time.deltaTime; var L = ValleyLand.I; if (dt <= 0 || !L) return; var grown = all.Where(f => f.role != 9 && f.gameObject.activeSelf).ToArray(); if (Asleep) { foreach (var kv in bed) if (!kv.Key.InTree && (kv.Key.At - L.perches[kv.Value].foot).magnitude < 5) kv.Key.ClimbUp(kv.Value); return; }
            if (cat != null && cat.Here) { float see = 0; foreach (var f in grown) { float d = (cat.At - f.At).magnitude; if (d > 190) continue; float o = 1 - L.Hidden(cat.At, cat.Tall, f.Eye); see += Mathf.Clamp01(o * 1.3f - .15f) * Mathf.Clamp01(1.25f - d / 170) * (.35f + Mathf.Clamp01(cat.Speed / 16)); } Alarm = Mathf.Clamp01(Alarm + dt * (see > .12f ? see * .34f : -.10f)); if (Alarm >= 1 && !Rallied) Rally(cat.At); if (Rallied) { Danger = cat.At; if ((cat.At - Centre).magnitude < 150 && see > .1f) rally = Mathf.Max(rally, 4); } } else Alarm = Mathf.MoveTowards(Alarm, 0, dt * .2f);
            if (Rallied)
            {   // a wall of shouting apes between the cat and the child
                rally -= dt; Vector3 c = Centre, to = Danger - c; to.y = 0; float far = to.magnitude; to /= Mathf.Max(far, .1f); Vector3 side = Vector3.Cross(Vector3.up, to), mid = c + to * Mathf.Clamp(far - 34, 0, 26); if (You.HasValue && (You.Value - c).magnitude < 130) { Vector3 y = You.Value + (Danger - You.Value).normalized * 5; mid = Vector3.Lerp(mid, y, .6f); } int i = 0; foreach (var f in grown) { Vector3 p = mid + side * ((i - (grown.Length - 1) / 2f) * 8.5f) - to * (Mathf.Abs(i - grown.Length / 2) * 2.4f); if ((f.At - p).magnitude > 5) f.Go(L.Keep(p, 3), 32); f.LookAt(Danger + Vector3.up * 5); if ((Danger - f.At).magnitude < 85 && cat != null && cat.Here) f.Hurl(cat.At + Vector3.up * 5); i++; } if (child && !childOff && !child.Carried) child.Go(c - to * 14, 26); if ((shout -= dt) < 0) { shout = Random.Range(1.4f, 2.8f); Sfx.At(Random.value < .5f ? voice + "mob" : voice + "alarm", c + Vector3.up * 10, .9f, 380); } if (rally <= 0) { Alarm = 0; Calmed?.Invoke(); foreach (var f in all) f.LookAt(null); } return;
            }
            if (Moving)
            {   // on the way: the big male first, the others behind him
                var big = grown[0]; float left = Flat(site - big.At).magnitude; bool hold = Waits && You.HasValue && (You.Value - big.At).magnitude > 105 && (You.Value - site).magnitude > left - 20; Vector3 way = Flat(site - big.At).normalized; if (hold) { big.pace = 0; if (You.HasValue) big.LookAt(You.Value + Vector3.up * 10); } else big.Go(site, walk); for (int i = 1; i < grown.Length; i++) { Vector3 p = big.At - way * (11 * i) + Vector3.Cross(Vector3.up, way) * (i % 2 == 0 ? 6 : -6); if (Flat(p - grown[i].At).magnitude > 6) grown[i].Go(p, Mathf.Clamp(Flat(p - grown[i].At).magnitude * 1.1f, walk * .8f, 26)); } if (child && !childOff && !child.Carried) { Vector3 p = grown[1].At - way * 6; if (Flat(p - child.At).magnitude > 5) child.Go(p, Mathf.Clamp(Flat(p - child.At).magnitude * 1.3f, walk * .8f, 28)); } if (left < 9) Moving = false; return;
            }
            if (Follow && You.HasValue)
            {
                Vector3 y = You.Value, wy = Flat(y - lead); if (wy.sqrMagnitude > 9 * 9) { lead = y - wy.normalized * 9; } wy = wy.sqrMagnitude > 1 ? wy.normalized : Vector3.forward; Vector3 sd = Vector3.Cross(Vector3.up, wy); int i = 0; foreach (var f in all) { if (f == child && (childOff || child.Carried)) continue; Vector3 p = y - wy * (12 + row * 9 + i / 2 * 9) + sd * ((i % 2 == 0 ? 7 : -7) + (row > 0 ? 2 : 0)); i++; f.Seated = false; float d = Flat(p - f.At).magnitude; if (d > 7) f.Go(L.Keep(p, 2), Mathf.Clamp(d * .9f, 12, f.role == 9 ? 38 : 43)); } site = y; return;
            }
            if (hearth.HasValue)
            {   // each has a place of their own round the fire
                Vector3 h = hearth.Value; int i = 0; foreach (var f in all) { if (f == child && (childOff || child.Carried)) continue; float a = -62 + hearthArc * i / Mathf.Max(1, all.Length - 1); i++; Vector3 p = L.Keep(h + Quaternion.Euler(0, a + hearthTurn, 0) * Vector3.forward * (f.role == 9 ? 11.5f : 14.5f), 1); bool there = Flat(p - f.At).magnitude < 4; if (!there) { f.Seated = false; if (f.pace <= 0) f.Go(p, 13); } else { f.Seated = true; f.pace = 0; f.LookAt(h + Vector3.up * (5 + 4 * Mathf.Sin(Time.time * .13f + i * 2))); } } return;
            }
            if ((tick -= dt) > 0) return; tick = .8f; int w = Mathf.FloorToInt(Time.time / 16) % grown.Length; foreach (var f in all) { if (f == child && (childOff || child.Carried) || f.InTree || Random.value > .22f || f.pace > 0) continue; bool guard = f == grown[w]; if (guard) { f.Idle(Upright.Act.None, 6, f.Eye + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * 60); continue; } if ((f.At - site).magnitude > spread + 8 || Random.value < .35f) f.Go(L.Keep(site + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * (spread * Mathf.Sqrt(Random.value)), 3), 9 * Random.Range(.8f, 1.1f)); else f.Idle(f.role == 9 ? Upright.Act.None : Random.value < .5f ? Upright.Act.Eat : Upright.Act.Dig, Random.Range(3f, 7)); }
        }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
