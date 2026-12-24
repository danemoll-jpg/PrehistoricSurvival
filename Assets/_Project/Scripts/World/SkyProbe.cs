using UnityEngine;

namespace Prehistoric
{
    // How much sky a moving thing can see, so it is dark in the hollow and bright on the limb like everything round it.
    public sealed class SkyProbe : MonoBehaviour
    {
        public float up = .5f, now = 1; Renderer[] rs; Material[][] ms; float want = 1; int k = 0; float hits; static readonly int Vis = Shader.PropertyToID("_Vis"); int skip;
        void Start() { rs = GetComponentsInChildren<Renderer>(true); ms = System.Array.ConvertAll(rs, r => r.materials); for (int i = 0; i < 12; i++) Ray(); now = want; Set(); skip = Random.Range(0, 4); }
        void Ray() { float a = k * 2.39996f, y = .15f + .85f * ((k * 5 % 12) / 12f), r = Mathf.Sqrt(1 - y * y); hits += Physics.Raycast(transform.position + Vector3.up * up, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), 45, ~(1 << 2), QueryTriggerInteraction.Ignore) ? 0 : 1; if (++k == 12) { want = Mathf.Lerp(.06f, 1, hits / 9f); k = 0; hits = 0; } }
        void Update() { if ((Time.frameCount + skip) % 4 != 0) return; Ray(); float b = Mathf.Lerp(now, want, .12f); if (Mathf.Abs(b - now) > .002f) { now = b; Set(); } }
        void Set() { foreach (var a in ms) foreach (var m in a) if (m) m.SetFloat(Vis, now); }
    }
}
