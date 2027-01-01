using UnityEngine;

namespace Prehistoric
{
    // Another owl in your hunting ground. It flies round the glade; whoever is struck three times looks for another place.
    public sealed class OwlRival : OwlTarget
    {
        public enum S { Away, Sits, Flies, Leaves } public S State { get; private set; } public OwlBody body; public int Hits { get; private set; } public const int Need = 3; float a, t, v, safe, high; Vector3 c, pos, dir = Vector3.forward; Vector3 seat; readonly int mask = ~(1 << 2);
        public override Vector3 At => pos; public override bool Open => State is S.Sits or S.Flies && safe <= 0; public override float Wide => 9; public override float Far => 90; void Awake() => Show(false); void Show(bool b) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = b; }
        public void Come(Vector3 glade, Vector3 perch) { c = glade; seat = perch + Vector3.up * 2.6f; pos = seat; Hits = 0; safe = 0; State = S.Sits; body.fold = 1; body.Snap(); Show(true); t = 0; dir = (c - pos); dir.y = 0; dir.Normalize(); transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir)); } public void Go() { State = S.Away; Show(false); }
        public override bool Struck() { Hits++; safe = 2.2f; Sfx.At("owl_screech", pos, 1, 260); OwlRules.I.Drove(); if (Hits >= Need) { State = S.Leaves; t = 0; } else Start1(); return false; }
        void Start1() { if (State == S.Flies) return; State = S.Flies; body.fold = 0; Vector3 d = pos - c; a = Mathf.Atan2(d.z, d.x); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || State == S.Away) return; t += dt; safe -= dt; if (State == S.Sits) { body.turn = Mathf.Sin(t * .6f) * 55; if (t > 5) { t = 0; Sfx.At("owl_hoot", pos, 1, 330); } if ((Flier.I.Eye - pos).magnitude < 45 && Flier.I.State == Flier.S.Flying) { Sfx.At("owl_screech", pos, .9f, 260); Start1(); } return; }
            body.turn = 0; Vector3 want; if (State == S.Leaves) { want = (new Vector3(pos.x, 0, pos.z).normalized + Vector3.up * .35f).normalized; v = Mathf.MoveTowards(v, 110, dt * 40); if (t > 7) { Go(); return; } }
            else { a += dt * .42f; float r = c.y * .72f; high = 46 + 22 * Mathf.Sin(t * .5f); Vector3 g = new Vector3(c.x + Mathf.Cos(a + .5f) * r, high, c.z + Mathf.Sin(a + .5f) * r); want = (g - pos).normalized; v = Mathf.MoveTowards(v, safe > 0 ? 92 : 66, dt * 50); }
            if (Physics.SphereCast(pos, 4, want, out var h, 34, mask, QueryTriggerInteraction.Ignore)) want = (want + h.normal * 1.1f + Vector3.up * .25f).normalized; dir = Vector3.Slerp(dir, want, 1 - Mathf.Exp(-dt * 3)).normalized; pos += dir * v * dt; body.beat = State == S.Leaves || safe > 0 || dir.y > .05f ? 1 : .25f; transform.SetPositionAndRotation(pos, Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-dt * 6)));
        }
    }
}
