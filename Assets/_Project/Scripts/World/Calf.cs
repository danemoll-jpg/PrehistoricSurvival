using UnityEngine;

namespace Prehistoric
{
    // The calf, born last spring. It walks where you can see it, hides behind you when something comes, and falls through the ice.
    public sealed class Calf : Herdmate
    {
        public enum C { Near, Hide, Run, Water, Out, Mid } public C Mood { get; private set; } = C.Near; public Vector3 hole; public float Kick { get; private set; } /* 0..1 while it kicks upward */ public float KickT { get; private set; } Vector3 from, goal; float ct, cry, wet; bool touched; public Vector3 Nose => Head; public System.Action Fell;
        public void Near() { Mood = C.Near; ct = 0; Set(S.Follow); } public void Hide() { Mood = C.Hide; ct = 0; } public void Mid(Vector3 p) { Mood = C.Mid; spot = p; ct = 0; } public void RunTo(Vector3 h) { hole = h; Mood = C.Run; ct = 0; } public void Cry(float v = .9f) => Sfx.At("calf_scream", Head, v, 700, .07f); public void Speak(float v = .6f) => Sfx.At("calf_call", Head, v, 220, .08f);
        public void Out(Vector3 p) { Mood = C.Out; ct = 0; from = At; goal = ValleyLand.On(p); } public void Fall(Vector3 h) { hole = h; Mood = C.Water; ct = 0; KickT = 1.2f; transform.position = new Vector3(h.x, -7, h.z); sp = 0; }
        protected override void Start() { base.Start(); cry = 5; }
        protected override void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Matriarch.I; if (dt <= 0 || !P || !ValleyLand.I) return; ct += dt; grab = null; lift = Mathf.MoveTowards(lift, 0, dt); Kick = Mathf.MoveTowards(Kick, 0, dt * 1.4f); Vector3 you = P.Feet, right = Vector3.Cross(Vector3.up, P.Fwd), to = Fwd; float want = 0;
            void Reach(Vector3 p, float v, float near) { Vector3 d = Flat(p - At); float m = d.magnitude; if (m > near) { to = d; want = Mathf.Min(v, m * 1.1f + 2); } }
            if (Mood is C.Run or C.Water or C.Out)
            {   // over the ice, in the water and out again: no ground to walk on
                Vector3 p = At; if (Mood == C.Run) { Vector3 d = Flat(hole - p); float m = d.magnitude; yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 200); sp = Mathf.MoveTowards(sp, m > 3 ? 27 : 0, dt * 40); p += Quaternion.Euler(0, yaw, 0) * Vector3.forward * Mathf.Min(sp * dt, m); p.y = Mathf.Max(ValleyLand.Y(p.x, p.z), .6f); if (m < 3.5f) { Fell?.Invoke(); return; } }
                else if (Mood == C.Water) { sp = 5; if ((KickT -= dt) < 0) { KickT = 2.5f; Kick = 1; Sfx.At("splash", p, .8f, 260, .1f); River.I.Ring(p, 1); if (Random.value < .6f) Cry(.6f); } Vector3 d = Flat(you - p); yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 60); float up = -7 + 3.4f * Mathf.Sin(Mathf.Clamp01(Kick) * Mathf.PI) + .3f * Mathf.Sin(Time.time * 3); p = new Vector3(hole.x, Mathf.Lerp(p.y, up, 1 - Mathf.Exp(-dt * 9)), hole.z); if (Random.value < dt * 1.5f) River.I.Ring(p, .5f); }
                else { float k = Mathf.Clamp01(ct / 1.5f), e = k * k * (3 - 2 * k); p = Vector3.Lerp(from, goal, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * 2.5f); sp = 6; if (k >= 1) { Near(); IceAir.I.Snow(p, 10); } }
                transform.SetPositionAndRotation(p, Quaternion.Euler(Mood == C.Water ? -22 : 0, yaw, 0)); body.speed = sp; body.airborne = Mood == C.Water; body.strideLength = 9; body.stride += dt * (Mood == C.Water ? 1.4f : sp / 9); body.lookAt = P.Eye; grab = Mood == C.Water ? Head + Fwd * 8 + Vector3.up * 3 : (Vector3?)null; return;
            }
            body.airborne = false; switch (Mood)
            {
                case C.Near: { Vector3 p = State == S.Graze ? spot : you + P.Fwd * 30 + right * 17; float m = Far(At, p); if (rest > 0) rest -= dt; if (m < 10 && P.Speed < 4) rest = .5f; if (rest <= 0) Reach(p, m > 50 ? 42 : P.Speed + 7, 5); if (want <= 0 && P.Speed < 3) { to = Flat(P.Eye - At); body.lookAt = P.Eye; } else body.lookAt = null; if ((cry -= dt) < 0) { cry = Random.Range(7f, 16); Speak(.5f); lift = .8f; } break; }
                case C.Hide: { Vector3 p = you - P.Fwd * 24; Reach(p, 40, 5); body.lookAt = P.Eye; break; }
                case C.Mid: Reach(spot, 30, 4); body.lookAt = P.Eye; if ((cry -= dt) < 0) { cry = Random.Range(5f, 9); Speak(.7f); } break;
            }
            Apart(you, dt); Move(to, want * Mathf.Lerp(1, P.slow, .6f), 150, 40, dt, true, 40); body.lift = .28f;
        }
    }
}
