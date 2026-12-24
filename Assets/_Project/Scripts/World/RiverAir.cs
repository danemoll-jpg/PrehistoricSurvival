using UnityEngine;

namespace Prehistoric
{
    // Small things floating round you: specks and silt under water, bubbles when you breathe out, and dust over the banks.
    public sealed class RiverAir : MonoBehaviour
    {
        public Material soft; ParticleSystem silt, bub; bool was;
        ParticleSystem Make(string n, Vector3 box, int max) { var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; return p; }
        void Start()
        {
            silt = Make("Silt", new Vector3(26, 12, 26), 700); var m = silt.main; m.startLifetime = 7; m.startSize = new ParticleSystem.MinMaxCurve(.012f, .05f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.55f, .55f, .30f, .5f), new Color(.80f, .75f, .50f, .28f)); var e = silt.emission; e.rateOverTime = 90; var n = silt.noise; n.enabled = true; n.frequency = .2f; n.strength = .35f; silt.Play();
            bub = Make("Bubbles", new Vector3(.3f, .1f, .3f), 80); m = bub.main; m.startLifetime = 2.2f; m.startSize = new ParticleSystem.MinMaxCurve(.03f, .11f); m.startColor = new Color(.85f, .92f, .85f, .55f); e = bub.emission; e.rateOverTime = 0; var v = bub.velocityOverLifetime; v.enabled = true; v.y = new ParticleSystem.MinMaxCurve(2.6f, 4.2f); v.x = v.z = new ParticleSystem.MinMaxCurve(-.3f, .3f); bub.Play();
        }
        void LateUpdate()
        {
            var P = Swimmer.I; if (!P || !silt) return; bool u = P.Under; var e = silt.emission; e.enabled = u; if (was != u) { was = u; if (!u) silt.Clear(); } float drop = Mathf.Min(0, River.I.level - 6.2f - P.Eye.y); silt.transform.position = P.Eye + Vector3.up * drop + P.cam.transform.forward * 5; if (!u) return; bub.transform.position = P.Eye + P.Fwd * 1.0f - Vector3.up * .5f; if (P.Bite > .9f || P.Dart > .37f || Random.value < Time.deltaTime * .35f) bub.Emit(P.Dart > .37f ? 2 : 3); }
    }
}
