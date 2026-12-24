using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // The player's own forepaws: the arms of the mammal model, cut free of the body, reaching out in front of the eyes and stepping with the stride.
    public sealed class Paws : MonoBehaviour
    {
        public Climber who; public SkinnedMeshRenderer skin; public Shader fur; public float size = 1.2f; public GameObject held;
        readonly Transform[] a = new Transform[2], b = new Transform[2], c = new Transform[2]; readonly Quaternion[] ra = new Quaternion[2], rb = new Quaternion[2], rc = new Quaternion[2]; readonly Vector3[] hand = new Vector3[2]; readonly Vector3[] norm = { Vector3.up, Vector3.up }; float l1, l2; float eat; Vector3 eyeWas; int mask = ~(1 << 2); bool init;
        public void EatNow() => eat = 1;

        void Start()
        {
            var t = new Dictionary<string, Transform>(); foreach (var x in GetComponentsInChildren<Transform>()) t[x.name] = x; int k = 0;
            foreach (var s in new[] { ".L", ".R" }) { a[k] = t["armU" + s]; b[k] = t["armL" + s]; c[k] = t["hand" + s]; ra[k] = Quaternion.Inverse(transform.rotation) * a[k].rotation; rb[k] = Quaternion.Inverse(transform.rotation) * b[k].rotation; rc[k] = Quaternion.Inverse(transform.rotation) * c[k].rotation; k++; }
            for (int i = 0; i < 2; i++) { a[i].SetParent(transform, true); a[i].localScale *= size; } l1 = Vector3.Distance(a[0].position, b[0].position); l2 = Vector3.Distance(b[0].position, c[0].position);
            skin.sharedMesh = Cut(skin.sharedMesh, skin.bones); skin.updateWhenOffscreen = true; Fur.Dress(skin, fur, 26, .024f, 420); foreach (var r in GetComponentsInChildren<Renderer>()) if (r != skin) r.enabled = false; gameObject.AddComponent<SkyProbe>().up = .7f; init = true;
        }
        public static Mesh Cut(Mesh m, Transform[] bones)
        {
            var o = Instantiate(m); var w = m.boneWeights; var keep = new bool[w.Length]; for (int i = 0; i < w.Length; i++) { float s = 0; void A(int b, float v) { if (bones[b].name.StartsWith("arm") || bones[b].name.StartsWith("hand")) s += v; } A(w[i].boneIndex0, w[i].weight0); A(w[i].boneIndex1, w[i].weight1); A(w[i].boneIndex2, w[i].weight2); A(w[i].boneIndex3, w[i].weight3); keep[i] = s > .5f; }
            // only arm bones may move what is left
            for (int i = 0; i < w.Length; i++) if (keep[i]) { var q = w[i]; float t = 0; float F(int b, float v) { bool arm = bones[b].name.StartsWith("arm") || bones[b].name.StartsWith("hand"); t += arm ? v : 0; return arm ? v : 0; } q.weight0 = F(q.boneIndex0, q.weight0); q.weight1 = F(q.boneIndex1, q.weight1); q.weight2 = F(q.boneIndex2, q.weight2); q.weight3 = F(q.boneIndex3, q.weight3); q.weight0 /= t; q.weight1 /= t; q.weight2 /= t; q.weight3 /= t; w[i] = q; }
            var tr = m.triangles; var n = new List<int>(); for (int i = 0; i < tr.Length; i += 3) if (keep[tr[i]] && keep[tr[i + 1]] && keep[tr[i + 2]]) { n.Add(tr[i]); n.Add(tr[i + 1]); n.Add(tr[i + 2]); } o.boneWeights = w; o.triangles = n.ToArray(); return o;
        }
        void LateUpdate()
        {
            if (!init || !who) return; float dt = Time.deltaTime; Vector3 moved = who.Eye - eyeWas; eyeWas = who.Eye; if (!who.Grounded) { hand[0] += moved; hand[1] += moved; } var cam = who.cam.transform; Vector3 up = Vector3.Slerp(who.Up, cam.up, .25f).normalized, f = Vector3.ProjectOnPlane(who.Fwd, up).normalized, r = Vector3.Cross(up, f); eat = Mathf.MoveTowards(eat, 0, dt * .75f);
            float go = Mathf.Clamp01(who.Speed / 5), half = who.Running ? .62f : .34f; if (held) held.SetActive(eat > .25f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1, ph = Mathf.Repeat(who.Stride + (who.Running ? i * .14f : i * .5f), 1), duty = .58f; Vector3 home = who.transform.position + f * 1.08f + r * (s * .21f); float raise = 0, x = 0; Vector3 n = who.Up, at;
                if (who.Grounded)
                {
                    if (go > .05f) { if (ph < duty) x = Mathf.Lerp(half, -half, ph / duty); else { float u = (ph - duty) / (1 - duty); x = Mathf.Lerp(-half, half, Mathf.SmoothStep(0, 1, u)); raise = Mathf.Sin(u * Mathf.PI); } }
                    at = home + f * (x * go * .8f); if (Physics.Raycast(at + up * .9f, -up, out var h, 1.9f, mask, QueryTriggerInteraction.Ignore)) { at = h.point; n = h.normal; } at += up * (raise * .22f * go + .085f);
                }
                else at = who.Eye + cam.forward * 1.0f + r * (s * .24f) - cam.up * .42f;
                if (eat > 0) { float e = Mathf.Sin(Mathf.Clamp01(eat * 1.6f) * Mathf.PI * .5f); at = Vector3.Lerp(at, who.Eye + cam.forward * .62f - cam.up * (.30f + Mathf.Sin(Time.time * 22) * .012f) + r * (s * .10f), e); n = Vector3.Slerp(n, (r * -s + up * .2f).normalized, e); }
                hand[i] = dt <= 0 || (hand[i] - at).sqrMagnitude > 9 ? at : Vector3.Lerp(hand[i], at, 1 - Mathf.Exp(-dt * (who.Grounded ? 42 : 14))); norm[i] = Vector3.Slerp(norm[i], n, 1 - Mathf.Exp(-dt * 16)).normalized;
                Vector3 sh = cam.position - cam.up * .44f - cam.forward * .26f + r * (s * .22f) /* always just out of sight below the eyes */, d = hand[i] - sh; float D = Mathf.Clamp(d.magnitude, .1f, 10); d /= D; float k = Mathf.Max(1, D / ((l1 + l2) * .97f)), L1 = l1 * k, L2 = l2 * k, cs = Mathf.Clamp((L1 * L1 + D * D - L2 * L2) / (2 * L1 * D), -1, 1); // a long reach stretches a little, unseen
                Vector3 el = sh + d * (cs * L1) + Vector3.ProjectOnPlane(-up + r * (s * .35f), d).normalized * (Mathf.Sqrt(1 - cs * cs) * L1); var baseRot = Quaternion.LookRotation(f, up); a[i].position = sh; a[i].rotation = baseRot * ra[i]; b[i].rotation = baseRot * rb[i];
                a[i].rotation = Quaternion.FromToRotation(b[i].position - a[i].position, el - sh) * a[i].rotation; b[i].position = el; b[i].rotation = Quaternion.FromToRotation(c[i].position - b[i].position, hand[i] - el) * b[i].rotation; c[i].position = hand[i];
                c[i].rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(f + r * (s * .12f), norm[i]), norm[i]) * Quaternion.AngleAxis(raise * go * 38, Vector3.right) * rc[i];
            }
            if (held) held.transform.position = (hand[0] + hand[1]) * .5f + cam.forward * .05f;
        }
    }
    public static class Fur
    {
        public static void Dress(SkinnedMeshRenderer r, Shader s, int layers, float len, float strands)
        {
            var m = r.sharedMesh; if (m.colors32.Length == 0) { m = Object.Instantiate(m); Mark(m, r.bones); r.sharedMesh = m; } var src = r.sharedMaterial; var a = new Material[layers];
            for (int i = 0; i < layers; i++) { a[i] = new Material(s); a[i].SetTexture("_MainTex", src.GetTexture("_MainTex")); a[i].SetColor("_Tint", src.GetColor("_Tint")); a[i].SetFloat("_Shell", i / (float)(layers - 1)); a[i].SetFloat("_Len", len); a[i].SetFloat("_Dens", strands); a[i].renderQueue = 2450 + i; } r.materials = a;
        }
        static void Mark(Mesh m, Transform[] bones)
        {   // bare: toes, nose tip, ears are short
            var v = m.vertices; var w = m.boneWeights; var c = new Color[v.Length]; var bp = m.bindposes; for (int i = 0; i < v.Length; i++) { string n = bones[w[i].boneIndex0].name; float f = 1; Vector3 l = bp[w[i].boneIndex0].MultiplyPoint3x4(v[i]); if (n.StartsWith("hand") || n.StartsWith("foot")) f = Mathf.Clamp01(1 - Mathf.Abs(l.y) * 12f / Mathf.Max(.01f, m.bounds.size.z)) * w[i].weight0 * .75f + (1 - w[i].weight0) * .8f; else if (n == "head") f = .4f; else if (n.StartsWith("tail")) f = .45f; c[i] = new Color(f, 0, 0, 1); } m.colors = c;
        }
    }
}
