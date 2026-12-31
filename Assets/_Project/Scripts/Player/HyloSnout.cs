using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    /// <summary>Your own body under your eyes: the head is set exactly where you look from, so you see your snout, your claws and, when you look back, your tail, as long as you have one.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class HyloSnout : MonoBehaviour
    {
        public static readonly Vector3 Seat = new Vector3(0, .50f, .66f); /* just over the brow, in the model's own measure */ public Scurrier who; public float back; /* how far the model has been moved back so that the head comes under the eyes */ Transform head, model; Quaternion rest; Vector3 seat; bool init; Transform cut; float grown = 1; public bool Tail { get => grown > .5f; }
        void Start() { var a = GetComponent<Animal>(); head = a.Bone("head"); cut = a.Bone("tail2"); model = transform.GetChild(0); rest = Quaternion.Inverse(transform.rotation) * head.rotation; seat = Quaternion.Inverse(transform.rotation) * (transform.TransformPoint(Seat - Vector3.forward * back) - head.position); init = true; }
        public void SetTail(float g) { grown = g; if (cut) cut.localScale = Vector3.one * Mathf.Max(g, .02f); }
        void LateUpdate() { if (!init || Time.deltaTime <= 0) return; var c = who.cam.transform; float p = Mathf.Clamp(who.Pitch, -40, 45); var q = Quaternion.LookRotation(who.Fwd, transform.up) * Quaternion.Euler(p, 0, 0); head.rotation = q * rest; model.position += c.position - (head.position + q * seat); }
        /// <summary>The tail that stays behind: it goes on wriggling by itself.</summary>
        public LooseTail Drop()
        {
            var g = Instantiate(model.gameObject); g.name = "Loose tail"; g.transform.SetPositionAndRotation(model.position, model.rotation); g.transform.localScale = model.lossyScale; var r = g.GetComponentInChildren<SkinnedMeshRenderer>(); r.gameObject.layer = 0; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; var m = r.sharedMesh; var o = Instantiate(m); var w = m.boneWeights; bool T(int b) => r.bones[b].name is "tail2" or "tail3" or "tail4"; var keep = new bool[w.Length]; for (int i = 0; i < w.Length; i++) keep[i] = T(w[i].boneIndex0) && w[i].weight0 > .4f; var tr = m.triangles; var n = new List<int>(); for (int i = 0; i < tr.Length; i += 3) if (keep[tr[i]] && keep[tr[i + 1]] && keep[tr[i + 2]]) { n.Add(tr[i]); n.Add(tr[i + 1]); n.Add(tr[i + 2]); } o.triangles = n.ToArray(); r.sharedMesh = o; foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name == "tail2") t.localScale = Vector3.one; SetTail(0); return g.AddComponent<LooseTail>();
        }
    }
}
