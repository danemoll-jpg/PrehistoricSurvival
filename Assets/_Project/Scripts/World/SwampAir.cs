using UnityEngine;

namespace Prehistoric
{
    // What hangs and falls in the air of the swamp: gnats and dust in the light, drops from the trees, splashes, and at the end the great rain.
    public sealed class SwampAir : MonoBehaviour
    {
        public static SwampAir I { get; private set; } public Material soft; ParticleSystem mote, gnat, drop, rain; void Awake() => I = this;
        ParticleSystem Make(string n, Vector3 box, int max) { var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; return p; }
        void Start()
        {
            mote = Make("Motes", new Vector3(30, 14, 30), 420); var m = mote.main; m.startLifetime = 9; m.startSize = new ParticleSystem.MinMaxCurve(.012f, .04f); m.startColor = new Color(.92f, .9f, .7f, .42f); var e = mote.emission; e.rateOverTime = 45; var n = mote.noise; n.enabled = true; n.strength = .5f; n.frequency = .2f; mote.Play();
            gnat = Make("Gnats", new Vector3(40, 9, 40), 200); m = gnat.main; m.startLifetime = 6; m.startSize = new ParticleSystem.MinMaxCurve(.05f, .09f); m.startColor = new Color(.10f, .09f, .06f, .9f); e = gnat.emission; e.rateOverTime = 22; n = gnat.noise; n.enabled = true; n.strength = 3.4f; n.frequency = .7f; gnat.Play();
            drop = Make("Drops", Vector3.one * .2f, 500); m = drop.main; m.gravityModifier = 5; m.startLifetime = .8f; e = drop.emission; e.enabled = false; rain = Make("Rain", new Vector3(56, 1, 56), 3200); m = rain.main; m.startLifetime = .75f; m.startSize = new ParticleSystem.MinMaxCurve(.03f, .06f); m.startColor = new Color(.80f, .86f, .92f, .38f); e = rain.emission; e.rateOverTime = 0; var v = rain.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.y = new ParticleSystem.MinMaxCurve(-62, -54); v.x = new ParticleSystem.MinMaxCurve(3, 5); v.z = new ParticleSystem.MinMaxCurve(0, 1); var r = rain.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .025f; r.lengthScale = 1; rain.Play();
        }
        public void Splash(Vector3 p, float k) { if (!drop) return; p.y = River.I.level; int n = (int)(46 * k); for (int i = 0; i < n; i++) { float a = Random.value * 6.283f; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); drop.Emit(new ParticleSystem.EmitParams { position = p + d * Random.Range(.2f, 1.5f), velocity = d * Random.Range(1f, 7) + Vector3.up * Random.Range(5f, 17) * Mathf.Sqrt(k), startSize = Random.Range(.05f, .2f), startColor = new Color(.78f, .82f, .76f, .7f), startLifetime = Random.Range(.5f, .9f) }, 1); } }
        void LateUpdate()
        {
            var P = Scurrier.I; if (!P || !mote) return; var c = P.cam.transform; mote.transform.position = c.position + c.forward * 9; Vector3 g = c.position + Vector3.ProjectOnPlane(c.forward, Vector3.up) * 16; g.y = Mathf.Max(SwampLand.Y(g.x, g.z), River.I.level) + 5; gnat.transform.position = g; float r = Daylight.I.rain; var e = rain.emission; bool roof = SwampLand.I.In(P.Feet, false) && !SwampRules.I.Ending; e.rateOverTime = roof ? r * 220 : r * 3000; var sh = rain.shape; sh.scale = roof ? new Vector3(11, 1, 11) : new Vector3(56, 1, 56); rain.transform.position = roof ? SwampLand.I.stumpB + Vector3.up * 26 : c.position + Vector3.up * 24 + Vector3.ProjectOnPlane(c.forward, Vector3.up) * 12; e = gnat.emission; e.rateOverTime = 22 * (1 - r);
            if (r > .3f) for (int i = 0; i < 2; i++) if (Random.value < Time.deltaTime * 14 * r) { Vector3 q = c.position + c.forward * Random.Range(5f, 40) + Random.insideUnitSphere * 22; if (River.I.Depth(q) > .2f) River.I.Ring(q, .25f); }
        }
    }
}
