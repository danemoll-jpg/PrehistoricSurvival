using UnityEngine;

namespace Prehistoric
{
    // What all the big animals of the T. rex chapter have in common: weight. They turn slowly, take time to get going, walk round trunks, and shake the ground.
    public abstract class Heavy : MonoBehaviour
    {
        public Animal body; public float wide = 6, stepWalk = 16, stepRun = 24; public string foot = "giant_step"; public float loud = .5f; protected float yaw, sp, fall, side = 1; protected readonly Bark bark = new Bark(); public Vector3 At => transform.position; public float Speed => sp; public bool Shown { get; private set; } = true; Renderer[] rs;
        protected static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); public static float Far(Vector3 a, Vector3 b) => Flat(a - b).magnitude; public Vector3 Fwd => transform.forward;
        protected virtual void Awake() { rs = GetComponentsInChildren<Renderer>(); body.FootDown = p => { if (!Shown || !Tyrant.I) return; float m = (p - Tyrant.I.Feet).magnitude; if (m < 220) Sfx.At(foot, p, loud * (sp > 25 ? 1 : .6f), 260, .12f); if (m < 60) Tyrant.I.Shake = (sp > 25 ? .2f : .07f) * loud * (1 - m / 60); }; }
        public void Show(bool b) { if (b == Shown) return; Shown = b; foreach (var r in rs) r.enabled = b; body.enabled = b; }
        public virtual void Put(Vector3 p, float face) { transform.position = ValleyLand.On(p); yaw = face; sp = 0; fall = 0; body.lunge = body.jawOpen = 0; body.lookAt = null; Show(true); transform.rotation = Quaternion.Euler(0, yaw, 0); }
        /// <summary>One step of the way: turns towards a direction and walks at this speed.</summary>
        protected void Move(Vector3 to, float want, float turn, float gain, float dt, bool round = true, float brake = 40)
        {
            Vector3 me = At; var L = ValleyLand.I; to = Flat(to); if (to.sqrMagnitude < 1e-4f) to = transform.forward; to.Normalize(); if (round && want > 0) to = bark.Turn(L.Round(me, to, wide)); float ty = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, was = yaw; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * turn); float v = want * Mathf.Clamp01(1.4f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 90); sp = Mathf.MoveTowards(sp, v, dt * (v > sp ? gain : brake)); me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); me = bark.Keep(body, L.Keep(me, wide, 6), yaw, sp, dt); me.y = Mathf.Lerp(At.y, ValleyLand.Y(me.x, me.z), 1 - Mathf.Exp(-dt * 12)); transform.SetPositionAndRotation(me, Quaternion.Euler(0, yaw, 0));
            float rate = Mathf.DeltaAngle(was, yaw) / Mathf.Max(dt, 1e-3f), run = Mathf.InverseLerp(20, 32, sp); body.speed = Mathf.Max(sp, Mathf.Abs(rate) * .10f); body.strideLength = Mathf.Lerp(stepWalk, stepRun, run); body.lift = Mathf.Lerp(.28f, .42f, run); body.stride += body.speed * dt / body.strideLength; body.turn = Mathf.Lerp(body.turn, Mathf.Clamp(rate / 60, -1.6f, 1.6f), .12f);
        }
        /// <summary>Lies down on its side for good; lie: how high its middle is then.</summary>
        protected void Tumble(float dt, float lie) { if (fall >= 1) return; fall = Mathf.MoveTowards(fall, 1, dt * .75f); sp = body.speed = 0; body.turn = Mathf.MoveTowards(body.turn, 0, dt * 6); body.lookAt = null; float e = fall * fall * (3 - 2 * fall); transform.SetPositionAndRotation(ValleyLand.On(At) + Vector3.up * (lie * e), Quaternion.Euler(0, yaw, 82 * side * e)); if (fall >= 1) { Sfx.At("mammoth_fall", At, .8f, 500); if (Tyrant.I) Tyrant.I.Shake = .5f * Mathf.Clamp01(1 - Far(At, Tyrant.I.Feet) / 120); } }
    }
}
