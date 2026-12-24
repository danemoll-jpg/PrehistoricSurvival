using UnityEngine;

namespace Prehistoric
{
    // Didelphodon, the rival. Once a day it smells your store, climbs the home tree and stands on the limb with its head in the doorway, eating one seed after another.
    // It is far too strong to fight: dart in and bite its nose, or stay out of its way until it has had enough. Its way up is worked out in the editor (GameRig.Way).
    public sealed class Thief : MonoBehaviour
    {
        public enum S { Away, Below, Up, Turn, Raid, Back, Down } public S State { get; private set; } = S.Away; public Animal body; public SkinnedMeshRenderer skin; public Shader fur; public Vector3[] way, ups; public Vector3 door = new Vector3(.3f, 121, 7);
        public float pace = 7; public int Taken { get; private set; } public Vector3 Head => head ? head.position : transform.position; public bool Here => State != S.Away; public bool Threat => State is S.Below or S.Up or S.Turn or S.Raid; public bool CanBite => Threat && Mathf.Min(Vector3.Distance(Climber.I.Eye, Head) - 5.2f, Vector3.Distance(Climber.I.Eye, transform.position + transform.up * 1.6f) - 4.6f) < 0;
        const float Gap = 1f; float s, t, turned, snap = -1, close, wait = 45, eat, flip; int most; Transform head; bool snapped;
        void Start() { head = body.Bone("head"); Fur.Dress(skin, fur, 12, .10f, 420); gameObject.AddComponent<SkyProbe>().up = 2.5f; body.FootDown = p => { if (Vector3.Distance(p, Climber.I.Eye) < 70) Sfx.At("thief_step", p, .6f, 70); }; Show(false); }
        void Show(bool b) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = b; body.enabled = b; if (!b) State = S.Away; }
        public void Hold(float secs) { wait = secs; } public void Gone() { Show(false); wait = 60; Survival.I.D.raidDay = Daylight.I.day + 1; }
        public void Come(float from = 0) { if (Here) return; Show(true); To(from > 0 ? S.Up : S.Below); s = from; turned = flip = 0; pace = 7; Taken = 0; most = Survival.I.Has(Trait.Teeth) ? 1 : Mathf.Clamp(Survival.I.D.stored / 3, 1, 3); Survival.I.D.raidDay = Daylight.I.day + 1; Place(); Survival.I.Tell("A Didelphodon has smelled your store. Get home and bite it!"); Sfx.At("thief_growl", Head, .8f, 160); }
        public void Bitten() { if (!Threat) return; Sfx.At("thief_yelp", Head, 1, 90); Survival.I.Tell(Taken > 0 ? $"You bit it! It runs, with {Taken} of your store in its belly." : "You bit it! It runs, and your store is untouched."); Survival.I.D.raidDay = Daylight.I.day + (Survival.I.Has(Trait.Teeth) ? 5 : 2); snap = -1; body.lunge = 0; To(turned > 0 ? S.Back : S.Down); pace = 17; }
        void To(S x) { State = x; t = 0; }
        void Update()
        {
            float dt = Time.deltaTime; var sv = Survival.I; if (dt <= 0 || !sv || !Climber.I) return; t += dt;
            if (State == S.Away) { if (!sv.Dead && !sv.Asleep && Daylight.I.day >= sv.D.raidDay && sv.D.stored >= 3 && !Daylight.I.Night && (wait -= dt) < 0) { wait = Random.Range(40, 90); Come(); } return; }
            if (sv.Asleep) { Gone(); return; }
            float go = 0, end = (way.Length - 1) * Gap; switch (State)
            {
                case S.Below: if (t > 22) { To(S.Up); sv.Tell("The Didelphodon is climbing your tree. Bite it to drive it off!"); Sfx.At("thief_growl", Head, 1, 200); } break;
                case S.Up: go = 1; if (s >= end) To(S.Turn); break;
                case S.Turn: turned = Mathf.MoveTowards(turned, 1, dt / 1.3f); if (turned >= 1) { To(S.Raid); eat = 4; Sfx.At("thief_sniff", Head, 1, 90); } break;
                case S.Raid:
                    if ((eat -= dt) < 0) { eat = 5; if (sv.Steal()) { Taken++; Sfx.At(Random.value < .5f ? "eat" : "thief_sniff", Head, 1, 80, .2f); } else if (Taken == 0) Sfx.At("thief_sniff", Head, 1, 80); if (Taken >= most || sv.D.stored == 0) { sv.Tell(Taken > 0 ? $"The Didelphodon ate {Taken} and is leaving. Next time, bite it to drive it off." : "It found nothing and is leaving."); To(S.Back); pace = 9; } } break;
                case S.Back: turned = Mathf.MoveTowards(turned, 0, dt / .9f); if (turned <= 0) { flip = 1; To(S.Down); } break;
                case S.Down: flip = Mathf.MoveTowards(flip, 1, dt / .6f); go = flip < 1 ? 0 : -1; if (s <= 0) { Show(false); return; } break;
            }
            // anyone who stays in front of those jaws gets them; a quick dart in and out is safe
            Vector3 d = Climber.I.Eye - Head; bool front = d.magnitude < 5.4f && Vector3.Angle(transform.forward, d) < 80; if (snap < 0) { close = front ? close + dt : Mathf.Max(0, close - dt * 2); if (front && close > .2f && close - dt <= .2f) Sfx.At("thief_growl", Head, 1, 60); if (State != S.Down && State != S.Back && close > (State == S.Raid ? 2.2f : 1.5f) && !sv.Dead) { snap = 0; snapped = false; close = 0; Sfx.At("thief_snap", Head, 1, 60); } }
            else { snap += dt * 2.4f; if (snap > .5f && !snapped) { snapped = true; if (front) sv.Hurt(.35f, "A Didelphodon caught you.", d); } if (snap > 1.3f) snap = -1; }
            bool blocked = go != 0 && Vector3.Distance(Climber.I.transform.position, transform.position + transform.forward * 5) < 3.4f; if (blocked && Threat) go = 0;
            s = Mathf.Clamp(s + go * pace * dt, 0, end); body.speed = Mathf.Abs(go) * pace; body.stride += body.speed * dt / body.strideLength; if (State == S.Turn || State == S.Back) { body.speed = 2; body.stride += dt * .8f; }
            float raid = State == S.Raid ? .55f + .3f * Mathf.Sin(t * 2.1f) : 0; body.lunge = Mathf.MoveTowards(body.lunge, snap >= 0 ? Mathf.Sin(Mathf.Clamp01(snap) * Mathf.PI) : raid, dt * (snap >= 0 ? 6 : 1.6f)); body.lookAt = d.magnitude < 16 ? Climber.I.Eye : State == S.Raid ? WorldInfo.I.den + new Vector3(2.5f, -.5f, 2) : (Vector3?)null; Place();
        }
        void Place()
        {
            Vector3 At(Vector3[] a, float x) { x = Mathf.Clamp(x / Gap, 0, a.Length - 1.001f); int i = (int)x; return Vector3.Lerp(a[i], a[i + 1], x - i); }
            Vector3 p = At(way, s), up = At(ups, s).normalized, f = At(way, s + 2.5f) - At(way, s - 2.5f); f = Quaternion.AngleAxis(180 * Mathf.SmoothStep(0, 1, flip), up) * f; f = Vector3.ProjectOnPlane(f, up).normalized;
            if (turned > 0) { Vector3 to = Vector3.ProjectOnPlane(door - p, up).normalized, from = State == S.Back ? -f : f; float a = Vector3.SignedAngle(from, to, up); f = Quaternion.AngleAxis(a * Mathf.SmoothStep(0, 1, turned), up) * from; }
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(f, up));
        }
    }
}
