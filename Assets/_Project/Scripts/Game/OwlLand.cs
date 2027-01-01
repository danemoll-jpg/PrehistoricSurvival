using UnityEngine;

namespace Prehistoric
{
    // The owl's hunting ground: a tall forest with open glades, a pond, a nest high in a hollow tree, and every limb an owl can land on.
    public sealed class OwlLand : MonoBehaviour
    {
        public static OwlLand I { get; private set; } public PerchData perches; public Vector3 nest /* the floor of the hollow */, trunk /* the foot of its tree */; public int porch; public int[] way /* pairs: where you land, where the young one lands, from the nest to the glade */; public Vector3[] holes, glades /* y = how wide */, trunks; public Vector4[] cover; public Transform surface; public float level = -1.6f, half = 420;
        void Awake() => I = this; void OnEnable() => I = this; void OnDisable() => Shader.SetGlobalVector("_PsWater", Vector4.zero); void Update() => Apply();
        public void Apply() { if (surface) surface.position = new Vector3(0, level, 0); Shader.SetGlobalVector("_PsWater", new Vector4(level, .10f, .2f, 1)); Shader.SetGlobalVector("_PsMurk", new Vector4(.06f, .10f, .07f, .16f)); }
        static readonly RaycastHit[] hit = new RaycastHit[24];
        /// <summary>The forest floor, whatever stands on it.</summary>
        public static float Y(float x, float z) { int n = Physics.RaycastNonAlloc(new Vector3(x, 60, z), Vector3.down, hit, 120, ~(1 << 2), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (hit[i].collider.name.StartsWith("Ground")) return hit[i].point.y; return 0; }
        public static Vector3 On(Vector3 p) => new Vector3(p.x, Y(p.x, p.z), p.z);
    }
}
