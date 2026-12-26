using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    /// <summary>The rules of a chapter in which a big cat comes out of the dark.</summary>
    public interface INight { bool Peace { get; } float Lit(Vector3 p); Vector3 LitBy(Vector3 p); float Ring { get; } float Boldness { get; } float Patience { get; } float Pause { get; } bool Backed { get; } void Comes(Fang c); void About(Fang c); void Charged(Fang c); void Drove(int how); void Bitten(Fang c); }
    // Dinofelis by the lake, and the cave lion of the Ice Age. By day it follows the smell of meat, by night it goes round the edge of the light. It never steps into the light of a fire.
    // Away from the fire it works itself up: you see its eyes, it growls, it crouches, and only then it comes. Fire, a stone or the shouting group turns it back.
    public sealed class Fang : MonoBehaviour, ICat
    {
        public static INight Q; /* how big against Dinofelis */ public float big = 1; public string voice = "cat_", step = "grass_step"; public enum S { Away, Near, Round, Crouch, Charge, Flee } public S State { get; private set; } public Animal body; public GameObject eyes; public float hold = 1e9f; public bool Here => State != S.Away; public bool Hot => State is S.Crouch or S.Charge; public Vector3 At => transform.position; public Vector3 Head => transform.position + transform.forward * (8 * big) + Vector3.up * ((low > .5f ? 5 : 8) * big); public float Speed => sp; public float Tall => Mathf.Lerp(9, 5.5f, low);
        public float Nerve { get; private set; } /* 0..1: at 1 it comes */ public int Charges, Hits, Turned; float t, yaw, sp, low = 1, growl, rustle, side = 1; bool done, shown = true; Vector3 goal; Renderer[] rs; public string Why = "";
        void Awake() { rs = GetComponentsInChildren<Renderer>().Where(r => !eyes || !r.transform.IsChildOf(eyes.transform)).ToArray(); } void Start() { Show(Here); body.FootDown = p => { if (sp > 20) Sfx.At(step, p, .8f, 150, .12f); }; } void Show(bool b) { if (eyes) eyes.SetActive(b && Daylight.I.Night && State != S.Flee); if (b == shown) return; shown = b; foreach (var r in rs) r.enabled = b; body.enabled = b; }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); void Set(S s) { State = s; t = 0; } public void Away(float secs) { hold = secs; Nerve = 0; Set(S.Away); Show(false); }
        /// <summary>From now on it is there, out in the grass.</summary>
        public void Come(float near = 150, float far = 200) { var P = Strider.I; Vector3 p = ValleyLand.I.Cover(P.Feet, near, far, P.Fwd, 5); transform.position = p; Vector3 d = Flat(P.Feet - p); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; sp = 0; Nerve = 0; done = false; side = Random.value < .5f ? -1 : 1; Set(S.Near); Show(true); Q.Comes(this); }
        public void Flee(float secs, string why) { Why = why; hold = secs; Nerve = 0; Set(S.Flee); goal = At + Flat(At - Strider.I.Feet).normalized * 320; Turned++; }
        public void Struck(Vector3 from, bool you) { Sfx.At(voice + "hurt", Head, 1, 260); if (State is S.Flee or S.Away) return; Flee(50, "stone"); Q.Drove(you ? 1 : 2); }
        void Update()
        {
            var P = Strider.I; var L = ValleyLand.I; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0 || !P || Q == null || !L) return; if (State == S.Away) { if (Q.Peace || (hold -= dt) > 0) return; Come(); return; }
            t += dt; growl -= dt; rustle -= dt; Vector3 me = At, you = P.Feet, d = Flat(you - me); float m = Mathf.Max(d.magnitude, .1f), want = 0, turn = 170, stoop = 1; Vector3 dir = d / m, to = dir; bool lit = Q.Lit(you) > 0; if (Q.Peace && State != S.Flee) { Flee(60, "peace"); Turned--; }
            switch (State)
            {
                case S.Near: want = m > 120 ? 24 : 12; if (rustle < 0 && m < 140) { rustle = Random.Range(2.2f, 4); Sfx.At(step, me, 1, 170, .2f); } if (m < Q.Ring + 6 || Q.Lit(me + dir * 14) > 0) Set(S.Round); if (t > 40) Flee(30, "tired"); break;
                case S.Round:
                {   // round and round, as near as the fire lets it
                    if (growl < 0) { growl = Random.Range(4f, 7.5f); Sfx.At(voice + "growl", Head, .8f, 260); } float r = Q.Ring; Vector3 tan = Vector3.Cross(Vector3.up, dir) * side; to = (tan + dir * Mathf.Clamp((m - r) / 18, -1.4f, 1)).normalized; if (Q.Lit(me) > 0) to = (Flat(me - Q.LitBy(me)).normalized + tan * .5f).normalized; want = Mathf.Abs(m - r) > 30 ? 20 : 10; stoop = .7f; if (Random.value < dt * .12f) side = -side;
                    Nerve = Mathf.Clamp01(Nerve + dt * (lit ? -.12f : Q.Boldness * (Vector3.Angle(Flat(P.Look), -dir) < 35 ? .5f : 1))); if (Nerve >= 1) { Set(S.Crouch); Sfx.At(voice + "growl", Head, 1, 300); Q.About(this); } if (lit && t > Q.Patience) { Flee(Q.Pause, "light"); Turned--; } break;
                }
                case S.Crouch: turn = 280; if (lit) { Nerve = .6f; Set(S.Round); break; } if (t > 1.7f) { Charges++; done = false; Set(S.Charge); Sfx.At(voice + "roar", Head, 1, 420); Sfx.At("grass_rush", me, 1, 260); Q.Charged(this); } break;
                case S.Charge: stoop = 0; turn = 220; want = 55; if (Q.Lit(me + dir * 8) > 0) { Flee(45, "fire"); Q.Drove(3); break; } if (Q.Backed && m < 62) { Flee(70, "group"); Q.Drove(0); break; } if (m < 11 * big && !done) { done = true; Hits++; Q.Bitten(this); P.Push(dir * 34); Flee(28, "hit"); break; } if (t > 7) Flee(35, "tired"); break;
                case S.Flee: stoop = t < 3 ? 0 : 1; to = Flat(goal - me).normalized; want = t < 4 ? 46 : 24; turn = 260; if (t > 4 && m > 170 || t > 16) Away(hold); break;
            }
            if (State == S.Away) return; if (want > 0) to = L.Round(me, to, 4); float ty = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, was = yaw; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * turn); sp = Mathf.MoveTowards(sp, want * Mathf.Clamp01(1.5f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 80), dt * (want > 30 ? 90 : 34)); me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); me = L.Keep(me, 4); me.y = Mathf.Lerp(At.y, ValleyLand.Y(me.x, me.z), 1 - Mathf.Exp(-dt * 14)); transform.position = me; low = Mathf.MoveTowards(low, stoop, dt * 3);
            Vector3 up = Vector3.Slerp(Vector3.up, River.I.Normal(me), .6f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, yaw, 0) * Vector3.forward, up), up), 1 - Mathf.Exp(-dt * 10)); if (big > 1) { body.speed = sp; body.strideLength = sp > 28 ? 30 : 15; body.lift = sp > 28 ? .4f : .25f; body.stride += sp * dt / body.strideLength; body.crouch = low * 1.6f; body.turn = Mathf.Lerp(body.turn, Mathf.Clamp(Mathf.DeltaAngle(was, yaw) / dt / 60, -2, 2), .15f); } else Sabre.Gait(body, sp, low, dt, Mathf.DeltaAngle(was, yaw) / dt); body.lookAt = State == S.Flee ? null : P.Eye; body.jawOpen = Mathf.MoveTowards(body.jawOpen, State == S.Charge ? 1 : State == S.Crouch ? .6f : 0, dt * 4); if (eyes) { eyes.SetActive(Daylight.I.Night && State != S.Flee && Vector3.Dot(transform.forward, P.Eye - me) > -8); var h = body.Bone("head"); if (h) eyes.transform.position = h.position + (P.Eye - h.position).normalized * (1.9f * big); eyes.transform.rotation = P.cam.transform.rotation; }
        }
    }
}
