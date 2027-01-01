using UnityEngine;

namespace Prehistoric
{
    // What the air carries in the dying Karoo: fine ash that never stops falling, dust under feet, and the storm at the end.
    public sealed class GorgonAir : MonoBehaviour
    {
        public static GorgonAir I { get; private set; } public Material soft; ParticleSystem ash, storm, drift, dust, drops; public static readonly Vector3 Wind = new Vector3(.8f, 0, .6f);
        ParticleSystem Make(string n, Vector3 box, int max, float stretch = 0) { var g = new GameObject(n); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 3; if (stretch > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = stretch; r.lengthScale = 1; } var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; Rate(p, 0); return p; }
        static void Rate(ParticleSystem p, float r) { var e = p.emission; e.rateOverTime = r; } static void Drift(ParticleSystem p, Vector3 a, Vector3 b) { var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(a.x, b.x); v.y = new ParticleSystem.MinMaxCurve(a.y, b.y); v.z = new ParticleSystem.MinMaxCurve(a.z, b.z); }
        static void Fade(ParticleSystem p, float grow) { var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(.7f, .5f), new GradientAlphaKey(0, 1) }); c.color = g; var z = p.sizeOverLifetime; z.enabled = grow > 1; z.size = new ParticleSystem.MinMaxCurve(grow, AnimationCurve.Linear(0, 1 / Mathf.Max(grow, 1), 1, 1)); }
        void Awake() => I = this;
        void Start()
        {
            ash = Make("Ash", new Vector3(90, 40, 90), 700); var m = ash.main; m.startLifetime = 8; m.startSize = new ParticleSystem.MinMaxCurve(.07f, .20f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.62f, .58f, .54f, .8f), new Color(.34f, .31f, .29f, .8f)); Drift(ash, new Vector3(1, -5, 0), new Vector3(5, -2.5f, 3)); Fade(ash, 1); ash.Play();
            storm = Make("Storm", new Vector3(110, 46, 110), 4200, .02f); m = storm.main; m.startLifetime = 1.3f; m.startSize = new ParticleSystem.MinMaxCurve(.10f, .34f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.80f, .55f, .34f, .7f), new Color(.52f, .36f, .24f, .5f)); Drift(storm, Wind * 70 + Vector3.down * 8, Wind * 110 + Vector3.up * 5); Fade(storm, 1); storm.Play();
            drift = Make("Blowing dust", new Vector3(130, 5, 130), 240); m = drift.main; m.startLifetime = 2.4f; m.startSize = new ParticleSystem.MinMaxCurve(14, 30); m.startColor = new Color(.66f, .45f, .28f, .10f); Drift(drift, Wind * 34, Wind * 66 + Vector3.up * 3); Fade(drift, 1.6f); drift.Play();
            dust = Make("Dust", Vector3.one, 500); Fade(dust, 2.4f); dust.Play(); drops = Make("Drops", Vector3.one, 200); m = drops.main; m.gravityModifier = 3; drops.Play();
        }
        public void Dust(Vector3 p, int n) { if (!dust) return; for (int i = 0; i < n; i++) { Vector3 r = Random.insideUnitSphere; dust.Emit(new ParticleSystem.EmitParams { position = p + new Vector3(r.x, .4f, r.z), velocity = new Vector3(r.x * 5, Random.Range(1.5f, 5), r.z * 5) + Wind * 2, startSize = Random.Range(1f, 3.2f), startLifetime = Random.Range(.5f, 1.3f), startColor = new Color(.62f, .47f, .34f, .22f) }, 1); } }
        /// <summary>Blood, or water.</summary>
        public void Splash(Vector3 p, Vector3 way, int n, Color c) { if (!drops) return; for (int i = 0; i < n; i++) drops.Emit(new ParticleSystem.EmitParams { position = p, velocity = way * Random.Range(3f, 12) + Random.insideUnitSphere * 9 + Vector3.up * 4, startSize = Random.Range(.12f, .42f), startLifetime = Random.Range(.3f, .8f), startColor = c }, 1); }
        void Update()
        {
            var P = Prowler.I; if (!P || !ash) return; float s = Daylight.I.dust; Vector3 e = P.Eye, f = P.Fwd; ash.transform.position = e + f * 26 + Vector3.up * 12; Rate(ash, 60 * (1 - s)); storm.transform.position = e + f * 24 - Wind * 42 + Vector3.up * 6; Rate(storm, 3000 * s); Vector3 g = e + f * 40 - Wind * 46; g.y = ValleyLand.Y(P.At.x, P.At.z) + 3; drift.transform.position = g; Rate(drift, 5 + 80 * s);
        }
    }
}
