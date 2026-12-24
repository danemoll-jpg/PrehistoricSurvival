using UnityEngine;

namespace Prehistoric
{
    // The giants that walk through: Tyrannosaurus and Triceratops, along the wide lane beyond the trees. They never notice something as small as you, but you feel every step.
    public sealed class Giant : MonoBehaviour
    {
        public Animal body; public float pace = 26, weight = 1; public string step = "giant_step", voice; public bool Walking { get; private set; } float s, call; Vector3[] path; int mask = ~(1 << 2);
        void Start() { path = WorldInfo.I.giantPath; body.FootDown = p => { float d = Vector3.Distance(p, Climber.I.Eye), k = Mathf.Clamp01(1 - d / 480) * weight; Sfx.At(step, p, 1, 620); Climber.I.Shake = k * .62f; Survival.I.Thump(k); }; Show(false); }
        void Show(bool b) { Walking = b; body.gameObject.SetActive(b); }
        public void Hide() => Show(false);
        public void Go(float from = 0) { if (Walking) return; s = from; call = 4; Show(true); Place(); }
        void Place() { float u = s / 50f; int i = Mathf.Min((int)u, path.Length - 2); Vector3 a = path[i], b = path[i + 1], p = Vector3.Lerp(a, b, u - i); p.z += Mathf.Sin(s * .012f) * 14; if (Physics.Raycast(p + Vector3.up * 30, Vector3.down, out var h, 80, mask, QueryTriggerInteraction.Ignore)) p.y = h.point.y; body.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(b.x - a.x, 0, Mathf.Cos(s * .012f) * .168f * 50))); }
        void Update() { if (!Walking) return; float dt = Time.deltaTime; s += pace * dt; if (s > (path.Length - 1.05f) * 50) { Show(false); return; } Place(); body.speed = pace; body.stride += pace * dt / body.strideLength; call -= dt; if (call < 0 && voice != null) { call = Random.Range(14, 24); Sfx.At(voice, body.transform.position + Vector3.up * 40, 1, 800); } }
    }
}
