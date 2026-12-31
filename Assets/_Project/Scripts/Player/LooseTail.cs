using UnityEngine;

namespace Prehistoric
{
    /// <summary>A dropped tail: it wriggles, hard at first and then slower, wherever it lies or whoever has it in its mouth.</summary>
    public sealed class LooseTail : MonoBehaviour
    {
        Transform[] t; Quaternion[] q; float age; public Transform mouth; Vector3 v; float floor; public float life = 9;
        void Start() { t = new Transform[3]; q = new Quaternion[3]; foreach (var x in GetComponentsInChildren<Transform>()) for (int i = 0; i < 3; i++) if (x.name == "tail" + (i + 2)) { t[i] = x; q[i] = x.localRotation; } v = Vector3.up * 5; }
        void LateUpdate()
        {
            float dt = Time.deltaTime; age += dt; if (age > life) { Destroy(gameObject); return; } float a = 34 * Mathf.Exp(-age * .25f); for (int i = 0; i < 3; i++) if (t[i]) { t[i].localRotation = q[i]; t[i].Rotate(Vector3.up, Mathf.Sin(age * 21 - i * 1.3f) * a, Space.World); }
            if (!t[0]) return; if (mouth) { transform.position += mouth.position - t[0].position; return; } floor = SwampLand.Y(t[0].position.x, t[0].position.z) + .06f; if (Physics.Raycast(t[0].position + Vector3.up, Vector3.down, out var h, 6, ~(1 << 2), QueryTriggerInteraction.Ignore)) floor = h.point.y + .06f; v.y -= 40 * dt; float y = t[0].position.y + v.y * dt; if (y < floor) { v.y = a > 8 ? Random.Range(2f, 4f) : 0; transform.position += Vector3.up * (floor - t[0].position.y); } else transform.position += Vector3.up * (v.y * dt);
        }
    }
}
