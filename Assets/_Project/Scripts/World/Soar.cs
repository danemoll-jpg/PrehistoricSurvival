using UnityEngine;

namespace Prehistoric
{
    // Another Maiopatagium: your mother, later your own young on your back. Sits on bark, and glides from tree to tree in a long falling line.
    public sealed class Soar : MonoBehaviour
    {
        public GlideBody body; public bool Flies { get; private set; } public int At { get; private set; } = -1; public float size = 1; Vector3 a, b, na, nb, c; float t, T; Transform ride; GlideBody carrier; Vector3 rideAt; public Vector3 Middle => transform.position + transform.up * .5f;
        PerchData D => GlideLand.I.perches;
        /// <summary>Head up on the bark of a trunk, or along a limb.</summary>
        static Quaternion Sit(Vector3 n, Vector3 way) { Vector3 f = Vector3.ProjectOnPlane(n.y > .55f ? way : Vector3.up, n); return Quaternion.LookRotation(f.sqrMagnitude < .01f ? Vector3.ProjectOnPlane(Vector3.forward, n) : f, n); }
        public void Put(int perch, Vector3 look) { ride = null; At = perch; Flies = false; transform.SetPositionAndRotation(D.p[perch], Sit(D.n[perch], look)); body.fold = 1; }
        public void Go(int perch) { if (ride || perch == At && !Flies) return; a = transform.position + transform.up * .5f; na = transform.up; At = perch; b = D.p[perch]; nb = D.n[perch]; Vector3 d = b - a; T = Mathf.Max(1.1f, d.magnitude / 34); c = Vector3.Lerp(a, b, .6f) + Vector3.down * (d.magnitude * .10f) + na * 4; t = 0; Flies = true; Sfx.At("jump", a, .6f, 90); }
        /// <summary>Holds on to somebody's back.</summary>
        public void Ride(Transform on, Vector3 place) { carrier = on.GetComponent<GlideBody>(); ride = on; rideAt = place; Flies = false; }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (ride) { transform.SetPositionAndRotation(ride.TransformPoint(rideAt), ride.rotation); body.fold = 1; body.speed = 0; if (carrier) body.Show(carrier.Seen); return; } if (!Flies) return; t += dt / T; if (t >= 1) { Flies = false; transform.SetPositionAndRotation(b, Sit(nb, b - a)); body.fold = 1; body.wind = 0; Sfx.At("land", b, .6f, 90); return; }
            float u = t; Vector3 p = (1 - u) * (1 - u) * a + 2 * u * (1 - u) * c + u * u * b, v = (1 - u) * (c - a) + u * (b - c); transform.position = p; var q = Quaternion.LookRotation(v, Vector3.up); if (t > .88f) q = Quaternion.Slerp(q, Sit(nb, v), (t - .88f) / .12f); if (t < .12f) q = Quaternion.Slerp(transform.rotation, q, dt * 9); transform.rotation = q; body.fold = t is > .08f and < .93f ? 0 : 1; body.wind = 40; body.speed = 0;
        }
    }
}
