using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // A cub: plays about at the rocks, comes to meet you, follows, or hangs from your jaws.
    public sealed class Cub : MonoBehaviour
    {
        public Animal body; public Vector3 home; public bool Lost, Carried; public float roam = 16; Vector3 goal; float sp, yaw, wait, mew; readonly Bark bark = new Bark(); public Vector3 At => transform.position; public void Put(Vector3 p) { transform.position = ValleyLand.On(p); goal = p; Carried = false; sp = 0; } public Transform eatAt; public Heavy jaws; /* somebody else carries it */
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); var L = ValleyLand.I; var P = Prowler.I; if (dt <= 0 || !L || !P) return; body.enabled = true; if ((mew -= dt) < 0) { mew = Lost ? 5 : Random.Range(9f, 20); if ((P.Feet - At).magnitude < (Lost ? 500 : 120)) Sfx.At("cub_mew", At + Vector3.up * 3, Lost ? 1 : .45f, Lost ? 480 : 130, .1f); }
            if (Carried) { if (jaws) transform.SetPositionAndRotation(jaws.At + jaws.Fwd * 14.5f + Vector3.up * 6.5f, jaws.transform.rotation); else transform.SetPositionAndRotation(P.Mouth - Vector3.up * (P.stand > 10 ? 6.6f : 3.4f), Quaternion.LookRotation(P.Fwd)); body.speed = 0; body.airborne = true; return; } body.airborne = false; wait -= dt; Vector3 me = At; if (Lost) goal = me; else if (eatAt) goal = eatAt.position + (me - eatAt.position).normalized * 5; else if (wait < 0) { wait = Random.Range(2f, 6); goal = (P.Feet - home).magnitude < 34 && Random.value < .6f ? P.Feet + (me - P.Feet).normalized * 7 : home + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * (roam * Random.value); } Vector3 d = goal - me; d.y = 0; float want = d.magnitude > 2 ? Mathf.Clamp(d.magnitude * 1.4f, 5, 16) : 0; if (want > 0) { float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * 260); } sp = Mathf.MoveTowards(sp, want, dt * 40); me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); me = L.Keep(me, 1.5f, 1); if (!Lost) me = bark.Keep(body, me, yaw, sp, dt); /* under the snow it stays where it is */ if (bark.Touches && d.magnitude < 9) goal = me; me.y = ValleyLand.Y(me.x, me.z); transform.SetPositionAndRotation(me, Quaternion.Euler(0, yaw, 0)); body.speed = sp; body.strideLength = 4.2f; body.stride += sp * dt / 4.2f; body.lookAt = (P.Feet - me).magnitude < 60 ? P.Eye : null;
        }
    }
}
