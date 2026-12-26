using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // The animal of the long run. It is faster than you, but it cannot sweat and run at once: each flight makes it hotter, only shade and rest cool it. Kept moving, it has to stop in the end.
    public sealed class LongRunner : MonoBehaviour
    {
        public enum S { Graze, Flee, Rest, Spent, Dead } public S State { get; private set; } public Animal body; public float heat; public int Flights; public readonly List<Vector3> tracks = new List<Vector3>(); float yaw, sp, t, fall, up = 1, most, dust; int goal = -1; bool shown = true; Renderer[] rs; Vector3 aim; public Vector3 At => transform.position; public Vector3 Middle => At + Vector3.up * 8; public float Speed => sp; public float Far { get; private set; }
        void Awake() => rs = GetComponentsInChildren<Renderer>(); void Start() => body.FootDown = p => { if (sp > 20 && Random.value < .6f) { Sfx.At("horse_step", p, .7f, 200, .12f); LakeAir.I.Dust(p, .8f); } }; public void Show(bool b) { if (b == shown) return; shown = b; foreach (var r in rs) r.enabled = b; body.enabled = b; }
        public void Put(Vector3 p, float face) { transform.position = ValleyLand.On(p); yaw = face; sp = 0; fall = 0; heat = most = 0; Flights = 0; tracks.Clear(); State = S.Graze; t = 0; transform.rotation = Quaternion.Euler(0, yaw, 0); Show(true); } static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); public void Warm(float h) => heat = most = h;
        void Off(S s) { State = s; t = 0; } public void Kill() { Off(S.Dead); Sfx.At("horse_snort", At, .6f, 90); }
        /// <summary>To a shady tree well away from you, never past you.</summary>
        void Pick(Vector3 you)
        { var A = LakeLand.I.shade; int b = -1; float bs = -1e9f; Vector3 away = Flat(At - you).normalized; for (int i = 0; i < A.Length; i++) { if (i == goal) continue; Vector3 d = Flat(A[i] - At); float m = d.magnitude; if (m < 200 || m > 520 || Flat(A[i] - you).magnitude < 210) continue; float s = Vector3.Dot(d / m, away) * 1.4f - Mathf.Abs(m - 330) / 260 - Mathf.Max(0, Mathf.Abs(A[i].x) - 520) / 180 - Mathf.Max(0, Mathf.Abs(A[i].z) - 540) / 180 + Random.value * .3f; if (s > bs) { bs = s; b = i; } } goal = b >= 0 ? b : Random.Range(0, A.Length); aim = A[goal]; Flights++; Off(S.Flee); Sfx.At("horse_squeal", At, .8f, 340); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); var L = ValleyLand.I; var P = Strider.I; if (dt <= 0 || !L || !P || !shown) return; t += dt; Vector3 me = At, you = P.Feet; float m = Flat(you - me).magnitude, want = 0; Far = m; if (State == S.Dead) { fall = Mathf.MoveTowards(fall, 1, dt * 1.6f); sp = body.speed = 0; transform.position = ValleyLand.On(me) + Vector3.up * (1.5f * fall); transform.rotation = Quaternion.Euler(0, yaw, 84 * fall); return; }
            Vector3 to = Quaternion.Euler(0, yaw, 0) * Vector3.forward; switch (State)
            {
                case S.Graze: if (m < (P.Ducked ? 70 : 125)) Pick(you); break;
                case S.Flee: { Vector3 d = Flat(aim - me); to = d.normalized; if (m < 60) to = (to + Flat(me - you).normalized * .8f).normalized; float slow = Mathf.InverseLerp(.35f, 1, heat); want = (t < 4.5f || m < 80 ? Mathf.Lerp(57, 38, slow) : Mathf.Lerp(43, 27, slow)); heat += dt * .0165f * (want / 45); most = Mathf.Max(most, heat); if (heat >= 1) { heat = 1; Off(S.Spent); LakeRules.I.Spent(); break; } if (d.magnitude < 12) Off(S.Rest); else if (t > 26) Pick(you); break; }
                case S.Rest: heat = Mathf.Max(most - .16f, heat - dt * .008f); if (m < 92 || P.Running && m < 118) Pick(you); break;
                case S.Spent: up = .2f; break;
            }
            to = want > 0 ? L.Round(me, to, 4) : to; float ty = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, was = yaw; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * (m < 60 ? 260 : 170)); sp = Mathf.MoveTowards(sp, want * Mathf.Clamp01(1.5f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 90), dt * 50); me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); me = L.Keep(me, 4, 2); me.y = Mathf.Lerp(At.y, ValleyLand.Y(me.x, me.z), 1 - Mathf.Exp(-dt * 14)); float pant = State is S.Rest or S.Spent ? Mathf.Sin(Time.time * 13) * .8f * heat : 0; transform.SetPositionAndRotation(me, Quaternion.Euler(pant * .5f, yaw, State == S.Spent ? Mathf.Sin(Time.time * 1.7f) * 3 : 0));
            if (tracks.Count == 0 || Flat(tracks[^1] - me).sqrMagnitude > 11 * 11) { tracks.Add(ValleyLand.On(me)); if (tracks.Count > 170) tracks.RemoveAt(0); } if (sp > 24 && (dust -= dt) < 0) { dust = .10f; LakeAir.I.Dust(me, 1.15f); }
            body.speed = sp; body.strideLength = sp > 25 ? 24 : 11; body.lift = sp > 25 ? .5f : .3f; body.stride += sp * dt / body.strideLength; body.turn = Mathf.Lerp(body.turn, Mathf.Clamp(Mathf.DeltaAngle(was, yaw) / dt / 60, -2, 2), .15f); body.crouch = State == S.Spent ? 1.4f : 0; float hu = State == S.Graze ? Mathf.PerlinNoise(Time.time * .2f, 3) > .5f ? 1 : 0 : State == S.Spent ? .1f : heat > .7f && State == S.Rest ? .45f : 1; up = Mathf.MoveTowards(up, hu, dt * 2); Vector3 f = transform.forward; body.lookAt = Vector3.Lerp(me + f * 14 + Vector3.up, m < 220 && State != S.Flee ? P.Eye : me + f * 40 + Vector3.up * 13, up); body.jawOpen = heat > .5f ? .35f + .2f * Mathf.Sin(Time.time * 13) : 0;
        }
    }
}
