using UnityEngine;

namespace Prehistoric
{
    // What the season does to the picture: colour and loss of leaves, frost, and what drifts through the air round you.
    public sealed class Seasons : MonoBehaviour
    {
        public Material soft; ParticleSystem air; float autumn, frost, spring, bare; int was = -1; public static readonly int Id = Shader.PropertyToID("_PsSeason"), Id2 = Shader.PropertyToID("_PsSeason2");
        void Update()
        {
            var S = Survival.I; if (!S || !Climber.I) return; bool end = S.Epilogue; float d = S.D.day - 1 + Mathf.Clamp01((Daylight.I.hour - 6) / 24f); int now = end ? 9 : (int)S.Now;
            autumn = end ? 0 : Mathf.Clamp01((d - 1.7f) / 1.5f) * (1 - Mathf.Clamp01((d - 5.7f) / .35f)); frost = end ? 0 : Mathf.Clamp01((d - 3.95f) / .3f) * (1 - Mathf.Clamp01((d - 5.85f) / .2f)); spring = S.Now == Season.Spring && !end ? 1 : 0; bare = end ? 0 : Mathf.Clamp01((d - 2.8f) / 1.3f) * .55f * (1 - Mathf.Clamp01((d - 5.75f) / .35f));
            Shader.SetGlobalVector(Id, new Vector4(autumn, frost * (.6f + .4f * Mathf.InverseLerp(14, 7, Daylight.I.hour)), Mathf.Max(bare, Daylight.LeafLoss), Daylight.Char)); Shader.SetGlobalVector(Id2, new Vector4(spring, end ? 1 : 0, 0, 0)); Daylight.I.autumn = autumn; Daylight.I.winter = frost;
            if (!air) { var g = new GameObject("Air"); g.transform.SetParent(transform); air = g.AddComponent<ParticleSystem>(); air.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var sh = air.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(60, 22, 60); var m = air.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 500; m.startSpeed = 0; var nz = air.noise; nz.enabled = true; nz.frequency = .15f; }
            if (now != was) { was = now; Set(now); } air.transform.position = Climber.I.Eye + Vector3.up * 5; var e = air.emission; e.enabled = !S.Safe && !end && !(S.impact && S.impact.Running && S.impact.T > 20);
        }
        void Set(int k)
        {
            air.Clear(); var m = air.main; var e = air.emission; var v = air.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; var n = air.noise; ParticleSystem.MinMaxCurve R(float a, float b) => new ParticleSystem.MinMaxCurve(a, b); ParticleSystem.MinMaxGradient C(float r, float g, float b, float a, float r2, float g2, float b2, float a2) => new ParticleSystem.MinMaxGradient(new Color(r, g, b, a), new Color(r2, g2, b2, a2)); m.startLifetime = 8;
            // summer dust in the light; falling leaves (alpha over 1 means a hard edge); a few flakes; pollen
            if (k == 1) { m.startSize = R(.35f, .9f); m.startColor = C(.85f, .55f, .10f, 1, .55f, .22f, .06f, 1); e.rateOverTime = 7; v.x = R(-3, 2); v.y = R(-5, -2.4f); v.z = R(-2, 2); n.strength = 3; m.startRotation = R(0, 6.28f); var ro = air.rotationOverLifetime; ro.enabled = true; ro.z = R(-2.5f, 2.5f); air.GetComponent<ParticleSystemRenderer>().sharedMaterial = leaf ? leaf : soft; }
            else { air.GetComponent<ParticleSystemRenderer>().sharedMaterial = soft; if (k == 2) { m.startSize = R(.03f, .085f); m.startColor = C(.95f, .97f, 1, .9f, .8f, .85f, .95f, .7f); e.rateOverTime = 42; v.x = R(-1.6f, .8f); v.y = R(-3, -1.4f); v.z = R(-1, 1); n.strength = .8f; } else { m.startSize = R(.012f, .035f); m.startColor = k == 3 ? C(1, .95f, .6f, .8f, .9f, 1, .7f, .6f) : C(1, .95f, .8f, .5f, 1, .9f, .7f, .3f); e.rateOverTime = 26; v.x = R(-.6f, .6f); v.y = R(-.25f, .3f); v.z = R(-.6f, .6f); n.strength = .5f; } }
            air.Play();
        }
        public Material leaf;
    }
}
