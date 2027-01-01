using UnityEngine;

namespace Prehistoric
{
    // What only the land of the Inostrancevia chapter has (the Karoo in South Africa, about 252 million years ago): where the herd feeds, the two waterholes, the shade of the trees that are still alive, and the dead ones that will fall.
    public sealed class GorgonLand : MonoBehaviour
    {
        public static GorgonLand I { get; private set; } public Vector3 den, denLook, bad, last, lastShore, lee, leeLook, hole; public Vector3[] graze; public Vector4[] crowns; /* the middle of each living crown, and how wide it is */ public Transform[] snags;
        void Awake() => I = this; void OnEnable() => I = this;
        /// <summary>Where the shadow of this crown lies just now.</summary>
        public Vector3 ShadeAt(int i) { Vector3 c = crowns[i], f = Daylight.I.sun.transform.forward; float y = ValleyLand.Y(c.x, c.z); Vector3 p = c + f * ((c.y - y) / Mathf.Max(.2f, -f.y)); return ValleyLand.On(p); }
        /// <summary>0..1: how well you stand in the shade.</summary>
        public float Shade(Vector3 p) { float s = 0; for (int i = 0; i < crowns.Length; i++) { Vector3 q = ShadeAt(i) - p; q.y = 0; s = Mathf.Max(s, Mathf.Clamp01((crowns[i].w * 1.1f - q.magnitude) / 6)); } return s; }
    }
}
