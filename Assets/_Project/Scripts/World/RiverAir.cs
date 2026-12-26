using UnityEngine;

namespace Prehistoric
{
    // Small things floating round you: specks and silt under water, bubbles when you breathe out, and dust over the banks.
    public sealed class RiverAir : MonoBehaviour
    {
        public Material soft; ParticleSystem silt, bub; bool was; /// <summary>1 for a river; more for the open sea: coarser specks over a wider room, pale.</summary>
        public float wide = 1;
        ParticleSystem Make(string n, Vector3 box, int max) { var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; return p; }
        void Start()
        {
            silt = Make("Silt", new Vector3(26, 12, 26), 700); var m = silt.main; m.startLifetime = 7; m.startSize = new ParticleSystem.MinMaxCurve(.012f, .05f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.55f, .55f, .30f, .5f), new Color(.80f, .75f, .50f, .28f)); var e = silt.emission; e.rateOverTime = 90; var n = silt.noise; n.enabled = true; n.frequency = .2f; n.strength = .35f; if (wide > 1) { var sh = silt.shape; sh.scale = new Vector3(26, 16, 26) * wide; m.startSize = new ParticleSystem.MinMaxCurve(.03f, .13f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.70f, .85f, .88f, .42f), new Color(.85f, .95f, .95f, .2f)); m.maxParticles = 1100; m.startLifetime = 5; e.rateOverTime = 210; } silt.Play();
            bub = Make("Bubbles", new Vector3(.3f, .1f, .3f), 80); m = bub.main; m.startLifetime = 2.2f; m.startSize = new ParticleSystem.MinMaxCurve(.03f, .11f); m.startColor = new Color(.85f, .92f, .85f, .55f); e = bub.emission; e.rateOverTime = 0; var v = bub.velocityOverLifetime; v.enabled = true; v.y = new ParticleSystem.MinMaxCurve(2.6f, 4.2f); v.x = v.z = new ParticleSystem.MinMaxCurve(-.3f, .3f); bub.Play();
        }
        void LateUpdate()
        {
            if (!Diver.Here || !silt) return; bool u = Diver.Under; Vector3 eye = Diver.Eye; var e = silt.emission; e.enabled = u; if (was != u) { was = u; if (!u) silt.Clear(); } float drop = Mathf.Min(0, River.I.level - (wide > 1 ? 8.2f * wide : 6.2f) - eye.y); silt.transform.position = eye + Vector3.up * drop + Diver.Cam.transform.forward * (5 * wide); if (!u) return; bub.transform.position = eye + Diver.Fwd * 1.0f - Vector3.up * .5f; if (Diver.Puff || Random.value < Time.deltaTime * .35f) bub.Emit(3); }
    }
}
