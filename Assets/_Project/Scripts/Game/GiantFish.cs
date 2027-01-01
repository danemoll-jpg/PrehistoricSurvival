using UnityEngine;

namespace Prehistoric
{
    // A big deep-bodied fish with teeth like pebbles (Pycnodus), grazing round a rock. It keeps the rock between you and itself when you make a noise; what comes gliding it notices late.
    public sealed class GiantFish : MonoBehaviour
    {
        public Vector4 rock; public float ang, high; public bool Eaten { get; private set; } Renderer r; float dart, spin = 1, back, t, tired; Vector3 was; public bool Darting => dart > 0;
        void Start() { r = GetComponentInChildren<Renderer>(); t = ang * 7; Pose(1); was = transform.position; }
        float Wide => rock.w * 1.2f + 9;
        public void Eat() { Eaten = true; back = 60; r.enabled = false; }
        public void Back() { Eaten = false; r.enabled = true; }
        void Pose(float k) { float a = ang * Mathf.Deg2Rad; Vector3 p = new Vector3(rock.x + Mathf.Cos(a) * Wide, 0, rock.z + Mathf.Sin(a) * Wide); float b = River.I.Bed(p.x, p.z); p.y = Mathf.Max(b + 7, rock.y + rock.w * high) + Mathf.Sin(t * .6f) * 2; Vector3 d = p - was; was = p; transform.position = Vector3.Lerp(transform.position, p, k); if (d.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized), .12f); }
        void Update()
        {
            var P = Fluke.I; if (!P || !River.I) return; float dt = Mathf.Min(Time.deltaTime, .06f); if (Eaten) { if ((back -= dt) < 0 && (transform.position - P.Eye).magnitude > 220) Back(); return; } Vector3 d = transform.position - P.Mouth; float l = d.magnitude; if (l > 420) return; t += dt; dart -= dt; tired = Mathf.Max(0, tired - dt * .07f);
            if (dart < -.4f && l < 20 + 34 * P.Notice) { dart = Mathf.Lerp(1.3f, .35f, tired); tired = Mathf.Min(1, tired + .34f); /* it soon runs out of breath */ Vector3 o = transform.position - new Vector3(rock.x, 0, rock.z), y = P.Eye - new Vector3(rock.x, 0, rock.z); spin = o.x * y.z - o.z * y.x > 0 ? -1 : 1; if (l < 120) Sfx.At("dart", transform.position, .4f, 120); } if (dart < 0 && Random.value < dt * .12f) spin = -spin; ang += spin * (dart > 0 ? 50 : 4.5f) / Wide * Mathf.Rad2Deg * dt; Pose(1 - Mathf.Exp(-dt * 8));
        }
    }
}
