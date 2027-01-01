using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    /// <summary>Grass under deep snow: lumps that are pushed aside one sweep of the tusks at a time.</summary>
    public sealed class SnowPatch : MonoBehaviour
    {
        public Transform[] lumps; public GameObject grass; float[] left, now; Vector3[] at, size; public Vector3 At => transform.position; public bool Clear => left != null && left.All(x => x <= 0);
        void Awake() { left = lumps.Select(_ => 1f).ToArray(); now = lumps.Select(_ => 1f).ToArray(); at = lumps.Select(l => l.localPosition).ToArray(); size = lumps.Select(l => l.localScale).ToArray(); }
        public void Set(bool clear) { if (left == null) Awake(); for (int i = 0; i < left.Length; i++) { left[i] = now[i] = clear ? 0 : 1; lumps[i].localPosition = at[i]; } Show(); }
        /// <summary>A sweep here: takes the two or three nearest lumps. False when nothing was in reach.</summary>
        public bool Sweep(Vector3 p, Vector3 f) { if (Clear || Heavy.Far(p, At) > 24) return false; foreach (int i in Enumerable.Range(0, left.Length).Where(i => left[i] > 0).OrderBy(i => Heavy.Far(lumps[i].position, p)).Take(2)) { left[i] = 0; lumps[i].position += Vector3.Cross(Vector3.up, f) * (i % 2 == 0 ? 1.5f : -1.5f); IceAir.I.Snow(lumps[i].position + Vector3.up * 2, 14); } return true; }
        void Show() { for (int i = 0; i < left.Length; i++) { bool on = now[i] > .02f; if (lumps[i].gameObject.activeSelf != on) lumps[i].gameObject.SetActive(on); if (on) lumps[i].localScale = Vector3.Scale(size[i], new Vector3(.7f + .3f * now[i], now[i], .7f + .3f * now[i])); } }
        void Update() { bool any = false; for (int i = 0; i < left.Length; i++) if (now[i] != left[i]) { now[i] = Mathf.MoveTowards(now[i], left[i], Time.deltaTime * 2.6f); any = true; } if (any) Show(); }
    }
}
