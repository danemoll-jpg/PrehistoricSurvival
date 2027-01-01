using UnityEngine;

namespace Prehistoric
{
    // The air of the Jurassic forest: dust in the light, mist over the lake; and at the end falling ash and the hot grey cloud that rolls through the trees.
    public sealed class GlideAir : MonoBehaviour
    {
        public Material soft; ParticleSystem motes, ash, wall, rush; Glider P; float a;
        ParticleSystem Make(string n, Vector3 box, int max, float stretch = 0) { var g = new GameObject(n); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 3; if (stretch > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = stretch; r.lengthScale = 1; } var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; Rate(p, 0); return p; }
        static void Rate(ParticleSystem p, float r) { var e = p.emission; e.rateOverTime = r; } static void Drift(ParticleSystem p, Vector3 a, Vector3 b) { var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(a.x, b.x); v.y = new ParticleSystem.MinMaxCurve(a.y, b.y); v.z = new ParticleSystem.MinMaxCurve(a.z, b.z); }
        static void Fade(ParticleSystem p, float grow) { var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(.8f, .6f), new GradientAlphaKey(0, 1) }); c.color = g; if (grow > 1) { var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(grow, AnimationCurve.Linear(0, 1 / grow, 1, 1)); } }
        void Start()
        {
            P = Glider.I; motes = Make("Motes", new Vector3(50, 26, 50), 300); var m = motes.main; m.startLifetime = 8; m.startSize = new ParticleSystem.MinMaxCurve(.02f, .05f); m.startColor = new Color(1, .95f, .75f, .4f); Drift(motes, new Vector3(-.4f, -.3f, -.4f), new Vector3(.6f, .2f, .5f)); Fade(motes, 1); Rate(motes, 30); motes.Play();
            rush = Make("Air", new Vector3(26, 20, 26), 200, .035f); m = rush.main; m.startLifetime = .7f; m.startSize = new ParticleSystem.MinMaxCurve(.015f, .035f); m.startColor = new Color(1, 1, 1, .28f); Fade(rush, 1); rush.Play();
            ash = Make("Ash", new Vector3(110, 50, 110), 1500); m = ash.main; m.startLifetime = 8; m.startSize = new ParticleSystem.MinMaxCurve(.08f, .26f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.66f, .64f, .62f, .9f), new Color(.38f, .36f, .35f, .9f)); Drift(ash, new Vector3(-1, -6, 1), new Vector3(3, -3, 6)); Fade(ash, 1); ash.Play();
            wall = Make("Hot cloud", new Vector3(300, 130, 34), 520); m = wall.main; m.startLifetime = new ParticleSystem.MinMaxCurve(4, 6.5f); m.startSize = new ParticleSystem.MinMaxCurve(28, 60); m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.74f, .65f, .58f, .7f), new Color(.33f, .285f, .26f, .7f)); Drift(wall, new Vector3(-5, 3, 9), new Vector3(5, 14, 20)); Fade(wall, 1.7f); var ro = wall.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-.3f, .3f); wall.Play();
        }
        void LateUpdate()
        {
            var S = GlideRules.I; if (!P || !motes || !S) return; float dt = Time.deltaTime; Vector3 e = P.Eye, f = P.cam.transform.forward; bool on = S.Ash && !S.Ending; motes.transform.position = e + f * 14; rush.transform.position = e + P.Vel * .35f; Rate(rush, P.Flying ? Mathf.Clamp(P.Speed - 24, 0, 50) * 2.2f : 0); ash.transform.position = e + f * 30 + Vector3.up * 14;
            float z = P.transform.position.z, past = Mathf.Clamp01((z - GlideLand.I.cliff + 110) / 170), want = on ? .78f * (1 - past) : 0; a = S.StepT < .2f ? want : Mathf.MoveTowards(a, want, dt * .3f); if (!S.Ending) { Daylight.I.ash = a; Daylight.I.haze = Haze * (1 + a * .5f) * (on ? 1 - .55f * past : 1); } Rate(ash, on ? 150 * (1 - past * .85f) : 0); wall.transform.position = new Vector3(e.x * .6f, 60, S.Front - 16); Rate(wall, on && z - S.Front < 420 ? 85 : 0); if (!on && wall.particleCount > 0) wall.Clear();
        }
        public const float Haze = .40f;
    }
}
