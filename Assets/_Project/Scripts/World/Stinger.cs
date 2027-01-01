using UnityEngine;

namespace Prehistoric
{
    // A ray that lies buried in the sand, where eyes do not find it. You feel the weak electricity of its body. Come too fast and it bursts out, flaps away and buries itself again; each time it gets more tired.
    public sealed class Stinger : MonoBehaviour
    {
        public Transform body; public bool Eaten { get; private set; } public bool Fleeing => flee > 0; public float Felt { get; private set; } float flee, tired, t, sunk = 1, turn; Vector3 dir = Vector3.forward, home; Renderer r; Material m; static readonly int Swim = Shader.PropertyToID("_Swim");
        void Awake() { home = transform.position; if (body) r = body.GetComponent<Renderer>(); t = transform.position.x; dir = Quaternion.Euler(0, t * 37, 0) * dir; } void Start() { m = r.material; Lie(1); }
        public void Eat() { Eaten = true; r.enabled = false; } public void Back() { Eaten = false; r.enabled = true; transform.position = home; flee = tired = 0; sunk = 1; } public void Feel(float s) => Felt = Mathf.Max(Felt, s);
        void Lie(float k) { Vector3 p = transform.position; float b = River.I.Bed(p.x, p.z); p.y = Mathf.Lerp(p.y, b + Mathf.Lerp(5, -.25f, sunk), k); transform.position = p; Vector3 n = Vector3.Slerp(Vector3.up, River.I.Normal(p), sunk); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(dir, n), n), k); }
        void Update()
        {
            var P = Fluke.I; if (!P || !River.I || Eaten) return; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0) return; t += dt; Felt = Mathf.Max(0, Felt - dt); Vector3 q = transform.position - P.Mouth; float d = q.magnitude; if (d > 700) return; if (d < 62) Felt = Mathf.Max(Felt, .6f); tired = Mathf.Max(0, tired - dt * .03f);
            if (flee <= 0 && d < 9 + 32 * P.Notice && (P.Strike <= 0 || d > 16)) { flee = Mathf.Lerp(1.7f, .7f, tired); tired = Mathf.Min(1, tired + .4f); dir = Vector3.ProjectOnPlane(q, Vector3.up).normalized; turn = Random.Range(-50f, 50); if (sunk > .5f) { Sfx.At("dart", transform.position, .6f, 160); if (Spray.I) Spray.I.Sand(transform.position, 26); } }
            if (flee > 0) { flee -= dt; sunk = Mathf.MoveTowards(sunk, 0, dt * 5); dir = Quaternion.Euler(0, turn * dt, 0) * dir; Vector3 p = transform.position + dir * (Mathf.Lerp(54, 36, tired) * dt), o = p - MegaLand.I.bay; o.y = 0; if (o.magnitude > 330) dir = Vector3.Slerp(dir, -o.normalized, dt * 4).normalized; if (River.I.Depth(p) < 16) dir = River.I.Deeper(p, 20); p.y = transform.position.y; transform.position = p; if (flee <= 0 && Spray.I) Spray.I.Sand(transform.position, 14); }
            else sunk = Mathf.MoveTowards(sunk, 1, dt * .9f); m.SetVector(Swim, new Vector4(flee > 0 ? .09f : 0, 6, 14, 0)); Lie(1 - Mathf.Exp(-dt * 9));
        }
    }
}
