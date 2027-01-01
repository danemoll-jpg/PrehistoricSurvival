using UnityEngine;

namespace Prehistoric
{
    // The smell of the whales, drifting through the water as thin pale threads. You always sense a little of it; when you smell for it, you see it far off.
    public sealed class Scent : MonoBehaviour
    {
        public static Scent I { get; private set; } public Material soft; ParticleSystem p; float want; public bool On; public float Strong; void Awake() => I = this;
        void Start() { var o = new GameObject("Scent"); o.transform.SetParent(transform); p = o.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = o.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .9f; r.lengthScale = 2; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 900; m.startSpeed = 0; m.playOnAwake = false; var e = p.emission; e.enabled = false; var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) }); c.color = g; }
        void Update()
        {
            var P = Fluke.I; var L = MegaLand.I; if (!On || !P || !L || !p) return; Strong = Mathf.Max(0, Strong - Time.deltaTime); float s = Mathf.Clamp01(Strong), t = L.Along(P.Eye, out _); want += Time.deltaTime * Mathf.Lerp(45, 130, s);
            while (want > 1) { want--; float u = Mathf.Clamp01(t + Random.Range(-.03f, s > 0 ? .24f : .13f)); Vector3 a = L.On(u), b = L.On(u - .02f) - a; float w = Time.time * .3f + u * 40; a += new Vector3(Mathf.Sin(w) * 9, Mathf.Sin(w * 1.7f) * 7, Mathf.Cos(w * 1.3f) * 9) + Random.insideUnitSphere * 6; p.Emit(new ParticleSystem.EmitParams { position = a, velocity = b.normalized * Random.Range(5f, 11), startSize = Random.Range(.7f, 1.8f), startColor = Color.Lerp(new Color(.95f, .62f, .45f, .34f), new Color(1, .70f, .42f, .8f), s), startLifetime = 3.6f }, 1); }
        }
    }
}
