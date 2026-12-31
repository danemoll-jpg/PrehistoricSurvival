using UnityEngine;

namespace Prehistoric
{
    // The giant griffinfly, sixty-five centimetres from wing to wing. It hunts by eye, in the open: under ferns and inside a hollow it loses you, and it flies over whoever lies flat.
    public sealed class Griffin : MonoBehaviour
    {
        public enum S { Away, Roam, Spot, Swoop, Climb } public S State { get; private set; } public System.Action Hit, Passed; public System.Action<S> Now; public bool hunts; public float every = 8; public Vector3 centre; public bool follow = true; Transform[] w; Quaternion[] rw; Transform[] ab; Quaternion[] ra; Transform[] legs; Quaternion[] rl; AudioSource buzz; Scurrier P => Scurrier.I; float t, cool = 4, ang, beat, catchT; Vector3 vel, goal; Vector3 aimAt; bool did; public Vector3 At => transform.position; public int Swoops, Misses;
        /// <summary>How well you can be seen from the air, 0..1.</summary>
        public float Seen { get; private set; } float hide;
        void Awake()
        {
            Transform F(string n) { foreach (var x in GetComponentsInChildren<Transform>()) if (x.name == n) return x; return null; } w = new[] { F("wingAL"), F("wingAR"), F("wingBL"), F("wingBR") }; rw = System.Array.ConvertAll(w, x => Quaternion.Inverse(transform.rotation) * x.rotation); ab = new[] { F("ab1"), F("ab2"), F("ab3") }; ra = System.Array.ConvertAll(ab, x => x.localRotation); legs = new[] { F("leg0L"), F("leg0R"), F("leg1L"), F("leg1R"), F("leg2L"), F("leg2R") }; rl = System.Array.ConvertAll(legs, x => x.localRotation);
        }
        void Start() { buzz = Sfx.Loop("big_wings", transform, 95); buzz.priority = 20; }
        public void Come(Vector3 from, bool hunt) { transform.position = from; vel = Vector3.zero; hunts = hunt; cool = every * .6f; State = S.Roam; t = 0; ang = Random.value * 6; gameObject.SetActive(true); }
        public void Go() { State = S.Away; gameObject.SetActive(false); if (buzz) buzz.volume = 0; }
        void To(S s) { State = s; t = 0; Now?.Invoke(s); } public void Swoop() { cool = 0; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || !P) return; t += dt; cool -= dt; catchT -= dt; Vector3 me = At, you = P.Feet + Vector3.up * .3f;
            { bool roof = SwampLand.I.In(P.Feet, true) || SwampLand.I.In(P.Feet, false) || SwampLand.I.Cover(P.Feet) > .3f; Seen = roof ? 0 : P.Frozen && P.Speed < .5f ? .45f : 1; hide = Mathf.MoveTowards(hide, roof ? 1 : 0, dt * 2.5f); }
            float fast = 16, turn = 3; switch (State)
            {
                case S.Roam: ang += dt * .55f; goal = (follow ? P.Feet : centre) + new Vector3(Mathf.Cos(ang) * 19, 13 + Mathf.Sin(ang * 2.3f) * 3.5f, Mathf.Sin(ang) * 19); if (hunts && cool < 0 && Seen > .3f && !P.Locked && (me - you).magnitude < 34) To(S.Spot); break;
                case S.Spot: // it hangs still in the air, facing you: the warning
                    { Vector3 o = Vector3.ProjectOnPlane(me - you, Vector3.up).normalized; if (o.sqrMagnitude < .1f) o = Vector3.forward; goal = you + o * 11 + Vector3.up * 7.5f; fast = 20; turn = 5; if (hide > .8f) { cool = every * .5f; Misses++; Passed?.Invoke(); To(S.Climb); } else if (t > 1.5f && (me - goal).magnitude < 7 || t > 3) { aimAt = you + Vector3.ClampMagnitude(P.Vel, 14) * .32f; did = false; Swoops++; To(S.Swoop); } } break;
                case S.Swoop: { if (t < .28f) aimAt = Vector3.Lerp(aimAt, you, dt * 6); Vector3 d = aimAt - me; Vector3 flat = Vector3.ProjectOnPlane(d, Vector3.up); goal = me + (flat.normalized * 10 + Vector3.up * Mathf.Clamp((aimAt.y + .55f - me.y) * 10 / Mathf.Max(flat.magnitude, 2), -14, 6)); fast = 34; turn = 11; float r = (me - you).magnitude; if (!did && r < 1.75f && catchT < 0 && hide < .8f) { did = true; if (P.Flat) { Misses++; Passed?.Invoke(); } else { catchT = 2; Hit?.Invoke(); } } if (Vector3.Dot(flat, vel) < 0 || t > 1.7f) { if (!did) { Misses++; Passed?.Invoke(); } cool = every * Random.Range(.8f, 1.2f); To(S.Climb); } } break;
                case S.Climb: goal = me + Vector3.ProjectOnPlane(vel, Vector3.up).normalized * 10 + Vector3.up * 8; fast = 22; if (t > 1.1f) To(S.Roam); break;
            }
            Vector3 want = Vector3.ClampMagnitude((goal - me) * (State == S.Spot ? 2.4f : 3), fast); vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * turn)); Vector3 np = me + vel * dt; float g = Mathf.Max(SwampLand.Y(np.x, np.z), River.I.level) + (State == S.Swoop ? .7f : 5); if (np.y < g) np.y = Mathf.Lerp(np.y, g, dt * 8); foreach (var o in SwampLand.I.trees) { float x = np.x - o.x, z = np.z - o.y, r = o.z + 2.5f, m = x * x + z * z; if (m < r * r) { m = Mathf.Max(Mathf.Sqrt(m), .01f); np.x = o.x + x / m * r; np.z = o.y + z / m * r; } }
            Vector3 face = State == S.Spot ? you - np : vel + Vector3.ProjectOnPlane(transform.forward, Vector3.up) * 3; face.y *= .6f; if (face.sqrMagnitude > .1f) { float bank = Mathf.Clamp(Vector3.SignedAngle(transform.forward, face, Vector3.up), -45, 45); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face) * Quaternion.Euler(0, 0, -bank), 1 - Mathf.Exp(-dt * 7)); } transform.position = np; if (buzz) { buzz.volume = Mathf.Lerp(buzz.volume, State == S.Swoop ? 1 : State == S.Spot ? .8f : .45f, dt * 5); buzz.pitch = Mathf.Lerp(buzz.pitch, State == S.Swoop ? 1.25f : 1, dt * 5); }
        }
        void LateUpdate()
        {
            float dt = Time.deltaTime; beat += dt * 17; for (int i = 0; i < 4; i++) { float s = i % 2 == 0 ? 1 : -1, a = Mathf.Sin(beat * 6.283f + (i > 1 ? 2.2f : 0)) * 34 + 6; w[i].rotation = transform.rotation * Quaternion.AngleAxis(a * s, Vector3.forward) * Quaternion.AngleAxis(Mathf.Cos(beat * 6.283f + (i > 1 ? 2.2f : 0)) * 14, Vector3.right) * rw[i]; }
            for (int i = 0; i < 3; i++) { ab[i].localRotation = ra[i]; ab[i].Rotate(transform.right, 2.5f * Mathf.Sin(Time.time * 1.7f - i) - (State == S.Spot ? 6 : 0), Space.World); } float reach = State == S.Swoop ? 1 : 0; for (int i = 0; i < 6; i++) { legs[i].localRotation = rl[i]; legs[i].Rotate(transform.right, Mathf.Lerp(24, -25, reach) + 3 * Mathf.Sin(Time.time * 3 + i), Space.World); }
        }
    }
}
