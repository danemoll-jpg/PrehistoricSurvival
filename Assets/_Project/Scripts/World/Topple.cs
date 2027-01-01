using UnityEngine;

namespace Prehistoric
{
    // A dead tree that the storm brings down. It creaks first and leans; whoever steps aside at once is safe.
    public sealed class Topple : MonoBehaviour
    {
        public enum S { Stands, Creaks, Falls, Lies } public S State { get; private set; } public Vector3 Way { get; private set; } = Vector3.forward; public Vector3 At => home; public float Long => 62; public System.Action Hit; float t; Vector3 home; Quaternion rest; bool struck; const float Warn = 1.9f, Time1 = .95f;
        void Awake() { home = transform.position; rest = transform.rotation; } public void Again() { State = S.Stands; t = 0; struck = false; transform.SetPositionAndRotation(home, rest); }
        /// <summary>It will come down on this place.</summary>
        public void Begin(Vector3 on) { if (State != S.Stands) return; Vector3 d = on - home; d.y = 0; Way = d.sqrMagnitude > 1 ? d.normalized : Vector3.right; State = S.Creaks; t = 0; Sfx.At("branch_creak", home + Vector3.up * 8, 1, 400); }
        /// <summary>Would it hit somebody who stands there?</summary>
        public bool Under(Vector3 p, float wide = 7) { Vector3 q = p - home; q.y = 0; float a = Vector3.Dot(q, Way); return a > -3 && a < Long && (q - Way * a).magnitude < wide; }
        void Update()
        {
            if (State is S.Stands or S.Lies) return; float dt = Time.deltaTime; if (dt <= 0) return; t += dt; float a; if (State == S.Creaks) { a = 7 * t / Warn + Mathf.Sin(t * 21) * .7f * t; if (t > Warn) { State = S.Falls; t = 0; Sfx.At("branch_crack", home + Vector3.up * 5, 1, 500); } }
            else { float e = Mathf.Clamp01(t / Time1); a = Mathf.Lerp(7, 86, e * e); var P = Prowler.I; if (!struck && e > .82f) { struck = true; if (Under(P.Feet, 5.5f) || Under(P.Feet + P.Fwd * 8, 5)) Hit?.Invoke(); } if (e >= 1) { State = S.Lies; Sfx.At("mammoth_fall", home + Way * 30, 1, 600); P.Shake = .6f * Mathf.Clamp01(1.2f - Heavy.Far(P.Feet, home + Way * 30) / 120); for (int i = 0; i < 12; i++) GorgonAir.I.Dust(ValleyLand.On(home + Way * (i * 5)), 5); } }
            transform.SetPositionAndRotation(home + Vector3.up * (1.2f * a / 86), Quaternion.AngleAxis(a, Vector3.Cross(Vector3.up, Way)) * rest);
        }
    }
}
