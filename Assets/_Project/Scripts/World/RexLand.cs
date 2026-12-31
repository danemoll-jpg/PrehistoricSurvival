using UnityEngine;

namespace Prehistoric
{
    // What only the land of the T. rex chapter has (Hell Creek, 66 million years ago): where the woods hide you, the nest, the herd's places, the drinking place and who stands there.
    // 1 unit is 30 cm here, so that a T. rex fits into a land of the usual size. Trunks and ferns are in ValleyLand, the shape of the ground in River, as in the valley.
    public sealed class RexLand : MonoBehaviour
    {
        public static RexLand I { get; private set; } public Vector3 nest, nestLook, drink, drinkLook, ambush, rivalFrom, bull; public Vector3[] graze, bullWalk; public float[] wood; public int nx, nz; public float x0, z0, cell;
        void Awake() => I = this; void OnEnable() => I = this;
        /// <summary>0..1: how thick the wood stands here.</summary>
        public float Wood(Vector3 p) { float u = Mathf.Clamp((p.x - x0) / cell, 0, nx - 1.001f), v = Mathf.Clamp((p.z - z0) / cell, 0, nz - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = i + j * nx; return Mathf.Lerp(Mathf.Lerp(wood[k], wood[k + 1], u), Mathf.Lerp(wood[k + nx], wood[k + nx + 1], u), v); }
        /// <summary>0..1: how well somebody big is hidden here from somebody there.</summary>
        public float Hidden(Vector3 p, Vector3 from) { Vector3 d = from - p; d.y = 0; float m = d.magnitude; d /= Mathf.Max(m, .1f); float s = Wood(p); for (int i = 1; i < 4; i++) s = Mathf.Max(s, .9f * Wood(p + d * Mathf.Min(i * 16, m * .7f))); return Mathf.Clamp01(s * 1.25f); }
    }
}
