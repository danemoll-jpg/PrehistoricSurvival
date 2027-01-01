using UnityEngine;

namespace Prehistoric
{
    // Mud in the water: the trilobite's cloud, and the great slide. Also turns the water brown where you are inside it.
    public sealed class DawnAir : MonoBehaviour
    {
        public static DawnAir I { get; private set; } public Material soft; ParticleSystem mud, wall; public float Brown; float murk; Vector3 tint; readonly Color C = new Color(.60f, .54f, .43f); void Awake() => I = this;
        void Start() { murk = River.I.murk; tint = River.I.tint; mud = Make("Mud", 500, .9f); wall = Make("Slide", 1400, .5f); }
        ParticleSystem Make(string n, int max, float drag) { var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sortMode = ParticleSystemSortMode.Distance; r.maxParticleSize = 4; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0; var e = p.emission; e.enabled = false; var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .35f, 1, 1.5f)); var c = p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(.7f, .5f), new GradientAlphaKey(0, 1) }); c.color = gr; var v = p.limitVelocityOverLifetime; v.enabled = true; v.drag = drag; v.limit = 999; var o = p.noise; o.enabled = true; o.strength = 1.2f; o.frequency = .06f; var ro = p.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-.4f, .4f); p.Play(); return p; }
        void Emit(ParticleSystem p, Vector3 at, Vector3 v, float size, float al, float life, float k = 1) { var e = new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, rotation = Random.Range(0, 360f) }; var c = C * (k * Random.Range(.8f, 1.15f)); c.a = al; e.startColor = c; p.Emit(e, 1); }
        public void Mud(Vector3 p, float size, float al, float life) { if (mud) Emit(mud, p, Vector3.up * Random.Range(1.2f, 3.2f) + Random.insideUnitSphere * 1.6f, size, al, life); } public void Clear() { if (mud) mud.Clear(); if (wall) wall.Clear(); Brown = 0; }
        /// <summary>The front of the slide, rolling towards +z.</summary>
        public void Front(float z, float x, float high, float speed, float dt) { if (!wall) return; int n = Mathf.Min(20, Mathf.CeilToInt(dt * 320)); for (int i = 0; i < n; i++) { float u = Random.value; var p = new Vector3(x + Random.Range(-230f, 230f), 0, z - Random.Range(0, 34f) - u * 22); p = DawnLand.On(p, u * u * high); Emit(wall, p, new Vector3(Random.Range(-5f, 5f), 5 * (1 - u) + 2, speed * Random.Range(.7f, 1.1f)), Random.Range(20, 46f), .62f, Random.Range(2.4f, 3.8f), .85f); } }
        void LateUpdate() { var R = River.I; if (!R) return; float b = Mathf.Clamp01(Brown); R.murk = Mathf.Lerp(murk, .11f, b * b); R.tint = Vector3.Lerp(tint, new Vector3(.31f, .27f, .19f), b); }
    }
}
