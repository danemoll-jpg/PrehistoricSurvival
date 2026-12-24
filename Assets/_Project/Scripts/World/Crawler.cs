using UnityEngine;

namespace Prehistoric
{
    // Something small with many legs that walks slowly over the banks: food that nothing else on land is after yet.
    public sealed class Crawler : MonoBehaviour
    {
        public bool worm; public float gone; float yaw, turnT, turnV, speed; Material[] m; Vector3 home; Renderer[] rs; static readonly int Swim = Shader.PropertyToID("_Swim"), Glow = Shader.PropertyToID("_Glow");
        void Start() { home = transform.position; yaw = Random.Range(0, 360f); speed = worm ? 0 : Random.Range(.35f, .7f); rs = GetComponentsInChildren<Renderer>(); m = System.Array.ConvertAll(rs, r => r.material); foreach (var q in m) q.SetVector(Swim, worm ? new Vector4(.05f, 5, 2, yaw) : new Vector4(.03f, 5, 6, yaw)); Put(); }
        public void Lit(float v) { if (m != null) foreach (var q in m) q.SetFloat(Glow, v); }
        public void Eaten() { gone = 90; foreach (var r in rs) r.enabled = false; }
        void Update()
        {
            var P = Swimmer.I; if (!P) return; float dt = Time.deltaTime; if (gone > 0) { if ((gone -= dt) <= 0) { if ((home - P.Eye).magnitude < 40) gone = 8; else { transform.position = home; Put(); foreach (var r in rs) r.enabled = true; } } return; }
            if (worm || (transform.position - P.Eye).sqrMagnitude > 3600) return; if ((turnT -= dt) < 0) { turnT = Random.Range(1.5f, 5); turnV = Random.Range(-28f, 28); if ((transform.position - home).magnitude > 14) turnV = Mathf.DeltaAngle(yaw, Quaternion.LookRotation(home - transform.position).eulerAngles.y) / turnT; } yaw += turnV * dt;
            transform.position += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (speed * dt); if (River.I.Depth(transform.position) > -.2f) { yaw += 180 * dt; transform.position = Vector3.MoveTowards(transform.position, home, dt * 2); } Put();
        }
        void Put() { var p = transform.position; p.y = River.I.Bed(p.x, p.z) + (worm ? -.02f : .03f); if (Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var h, 5, ~(1 << 2), QueryTriggerInteraction.Ignore)) p = h.point; var n = River.I.Normal(p); transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, yaw, 0) * Vector3.forward, n), n)); }
    }
}
