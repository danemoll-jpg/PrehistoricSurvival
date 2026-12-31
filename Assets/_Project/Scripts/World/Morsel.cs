using UnityEngine;

namespace Prehistoric
{
    // An insect of the coal swamp. The flat runner is off as soon as you come close too fast; the many-legged one only curls along slowly. Both can be anywhere: on the ground, on a log, up a trunk.
    public sealed class Morsel : MonoBehaviour
    {
        public bool slow, eaten; Vector3 home, up, dir, pos; float runT, restT, back; Material[] m; Renderer[] rs; int mask = ~(1 << 2); static readonly int Glow = Shader.PropertyToID("_Glow"), Swim = Shader.PropertyToID("_Swim"); public Vector3 At => pos; public Vector3 Up => up;
        public void Put(Vector3 p, Vector3 n) { home = pos = p; up = n; dir = Vector3.ProjectOnPlane(Random.onUnitSphere, n).normalized; rs = GetComponentsInChildren<Renderer>(true); m = System.Array.ConvertAll(rs, r => r.material); if (slow) foreach (var q in m) q.SetVector(Swim, new Vector4(.03f, 5, 6, p.x)); Set(1); }
        public void Lit(float v) { if (m != null) foreach (var q in m) q.SetFloat(Glow, v); }
        public void Eat() { eaten = true; back = 70; foreach (var r in rs) r.enabled = false; }
        void Update()
        {
            var P = Scurrier.I; if (!P || m == null) return; float dt = Time.deltaTime; if (eaten) { if ((back -= dt) < 0 && (home - P.Eye).magnitude > 30) { eaten = false; pos = home; foreach (var r in rs) r.enabled = true; } return; } float d = (pos - P.Feet).magnitude; if (d > 70) return;
            // it hears a runner from far, somebody who creeps only at the last moment
            float hear = P.Running ? 8 : P.Speed > 1 ? P.Frozen ? 1 : 2.6f : 0; if (!slow && runT <= 0 && restT <= 0 && d < hear) { runT = Random.Range(.5f, .9f); restT = Random.Range(2.2f, 3.4f); dir = Vector3.ProjectOnPlane(pos - P.Feet, up).normalized; dir = Quaternion.AngleAxis(Random.Range(-50f, 50f), up) * dir; }
            restT -= dt; float v = slow ? .45f : 0; if (runT > 0) { runT -= dt; v = 15; } else if (!slow && Random.value < dt * .5f) dir = Quaternion.AngleAxis(Random.Range(-70f, 70f), up) * dir; if ((pos - home).magnitude > 16) dir = Vector3.ProjectOnPlane(home - pos, up).normalized; if (slow && Random.value < dt * .4f) dir = Quaternion.AngleAxis(Random.Range(-40f, 40f), up) * dir;
            if (v > 0)
            {
                Vector3 q = pos + dir * (v * dt); if (Physics.Raycast(q + up * .8f, -up, out var h, 2.2f, mask, QueryTriggerInteraction.Ignore) && Vector3.Angle(h.normal, up) < 60 && (h.point.y > River.I.level + .15f)) { if (Physics.Raycast(pos + up * .3f, dir, out var w, .5f, mask, QueryTriggerInteraction.Ignore)) dir = Vector3.ProjectOnPlane(Vector3.Reflect(dir, w.normal), up).normalized; else { pos = h.point; up = Vector3.Slerp(up, h.normal, 1 - Mathf.Exp(-dt * 12)).normalized; } } else dir = Vector3.ProjectOnPlane(home - pos + Random.insideUnitSphere, up).normalized; dir = Vector3.ProjectOnPlane(dir, up).normalized;
            }
            Set(dt * 12);
        }
        void Set(float k) { if (dir.sqrMagnitude < .1f) dir = Vector3.ProjectOnPlane(Vector3.forward, up).normalized; transform.SetPositionAndRotation(pos + up * .02f, Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, up), k)); }
    }
}
