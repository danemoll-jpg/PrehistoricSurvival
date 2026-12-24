using UnityEngine;

namespace Prehistoric
{
    // The tree snake: a tube along its own track over the limb, skinned with Dan's picture (seen from above). It lies in wait, warns, then strikes.
    public sealed class Snake : MonoBehaviour
    {
        public Vector3[] track, normals; public float[] half; public float length = 24, speed = 2.2f; public Material mat; public float s; public string State { get; private set; } = "crawl";
        Mesh m; Vector3[] v, n; const int R = 14; int N; float dir = 1, wait, warn, cool; float total, phase; public Vector3 Head { get; private set; } Vector3 strikeFrom, strikeTo; float strike = -1;
        void Start()
        {
            N = half.Length; m = new Mesh(); m.MarkDynamic(); v = new Vector3[N * (R + 1)]; n = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var t = new int[(N - 1) * R * 6]; int k = 0;
            for (int i = 0; i < N; i++) for (int j = 0; j <= R; j++) { float a = j / (float)R * Mathf.PI * 2, x = Mathf.Sin(a); uv[i * (R + 1) + j] = new Vector2((i + .5f) / N, .5f + x * .49f * (Mathf.Cos(a) > 0 ? 1 : .92f)); }
            for (int i = 0; i < N - 1; i++) for (int j = 0; j < R; j++) { int a = i * (R + 1) + j, b = a + R + 1; t[k++] = a; t[k++] = a + 1; t[k++] = b; t[k++] = b; t[k++] = a + 1; t[k++] = b + 1; }
            m.vertices = v; m.uv = uv; m.triangles = t; gameObject.AddComponent<MeshFilter>().sharedMesh = m; gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat; total = track.Length - 1; s = total * .55f; Shape(); gameObject.AddComponent<SkyProbe>();
        }
        Vector3 On(float x, out Vector3 up, out Vector3 along) { x = Mathf.Clamp(x, 0, total - .001f); int i = (int)x; float f = x - i; up = Vector3.Slerp(normals[i], normals[i + 1], f).normalized; along = (track[i + 1] - track[i]).normalized; return Vector3.Lerp(track[i], track[i + 1], f); }
        void Update()
        {
            float dt = Time.deltaTime; var p = Climber.I; if (!p || dt <= 0) return; float d = Vector3.Distance(p.Eye, Head); cool -= dt; bool sees = d < 24 * Mathf.Lerp(.45f, 1, p.Notice) && !Survival.I.Safe && !Physics.Linecast(Head + Vector3.up, p.Eye, ~(1 << 2), QueryTriggerInteraction.Ignore);
            if (strike >= 0)
            { strike += dt * 5; if (strike > 1 && State == "strike") { State = "back"; if (Vector3.Distance(p.Eye, strikeTo) < 2.2f) Survival.I.Hurt(.45f, "A tree snake caught you.", strikeTo - strikeFrom); } if (strike > 2.4f) { strike = -1; cool = 5; State = "crawl"; } }
            else if (sees && cool <= 0) { State = "warn"; if (warn == 0) Sfx.At("hiss", Head, .9f, 40); warn += dt * (p.Frozen ? .35f : 1); if (warn > 1.5f && d < 10) { State = "strike"; strike = 0; strikeFrom = Head; strikeTo = p.Eye; warn = 0; Sfx.At("snake_strike", Head, 1, 50); } }
            else { State = "crawl"; warn = Mathf.Max(0, warn - dt); wait -= dt; if (wait <= 0) { s += dir * speed * dt; phase += speed * dt; if (s > total - 1) { dir = -1; wait = 9; s = total - 1; } if (s < length / Step() + 1) { dir = 1; wait = 6; s = length / Step() + 1; } } }
            Shape();
        }
        float Step() => Vector3.Distance(track[0], track[1]);
        void Shape()
        {
            float st = Step(); Vector3 last = Vector3.zero; for (int i = 0; i < N; i++)
            {
                float back = i / (float)(N - 1) * length, amp = Mathf.Min(1, back / 4) * .55f * (1 - .3f * i / N); Vector3 c = On(s - back / st, out var up, out var al), side = Vector3.Cross(up, al).normalized; float r = half[i] * length; float w = Mathf.Sin((back + phase * dir) * .75f) * amp; c += side * w - up * (Mathf.Abs(w) * Mathf.Abs(w) * .16f); c += up * (r * .72f);
                float fr = Mathf.Clamp01(1 - back / 7f); if (warn > 0 && Climber.I) { float e = Mathf.SmoothStep(0, 1, Mathf.Clamp01(warn * 2)) * fr * fr; c += up * (e * 2.6f) - al * (e * 1.3f) + side * Mathf.Sin(Time.time * 2) * e * .3f; }
                if (strike >= 0) { float e = strike < 1 ? strike * strike : Mathf.Clamp01(1 - (strike - 1) / 1.4f); c += (strikeTo - strikeFrom) * (e * fr); }
                if (i == 0) { Head = c; last = c + al; } Vector3 z = (last - c); if (z.sqrMagnitude < 1e-6f) z = al; z.Normalize(); last = c; Vector3 X = Vector3.Cross(up, z).normalized, Y = Vector3.Cross(z, X); float flat = i < 9 ? .62f : .86f;
                for (int j = 0; j <= R; j++) { float a = j / (float)R * Mathf.PI * 2; Vector3 q = X * Mathf.Sin(a) + Y * (Mathf.Cos(a) * flat); int k = i * (R + 1) + j; v[k] = c + q * r; n[k] = (X * Mathf.Sin(a) + Y * Mathf.Cos(a) / flat).normalized; }
            }
            m.vertices = v; m.normals = n; m.RecalculateTangents(); m.RecalculateBounds();
        }
    }
}
