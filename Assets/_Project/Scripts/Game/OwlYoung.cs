using UnityEngine;

namespace Prehistoric
{
    // Your young: two in the nest that beg as soon as you come near, and in the last night one of them flies.
    public sealed class OwlYoung : MonoBehaviour
    {
        public OwlBody body; public bool flies; public bool Busy => k < 1; public Vector3 Foot { get; private set; } Vector3 a, b, m; float k = 1, len, voice, hop; OwlPrey prey; public bool Hunting => prey; public System.Action Fed; const float Up = 1.75f;
        public void Put(Vector3 foot, Vector3 look) { Foot = foot; k = 1; prey = null; body.fold = 1; body.claws = body.beat = 0; body.Snap(); look.y = 0; transform.SetPositionAndRotation(foot + Vector3.up * Up, Quaternion.LookRotation(look.normalized)); }
        public void FlyTo(Vector3 foot) { a = transform.position; b = foot + Vector3.up * Up; Foot = foot; k = 0; len = Mathf.Max(1.2f, (b - a).magnitude / 42); body.fold = 0; body.beat = 1; }
        public void Hunt(OwlPrey p) { prey = p; FlyTo(p.At); body.beat = .2f; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; hop += dt; if (k >= 1) { Vector3 d = Flier.I.Eye - transform.position; d.y = 0; if (d.sqrMagnitude > 1) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized), dt * 2); body.nod = Mathf.Max(0, Mathf.Sin(hop * 7)) * (OwlRules.I.Begs ? 14 : 3); if (OwlRules.I.Begs && (voice -= dt) < 0) { voice = Random.Range(.8f, 2.2f); Sfx.At("owlet_beg", transform.position, .5f, 240, .12f); } return; }
            k = Mathf.Min(1, k + dt / len); if (prey) b = prey.At + Vector3.up * 2; float q = Mathf.SmoothStep(0, 1, k); Vector3 was = transform.position, p = Vector3.Lerp(a, b, q) + Vector3.up * ((prey ? 2 : 6) * Mathf.Sin(q * Mathf.PI) + Mathf.Sin(Time.time * 9) * .25f); transform.position = p; Vector3 v = p - was; if (v.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v), 1 - Mathf.Exp(-dt * 6)); body.claws = k > .8f ? 1 : 0;
            if (k >= 1) { body.fold = 1; body.beat = body.claws = 0; if (prey) { var x = prey; prey = null; Foot = x.At; Sfx.At("owl_catch", p, .7f, 120); x.Struck(); x.Eaten(); Fed?.Invoke(); } }
        }
    }
}
