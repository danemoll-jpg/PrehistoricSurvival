using UnityEngine;

namespace Prehistoric
{
    // Hyainailouros, the great hunter on the forest floor. You hear it before you see it. It cannot climb; the group's screaming makes it stop and look up; after a bite it shakes its head for a moment, and that is your chance.
    public sealed class Hyain : MonoBehaviour
    {
        public enum S { Away, Roam, Hunt, Charge, Stop, Wait, Leave } public S State { get; private set; } public Animal body; public float T { get; private set; } public Vector3 At => transform.position; public Vector3 Head => transform.position + transform.forward * 15 + Vector3.up * 11; public bool Here => State != S.Away; public bool Hot => State is S.Hunt or S.Charge; public int Hits, Scared, Hunts; public float hold = 1e9f; public Vector3 den; public string Result = "";
        float yaw, sp, step, growl, jaw, wait; Vector3 goal; Renderer[] rs; bool shown = true;
        void Awake() { rs = GetComponentsInChildren<Renderer>(); } void Start() { Show(false); body.FootDown = p => Sfx.At("hyain_step", p, sp > 20 ? 1 : .6f, sp > 20 ? 220 : 130, .1f); } void Show(bool b) { if (b == shown) return; shown = b; foreach (var r in rs) r.enabled = b; body.enabled = b; } void Set(S s) { if (Pad.Scripted) Debug.Log($"[Hyain] {State} -> {s} after {T:0.0} s, {(Ape.I ? Flat(Ape.I.Feet - At).magnitude : 0):0} away"); State = s; T = 0; } static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        public void Away(float secs) { hold = secs; if (State != S.Away) Set(S.Away); Show(false); sp = 0; }
        /// <summary>Appears on the ground this far away, out of sight, and walks about near a point.</summary>
        public void Come(Vector3 near, float far, Vector3? from = null)
        {
            Vector3 best = near + Vector3.right * far; float bs = -1e9f; if (from.HasValue) best = from.Value; else for (int i = 0; i < 16; i++) { Vector3 p = near + Quaternion.Euler(0, i * 22.5f + Random.Range(0, 20f), 0) * Vector3.forward * far; float s = -Trunk(p, out _) * 3; if (Vector3.Dot(Flat(p - Ape.I.Eye).normalized, Flat(Ape.I.cam.transform.forward).normalized) > .5f) s -= 40; if (p.z > 1240 || p.z < -240 || Mathf.Abs(p.x) > 270) s -= 200; if (s > bs) { bs = s; best = p; } }
            transform.position = Woods.Floor(best); goal = near; yaw = Quaternion.LookRotation(Flat(near - best)).eulerAngles.y; Show(true); Set(S.Roam); growl = .5f; Hunts++;
        }
        static float Trunk(Vector3 p, out Vector3 away) { float b = 0; away = Vector3.zero; foreach (var t in Woods.I.trunk) { Vector3 d = Flat(p - t); float m = d.magnitude; if (m < 34) { float k = 1 - m / 34; b += k; away += d / Mathf.Max(m, .1f) * k; } } return b; }
        /// <summary>Can it get at you? Only on the ground, or low on a trunk.</summary>
        public static bool Open() { var P = Ape.I; return !ApeRules.I.Peace && P.Heart.y - Woods.Floor(P.Feet).y < 17; }
        public void Scare(float secs) { if (State is not (S.Hunt or S.Charge or S.Roam)) return; Scared++; Result = "stopped by the screaming"; wait = secs; Set(S.Stop); Sfx.At("hyain_growl", Head, 1, 260); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); var P = Ape.I; var Q = ApeRules.I; if (dt <= 0 || !P || !Q) return; T += dt; if (State == S.Away) { if (hold < 1e6f && !Q.Peace && (hold -= dt) < 0) { hold = 1e9f; Come(P.Feet, 170); Q.Heard(this); } return; }
            Vector3 d = Flat(P.Feet - At); float m = d.magnitude, want = 0; bool open = Open(); growl -= dt; Vector3 to = goal;
            switch (State)
            {
                case S.Roam: want = 11; if (growl < 0) { growl = Random.Range(5f, 8); Sfx.At("hyain_growl", Head, 1, 380, .08f); } if (Flat(goal - At).magnitude < 14) goal = Woods.Floor(P.Feet + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(40, 90)); if (open && T > 3 && m < 210) { Set(S.Hunt); Q.Hunted(this); Sfx.At("hyain_growl", Head, 1, 420); } else if (T > 45 && !open) Leave(); break;
                case S.Hunt: want = 20; to = P.Feet; if (!open) { Set(S.Wait); break; } if (T > 2.6f && m < 150) { Set(S.Charge); Sfx.At("hyain_roar", Head, 1, 460); Q.Charged(this); } break;
                case S.Charge: want = m < 24 ? 34 : 43; to = P.Feet + P.Vel * .15f; if (!open && m < 60) { Result = "you were up the tree"; Set(S.Wait); Sfx.At("hyain_snap", Head, 1, 160); Q.Safe_(); break; } if (!open) { Set(S.Wait); break; } if (m < 17 && Vector3.Angle(Flat(transform.forward), d) < 50) { Hits++; Result = "bit you"; jaw = 1; wait = 4.2f; Set(S.Stop); Sfx.At("hyain_snap", Head, 1, 160); Q.Bitten(d.normalized); } else if (T > 14) Leave(); break;
                case S.Stop: want = 0; if (T > wait) { if (open) { Set(S.Hunt); T = 1.2f; } else Set(S.Wait); } break;
                case S.Wait: to = P.Feet; want = m > 26 ? 14 : 0; if (growl < 0) { growl = 4; Sfx.At("hyain_growl", Head, 1, 300); } if (open && T > 4 && m < 130) { Set(S.Hunt); Q.Hunted(this); } else if (T > 11) Leave(); break;
                case S.Leave: want = 15; if (open && m < 120 && T > 5) { Set(S.Hunt); Q.Hunted(this); } else if (T > 16 || m > 260 && T > 5) Away(Q.On ? Random.Range(30f, 50) : 1e9f); break;
            }
            Vector3 dir = Flat(to - At); if (dir.sqrMagnitude > .1f) dir.Normalize(); Trunk(At + transform.forward * 10, out var off); off = Flat(off); if (off.sqrMagnitude > .001f) { Vector3 side = Vector3.Cross(Vector3.up, off.normalized); if (Vector3.Dot(side, dir) < 0) side = -side; dir = (dir + (off.normalized * .5f + side) * Mathf.Min(1.6f, off.magnitude * 2.2f)).normalized; }
            if (State != S.Stop && dir.sqrMagnitude > .1f) yaw = Mathf.MoveTowardsAngle(yaw, Quaternion.LookRotation(dir).eulerAngles.y, dt * (State == S.Charge ? 130 : 90)); sp = Mathf.MoveTowards(sp, want, dt * (want > sp ? 30 : 60)); Vector3 np = Woods.Floor(At + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt)); foreach (var t in Woods.I.trunk) { Vector3 q = Flat(np - t); if (q.magnitude < 15) np = Woods.Floor(t + q.normalized * 15); } Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward, a = Woods.Floor(np + f * 8), b = Woods.Floor(np - f * 8); transform.SetPositionAndRotation(np, Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(a - b), 1 - Mathf.Exp(-dt * 10)));
            jaw = Mathf.MoveTowards(jaw, State == S.Charge && m < 60 ? .9f : State == S.Wait && growl > 3 ? .6f : 0, dt * 3); body.jawOpen = jaw; body.speed = sp; body.stride += sp * dt / Mathf.Lerp(14, 26, sp / 43); body.lookAt = State is S.Leave ? null : State == S.Stop && Result.StartsWith("stop") ? Q.kin.Centre : P.Eye;
        }
        void Leave() { Set(S.Leave); goal = Woods.Floor(At + Flat(At - Ape.I.Feet).normalized * 200); }
    }
}
