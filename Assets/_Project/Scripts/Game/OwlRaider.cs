using UnityEngine;

namespace Prehistoric
{
    // Vulpavus on its way up to your nest. It climbs in rushes; between them it turns and shows its teeth, and then you had better not be there.
    public sealed class OwlRaider : OwlTarget
    {
        public enum S { Away, Climb, Rear, Slip, Leave } public S State { get; private set; } public Animal body; public int Hits { get; private set; } public int Need = 2; /* it climbs after your young one */ public OwlYoung after; public float Part => Mathf.Clamp01(y / Top); float y, t, side, safe, top; Vector3 pos, outw, was; readonly int mask = ~(1 << 2); static readonly RaycastHit[] hit = new RaycastHit[16];
        float Top => OwlLand.I.nest.y - 7; public override Vector3 At => pos + outw * 1.5f; public override bool Open => State is S.Climb or S.Rear && safe <= 0; public override float Wide => 6; public override float Far => 100; public Vector3 Head => pos + outw * 2 + Vector3.up * 4;
        void Awake() { Show(false); } void Show(bool b) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = b; body.enabled = b; }
        public void Come(OwlYoung a = null) { after = a; Hits = 0; y = a ? 2 : 6; pos = Vector3.zero; outw = Vector3.zero; side = a ? OwlYoung.Side : Random.value < .5f ? 38 : -38; State = S.Climb; t = 0; safe = 0; Show(true); Put(); } public void Go() { State = S.Away; Show(false); }
        public override bool Struck()
        {
            if (State == S.Rear) { safe = 1.5f; OwlRules.I.Bitten(); return false; } Hits++; safe = 1.6f; State = S.Slip; t = 0; body.airborne = true; Sfx.At("thief_yelp", pos, 1, 160); if (Hits >= Need) { State = S.Leave; } OwlRules.I.Raided(false); return false;
        }
        void Put()
        {
            Vector3 ax = OwlLand.I.trunk, o = Quaternion.Euler(0, side, 0) * Vector3.forward; Vector3 from = new Vector3(ax.x, ax.y + y, ax.z); int n = Physics.RaycastNonAlloc(from + o * 34, -o, hit, 34, mask, QueryTriggerInteraction.Ignore); float b = 1e9f; for (int i = 0; i < n; i++) { Vector3 q = hit[i].point - from; q.y = 0; if (q.magnitude < b) { b = q.magnitude; was = hit[i].point; outw = Vector3.Slerp(outw == Vector3.zero ? o : outw, Vector3.ProjectOnPlane(hit[i].normal, Vector3.up * .3f).normalized, .2f).normalized; } }
            pos = Vector3.Lerp(pos == Vector3.zero || (pos - was).magnitude > 12 ? was : pos, was, .25f); Vector3 up = Vector3.ProjectOnPlane(Vector3.up, outw).normalized; transform.SetPositionAndRotation(pos, Quaternion.LookRotation(State == S.Leave ? -up : up, outw));
        }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || State == S.Away) return; t += dt; safe -= dt; float v = 0; body.lookAt = null; switch (State)
            {
                case S.Climb: v = after ? 4.8f : 2.9f; if (after && y > after.Y - 5) { State = S.Leave; t = 0; Sfx.At("stalker_hiss", pos, 1, 180); OwlRules.I.Grabbed(); break; } body.jawOpen = Mathf.MoveTowards(body.jawOpen, 0, dt * 3); if (t > 4.2f) { State = S.Rear; t = 0; Sfx.At("stalker_hiss", pos, 1, 180); OwlRules.I.Reared(); } if (!after && y >= Top) { OwlRules.I.Raided(true); State = S.Leave; t = 0; } break;
                case S.Rear: body.jawOpen = Mathf.MoveTowards(body.jawOpen, 1, dt * 4); body.lookAt = Flier.I.Eye; if (t > 2.2f) { State = S.Climb; t = 0; } break;
                case S.Slip: y -= dt * 26 * Mathf.Clamp01(1 - t); if (t > .9f) { body.airborne = false; State = S.Climb; t = 1.5f; } break;
                case S.Leave: body.airborne = false; v = -17; if (y < 3) { Go(); return; } break;
            }
            y = Mathf.Max(2, y + v * dt); body.speed = Mathf.Abs(v); body.stride += Mathf.Abs(v) * dt / body.strideLength; Put();
        }
    }
}
