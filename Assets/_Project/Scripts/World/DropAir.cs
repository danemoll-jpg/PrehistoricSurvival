using UnityEngine;

namespace Prehistoric
{
    // Specks drifting in the water, sharp far away and soft and large close to the eye, as under a microscope.
    public sealed class DropAir : MonoBehaviour
    {
        public Material soft; ParticleSystem a, b;
        ParticleSystem Make(string n, float box, int max, float rate, float s0, float s1, Color c0, Color c1)
        {
            var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = .2f; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = Vector3.one * box; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; m.startLifetime = 9; m.startSize = new ParticleSystem.MinMaxCurve(s0, s1); m.startColor = new ParticleSystem.MinMaxGradient(c0, c1); var e = p.emission; e.rateOverTime = rate; var q = p.noise; q.enabled = true; q.frequency = .12f; q.strength = .5f;
            var col = p.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(1, .8f), new GradientAlphaKey(0, 1) }); col.color = gr; p.Play(); return p;
        }
        void Start() { a = Make("Specks", 44, 1100, 120, .03f, .11f, new Color(.80f, .85f, .55f, .6f), new Color(.65f, .9f, .75f, .35f)); b = Make("Near specks", 9, 60, 6, .10f, .34f, new Color(.7f, .9f, .7f, .10f), new Color(.9f, .85f, .6f, .05f)); }
        void LateUpdate() { var P = Floater.I; if (!P || !a) return; a.transform.position = b.transform.position = P.Eye + P.cam.transform.forward * 6; }
    }
}
