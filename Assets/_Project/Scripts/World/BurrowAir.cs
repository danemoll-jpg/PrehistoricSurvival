using UnityEngine;

namespace Prehistoric
{
    // What flies about in the dry land: motes in the sun, earth from your claws, the dust storm, the rain.
    public sealed class BurrowAir : MonoBehaviour
    {
        public Material soft; ParticleSystem motes, dirt, storm, rain, bub; Digger P;
        ParticleSystem Make(string n, Vector3 box, int max, float stretch = 0) { var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (stretch > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = stretch; r.lengthScale = 1; } var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; return p; }
        static void Drift(ParticleSystem p, Vector3 a, Vector3 b) { var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(a.x, b.x); v.y = new ParticleSystem.MinMaxCurve(a.y, b.y); v.z = new ParticleSystem.MinMaxCurve(a.z, b.z); }
        void Start()
        {
            P = Digger.I; motes = Make("Motes", new Vector3(30, 12, 30), 500); var m = motes.main; m.startLifetime = 7; m.startSize = new ParticleSystem.MinMaxCurve(.012f, .04f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.9f, .7f, .45f, .5f), new Color(1, .85f, .6f, .25f)); var e = motes.emission; e.rateOverTime = 60; Drift(motes, new Vector3(.6f, -.1f, .2f), new Vector3(1.6f, .2f, .9f)); motes.Play();
            dirt = Make("Earth", new Vector3(.8f, .6f, .4f), 400); m = dirt.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .8f); m.startSize = new ParticleSystem.MinMaxCurve(.02f, .075f); m.gravityModifier = 1.8f; m.startSpeed = new ParticleSystem.MinMaxCurve(1, 4.5f); e = dirt.emission; e.rateOverTime = 0; var sh = dirt.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 48; sh.radius = .5f; dirt.Play();
            storm = Make("Storm", new Vector3(46, 20, 46), 2600, .035f); m = storm.main; m.startLifetime = 1.3f; m.startSize = new ParticleSystem.MinMaxCurve(.03f, .16f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.85f, .55f, .3f, .6f), new Color(.6f, .38f, .2f, .35f)); Drift(storm, new Vector3(28, -3, 6), new Vector3(44, 3, 16)); e = storm.emission; e.rateOverTime = 0; storm.Play();
            rain = Make("Rain", new Vector3(44, 1, 44), 3000, .028f); m = rain.main; m.startLifetime = .75f; m.startSize = new ParticleSystem.MinMaxCurve(.02f, .035f); m.startColor = new Color(.75f, .80f, .85f, .42f); Drift(rain, new Vector3(2, -34, 1), new Vector3(4, -28, 2)); e = rain.emission; e.rateOverTime = 0; rain.Play();
            bub = Make("Bubbles", new Vector3(.3f, .1f, .3f), 80); m = bub.main; m.startLifetime = 1.4f; m.startSize = new ParticleSystem.MinMaxCurve(.03f, .11f); m.startColor = new Color(.85f, .85f, .75f, .55f); e = bub.emission; e.rateOverTime = 0; Drift(bub, new Vector3(-.3f, 2, -.3f), new Vector3(.3f, 3.6f, .3f)); bub.Play();
        }
        public void Spray(Vector3 at, Vector3 dir, bool stone) { if (!dirt) return; dirt.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-dir + Vector3.up * .7f)); float v = Mathf.Lerp(.28f, 1, Mathf.Exp(-P.Cover / 2.5f)); var m = dirt.main; m.startColor = new ParticleSystem.MinMaxGradient(new Color(.36f * v, .25f * v, .17f * v, 1), new Color(.58f * v, .43f * v, .31f * v, 1)); dirt.Emit(stone ? 4 : 34); }
        void LateUpdate()
        {
            if (!P || !motes) return; float open = P.Cover > 1.5f ? 0 : 1; void Rate(ParticleSystem p, float r) { var e = p.emission; e.rateOverTime = r; } Vector3 a = P.Eye + P.cam.transform.forward * 7; motes.transform.position = a; Rate(motes, P.Under ? 0 : open * 60); storm.transform.position = a - new Vector3(20, 0, 6); Rate(storm, open * 1500 * Daylight.I.dust); rain.transform.position = P.Eye + Vector3.up * 13 + P.Fwd * 7; Rate(rain, open * 2600 * Daylight.I.rain); if (P.Under) { bub.transform.position = P.Eye + P.Fwd * .8f - Vector3.up * .4f; if (Random.value < Time.deltaTime * 5) bub.Emit(2); }
        }
    }
}
