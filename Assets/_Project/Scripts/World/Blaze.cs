using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Prehistoric
{
    // A fire: a torch, a hearth or a burning tree. level 0..1 is how strongly it burns; 0 is out. Flames, smoke, sparks and the light it throws.
    public sealed class Blaze : MonoBehaviour
    {
        public Material tongue, glow, soft; public float level, high = 8, wide = 2.5f, reach = 90, bright = 900, smoke = 1; public string sound = "fire_camp"; public Vector3[] along; /* burns at all these places instead of at one */ public float wet; /* rain on it: more smoke, less flame */
        ParticleSystem fl, sm, sp; Light lamp; AudioSource a; float now, flick, seed; public float Now => now; public Vector3 At => transform.position;
        ParticleSystem Make(string n, Material mat, int max) { var g = new GameObject(n); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 3; var e = p.emission; e.enabled = false; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; return p; }
        static Gradient Grad(Color a, Color b, Color c, float al) { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, .4f), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(al, .15f), new GradientAlphaKey(al * .7f, .55f), new GradientAlphaKey(0, 1) }); return g; }
        void Awake()
        {
            seed = Random.value * 90; fl = Make("Flames", tongue, 900); var c = fl.colorOverLifetime; c.enabled = true; c.color = Grad(new Color(1, .78f, .42f), new Color(1, .42f, .12f), new Color(.4f, .06f, .02f), .75f); var z = fl.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .22f)); var r = fl.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1.6f; r.velocityScale = .03f; fl.Play();
            sm = Make("Smoke", soft, 260); c = sm.colorOverLifetime; c.enabled = true; c.color = Grad(Color.white, Color.white, Color.white, 1); z = sm.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .35f, 1, 1.5f)); sm.Play(); sp = Make("Sparks", glow, 160); c = sp.colorOverLifetime; c.enabled = true; c.color = Grad(Color.white, Color.white, new Color(1, .4f, .2f), 1); var no = sp.noise; no.enabled = true; no.strength = high * .25f; no.frequency = .3f; sp.Play();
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
                Vector3 at = m > 1 ? along[q] : transform.position; float f = now * (1 - .6f * wet); int n = Mathf.FloorToInt(dt * 62 * Mathf.Clamp01(f * 3) + Random.value); if (now > 0) for (int i = 0; i < n; i++) { Vector2 c = Random.insideUnitCircle * wide * (.35f + .65f * big); float x = 1 - c.magnitude / (wide + .01f), h = high * big * (.35f + .65f * x) * (1 - .5f * wet), life = Random.Range(.35f, .8f); fl.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(c.x, h * .12f, c.y), velocity = Vector3.up * (h / life * .62f) + w * (h * .12f), startSize = Mathf.Lerp(.35f, .62f, x) * (wide + high * .22f) * (.5f + .5f * big), startLifetime = life, startColor = new Color(1, .74f, .5f, .62f) }, 1); }
                if (now > 0 && Random.value < dt * (3 + 9 * wet) * smoke) { float s = (wide + high * .5f) * (.6f + .6f * big); float g = dark ? .05f : .36f; sm.Emit(new ParticleSystem.EmitParams { position = at + Vector3.up * high * big * .8f, velocity = w * (1.2f + high * .1f) + Vector3.up * Random.Range(.8f, 1.3f) * (3 + high * .22f), startSize = s, startLifetime = Random.Range(3f, 6), startColor = new Color(g, g * .97f, g * .92f, dark ? .16f : .22f) }, 1); } if (now > .05f && Random.value < dt * 5 * now) Spark(at);
            }
            flick = Mathf.Lerp(flick, .72f + .5f * Mathf.PerlinNoise(Time.time * 6, seed), 1 - Mathf.Exp(-dt * 18)); lamp.range = reach * (.45f + .55f * big); lamp.intensity = now <= 0 ? 0 : bright * (.15f + .85f * now) * flick * (dark ? 1 : .35f); lamp.transform.position = (m > 1 ? along[0] : transform.position) + new Vector3((flick - .9f) * wide, high * .55f * big + .8f, 0); if (a) a.volume = Mathf.MoveTowards(a.volume, now > 0 ? .25f + .6f * now : 0, dt);
        }
    }
}
