using UnityEngine;

namespace Prehistoric
{
    // The dry land after the great dying: where the waterholes, the den and the stones are, how high the water stands, and how green it is.
    public sealed class DryLand : MonoBehaviour
    {
        public static DryLand I { get; private set; } public Transform surface; public GameObject lush, dead; public Vector3[] holes; public float[] holeR; public Vector3 den, high; public Vector3[] hard; /* x, z, radius of whatever cannot be walked through */ public float level = -5, green, damp, clear = 1; readonly Vector4[] rings = new Vector4[10]; int ring; static readonly int Rings = Shader.PropertyToID("_PsRings");
        static readonly float[] Fall = { -5f, -5.7f, -6.7f, -7.7f, -8.3f, -8.6f };
        public static float LevelAt(float days) { int i = Mathf.Clamp((int)days, 0, Fall.Length - 2); return Mathf.Lerp(Fall[i], Fall[i + 1], Mathf.Clamp01(days - i)); }
        void Awake() => I = this; void OnEnable() => I = this; void OnDisable() => Shader.SetGlobalVector("_PsWater", Vector4.zero);
        void Update() { for (int i = 0; i < 10; i++) if (rings[i].w > 0) { rings[i].z += Time.deltaTime; if (rings[i].z > 4) rings[i].w = 0; } Apply(); }
        public void Apply()
        {
            if (surface) surface.position = new Vector3(0, level, 0); var e = GetComponent<Earth>(); if (e) e.level = level; if (lush && lush.activeSelf != green > .5f) lush.SetActive(green > .5f); if (dead && dead.activeSelf == green > .5f) dead.SetActive(green <= .5f); float day = Daylight.I ? Mathf.InverseLerp(5.4f, 7.5f, Daylight.I.hour) * Mathf.InverseLerp(20.2f, 18, Daylight.I.hour) : 1;
            Shader.SetGlobalVector("_PsWater", new Vector4(level, .10f, 1.4f * day, 1)); Shader.SetGlobalVector("_PsMurk", new Vector4(.42f, .29f, .15f, .16f / clear)); Shader.SetGlobalVector("_PsGrown", new Vector4(green, damp, 0, 0)); Shader.SetGlobalVectorArray(Rings, rings);
        }
        public void Ring(Vector3 p, float k) { rings[ring] = new Vector4(p.x, p.z, 0, k); ring = (ring + 1) % 10; }
        /// <summary>The waterhole nearest to a place that still holds water, or -1.</summary>
        public int Hole(Vector3 p) { int b = -1; float bd = 1e9f; for (int i = 0; i < holes.Length; i++) { if (holes[i].y > level - .3f) continue; float d = (holes[i] - p).sqrMagnitude; if (d < bd) { bd = d; b = i; } } return b; }
    }
}
