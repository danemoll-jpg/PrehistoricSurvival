using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // One three-toed horse. Grazes, looks up, runs.
    public sealed class Horse : MonoBehaviour
    {
        public Animal body; public bool weak; public Horses herd; public Vector3 goal; public float want, Up; /* 0 grazing .. 1 head up */ public bool Held, Dead; float yaw, sp, fall, look; readonly Bark bark = new Bark(); /* an elephant needs more room round a tree than a horse */ float Wide => herd.calm ? 13 : 4; public Vector3 At => transform.position; public Vector3 Eye => At + transform.forward * 5 + Vector3.up * Mathf.Lerp(4, 14, Up); public Vector3 Middle => At + Vector3.up * 8; public float Speed => sp; public float Yaw => yaw;
        public void Put(Vector3 p, float face) { transform.position = ValleyLand.On(p); yaw = face; goal = p; want = sp = 0; Held = Dead = false; fall = 0; transform.rotation = Quaternion.Euler(0, yaw, 0); gameObject.SetActive(true); } public void Go(Vector3 to, float v) { goal = to; want = v; }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); var L = ValleyLand.I; if (dt <= 0 || !L) return; if (Dead) { fall = Mathf.MoveTowards(fall, 1, dt * 1.8f); sp = 0; body.speed = 0; Vector3 g = ValleyLand.On(At); transform.position = g + Vector3.up * (1.5f * fall); transform.rotation = Quaternion.Euler(0, yaw, 84 * fall); return; }
            Vector3 me = At, d = goal - me; d.y = 0; bool go = want > 0 && d.magnitude > (bark.Touches ? 12 : 4) + Wide - 4; if (!go) want = 0; Vector3 f = go ? bark.Turn(L.Round(me, d.normalized, Wide)) : transform.forward; if (Held) { go = true; f = Quaternion.Euler(0, Mathf.Sin(Time.time * 2.3f) * 60, 0) * transform.forward; } float v = Held ? 11 : go ? want : 0; foreach (var o in herd.all) if (o != this && !o.Dead) { Vector3 q = me - o.At; q.y = 0; float m = q.magnitude; if (m < herd.room && m > .01f) me += q / m * ((herd.room - m) * dt * 2); }
            float ty = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, was = yaw; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * (want > 25 ? 190 : 90)); sp = Mathf.MoveTowards(sp, v * Mathf.Clamp01(1.5f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 90), dt * 46); me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); me = bark.Keep(body, L.Keep(me, Wide, 3), yaw, sp, dt); me.y = Mathf.Lerp(At.y, ValleyLand.Y(me.x, me.z), 1 - Mathf.Exp(-dt * 14)); transform.SetPositionAndRotation(me, Quaternion.Euler(0, yaw, 0));
            body.speed = sp; body.strideLength = (sp > 25 ? 24 : 11) * herd.leg; body.lift = sp > 25 ? .5f : .3f; body.stride += sp * dt / body.strideLength; body.turn = Mathf.Lerp(body.turn, Mathf.Clamp(Mathf.DeltaAngle(was, yaw) / dt / 60, -2, 2), .15f); Up = Mathf.MoveTowards(Up, sp > 14 || Held ? 1 : herd.Fear > .3f || look > 0 ? 1 : 0, dt * 2.2f); look -= dt; if (look < -Random.Range(5f, 11)) look = Random.Range(1.5f, 3.5f); float T = herd.tall; Vector3 low = At + transform.forward * (14 * T) + Vector3.up * 1; if (herd.calm) low = At + transform.forward * (30 * T) + Vector3.up * (8 * T); body.lookAt = Vector3.Lerp(low, herd.Fear > .3f && herd.cat != null ? herd.cat.Head : At + transform.forward * (40 * T) + Vector3.up * (13 * T), Up);
        }
    }
}
