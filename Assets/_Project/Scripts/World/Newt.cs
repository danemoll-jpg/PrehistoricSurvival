using UnityEngine;

namespace Prehistoric
{
    // Dendrerpeton, the hunter of the swamp: a salamander-like animal a metre long. In the water you see only rings and a dark back before it comes up. On land it is quick for a short way, and it cannot climb.
    public sealed class Newt : MonoBehaviour
    {
        public enum S { Away, Lurk, Stalk, Rise, Strike, Sink, Chase, Carry, Leave, Door, Look, Hurt } public S State { get; private set; } public Animal body; public Vector2 home; public float range = 34; public System.Action<Newt> Got; /* lives on land: goes away after a catch */ public bool land; public System.Action<S> Now; public float PatienceLeft => patience;
        Scurrier P => Scurrier.I; Transform head; float t, cool, yaw, sp, low, patience, breath; Vector3 aim, from, door, doorIn; int side = 1; Renderer[] rs; public LooseTail prize; public bool Shown { get; private set; } = true; public Vector3 At => transform.position; public Vector3 Head => head ? head.position : At; public Vector3 Nose => Head + transform.forward * 1.1f; static Newt turnOf; /* only one at a time comes for you, or there would be no way out */ bool MyTurn => !turnOf || turnOf == this || turnOf.State is not (S.Stalk or S.Rise or S.Strike or S.Sink or S.Carry); public bool Danger => State is S.Stalk or S.Rise or S.Strike or S.Chase; /// <summary>0..1 while it pushes into the hollow: how much time is left to bite.</summary>
        public float Reach { get; private set; }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); static float Far(Vector3 a, Vector3 b) => Flat(a - b).magnitude; float Level => River.I.level;
        void Awake() { rs = GetComponentsInChildren<Renderer>(); body.wriggle = 13; } void Start() { head = body.Bone("head"); body.FootDown = p => { if (Shown && low < .4f && P && (p - P.Eye).magnitude < 60) Sfx.At("protero_step", p, .35f, 70, .15f); }; }
        void Go(S s) { State = s; t = 0; Now?.Invoke(s); } public void Show(bool b) { if (b == Shown) return; Shown = b; foreach (var r in rs) r.enabled = b; body.enabled = b; }
        public void Hide() { Show(false); State = S.Away; Reach = 0; if (prize) Destroy(prize.gameObject); }
        public void Lurk() { Show(true); Vector3 p = new Vector3(home.x, 0, home.y); for (int i = 0; i < 40 && River.I.Depth(p) < 2.6f; i++) p = new Vector3(home.x + Random.Range(-range, range) * .6f, 0, home.y + Random.Range(-range, range) * .6f); low = 2.4f; transform.position = new Vector3(p.x, Level - low, p.z); cool = 1.5f; aim = p; State = S.Lurk; t = 0; }
        /// <summary>Out of the hollow and after you.</summary>
        public void Burst(Vector3 at, Vector3 dir, float secs) { Show(true); transform.position = SwampLand.On(at); yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; low = 0; sp = 3; patience = secs; Go(S.Chase); body.jawOpen = .9f; Sfx.At("newt_hiss", at, 1, 120); }
        /// <summary>It pushes its head in at one of the two doors.</summary>
        public void Push(Vector3 d, Vector3 inward, float warn, float time) { Show(true); door = d; doorIn = inward; breath = time; patience = warn; low = 0; yaw = Mathf.Atan2(inward.x, inward.z) * Mathf.Rad2Deg; transform.SetPositionAndRotation(SwampLand.On(d - inward * 13), Quaternion.Euler(0, yaw, 0)); Reach = 0; Go(S.Door); Sfx.At("newt_hiss", d, .8f, 90); }
        public void Bitten() { Reach = 0; Go(S.Hurt); Sfx.At("newt_hurt", Head, 1, 120); }
        public void Leave() { if (State != S.Away) Go(S.Leave); }
        void Walk(Vector3 to, float want, float turn, float dt) { Vector3 d = Flat(to - At); if (State is S.Lurk or S.Sink or S.Carry or S.Leave && d.sqrMagnitude > .01f) d = bark.Turn(d.normalized); float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; yaw = Mathf.MoveTowardsAngle(yaw, ty, turn * dt); sp = Mathf.MoveTowards(sp, want * Mathf.Clamp01(1.5f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 80), dt * 30); }
        /// <summary>Stays where it is beside you, its head turned to you.</summary>
        void Hover(Vector3 g, float dt) { sp = 0; Vector3 p = At, d = Flat(P.Feet - p), n = Vector3.MoveTowards(Flat(p), Flat(g), dt * (P.Rides ? 7 : 4)); if (Wet(n) || P.Rides) transform.position = new Vector3(n.x, p.y, n.z); yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 260 * dt); }
        void Place(float dt)
        {
            Vector3 p = At + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); foreach (var o in SwampLand.I.trees) for (int k = -1; k < 2; k++) { /* middle, head and tail */ Vector3 c = p + transform.forward * (k * 4.2f); float x = c.x - o.x, z = c.z - o.y, r = o.z + 1.3f, m = x * x + z * z; if (m < r * r) { m = Mathf.Max(Mathf.Sqrt(m), .01f); p.x += x / m * (r - m); p.z += z / m * (r - m); } }
            if (State is S.Lurk or S.Sink or S.Carry or S.Leave) p = bark.Keep(body, p, yaw, sp, dt); /* round fallen trunks, not through them; only when it strikes it reaches over them */
            float g = SwampLand.Y(p.x, p.z), y = Mathf.Max(g, Level - low); bool wet = y > g + .5f; p.y = Mathf.Lerp(At.y, y, 1 - Mathf.Exp(-dt * 9)); float slope = SwampLand.Y(p.x + transform.forward.x * 3, p.z + transform.forward.z * 3) - SwampLand.Y(p.x - transform.forward.x * 3, p.z - transform.forward.z * 3); transform.SetPositionAndRotation(p, Quaternion.Slerp(transform.rotation, Quaternion.Euler(wet ? pitch : -Mathf.Atan2(slope, 6) * Mathf.Rad2Deg, yaw, 0), 1 - Mathf.Exp(-dt * 10))); body.airborne = wet; body.swim = wet ? .5f : 0; body.speed = Mathf.Max(sp, wet ? 3 : 0); body.stride += body.speed * dt / 5.2f; body.strideLength = 5.2f;
        }
        float pitch; readonly Bark bark = new Bark(); void Jaw(float v, float dt, float k = 9) => body.jawOpen = Mathf.MoveTowards(body.jawOpen, v, dt * k);
        /// <summary>Can it get at you from the water? High up you are safe.</summary>
        bool InReach => P && !P.Locked && P.Feet.y < Level + 5.2f && River.I.Depth(P.Feet) > -.6f; bool Wet(Vector3 p) => River.I.Depth(p) > .7f;
        Vector3 Beside() { var M = Manylegs.I; if (P.Rides && M) { M.Point(P.RA, 0, out var d); Vector3 r = Vector3.Cross(Vector3.up, d); return M.Point(P.RA - 1, 0, out _) + r * (side * 7.6f); } Vector3 o = Flat(At - P.Feet); return P.Feet + o.normalized * 5.8f; }
        void Update()
        {
            float dt = Time.deltaTime; if (!P || dt <= 0 || State == S.Away) return; t += dt; cool -= dt; pitch = Mathf.MoveTowards(pitch, State == S.Strike ? -26 : 0, dt * 160); if (State is not (S.Door or S.Look)) Reach = 0; float m = Far(At, P.Feet); body.lookAt = State is S.Chase or S.Rise or S.Stalk ? P.Eye : (Vector3?)null;
            switch (State)
            {
                case S.Lurk:
                    low = Mathf.MoveTowards(low, 2.1f, dt); Jaw(-.25f, dt); if (Far(At, aim) < 5 || t > 9 || !Wet(At + transform.forward * 6)) { t = 0; for (int i = 0; i < 20; i++) { aim = new Vector3(home.x + Random.Range(-range, range), 0, home.y + Random.Range(-range, range)); if (River.I.Depth(aim) > 2.4f) break; } } Walk(aim, 4, 70, dt); if (Random.value < dt * .35f) River.I.Ring(Head, .35f);
                    if (cool < 0 && InReach && MyTurn && m < (P.Rides ? 60 : P.Swims ? 40 : P.Running ? 27 : P.Frozen ? 13 : 21)) { side = P.Rides ? Random.value < .5f ? -1 : 1 : side; turnOf = this; Go(S.Stalk); } break;
                case S.Stalk:
                    low = Mathf.MoveTowards(low, m < 14 ? 1.45f : 2, dt * 2); { Vector3 g = Beside(); float d = Far(At, g); if (d < 3) Hover(g, dt); else Walk(g, P.Rides ? 15 : Mathf.Lerp(5, 12, Mathf.InverseLerp(5, 24, d)), 210, dt); if (Random.value < dt * 5) River.I.Ring(Head + transform.forward, .55f); if (d < 3.2f && Vector3.Angle(transform.forward, Flat(P.Feet - At)) < 60) { Go(S.Rise); Sfx.At("surface", Head, .8f, 70); } else if (!InReach || m > 55 || t > 16 || !Wet(At) && !Wet(g)) { cool = 3; Go(S.Lurk); } } break;
                case S.Rise: // the warning: its head is out of the water and its mouth opens
                    low = Mathf.MoveTowards(low, .75f, dt * 3); Jaw(1, dt, 2.4f); Hover(Beside(), dt); if (Random.value < dt * 9) River.I.Ring(Head, .7f); if (t > .95f) { from = At; aim = P.Feet; if (P.Rides) aim = Manylegs.I.Point(P.RA, side * 1.35f, out _); Go(S.Strike); Sfx.At("lunge_splash", Head, .9f, 90); River.I.Ring(Head, 1.6f); SwampAir.I?.Splash(Head, 1); } break;
                case S.Strike:
                    { float k = Mathf.Clamp01(t / .20f); low = Mathf.Lerp(.75f, -1.2f, Mathf.Sin(k * Mathf.PI * .7f)); sp = Mathf.Lerp(26, 2, k); body.lunge = Mathf.Sin(k * Mathf.PI) * .5f; if (t is > .08f and < .26f) { bool hit = P.Rides ? P.RL * side > -.15f && (P.Feet - Manylegs.I.Point(P.RA, side * 1.3f, out _)).magnitude < 2.2f : (P.Feet - (Head + transform.forward)).magnitude < 2.0f || (P.Feet - Head).magnitude < 1.9f; if (hit && InReach) { Caught(); break; } } if (t > .28f) { Sfx.At("protero_snap", Head, .8f, 80); Jaw(0, 1); Go(S.Sink); } } break;
                case S.Sink: low = Mathf.MoveTowards(low, 2.5f, dt * 3); Jaw(-.25f, dt); body.lunge = 0; Walk(new Vector3(home.x, 0, home.y), 4, 90, dt); if (t < .2f) River.I.Ring(At, 1); if (t > 1.6f) { cool = P.Rides ? 3.4f : 4.5f; side = -side; Go(S.Lurk); } break;
                case S.Chase:
                    { low = .7f; patience -= dt; Walk(P.Feet, P.Feet.y > At.y + 4 ? m < 5 ? 0 : 7 : 12.5f, 230, dt); Jaw(m < 7 ? 1 : .35f, dt, 5); if (m < 6.8f && P.Feet.y < At.y + 3 && (P.Feet - (Head + transform.forward * .8f)).magnitude < 1.9f) { Caught(); break; } if (patience < 0) Go(S.Leave); } break;
                case S.Carry: { Jaw(.12f, dt); body.lunge = 0; low = 1.6f; Vector3 away = Flat(At - P.Feet).normalized; Walk(At + away * 20, t < 1.2f ? 0 : 6, 100, dt); if (t > 1.2f && t % .9f < dt) Sfx.At("crunch", Head, .5f, 60); if (t > 8) { if (prize) Destroy(prize.gameObject); cool = 2; Go(land ? S.Leave : S.Lurk); /* water hunters go back to their own water, also from the shallows */ } } break;
                case S.Leave: { Jaw(-.25f, dt); low = 2.2f; Vector3 d = River.I.Deeper(At, 6); if (d.sqrMagnitude < .1f || At.y > 4) d = Flat(At - P.Feet).normalized; Walk(At + d * 20, 7, 100, dt); if (t > 7 && m > 34 || t > 16) { Hide(); return; } } break;
                case S.Door: // first only the rustling and the hissing outside, then the head
                    { sp = 0; float k = Mathf.SmoothStep(0, 1, t / patience); transform.position = SwampLand.On(door - doorIn * Mathf.Lerp(13, 6.6f, k)); body.speed = 5; body.stride += dt * 1.1f; Jaw(.35f, dt); Reach = 0; if (t >= patience) { Go(S.Look); } return; }
                case S.Look:
                    { float k = t / breath; Reach = Mathf.Clamp01(1 - k); transform.position = SwampLand.On(door - doorIn * Mathf.Lerp(6.6f, 3.4f, Mathf.SmoothStep(0, 1, k))); body.speed = 3; body.stride += dt * .6f; Jaw(.3f + .7f * Mathf.PingPong(t * 1.6f, 1), dt, 6); if (k >= 1) { Got?.Invoke(this); Go(S.Hurt); } return; }
                case S.Hurt: { sp = 0; float k = Mathf.Clamp01(t / .5f); Vector3 want = SwampLand.On(door - doorIn * 16); transform.position = Vector3.Lerp(At, want, dt * 5 * k); transform.position = SwampLand.On(At); Jaw(t < .3f ? 1 : 0, dt); body.speed = 6; body.stride -= dt * 1.4f; return; }
            }
            Place(dt);
        }
        void Caught() { Jaw(0, 1); body.lunge = 0; Go(S.Carry); Sfx.At("protero_snap", Head, 1, 90); Got?.Invoke(this); }
        /// <summary>It has only your tail, and is busy with it.</summary>
        public void Hold(LooseTail l) { prize = l; l.mouth = head; l.life = 9; }
    }
}
