using UnityEngine;

namespace Prehistoric
{
    // Another Indohyus: grazes and wanders near a place, or, as your mother, leads you about, waits for you, and runs for the water when she hears the eagle.
    public sealed class Grazer : MonoBehaviour
    {
        public Animal body; public float size = 1; public bool leads; public Vector3 home; public float roam = 11; public Vector3? lookAt; Vector3 goal; readonly Bark bark = new Bark(); float wait = 3, sp, yaw, want, y, swim, stuck; bool eats, go; Vector3 last; public bool There => !go; public bool Eating => eats; public float Speed => sp;
        void Start() { if (home == Vector3.zero) home = transform.position; yaw = transform.eulerAngles.y; y = River.I.Bed(transform.position.x, transform.position.z); body.FootDown = p => { if (sp > 14 && Wader.I && (p - Wader.I.Eye).magnitude < 60) Sfx.At("hoof_step", p, .35f, 60, .12f); }; }
        public void Put(Vector3 p, float face) { transform.position = p; y = p.y; yaw = face; go = false; sp = 0; }
        /// <summary>Goes to a place, on land or along the bottom. Height above the bed only when it lies in a hollow trunk.</summary>
        public void Go(Vector3 to, float speed, bool eat = false) { goal = to; want = speed; go = true; eats = eat; stuck = 0; }
        public void Stay(bool eat) { go = false; eats = eat; want = 0; }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); var P = Wader.I; var R = River.I; if (dt <= 0 || !P || !R) return; Vector3 me = transform.position; if (!leads && (me - P.Feet).sqrMagnitude > 220 * 220) return;
            if (!leads && !go && (wait -= dt) < 0) { wait = Random.Range(5f, 13); Vector2 c = Random.insideUnitCircle * roam; Vector3 q = home + new Vector3(c.x, 0, c.y); if (R.Bed(q.x, q.z) > R.level + .3f) Go(q, 5, true); }
            Vector3 d = goal - me; d.y = 0; float w = 0; if (go) { w = want; if (d.magnitude < 2) { go = false; w = 0; } stuck += dt; if (stuck > 3) { if ((me - last).magnitude < 2 && !leads) go = false; last = me; stuck = 0; } }
            if (go) { Vector3 f = d.magnitude < 8 ? d.normalized : StreamLand.I.Round(me, d.normalized, 1.5f); f = bark.Turn(f); if (bark.Touches && d.magnitude < 6 * size) { go = false; w = 0; } yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, dt * (want > 12 ? 320 : 170)); w *= Mathf.Clamp01(1.4f - Mathf.Abs(Mathf.DeltaAngle(yaw, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg)) / 90); }
            float deep = R.level - y; if (deep > 3 * size) w = Mathf.Min(w, 15); sp = Mathf.MoveTowards(sp, w, dt * 38); me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); Vector3 had = transform.position; me = bark.Keep(body, me, yaw, sp, dt); if (bark.Touches) sp = Mathf.Min(sp, new Vector2(me.x - had.x, me.z - had.z).magnitude / dt + 3); float g = R.Bed(me.x, me.z); int hid = R.InHide(new Vector3(me.x, R.pools[0].hide.y, me.z)); if (hid >= 0) g = Mathf.Max(g, -3); y = Mathf.Lerp(y, g, 1 - Mathf.Exp(-dt * (deep > 3 && g < y ? 2.2f : 14))); me.y = y; transform.position = me;
            var n = R.Normal(me); var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, yaw, 0) * Vector3.forward, Vector3.Slerp(Vector3.up, n, .5f)), Vector3.Slerp(Vector3.up, n, .3f)); transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1 - Mathf.Exp(-dt * 9)); body.speed = sp; body.strideLength = (sp > 11 ? 7.5f : 2.6f) * size; body.stride += sp * dt / body.strideLength; body.airborne = y - g > 1.2f; Vector3 fw = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            float near = (P.Eye - me).magnitude; body.lookAt = lookAt ?? (eats && sp < .4f && Mathf.Repeat(Time.time * .13f + size * 7, 1) < .72f ? me + fw * (3.4f * size) - Vector3.up * .5f : near < 26 && sp < 2 ? P.Eye : (Vector3?)null); }
    }
}
