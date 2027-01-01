using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // One of the animals that come down to the river mouth to drink. The herd says where to go; it walks, drinks, looks up, and bolts. Caught, it hangs in a mouth.
    public sealed class Quarry : MonoBehaviour
    {
        public static readonly string[] Names = { "Indohyus", "little horse", "night hunter" }; public static readonly int[] Bites = { 3, 4, 2 }; public static readonly float[] Fight = { 2.6f, 3.8f, 2.0f }, Fast = { 27, 31, 28 };
        public Animal body; public float size = 1; public int kind; public Band herd; public Vector3 goal; public float pace; public bool Up { get; private set; } = true; public bool Taken; public bool Dead; /* eaten up: may come again with its herd */ public bool Free; public int bites; public float Speed => sp; float yaw, sp, y, head, late, wave; Vector3 fwdDrink; bool drink, bolt; Renderer[] rs; bool shown = true;
        public Vector3 Middle => transform.position + Vector3.up * (3 * size); void Awake() { rs = GetComponentsInChildren<Renderer>(); wave = Random.value * 9; }
        public void Show(bool b) { if (b == shown) return; shown = b; foreach (var r in rs) r.enabled = b; body.enabled = b; }
        void Start() => body.FootDown = p => { var L = Lurker.I; if (L && shown && (p - L.Eye).sqrMagnitude < 90 * 90 && (sp > 9 || L.Under || Random.value < .4f)) Sfx.At("hoof_step", p, sp > 9 ? .6f : .3f, 90, .14f); };
        public void Put(Vector3 p, Vector3 face) { transform.position = p; y = p.y; yaw = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg; sp = 0; drink = bolt = false; goal = p; Up = true; Taken = Dead = Free = false; body.airborne = false; body.enabled = shown; transform.rotation = Quaternion.Euler(0, yaw, 0); }
        public void Go(Vector3 to, float speed) { goal = to; pace = speed; drink = false; bolt = false; }
        readonly Bark bark = new Bark(); public void Drink(Vector3 towards) { drink = true; fwdDrink = towards; head = Random.Range(.4f, 2.5f); Up = true; }
        public void Bolt(Vector3 to, float after) { goal = to; late = after; bolt = true; drink = false; pace = Fast[kind]; }
        void Update()
        {
            if (Taken) return; var R = River.I; var L = Lurker.I; float dt = Mathf.Min(Time.deltaTime, .1f); if (dt <= 0 || !R || !L || !herd || herd.State == Band.S.Away) return; Vector3 me = transform.position, d = goal - me; d.y = 0; float w = 0; if (bolt && late > 0) late -= dt; else if (!drink && d.magnitude > 1.4f) w = pace;
            Vector3 f = drink ? fwdDrink : d.magnitude > 1.4f ? d.normalized : Quaternion.Euler(0, yaw, 0) * Vector3.forward; if (w > 0 && !drink) f = MouthLand.I.Round(me, f, 1.8f * size); if (w > 0) f = bark.Turn(f); if (bolt && late > 0) f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; float ty = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * (bolt ? 420 : 150)); w *= Mathf.Clamp01(1.45f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 80);
            sp = Mathf.MoveTowards(sp, w, dt * (bolt ? 62 : 18)); me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); me = bark.Keep(body, me, yaw, sp, dt); float g = R.Bed(me.x, me.z); y = Mathf.Lerp(y, g, 1 - Mathf.Exp(-dt * 14)); me.y = y; transform.position = me; var n = R.Normal(me); var up = Vector3.Slerp(Vector3.up, n, .5f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, yaw, 0) * Vector3.forward, up), up), 1 - Mathf.Exp(-dt * 10));
            // the head goes down to drink, and up again to look; one of the herd is nearly always looking
            if (drink) { if ((head -= dt) < 0) { bool can = !Up || herd.all.Any(q => q != this && q.Up && !q.Taken) || herd.all.Count(q => !q.Taken) == 1; if (Up && can) { Up = false; head = Random.Range(4f, 7.5f); if ((me - L.Eye).magnitude < 70) Sfx.At("drink", me, .5f, 60, .1f); } else { Up = true; head = Random.Range(1.6f, 3.4f); } } if (herd.Fear > .5f) { Up = true; head = Mathf.Max(head, 1.2f); } } else Up = true;
            body.speed = sp; body.strideLength = (sp > 11 ? 7.5f : 2.6f) * size; body.stride += sp * dt / body.strideLength; body.airborne = false; body.lookAt = !Up ? me + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (4.2f * size) - Vector3.up * (1.2f * size) : herd.Fear > .4f || (L.Eye - me).sqrMagnitude < 45 * 45 && L.Seen > .3f ? L.Eye : (Vector3?)null;
        }
        /// <summary>Hangs across a mouth; alive it kicks.</summary>
        public void Hang(Vector3 mouth, Quaternion look, float dt)
        { Taken = true; Show(true); sp = 0; body.speed = 0; body.airborne = true; body.stride += Dead ? 0 : dt * 2.4f; body.lookAt = null; float t = Time.time * (Dead ? 1.2f : 13) + wave, a = Dead ? 4 : 13; Quaternion q = look * Quaternion.Euler(Mathf.Sin(t * .7f) * a * .5f, 90 + Mathf.Sin(t) * a, (Dead ? 62 : 22) + Mathf.Cos(t * 1.3f) * a); transform.rotation = Quaternion.Slerp(transform.rotation, q, 1 - Mathf.Exp(-dt * 12)); transform.position = mouth - transform.rotation * new Vector3(0, 3.1f * size, 0); }
        /// <summary>Let go of: it floats, or lies on the bank.</summary>
        public void Drift(float dt) { var R = River.I; Vector3 p = transform.position; float bed = R.Bed(p.x, p.z), y1 = Mathf.Max(bed + 1.2f, R.level - 1.0f + Mathf.Sin(Time.time * 1.1f) * .12f); p.y = Mathf.Lerp(p.y, y1, 1 - Mathf.Exp(-dt * 2)); transform.position = p; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, transform.eulerAngles.y, 84), 1 - Mathf.Exp(-dt * 2)); body.speed = 0; body.airborne = true; body.lookAt = null; }
    }
}
