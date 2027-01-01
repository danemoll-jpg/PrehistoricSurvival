using UnityEngine;

namespace Prehistoric
{
    // Your sister, who hunts with you. She walks beside you, goes round to the far side of a herd, runs at it with a roar, and draws the eyes of others away from you.
    public sealed class Huntmate : Heavy
    {
        public enum S { Away, Follow, Round, Drive, Feint, Stay } public S State { get; private set; } = S.Away; public bool There { get; private set; } public bool Loud => State is S.Drive or S.Feint && t < 4.5f; public Vector3 Head => At + Fwd * 10 + Vector3.up * 11; public Vector3 mid, look; public Cub carries; Vector3 spot, way; float t, low, off, growl, reach, side1 = 1, best, since, turnTo; bool seen;
        protected override void Awake() { base.Awake(); body.FootDown = p => { var P = Prowler.I; if (Shown && P && (p - P.Feet).magnitude < 110) Sfx.At("snow_step", p, sp > 25 ? .7f : .3f, 110, .12f); if (sp > 30) IceAir.I.Snow(p, 3); }; }
        void Set(S s) { State = s; t = 0; There = false; } public void Away() { Set(S.Away); Show(false); } public void Follow() => Set(S.Follow); /// <summary>Round the middle m to the place p on the other side.</summary>
        public void Round(Vector3 m, Vector3 p, float r) { mid = m; spot = p; reach = r; best = 999; since = 0; turnTo = 0; Set(S.Round); } public void Aim(Vector3 m, Vector3 p) { mid = m; spot = p; }
        public void Drive(Vector3 w) { way = w.normalized; Set(S.Drive); Sfx.At("lion_roar", Head, 1, 700, .06f); } /// <summary>Runs at the middle, roars, and turns away in time.</summary>
        public void Feint(Vector3 m, float near) { mid = m; off = near; Set(S.Feint); Sfx.At("lion_roar", Head, 1, 700, .08f); } public void Stay(Vector3 p, Vector3 l) { spot = p; look = l; Set(S.Stay); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Prowler.I; if (dt <= 0 || !P || !ValleyLand.I || State == S.Away) return; t += dt; growl -= dt; Vector3 me = At, to = Fwd, right = Vector3.Cross(Vector3.up, P.Fwd); float want = 0, stoop = .2f, gain = 60; Vector3? see = null; void Reach(Vector3 p, float v, float near) { Vector3 d = Flat(p - me); float m = d.magnitude; if (m > near) { to = d; want = Mathf.Min(v, m * 1.3f + 3); } else There = true; }
            switch (State)
            {
                case S.Follow: { if (Mathf.Abs(Vector3.Dot(me - P.Feet, right)) > 6) side1 = Mathf.Sign(Vector3.Dot(me - P.Feet, right)); Vector3 p = P.Feet - P.Fwd * 8 + right * (19 * side1); float m = Far(me, p); Reach(p, m > 70 ? 62 : m > 26 ? Mathf.Max(P.Speed + 12, 24) : Mathf.Max(P.Speed + 3, 10), 6); stoop = P.low; if (want <= 0) { to = P.Fwd; if (Vector3.Angle(Fwd, to) < 50) to = Fwd; } break; }
                case S.Round: { Vector3 c = Flat(me - mid), g = Flat(spot - mid); float a = Vector3.SignedAngle(c, g, Vector3.up); /* something in the way: she turns round and takes the other side */ if (Mathf.Abs(a) < best - 4) { best = Mathf.Abs(a); since = 0; } else if (!There && (since += dt) > 3.5f) { since = 0; best = 999; turnTo = turnTo != 0 ? -turnTo : -Mathf.Sign(a); } if (turnTo != 0 && Mathf.Abs(a) > 30 && Mathf.Sign(a) != turnTo) a = 24 * turnTo; else if (Mathf.Abs(a) <= 30) turnTo = 0; if (t > 15 && !There && !seen) { Vector3 v = P.cam.transform.forward; if (Vector3.Angle(v, me - P.Eye) > 58 || (me - P.Eye).magnitude > 130) { float keep = t; Put(ValleyLand.I.Keep(spot, 5), Quaternion.LookRotation(g * -1).eulerAngles.y); me = At; seen = true; } } if (t < 1) seen = false; float r = Mathf.Lerp(Mathf.Max(c.magnitude, reach * .8f), reach, .5f); stoop = .7f; if (Mathf.Abs(a) < 16) Reach(spot, 44, 9); else { There = false; Vector3 p = mid + Quaternion.Euler(0, Mathf.Clamp(a, -24, 24), 0) * c.normalized * r; Reach(p, 46, 2); } if (want <= 0) { to = mid - me; stoop = 1; } see = mid + Vector3.up * 8; break; }
                case S.Drive: to = way; want = 43; gain = 90; if (t > 4.5f) Follow(); break;
                case S.Feint: { Vector3 d = Flat(mid - me); if (t < 4.5f) { if (d.magnitude > off) { to = d; want = 46; gain = 90; } else { to = d; if (growl < 0) { growl = 1.6f; Sfx.At("lion_growl", Head, 1, 400, .08f); } } see = mid + Vector3.up * 12; } else { to = -d; want = 48; if (t > 6.5f) Set(S.Round); } break; }
                case S.Stay: Reach(spot, 30, 5); if (want <= 0) { to = look; stoop = .5f; } break;
            }
            { Vector3 q = Flat(me - P.Feet - P.Fwd * 4); float m = q.magnitude; if (m < 15 && m > .01f) transform.position += q / m * ((15 - m) * dt * 4); }
            low = Mathf.MoveTowards(low, stoop, dt * 3); Move(to, want, 210, gain, dt, true, 60); body.strideLength = sp > 28 ? 30 : 15; body.lift = sp > 28 ? .4f : .25f; body.crouch = low * 1.7f; body.lookAt = see; body.jawOpen = Mathf.MoveTowards(body.jawOpen, Loud && t < 1.6f ? 1 : 0, dt * 4);
        }
    }
}
