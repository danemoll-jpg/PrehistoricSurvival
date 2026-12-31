using UnityEngine;

namespace Prehistoric
{
    // The giants that walk through: Tyrannosaurus, Triceratops and a small herd of Edmontosaurus, along the wide lane beyond the trees. They never notice something as small as you, but you feel every step.
    public sealed class Giant : MonoBehaviour
    {
        public Animal body; public float pace = 26, weight = 1; public string step = "giant_step", voice; public bool Walking { get; private set; } float s, call; Vector3[] path; int mask = ~(1 << 2);
        public float side, behind; public bool grazes; public bool Grazing { get; private set; } float graze, now, nextGraze; // a herd: each keeps its own place, and stops to eat on the way
        void Start() { path = WorldInfo.I.giantPath; body.FootDown = p => { float d = Vector3.Distance(p, Climber.I.Eye), k = Mathf.Clamp01(1 - d / 480) * weight; Sfx.At(step, p, 1, 620); Climber.I.Shake = k * (Climber.I.Speed > 1 ? .22f : .42f); Survival.I.Thump(k * .45f); /* felt, but it must never spoil your steering */ }; Show(false); }
        void Show(bool b) { Walking = b; body.gameObject.SetActive(b); }
        public void Hide() => Show(false);
        public void Go(float from = 0) { if (Walking) return; s = Mathf.Max(0, from - behind); call = 4 + behind * .1f; now = pace; graze = 0; nextGraze = 380 - behind * .55f; Grazing = false; Show(true); Place(); }
        void Place() { float u = s / 50f; int i = Mathf.Min((int)u, path.Length - 2); Vector3 a = path[i], b = path[i + 1], p = Vector3.Lerp(a, b, u - i); p.z += Mathf.Sin(s * .012f) * 14 + side; if (Physics.Raycast(p + Vector3.up * 30, Vector3.down, out var h, 80, mask, QueryTriggerInteraction.Ignore)) p.y = h.point.y; body.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(b.x - a.x, 0, Mathf.Cos(s * .012f) * .168f * 50))); }
        void Update()
        {
            if (!Walking) return; float dt = Time.deltaTime; if (grazes && !Grazing && s > nextGraze) { Grazing = true; graze = Random.Range(16, 24); } if (Grazing && (graze -= dt) < 0) { Grazing = false; nextGraze = s + Random.Range(110, 170); }
            now = Mathf.MoveTowards(now, Grazing ? 0 : pace, pace * .5f * dt); s += now * dt; if (s > (path.Length - 1.05f) * 50) { Show(false); return; } Place(); body.speed = now; body.stride += now * dt / body.strideLength;
            if (grazes) { var T = body.transform; float up = Mathf.Sin(Time.time * .35f + behind) > .75f ? 1 : 0; body.lookAt = Grazing && up == 0 ? T.position + T.forward * 55 - T.up * 26 + T.right * Mathf.Sin(Time.time * .5f + behind) * 12 : (Vector3?)null; }
            call -= dt; if (call < 0 && !string.IsNullOrEmpty(voice)) { call = Random.Range(14, 24); Sfx.At(voice, body.transform.position + Vector3.up * 40, 1, 800); }
        }
    }
}
