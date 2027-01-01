using UnityEngine;

namespace Prehistoric
{
    // The night air of the owl: fireflies over the glades, dust in the moonlight, and the rain of the second night.
    public sealed class OwlAir : MonoBehaviour
    {
        public static OwlAir I { get; private set; } public Material soft, glow; ParticleSystem mote, fly, rain, puff; void Awake() => I = this;
        ParticleSystem Make(string n, Material mat, Vector3 box, int max) { var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; return p; }
        void Start()
        {
            mote = Make("Motes", soft, new Vector3(60, 30, 60), 500); var m = mote.main; m.startLifetime = 7; m.startSize = new ParticleSystem.MinMaxCurve(.03f, .08f); m.startColor = new Color(.7f, .8f, .95f, .35f); var e = mote.emission; e.rateOverTime = 60; mote.Play();
            fly = Make("Fireflies", glow, new Vector3(170, 14, 170), 320); m = fly.main; m.startLifetime = new ParticleSystem.MinMaxCurve(4, 8); m.startSize = new ParticleSystem.MinMaxCurve(.22f, .42f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.55f, 1, .22f, 1), new Color(.85f, .95f, .3f, 1)); e = fly.emission; e.rateOverTime = 30; var no = fly.noise; no.enabled = true; no.strength = 2; no.frequency = .25f; var c = fly.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .1f), new GradientAlphaKey(.05f, .3f), new GradientAlphaKey(1, .5f), new GradientAlphaKey(.05f, .7f), new GradientAlphaKey(1, .85f), new GradientAlphaKey(0, 1) }); c.color = g; fly.Play();
            rain = Make("Rain", soft, new Vector3(90, 1, 90), 3600); m = rain.main; m.startLifetime = .8f; m.startSize = new ParticleSystem.MinMaxCurve(.04f, .08f); m.startColor = new Color(.7f, .78f, .9f, .32f); e = rain.emission; e.rateOverTime = 0; var v = rain.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.y = new ParticleSystem.MinMaxCurve(-95, -80); v.x = new ParticleSystem.MinMaxCurve(5, 8); v.z = new ParticleSystem.MinMaxCurve(0, 1); var r = rain.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1; r.velocityScale = .03f; rain.Play();
            puff = Make("Feathers", soft, Vector3.one * 2, 120); m = puff.main; m.startLifetime = 1.6f; m.startSize = new ParticleSystem.MinMaxCurve(.12f, .4f); m.startColor = new Color(.62f, .52f, .40f, .8f); m.gravityModifier = .15f; e = puff.emission; e.enabled = false;
        }
        public void Puff(Vector3 p, int n = 16) { if (!puff) return; for (int i = 0; i < n; i++) puff.Emit(new ParticleSystem.EmitParams { position = p + Random.insideUnitSphere * 1.5f, velocity = Random.insideUnitSphere * 7 + Vector3.up * 2 }, 1); }
        void LateUpdate() { var P = Flier.I; if (!P || !mote) return; var c = P.cam.transform; mote.transform.position = c.position + c.forward * 22; Vector3 g = c.position + Vector3.ProjectOnPlane(c.forward, Vector3.up) * 70; g.y = Mathf.Min(OwlLand.Y(g.x, g.z), 30) + 9; fly.transform.position = g; float r = Daylight.I.rain; var e = fly.emission; e.rateOverTime = Daylight.I.Night ? 30 * (1 - r) : 0; e = rain.emission; e.rateOverTime = OwlRules.I.Home ? 0 : r * 3200; rain.transform.position = c.position + Vector3.up * 34 + P.Vel * .35f; }
    }
}
