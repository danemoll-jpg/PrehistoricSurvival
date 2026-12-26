using UnityEngine;

namespace Prehistoric
{
    // Dinofelis, when you are the one it hunts. It comes through the high grass while nobody looks, freezes when you turn to it, growls before it charges.
    // It gives up when it has been seen and the group shouts at it, when a stone hits it, or when you are up a tree.
    public sealed class Sabre : MonoBehaviour, ICat
    {
        public enum S { Away, Stalk, Crouch, Charge, Seen, Leave, Pass, Prowl } public S State { get; private set; } public Animal body; public float hold = 1e9f; public bool Hot => State is S.Crouch or S.Charge or S.Seen; public bool Here => State != S.Away; public Vector3 At => transform.position; public Vector3 Head => transform.position + transform.forward * 8 + Vector3.up * (low > .5f ? 5 : 8); public float Speed => sp; public float Tall => Mathf.Lerp(9, 5.5f, low);
        public int Hits, Struck_, Charges, Driven; public float Found { get; private set; } /* 0..1: how surely you have made it out */ public float T => t; public string Result = ""; float t, yaw, sp, low, unseen, wait, rustle, growl, lame; bool done; Vector3 goal, hide; Renderer[] rs; bool shown = true;
        void Awake() { rs = GetComponentsInChildren<Renderer>(); } void Start() { Show(Here); body.FootDown = p => { if (sp > 20) Sfx.At("grass_step", p, .8f, 150, .12f); }; } void Show(bool b) { if (b == shown) return; shown = b; foreach (var r in rs) r.enabled = b; body.enabled = b; }
        void Set(S s) { if (Pad.Scripted && ValleyCheck.Talk) Debug.Log($"[Sabre] {State} -> {s} after {t:0.0} s, {(Strider.I ? (Strider.I.Feet - At).magnitude : 0):0} away, found {Found:0.00}"); State = s; t = 0; }
        public void Away(float secs) { hold = secs; State = S.Away; Found = 0; Show(false); } static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        void Put(Vector3 p) { transform.position = ValleyLand.On(p); Vector3 d = Flat(Strider.I.Feet - p); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; sp = 0; Show(true); transform.rotation = Quaternion.Euler(0, yaw, 0); }
        /// <summary>It is there from now on, hidden in the grass on a side you are not looking to.</summary>
        public void Come(float near = 150, float far = 210, Vector3? at = null) { var P = Strider.I; Put(at ?? ValleyLand.I.Cover(P.Feet, near, far, P.Fwd)); Found = 0; unseen = 0; done = false; Result = ""; Set(S.Stalk); }
        /// <summary>Walks from here to there without minding you: to be looked at.</summary>
        public void Pass(Vector3 a, Vector3 b) { Put(a); goal = b; Set(S.Pass); } /// <summary>Goes round under the trees at night.</summary>
        public void Prowl(Vector3 round) { hide = round; Put(round + Vector3.right * 90); Set(S.Prowl); }
        public void Leave(float secs, string why) { Result = why; hold = secs; Set(S.Leave); goal = At + Flat(At - Strider.I.Feet).normalized * 300; }
        public void Struck(Vector3 from, bool you) { Struck_++; Sfx.At("cat_hurt", Head, 1, 260); lame = 6; if (State is S.Leave or S.Away) return; var Q = ValleyRules.I; bool hot = Hot; Driven++; Leave(hot ? 75 : 55, "stone"); if (Q) Q.Drove(you ? 1 : 2); }
        void Update()
        {
            var P = Strider.I; var Q = ValleyRules.I; var L = ValleyLand.I; var G = Troop.I; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0 || !P || !Q || !L) return; if (State == S.Away) { if (Q.Peace || (hold -= dt) > 0) return; Come(); Q.Near(this); return; }
            t += dt; rustle -= dt; growl -= dt; lame -= dt; Vector3 me = At, you = P.Feet, d = Flat(you - me); float m = Mathf.Max(d.magnitude, .1f), want = 0; Vector3 dir = d / m, to = dir; bool off = Q.Peace || Q.Dead; float turn = 150, stoop = 1;
            bool line = P.Tree || L.Hidden(me, Tall, P.Eye) < .82f || m < 26, looking = Vector3.Angle(Flat(P.Look), -dir) < 24 && m < 150 && !P.Ducked && !P.Climbing; bool night = Daylight.I.hour > 19.6f || Daylight.I.hour < 5.4f; int friends = G ? G.Near(you, 48) : 0;
            if (State is S.Stalk or S.Crouch) { Found = Mathf.Clamp01(Found + dt * (looking ? (line ? 1.0f : .38f) * Mathf.Lerp(1.5f, .55f, m / 150) * (night ? .5f : 1) : -.12f)); if (Found >= 1 && State == S.Stalk) { Sfx.At("cat_growl", Head, 1, 300); Set(S.Seen); Q.Spotted(this); } }
            switch (State)
            {
                case S.Stalk:
                    if (off || P.Tree && t > 14) { Leave(45, "tree"); break; } { bool shy = looking && Found > .25f; unseen = looking ? 0 : unseen + dt; float near = friends >= 3 ? 72 : 50; /* never straight at you: a little to the side your back is turned to */ Vector3 back = -Flat(P.Fwd).normalized; to = Vector3.Angle(back, -dir) > 70 && m > 75 ? (dir + Vector3.Cross(Vector3.up, dir) * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, dir), back)) * .8f).normalized : dir; want = shy ? 0 : m > 130 ? 21 : m > near ? 11.5f : 0; if (sp > 6 && rustle < 0 && m < 130) { rustle = Random.Range(2.4f, 4.5f); Sfx.At("grass_step", me, 1, 170, .2f); }
                      if (m <= near + 6 && !shy && t > 3) { if (friends >= 3 && unseen < 6) want = 0; else { Set(S.Crouch); Sfx.At("cat_growl", Head, 1, 260); Q.About(this); } } if (t > 70) Leave(35, "tired"); } break;
                case S.Crouch: turn = 260; if (off || P.Tree) { Leave(50, "tree"); break; } if (t > 1.5f) { Charges++; done = false; Set(S.Charge); Sfx.At("cat_roar", Head, 1, 420); Sfx.At("grass_rush", me, 1, 260); Q.Charged(this); } break;
                case S.Charge:
                    stoop = 0; turn = 210; want = 56; to = dir; if (P.Tree && P.transform.position.y - ValleyLand.Y(you.x, you.z) > 10) { Leave(50, "tree"); Q.Drove(3); break; } if (off) { Leave(40, "off"); break; } if (G && G.Rallied && friends >= 2 && m < 60) { Driven++; Leave(80, "group"); Q.Drove(0); break; }
                    if (m < 11 && !done) { done = true; Hits++; Q.Bitten(this); P.Push(dir * 34); Leave(friends > 0 ? 60 : 14, "hit"); break; } if (t > 7) Leave(40, "tired"); break;
                case S.Seen: stoop = .35f; turn = 200; if (off || P.Tree) { Leave(45, "tree"); break; } if (G && G.Rallied && friends >= 2) { Driven++; Leave(80, "group"); Q.Drove(0); break; } if (!looking) unseen += dt; else unseen = 0; if (unseen > 1.6f || P.Running && t > 1) { Set(S.Crouch); Sfx.At("cat_growl", Head, 1, 260); Q.About(this); break; } if (growl < 0) { growl = 3.5f; Sfx.At("cat_growl", Head, .8f, 260); } if (t > 5.5f) { Leave(28, "stared"); Q.Drove(4); } break;
                case S.Leave: stoop = t < 3 ? 0 : 1; to = Flat(goal - me).normalized; want = lame > 0 ? 34 : t < 4 ? 46 : 22; turn = 260; if (t > 2 && m > 190 && !line || t > 11 && m > 150 || t > 20) Away(hold); break;
                case S.Pass: stoop = .3f; to = Flat(goal - me).normalized; want = 9; if (Flat(goal - me).magnitude < 12) Away(1e9f); break;
                case S.Prowl: { stoop = .1f; Vector3 q = Flat(me - hide); float r = Mathf.Max(q.magnitude, 1); to = (Vector3.Cross(Vector3.up, q / r) + -q / r * Mathf.Clamp((r - 42) / 25, -1, 1)).normalized; want = r > 70 ? 14 : 8; if (growl < 0) { growl = Random.Range(6f, 11); Sfx.At("cat_growl", Head, .8f, 240); } } break;
            }
            if (want > 0) to = L.Round(me, to, 4); float ty = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, was = yaw; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * turn); sp = Mathf.MoveTowards(sp, want * Mathf.Clamp01(1.5f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 80), dt * (want > 30 ? 90 : 34)); me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); me = L.Keep(me, 4); me.y = Mathf.Lerp(At.y, ValleyLand.Y(me.x, me.z), 1 - Mathf.Exp(-dt * 14)); transform.position = me; low = Mathf.MoveTowards(low, stoop, dt * 3);
            Vector3 up = Vector3.Slerp(Vector3.up, River.I.Normal(me), .6f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, yaw, 0) * Vector3.forward, up), up), 1 - Mathf.Exp(-dt * 10)); Gait(body, sp, low, dt, Mathf.DeltaAngle(was, yaw) / dt, lame > 0); body.lookAt = State is S.Leave or S.Pass ? null : P.Eye; body.jawOpen = Mathf.MoveTowards(body.jawOpen, State is S.Charge ? 1 : State is S.Seen or S.Crouch ? .55f + .3f * Mathf.Sin(t * 5) : 0, dt * 4);
        }
        /// <summary>How a big cat moves: long low steps when it stalks, bounds when it runs.</summary>
        public static void Gait(Animal b, float sp, float low, float dt, float turn, bool lame = false) { b.speed = sp; b.strideLength = sp > 28 ? 19 : 9.5f; b.lift = sp > 28 ? .5f : .3f; b.stride += sp * dt / b.strideLength; b.crouch = low * 2.2f + (lame ? .5f * Mathf.Abs(Mathf.Sin(b.stride * 6.283f)) : 0); b.airborne = false; b.turn = Mathf.Lerp(b.turn, Mathf.Clamp(turn / 60, -2, 2), .15f); }
    }
}
