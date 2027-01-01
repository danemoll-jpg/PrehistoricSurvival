using UnityEngine;

namespace Prehistoric
{
    // A mammoth, seen by the lions. The old one guards the open side and turns to whoever is loudest and nearest; the others stand with their heads outward; the young one can be frightened until it runs.
    public sealed class Bulwark : Heavy
    {
        public enum S { Stand, Guard, Charge, Bolt, Wander, Held, Hunt } public S State { get; private set; } public float size = 1; public bool old; Vector3 spot, look; float t, lift, voice, cool, swipe; Trunk trunk; public Vector3 Head => At + Fwd * (20 * size) + Vector3.up * (22 * size); public Vector3 mid; public System.Action Struck; /* where the noise comes from */ public Vector3? heed; public bool Hunting => State is S.Charge or S.Hunt; public float Since => t; float Dist => Far(At, Prowler.I.Feet); public Vector3 path; public Vector3 Middle => At + Vector3.up * (16 * size);
        protected override void Awake() { base.Awake(); body.FootDown = p => { var P = Prowler.I; if (!Shown || !P) return; float m = (p - P.Feet).magnitude; if (m < 200) { Sfx.At("giant_step", p, loud * (sp > 25 ? 1 : .55f), 240, .12f); if (sp > 20) IceAir.I.Snow(p, size > .5f ? 5 : 2); if (old && sp > 25 && m < 70) P.Shake = .2f * (1 - m / 70); } }; } void Start() { trunk = new Trunk(body); voice = Random.Range(3f, 14); }
        void Set(S s) { State = s; t = 0; } public void Stand(Vector3 p, Vector3 l) { spot = p; look = l; Set(S.Stand); } public void Guard(Vector3 m) { mid = m; heed = null; Set(S.Guard); cool = 1; } public void Bolt(Vector3 w) { look = w; Set(S.Bolt); Cry(1); } public void Wander(Vector3 p) { spot = p; Put(p, Random.Range(0, 360)); Set(S.Wander); } public void Hold(bool b) { Set(b ? S.Held : S.Wander); spot = At; } public void Hunt() { Set(S.Hunt); Cry(1); } public void Rest() { spot = At; look = Fwd; Set(S.Stand); }
        public void Cry(float v) { lift = 1; Sfx.At(size < .7f ? "calf_scream" : "mammoth_trumpet", Head, v, 1400, .08f); } /// <summary>Does it look this way?</summary>
        public bool Sees(Vector3 p, float half = 62) => Vector3.Angle(Fwd, Flat(p - At)) < half;
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Prowler.I; if (dt <= 0 || !P || !ValleyLand.I || !Shown) return; t += dt; cool -= dt; swipe -= dt; lift = Mathf.MoveTowards(lift, 0, dt * .5f); Vector3 to = Fwd; float want = 0, turn = 60, gain = 18; Vector3? see = null; void Reach(Vector3 p, float v, float near) { Vector3 d = Flat(p - At); float m = d.magnitude; if (m > near) { to = d; want = Mathf.Min(v, m * .9f + 2); } }
            switch (State)
            {
                case S.Stand: Reach(spot, 20, 5); if (want <= 0) { to = look; see = At + look * 80 + Vector3.up * 12; } break;
                case S.Guard:
                    {
                        Vector3 h = heed ?? mid + look * 80, d = Flat(h - mid).normalized, p = ValleyLand.I.Keep(mid + d * 42, wide); bool close = heed.HasValue && Far(h, At) < 120; if (Far(At, p) > 9 && !(close && Vector3.Angle(Fwd, Flat(h - At)) > 40 && Far(At, p) < 30)) { Vector3 c = Flat(At - mid); float a = Vector3.SignedAngle(c, d, Vector3.up); Reach(Mathf.Abs(a) > 30 ? mid + Quaternion.Euler(0, Mathf.Clamp(a, -30, 30), 0) * c.normalized * 46 : p, 24, 4); turn = 85; } else { to = h - At; turn = 75; } see = h + Vector3.up * 8;
                        if (close && cool < 0 && Far(h, At) < 84 && Vector3.Angle(Fwd, Flat(h - At)) < 24) { spot = h; Set(S.Charge); Cry(1); } break;
                    }
                case S.Charge: { Vector3 h = heed ?? spot; to = h - At; want = 41; turn = 62; gain = 30; see = h; if (t > 3.2f || Far(At, mid) > 98) { Set(S.Guard); cool = 2.6f; } break; }
                case S.Bolt: to = look; want = 46; turn = 130; gain = 46; break;
                case S.Wander: to = Quaternion.Euler(0, Mathf.Sin(t * .3f) * 80, 0) * Vector3.forward; turn = 20; want = Mathf.Sin(t * .37f) > .3f ? 5 : 0; if (Far(At, spot) > 18) { to = spot - At; want = 6; } break;
                case S.Held: to = Quaternion.Euler(0, Mathf.Sin(t * 2.1f) * 65, 0) * Fwd; want = 8; turn = 70; break;
                case S.Hunt: to = P.Feet - At; want = Mathf.Lerp(46, 30, t / 14); turn = 75; gain = 30; see = P.Eye; break;
            }
            if (Hunting && swipe < 0) { Vector3 d = Flat(P.Feet + P.Fwd * 4 - At - Fwd * (14 * size)); if (d.magnitude < 21 * size && Vector3.Angle(Fwd, Flat(P.Feet - At)) < 80) { swipe = 2; Struck?.Invoke(); if (State == S.Charge) { Set(S.Guard); cool = 3; } } }
            { Vector3 q = Flat(P.Feet - At); float m = q.magnitude, r = 13 * size; if (m < r && m > .01f && State != S.Held) P.Push(q / m * (60 * dt)); } if ((voice -= dt) < 0) { voice = Random.Range(9f, 20); if (Dist < 240) Sfx.At(size < .45f ? "calf_call" : "mammoth_low", Head, .5f, 260, .12f); }
            Move(to, want, turn, gain, dt, true, 26); body.lift = sp > 25 ? .3f : .2f; body.lookAt = see;
        }
        void LateUpdate() { if (Shown && trunk != null && Time.deltaTime > 0) trunk.Pose(Time.deltaTime, lift + (sp > 25 ? -.3f : 0), null, sp); }
    }
}
