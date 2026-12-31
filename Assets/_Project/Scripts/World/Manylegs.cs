using UnityEngine;

namespace Prehistoric
{
    // Arthropleura: over two metres of armoured plates on thirty pairs of feet. It eats plants, minds nobody, and walks its own shallow way through the lagoon. You can ride on its back.
    public sealed class Manylegs : MonoBehaviour
    {
        public static Manylegs I { get; private set; } public const int N = 16; public const float Link = 1.303f, High = 2.02f, Half = 2.35f, Long = 20f; public float s = 24, speed, pace = 2.5f; public bool goes; Transform[] b; Transform[][] f; Quaternion[] rb; Quaternion[][] rf; float ph, chew; AudioSource feet; public float End => SwampLand.I.WayLength - 1; public bool There => s >= End;
        void Awake()
        {
            I = this; b = new Transform[N]; f = new[] { new Transform[N], new Transform[N] }; rb = new Quaternion[N]; rf = new[] { new Quaternion[N], new Quaternion[N] }; foreach (var t in GetComponentsInChildren<Transform>()) { if (t.name.Length < 2) continue; if (t.name[0] == 'b' && int.TryParse(t.name.Substring(1), out int i)) b[i] = t; else if (t.name.StartsWith("fL") && int.TryParse(t.name.Substring(2), out i)) f[0][i] = t; else if (t.name.StartsWith("fR") && int.TryParse(t.name.Substring(2), out i)) f[1][i] = t; }
            for (int i = 0; i < N; i++) { rb[i] = Quaternion.Inverse(transform.rotation) * b[i].rotation; for (int k = 0; k < 2; k++) rf[k][i] = f[k][i].localRotation; }
        }
        void OnEnable() => I = this; void Start() { feet = Sfx.Loop("many_feet", b[6], 90); }
        public Vector3 Head => b[0].position; public Vector3 Mid => b[8].position;
        static float Wide(float a) => Half * Mathf.Clamp01(.45f + .55f * Mathf.Min(a, Long + 1.5f - a) / 3.2f); float Ground(Vector3 p, Vector3 d) => Mathf.Lerp(SwampLand.Y(p.x, p.z), (SwampLand.Y(p.x + d.x * 3, p.z + d.z * 3) + SwampLand.Y(p.x - d.x * 3, p.z - d.z * 3)) * .5f, .6f);
        /// <summary>A place on its back: a = how far behind the head, l = to the right of the middle.</summary>
        public Vector3 Point(float a, float l, out Vector3 dir) { Vector3 p = SwampLand.I.Way(s - a, out dir), r = Vector3.Cross(Vector3.up, dir); float g = Ground(p, dir); p.y = g + High - Mathf.Max(0, Mathf.Abs(l) - 1) * .42f + .03f * Mathf.Sin(ph * 6.283f - a * .8f); return p + r * (l + Sway(a)); }
        float Sway(float a) => .22f * Mathf.Sin(ph * 1.6f - a * .32f) * Mathf.Clamp01(speed);
        /// <summary>Is something over (or against) its back? Where on it, and how high the back is there.</summary>
        public bool Over(Vector3 q, float slack, out float a, out float l, out float top)
        {
            a = l = top = 0; if ((q - Mid).sqrMagnitude > 260) return false; float best = 1e9f; for (int i = 0; i < 27; i++) { float t = i * .8f; Vector3 p = SwampLand.I.Way(s - t, out _); float d = (p.x - q.x) * (p.x - q.x) + (p.z - q.z) * (p.z - q.z); if (d < best) { best = d; a = t; } } Vector3 c = Point(a, 0, out var dir); a -= Vector3.Dot(q - c, dir); l = Vector3.Dot(q - c, Vector3.Cross(Vector3.up, dir)); if (a < 0 || a > Long || Mathf.Abs(l) > Wide(a) + slack) return false; top = Point(a, Mathf.Clamp(l, -Half, Half), out _).y; return true;
        }
        public static float Edge(float a) => Wide(a);
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; speed = Mathf.MoveTowards(speed, goes && !There ? pace : 0, dt * 1.5f); s = Mathf.Min(s + speed * dt, End); ph += speed * dt / 2.6f; if (feet) feet.volume = Mathf.Lerp(feet.volume, speed > .3f ? .55f : 0, dt * 3); chew += dt;
            for (int i = 0; i < N; i++)
            {
                float a = i * Link; Vector3 p = SwampLand.I.Way(s - a, out var d), r = Vector3.Cross(Vector3.up, d); float g = Ground(p, d), gf = Ground(SwampLand.I.Way(s - a + 1.5f, out _), d), gb = Ground(SwampLand.I.Way(s - a - 1.5f, out _), d); Vector3 dd = (d * 3 + Vector3.up * (gf - gb)).normalized; p.y = g + 1.15f + .03f * Mathf.Sin(ph * 6.283f - a * .8f); p += r * Sway(a); var q = Quaternion.LookRotation(dd); if (i < 3 && speed < .4f) q = Quaternion.AngleAxis(Mathf.Sin(chew * .7f + i * .4f) * 5, Vector3.up) * Quaternion.AngleAxis(4 + 4 * Mathf.Sin(chew * 1.9f), r) * q; b[i].SetPositionAndRotation(p, q * rb[i]);
                for (int k = 0; k < 2; k++) { float w = ph * 6.283f * 1.5f - i * 1.15f + k * 2.6f, go = Mathf.Clamp01(speed), sd = k == 0 ? -1 : 1; var t = f[k][i]; t.localRotation = rf[k][i]; t.rotation = Quaternion.AngleAxis(Mathf.Sin(w) * 24 * go * sd, Vector3.up) * Quaternion.AngleAxis(Mathf.Max(0, Mathf.Cos(w)) * 16 * go * sd, d) * t.rotation; }
            }
            if (speed > .5f && River.I && Random.value < dt * 4) { int i = Random.Range(0, N); Vector3 p = b[i].position; if (River.I.Depth(p) > .2f) River.I.Ring(p + Vector3.Cross(Vector3.up, (b[0].position - b[4].position).normalized) * Random.Range(-3f, 3f), .35f); }
        }
    }
}
