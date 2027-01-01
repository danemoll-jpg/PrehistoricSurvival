using UnityEngine;

namespace Prehistoric
{
    // Your young: two in the nest that beg as soon as you come near, and in the last night one of them flies.
    public sealed class OwlYoung : MonoBehaviour
    {
        public OwlBody body; public bool flies; public bool Busy => k < 1; public Vector3 Foot { get; private set; } Vector3 a, b, m; float k = 1, len, voice, hop; OwlPrey prey; public bool Hunting => prey; public System.Action Fed; const float Up = 1.75f;
        // fallen out of the nest: it sits on the ground and calls, hops to its tree and climbs up again with claws and beak, as young owls of today do
        public enum M { Sits, Fallen, Hops, Climbs } public M Mode { get; private set; } public float Y { get; private set; } public const float Side = 38; public System.Action Back; public float Rang { get; private set; } = -9; Vector3 ground, outw; static readonly RaycastHit[] hit = new RaycastHit[16];
        public Vector3 At => transform.position;
        public void Drop(Vector3 g) { ground = g; FlyTo(g); Mode = M.Fallen; voice = 1.5f; }
        public void Climb() { if (Mode == M.Fallen && k >= 1) Mode = M.Hops; }
        void Fallen(float dt)
        {
            if ((voice -= dt) < 0) { voice = Mode == M.Fallen ? Random.Range(1.1f, 1.9f) : Random.Range(2f, 3.5f); Rang = Time.time; Sfx.At("owlet_beg", At, Mode == M.Fallen ? 1 : .6f, 560, .1f); } body.nod = Mathf.Max(0, Mathf.Sin(hop * 7)) * 9 - 16; /* it looks up to you */ if (Mode == M.Fallen) { Vector3 v = Flier.I.Eye - At; v.y = 0; if (v.sqrMagnitude > 1) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v.normalized), dt * 3); return; }
            Vector3 ax = OwlLand.I.trunk, o = Quaternion.Euler(0, Side, 0) * Vector3.forward; if (Mode == M.Hops)
            { Vector3 d = ax + o * 17 - Foot; d.y = 0; if (d.magnitude < 3 || Physics.Raycast(At, d.normalized, out var w, 3.5f, ~(1 << 2), QueryTriggerInteraction.Ignore) && d.magnitude < 22) { Mode = M.Climbs; Y = 3; outw = o; return; } Foot = OwlLand.On(Foot + d.normalized * (dt * 13)); transform.SetPositionAndRotation(Foot + Vector3.up * (Up + Mathf.Abs(Mathf.Sin(hop * 7)) * 1.3f), Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized), dt * 6)); return; }
            Y += dt * 2.2f * (.35f + 1.3f * Mathf.Max(0, Mathf.Sin(hop * 5))) * 1.2f; body.beat = .25f; Vector3 f = new Vector3(ax.x, ax.y + Y, ax.z), at = f + o * 6; float b = 1e9f; int n = Physics.RaycastNonAlloc(f + o * 34, -o, hit, 34, ~(1 << 2), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { Vector3 q = hit[i].point - f; q.y = 0; if (q.magnitude < b) { b = q.magnitude; at = hit[i].point; outw = Vector3.Slerp(outw, Vector3.ProjectOnPlane(hit[i].normal, Vector3.up * .3f).normalized, .15f).normalized; } }
            transform.SetPositionAndRotation(Vector3.Lerp(At, at + outw * 1.3f, 1 - Mathf.Exp(-dt * 8)), Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-outw + Vector3.up * .2f, Vector3.ProjectOnPlane(Vector3.up, outw).normalized), dt * 7)); if (At.y > OwlLand.I.nest.y - 5) { Mode = M.Sits; body.beat = 0; FlyTo(OwlLand.I.nest + new Vector3(-2.2f, 0, .4f)); Back?.Invoke(); }
        }
        public void Put(Vector3 foot, Vector3 look) { Foot = foot; k = 1; prey = null; Mode = M.Sits; Y = 0; body.fold = 1; body.claws = body.beat = 0; body.Snap(); look.y = 0; transform.SetPositionAndRotation(foot + Vector3.up * Up, Quaternion.LookRotation(look.normalized)); }
        public void FlyTo(Vector3 foot) { a = transform.position; b = foot + Vector3.up * Up; Foot = foot; k = 0; len = Mathf.Max(1.2f, (b - a).magnitude / 42); body.fold = 0; body.beat = 1; }
        public void Hunt(OwlPrey p) { prey = p; FlyTo(p.At); body.beat = .2f; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; hop += dt; if (k >= 1 && Mode != M.Sits) { Fallen(dt); return; } if (k >= 1) { Vector3 d = Flier.I.Eye - transform.position; d.y = 0; if (d.sqrMagnitude > 1) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized), dt * 2); body.nod = Mathf.Max(0, Mathf.Sin(hop * 7)) * (OwlRules.I.Begs ? 14 : 3); if (OwlRules.I.Begs && (voice -= dt) < 0) { voice = Random.Range(.8f, 2.2f); Sfx.At("owlet_beg", transform.position, .5f, 240, .12f); } return; }
            k = Mathf.Min(1, k + dt / len); if (prey) b = prey.At + Vector3.up * 2; float q = Mathf.SmoothStep(0, 1, k); Vector3 was = transform.position, p = Vector3.Lerp(a, b, q) + Vector3.up * ((prey ? 2 : 6) * Mathf.Sin(q * Mathf.PI) + Mathf.Sin(Time.time * 9) * .25f); transform.position = p; Vector3 v = p - was; if (v.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v), 1 - Mathf.Exp(-dt * 6)); body.claws = k > .8f ? 1 : 0;
            if (k >= 1) { body.fold = 1; body.beat = body.claws = 0; if (prey) { var x = prey; prey = null; Foot = x.At; Sfx.At("owl_catch", p, .7f, 120); x.Struck(); x.Eaten(); Fed?.Invoke(); } }
        }
    }
}
