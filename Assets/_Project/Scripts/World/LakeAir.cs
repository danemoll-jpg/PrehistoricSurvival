using UnityEngine;

namespace Prehistoric
{
    // What moves in the air over the lake: dust in the light, rain, the smoke of the volcano, dust under running feet, chips of stone, and lightning.
    public sealed class LakeAir : MonoBehaviour
    {
        public static LakeAir I { get; private set; } public Material soft, glow; ParticleSystem motes, rain, plume, dust, chip; LineRenderer bolt; float boltT; Strider P; public float Flash { get; private set; }
        ParticleSystem Make(string n, Vector3 box, int max, float stretch = 0) { var g = new GameObject(n); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 3; if (stretch > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = stretch; r.lengthScale = 1; } var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; Rate(p, 0); return p; }
        static void Rate(ParticleSystem p, float r) { var e = p.emission; e.rateOverTime = r; } static void Drift(ParticleSystem p, Vector3 a, Vector3 b) { var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(a.x, b.x); v.y = new ParticleSystem.MinMaxCurve(a.y, b.y); v.z = new ParticleSystem.MinMaxCurve(a.z, b.z); }
        static void Soft(ParticleSystem p, float grow) { var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(.7f, .5f), new GradientAlphaKey(0, 1) }); c.color = g; var z = p.sizeOverLifetime; z.enabled = grow > 1; z.size = new ParticleSystem.MinMaxCurve(grow, AnimationCurve.Linear(0, 1 / Mathf.Max(grow, 1), 1, 1)); }
        void Awake() => I = this;
        void Start()
        {
            P = Strider.I; motes = Make("Motes", new Vector3(60, 24, 60), 300); var m = motes.main; m.startLifetime = 7; m.startSize = new ParticleSystem.MinMaxCurve(.03f, .07f); m.startColor = new Color(1, .92f, .75f, .35f); Drift(motes, new Vector3(.2f, -.2f, .1f), new Vector3(1.6f, .3f, 1.2f)); Soft(motes, 1); motes.Play();
            rain = Make("Rain", new Vector3(90, 1, 90), 5000, .022f); m = rain.main; m.startLifetime = .8f; m.startSize = new ParticleSystem.MinMaxCurve(.035f, .06f); m.startColor = new Color(.72f, .78f, .85f, .40f); Drift(rain, new Vector3(6, -78, 4), new Vector3(10, -64, 8)); rain.Play();
            plume = Make("Plume", new Vector3(60, 8, 60), 120); m = plume.main; m.startLifetime = 46; m.startSize = new ParticleSystem.MinMaxCurve(150, 260); m.startColor = new Color(.62f, .60f, .60f, .30f); Drift(plume, new Vector3(5, 7, 0), new Vector3(9, 11, 3)); Soft(plume, 2.6f); m.prewarm = false; plume.transform.position = LakeLand.I.volcano; Rate(plume, 1.6f); plume.Play(); plume.Simulate(40, true, false); plume.Play();
            dust = Make("Dust", Vector3.one, 260); Soft(dust, 2.4f); dust.Play(); chip = Make("Chips", Vector3.one * .1f, 80); m = chip.main; m.gravityModifier = 4; chip.Play(); bolt = new GameObject("Lightning").AddComponent<LineRenderer>(); bolt.transform.SetParent(transform, false); bolt.sharedMaterial = glow; bolt.useWorldSpace = true; bolt.enabled = false; bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bolt.textureMode = LineTextureMode.Stretch;
        }
        /// <summary>Dust from under feet or hooves: it shows over the grass from far away.</summary>
        public void Dust(Vector3 p, float k) { if (!dust || Daylight.I.rain > .3f) return; float g = Daylight.I.Night ? .10f : .62f; dust.Emit(new ParticleSystem.EmitParams { position = p + new Vector3(Random.Range(-2f, 2), 1, Random.Range(-2f, 2)), velocity = new Vector3(Random.Range(1f, 4), Random.Range(2f, 5), Random.Range(1f, 3)) * k, startSize = Random.Range(5f, 9) * k, startLifetime = Random.Range(2f, 4), startColor = new Color(g, g * .80f, g * .58f, .30f) }, 1); }
        public void Chips(Vector3 p, Vector3 way, int n) { for (int i = 0; i < n; i++) chip.Emit(new ParticleSystem.EmitParams { position = p, velocity = way * Random.Range(3f, 9) + Random.insideUnitSphere * 5, startSize = Random.Range(.05f, .16f), startLifetime = .7f, startColor = new Color(.45f, .43f, .42f, 1) }, 1); }
        public void Strike(Vector3 at)
        { Vector3 top = at + new Vector3(90, 620, 60); int n = 26; bolt.positionCount = n; for (int i = 0; i < n; i++) { float k = i / (n - 1f); bolt.SetPosition(i, Vector3.Lerp(top, at, k) + (i == n - 1 ? Vector3.zero : new Vector3(Random.Range(-16f, 16), 0, Random.Range(-16f, 16)))); } bolt.startWidth = 5; bolt.endWidth = 3; bolt.startColor = bolt.endColor = new Color(.8f, .88f, 1, 1); boltT = .42f; Flash = 1; }
        /// <summary>Sheet lightning, somewhere in the clouds.</summary>
        public void Flicker(float k) => Flash = Mathf.Max(Flash, k);
        void Update()
        {
            if (!P || !rain) return; float dt = Time.deltaTime; var D = Daylight.I; Vector3 e = P.Eye, f = P.Fwd; motes.transform.position = e + f * 22; Rate(motes, D.Night || D.rain > .2f ? 0 : 40); rain.transform.position = e + Vector3.up * 34 + f * 24; Rate(rain, 5200 * Mathf.Clamp01(D.rain * 1.3f - .3f)); boltT -= dt; bolt.enabled = boltT > 0 && (boltT > .3f || Mathf.Repeat(boltT * 14, 1) > .4f); Flash = Mathf.MoveTowards(Flash, 0, dt * 2.6f); D.flash = Flash * (.75f + .25f * Mathf.Sin(Time.time * 70));
        }
    }
}
