using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Prehistoric
{
    // A fire: a torch, a hearth or a burning tree. level 0..1 is how strongly it burns; 0 is out. Flames, smoke, sparks and the light it throws.
    public sealed class Blaze : MonoBehaviour
    {
        public Material tongue, glow, soft; public float level, high = 8, wide = 2.5f, reach = 90, bright = 900, smoke = 1; public string sound = "fire_camp"; public Vector3[] along; /* burns at all these places instead of at one */ public float wet; /* rain on it: more smoke, less flame */
        ParticleSystem sm, sp; Mesh sheet; Vector3[] sv; Color[] sc; (Vector3 at, float high, float wide, float seed)[] fs; Vector3 was, drag; GameObject sheets; const int Rows = 7; Light lamp; AudioSource a; float now, flick, seed; public float Now => now; public Vector3 At => transform.position;
        ParticleSystem Make(string n, Material mat, int max) { var g = new GameObject(n); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 3; var e = p.emission; e.enabled = false; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; return p; }
        static Gradient Grad(Color a, Color b, Color c, float al) { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, .4f), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(al, .15f), new GradientAlphaKey(al * .7f, .55f), new GradientAlphaKey(0, 1) }); return g; }
        // the flames: a few sheets that stand upright and turn to the eye; bent back by whatever moves them through the air
        void Sheets()
        {
            int m = along == null || along.Length == 0 ? 1 : along.Length; var l = new System.Collections.Generic.List<(Vector3, float, float, float)>(); for (int q = 0; q < m; q++) { int n = m > 1 ? 2 : wide > 1 ? 5 : 2; for (int i = 0; i < n; i++) { float a = i * 2.4f + q, r = n > 2 ? (i == 0 ? 0 : wide * .55f) : 0; l.Add((new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), (i == 0 ? 1 : .62f + .10f * (i % 3)) * (m > 1 ? .7f + .15f * (q % 4) : 1), i == 0 ? 1 : .8f, Mathf.Repeat(q * .37f + i * .23f + seed, 1))); } } fs = l.ToArray();
            sheets = new GameObject("Flames"); sheets.transform.SetParent(null); sheet = new Mesh { name = "Flames" }; sheet.MarkDynamic(); int c = fs.Length; sv = new Vector3[c * Rows * 2]; sc = new Color[sv.Length]; var uv = new Vector2[sv.Length]; var t = new int[c * (Rows - 1) * 6]; int k = 0; for (int i = 0; i < c; i++) for (int j = 0; j < Rows; j++) { int b = (i * Rows + j) * 2; uv[b] = new Vector2(-1, j / (Rows - 1f)); uv[b + 1] = new Vector2(1, j / (Rows - 1f)); if (j == Rows - 1) continue; foreach (int x in new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }) t[k++] = x; }
            sheet.vertices = sv; sheet.uv = uv; sheet.triangles = t; sheet.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); sheets.AddComponent<MeshFilter>().sharedMesh = sheet; var r2 = sheets.AddComponent<MeshRenderer>(); r2.sharedMaterial = tongue; r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r2.receiveShadows = false; sheets.SetActive(false);
        }
        void OnDisable() { if (sheets) sheets.SetActive(false); } void OnDestroy() { if (sheets) Destroy(sheets); if (sheet) Destroy(sheet); }
        void Lick(float dt)
        {
            Vector3 v = (transform.position - was) / dt; was = transform.position; if (v.sqrMagnitude > 200 * 200) v = Vector3.zero; drag = Vector3.Lerp(drag, Vector3.ClampMagnitude(-v * .022f, .9f), 1 - Mathf.Exp(-dt * 9)); bool on = now > .01f && isActiveAndEnabled; if (sheets.activeSelf != on) sheets.SetActive(on); var cam = Camera.main; if (!on || !cam) return; float big = Mathf.Sqrt(now), f = 1 - .45f * wet, rain = Daylight.I ? Daylight.I.rain : 0; Vector3 e = cam.transform.position; int per = fs.Length / Mathf.Max(1, along == null || along.Length == 0 ? 1 : along.Length);
            for (int i = 0; i < fs.Length; i++)
            {
                var s = fs[i]; Vector3 b = (along == null || along.Length == 0 ? transform.position : along[i / per]) + s.at * (.4f + .6f * big), to = (e - b).normalized; Vector3 up = Vector3.up + drag + new Vector3(.10f, 0, .07f) * (1 + 3 * rain); /* seen from above it still has a height */ Vector3 cu = cam.transform.up; float top = Mathf.Clamp01(Mathf.Abs(to.y) * 1.25f - .35f); up = Vector3.Lerp(up, (cu + Vector3.up * .5f).normalized * .8f, top); Vector3 side = Vector3.Cross(up, to).normalized; float h = high * s.high * (.30f + .85f * big) * f * (.90f + .2f * Mathf.PerlinNoise(Time.time * 2.3f, s.seed * 50)), w = (wide * .9f + high * .16f) * s.wide * (.45f + .55f * big);
                var c = new Color(s.seed, Mathf.Clamp01(now * 5) * (1 - .35f * wet), Mathf.Clamp01((high - 3) / 14), 1); for (int j = 0; j < Rows; j++) { float y = j / (Rows - 1f); Vector3 p = b + Vector3.up * (-.04f * h) + (Vector3.Lerp(Vector3.up * (1 - top) + cu * top, up, y)) * (h * y) + to * (.12f * w); int q = (i * Rows + j) * 2; sv[q] = p - side * w; sv[q + 1] = p + side * w; sc[q] = sc[q + 1] = c; }
            }
            sheet.vertices = sv; sheet.colors = sc;
        }
        void Awake()
        {
            seed = Random.value * 90; was = transform.position; Sheets();
            sm = Make("Smoke", soft, 260); var c = sm.colorOverLifetime; c.enabled = true; c.color = Grad(Color.white, Color.white, Color.white, 1); var z = sm.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .35f, 1, 1.5f)); sm.Play(); sp = Make("Sparks", glow, 160); c = sp.colorOverLifetime; c.enabled = true; c.color = Grad(Color.white, Color.white, new Color(1, .4f, .2f), 1); var no = sp.noise; no.enabled = true; no.strength = high * .25f; no.frequency = .3f; sp.Play();
            lamp = new GameObject("Firelight").AddComponent<Light>(); lamp.transform.SetParent(transform, false); lamp.type = LightType.Point; lamp.color = new Color(1, .50f, .18f); lamp.shadows = LightShadows.None; lamp.intensity = 0; lamp.gameObject.AddComponent<UniversalAdditionalLightData>();
        }
        void Start() { if (sound != null) a = Sfx.Loop(sound, transform, Mathf.Max(70, high * 9)); }
        public void Snap(float v) { level = now = v; } /// <summary>A handful of sparks: new wood falls on it, or it is swung.</summary>
        public void Burst(int n) { for (int i = 0; i < n; i++) Spark(transform.position); }
        void Spark(Vector3 p) { float s = Mathf.Sqrt(high / 8); sp.Emit(new ParticleSystem.EmitParams { position = p + Random.insideUnitSphere * wide * .5f + Vector3.up * high * .2f, velocity = new Vector3(Random.Range(-3f, 4), Random.Range(7f, 18), Random.Range(-3f, 4)) * s, startSize = Random.Range(.08f, .2f) * s, startLifetime = Random.Range(.7f, 2.2f), startColor = new Color(1, .5f, .14f, 1) }, 1); }
        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return; now = Mathf.Lerp(now, level, 1 - Mathf.Exp(-dt * 2.5f)); if (now < .004f) now = 0; var D = Daylight.I; bool dark = D && D.Night; Vector3 w = new Vector3(.8f, 0, .6f) * (1 + 3 * (D ? D.rain : 0)); int m = along == null || along.Length == 0 ? 1 : along.Length; float big = Mathf.Sqrt(now);
            for (int q = 0; q < m; q++)
            {
                Vector3 at = m > 1 ? along[q] : transform.position; 
                if (now > 0 && Random.value < dt * (8 + 12 * wet) * smoke) { float s = (wide + high * .5f) * (.6f + .6f * big); float g = dark ? .05f : .48f; sm.Emit(new ParticleSystem.EmitParams { position = at + Vector3.up * high * big * .8f, velocity = w * (1.2f + high * .1f) + Vector3.up * Random.Range(.8f, 1.3f) * (3 + high * .22f), startSize = s, startLifetime = Random.Range(3f, 6), startColor = new Color(g, g * .97f, g * .92f, dark ? .08f : .085f) }, 1); } if (now > .05f && Random.value < dt * 5 * now) Spark(at);
            }
            Lick(dt); flick = Mathf.Lerp(flick, .72f + .5f * Mathf.PerlinNoise(Time.time * 6, seed), 1 - Mathf.Exp(-dt * 18)); lamp.range = reach * (.45f + .55f * big); lamp.intensity = now <= 0 ? 0 : bright * (.15f + .85f * now) * flick * (dark ? 1 : .35f); lamp.transform.position = (m > 1 ? along[0] : transform.position) + new Vector3((flick - .9f) * wide, high * .8f * big + 2.4f, 0); if (a) a.volume = Mathf.MoveTowards(a.volume, now > 0 ? .25f + .6f * now : 0, dt);
        }
    }
}
