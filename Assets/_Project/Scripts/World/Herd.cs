using UnityEngine;

namespace Prehistoric
{
    // Sifrhippus, a horse the size of a cat: a few of them on the forest floor, somewhere below you. They graze, wander, look up at a noise, and bolt when something comes close. They harm nobody.
    // Something moving in the trees makes them look up before you can hear it yourself.
    public sealed class Herd : MonoBehaviour
    {
        public static Herd I { get; private set; } public Animal[] herd; public const float Walk = 3.2f, Run = 24; public bool Bolting => fear > 0; public bool Tame; /* tests: does not mind you */ public Vector3 Mid { get; private set; } public bool Here { get; private set; } public bool Seen { get; private set; }
        sealed class One { public Animal a; public Vector3 pos, dir, to; public float speed, wait, hold; public bool graze; public readonly Bark bark = new Bark(); } One[] all; float fear, tick, snort; Vector3 from; static readonly RaycastHit[] hits = new RaycastHit[24]; const int Mask = ~(1 << 2);
        void Awake() => I = this;
        void Start() { all = System.Array.ConvertAll(herd, a => new One { a = a, dir = Random.onUnitSphere }); foreach (var o in all) { var q = o; o.a.gameObject.AddComponent<SkyProbe>().up = 3; o.a.FootDown = p => { if (q.speed > 6 && Leaper.I && Vector3.Distance(p, Leaper.I.Eye) < 95) Sfx.At("horse_step", p, .4f, 95, .12f); }; } Show(false); }
        void Show(bool b) { Here = b; foreach (var a in herd) a.gameObject.SetActive(b); }
        /// <summary>The forest floor at this place; false over water or where only a trunk is.</summary>
        public static bool Floor(Vector3 p, out Vector3 at, out Vector3 up)
        {
            at = p; up = Vector3.up; int n = Physics.RaycastNonAlloc(new Vector3(p.x, 24, p.z), Vector3.down, hits, 60, Mask, QueryTriggerInteraction.Ignore); float low = 1e9f; int k = -1; for (int i = 0; i < n; i++) if (hits[i].point.y < low) { low = hits[i].point.y; k = i; } if (k < 0 || Canopy.I && low < Canopy.I.level + .25f) return false; at = hits[k].point; up = hits[k].normal; return up.y > .6f;
        }
        static bool Clear(Vector3 p, Vector3 d, float far) => !Physics.SphereCast(p + Vector3.up * 2.4f, .9f, d, out _, far, Mask, QueryTriggerInteraction.Ignore);
        public bool Put(Vector3 near)
        {
            if (all == null) return false; for (int i = 0; i < 14; i++) { Vector2 r = Random.insideUnitCircle * 14; Vector3 c = near + new Vector3(r.x, 0, r.y); int n = 0; foreach (var o in all) for (int k = 0; k < 16; k++) { r = Random.insideUnitCircle * 13; if (!Floor(c + new Vector3(r.x, 0, r.y), out var at, out _) || Physics.CheckSphere(at + Vector3.up * 3, 1.6f, Mask, QueryTriggerInteraction.Ignore)) continue; bool shut = false; for (int m = 0; m < n; m++) if ((all[m].pos - at).magnitude < 5) shut = true; if (shut) continue; o.pos = at; o.to = at; o.dir = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward; o.speed = 0; o.graze = true; o.wait = Random.Range(2f, 9); n++; break; } if (n < all.Length) continue; Mid = c; fear = 0; Show(true); foreach (var o in all) o.a.transform.SetPositionAndRotation(o.pos, Quaternion.LookRotation(o.dir)); return true; }
            return false;
        }
        public void Scare(Vector3 at) { if (fear <= 0 && Here) Sfx.At("horse_snort", Mid + Vector3.up * 3, .8f, 130); fear = Random.Range(3.5f, 5.5f); from = at; }
        void Update()
        {
            float dt = Time.deltaTime; var P = Leaper.I; var R = CanopyRules.I; if (dt <= 0 || !P || !R || all == null) return; if (R.Ending) { if (Here) Show(false); return; } Vector3 me = P.Eye; Vector3 flat = Mid - me; flat.y = 0;
            if (!Here || flat.magnitude > 125) { if ((tick -= dt) > 0) return; tick = 1; if (Here) Show(false); Vector3 f = Vector3.ProjectOnPlane(P.cam.transform.forward, Vector3.up).normalized; Put(new Vector3(me.x, 0, me.z) + Quaternion.Euler(0, Random.Range(-60f, 60), 0) * new Vector3(0, 0, Random.Range(48f, 85))); return; }
            fear -= dt; if ((snort -= dt) < 0) { snort = Random.Range(14f, 30); Sfx.At("horse_snort", Mid + Vector3.up * 3, .35f, 85); }
            if (!Seen && (Mid - me).magnitude < 85 && !R.Threat && R.Card == null && R.NoteT <= 0 && Vector3.Angle(P.cam.transform.forward, Mid - me) < 28) { foreach (var o in all) if (!Physics.Linecast(me, o.pos + Vector3.up * 3, Mask, QueryTriggerInteraction.Ignore)) { Seen = true; if (me.y - o.pos.y < 18) R.Say("Horses, no bigger than a cat."); else { Sfx.At("horse_snort", Mid + Vector3.up * 3, .9f, 130); R.Say("Something snorts down there: horses, no bigger than a cat."); } break; } }
            // the fire, something close by, or the hunter overhead
            if (fear <= 0) { if (R.Fire && Mid.z - (me.z - R.FireGap) < 40) Scare(Mid - Vector3.forward * 20); else if (!Tame) foreach (var o in all) if ((o.pos + Vector3.up * 2 - P.Feet).magnitude < (P.Notice > .8f ? 24 : P.Notice > .4f ? 15 : 7)) { Scare(P.Feet); break; } }
            Stalker s = null; foreach (var q in R.stalkers) if (q.State != Stalker.S.Away && (q.Head - Mid).magnitude < 110) s = q; Vector3 sum = Vector3.zero; foreach (var o in all)
            {
                float want = 0; if (fear > 0) { Vector3 away = o.pos - from; away.y = 0; away = (away.normalized + (o.pos - Mid).normalized * .25f + (R.Fire ? Vector3.forward * 1.5f : Vector3.zero)); away.y = 0; o.hold -= dt; Turn(o, o.hold > 0 ? o.dir : away.normalized, dt, 5); want = Run; o.graze = false; o.wait = Random.Range(.5f, 2); }
                else if ((o.wait -= dt) > 0) { }
                else if (o.graze) { o.graze = false; Vector2 r = Random.insideUnitCircle * 15; o.to = Mid + new Vector3(r.x, 0, r.y); o.wait = -Random.Range(3f, 7); }
                else { Vector3 d = o.to - o.pos; d.y = 0; if (d.magnitude < 1.5f || o.wait < -14) { o.graze = true; o.wait = Random.Range(4f, 12); } else { Turn(o, d.normalized, dt, 1.6f); want = Walk; } }
                o.speed = Mathf.MoveTowards(o.speed, want, dt * (want > 5 ? 40 : 14)); Vector3 up = Vector3.up; if (o.speed > .05f) { Vector3 q = o.pos + o.dir * (o.speed * dt); if (Floor(q + o.dir * 2, out _, out _) && Floor(q, out var at, out up) && at.y - o.pos.y < 1.2f + o.speed * dt && at.y - o.pos.y > -1.1f - o.speed * dt * 2) o.pos = new Vector3(q.x, Mathf.Lerp(o.pos.y, at.y, 1 - Mathf.Exp(-dt * 18)), q.z); else { o.speed *= fear > 0 ? .6f : 0; o.dir = Way(o); o.hold = .7f; if (fear <= 0) o.to = Mid; } }
                { Vector3 k = o.bark.Keep(o.a, o.pos, Mathf.Atan2(o.dir.x, o.dir.z) * Mathf.Rad2Deg, o.speed, dt); if (k != o.pos && Floor(k, out var on, out _) && Mathf.Abs(on.y - o.pos.y) < 2) { o.pos = new Vector3(k.x, Mathf.Lerp(o.pos.y, on.y, 1 - Mathf.Exp(-dt * 18)), k.z); if (fear <= 0 && o.speed > 0 && !o.graze) o.dir = Vector3.Slerp(o.dir, o.bark.Turn(o.dir), 1 - Mathf.Exp(-dt * 5)).normalized; } }
                var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(o.dir, Vector3.Slerp(Vector3.up, up, .5f)), Vector3.Slerp(Vector3.up, up, .3f)); o.a.transform.SetPositionAndRotation(o.pos, Quaternion.Slerp(o.a.transform.rotation, rot, 1 - Mathf.Exp(-dt * 8))); o.a.speed = o.speed; o.a.strideLength = o.speed > 8 ? 7.5f : 2.6f; o.a.stride += o.speed * dt / o.a.strideLength;
                o.a.lookAt = s ? s.Head : fear > -2.5f && fear <= 0 ? from : o.graze && o.speed < .3f ? o.pos + o.dir * 3.2f - Vector3.up * 1.5f : (Vector3?)null; sum += o.pos;
            }
            Mid = Vector3.Lerp(Mid, sum / all.Length, fear > 0 ? 1 : dt * .2f);
        }
        /// <summary>Blocked: the direction nearest to this one that is open and has ground.</summary>
        static Vector3 Way(One o) { float side = Random.value < .5f ? 1 : -1; for (int i = 1; i <= 6; i++) for (int k = 0; k < 2; k++) { Vector3 d = Quaternion.Euler(0, i * 30 * (k == 0 ? side : -side), 0) * o.dir; if (Clear(o.pos, d, 6) && Floor(o.pos + d * 3, out var at, out _) && at.y - o.pos.y < 2) return d; } return -o.dir; }
        void Turn(One o, Vector3 want, float dt, float k) { if (want == Vector3.zero) return; if (o.speed > .5f && !Clear(o.pos, o.dir, 4 + o.speed * .35f)) { Vector3 l = Quaternion.Euler(0, -45, 0) * o.dir, r = Quaternion.Euler(0, 45, 0) * o.dir; bool cl = Clear(o.pos, l, 7), cr = Clear(o.pos, r, 7); want = cl && (!cr || Vector3.Dot(l, want) > Vector3.Dot(r, want)) ? l : cr ? r : -o.dir; k = 7; } o.dir = Vector3.Slerp(o.dir, want, 1 - Mathf.Exp(-dt * k)); o.dir.y = 0; o.dir.Normalize(); if (o.dir == Vector3.zero) o.dir = Vector3.forward; }
    }
}
