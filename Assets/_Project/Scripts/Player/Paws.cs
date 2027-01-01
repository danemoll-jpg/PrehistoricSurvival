using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // The player's own forepaws: the arms of the mammal model, cut free of the body, reaching out in front of the eyes and stepping with the stride.
    public sealed class Paws : MonoBehaviour
    {
        public Climber who; public Digger digger; public Wader wader; public float big = 1, strands = 420; public SkinnedMeshRenderer skin; public Shader fur; public float size = 1.2f, trim; /* more than 0: skin further from the arm than this part of its length is cut away (the glider) */ public GameObject held;
        readonly Transform[] a = new Transform[2], b = new Transform[2], c = new Transform[2]; readonly Quaternion[] ra = new Quaternion[2], rb = new Quaternion[2], rc = new Quaternion[2]; readonly Vector3[] hand = new Vector3[2]; readonly Vector3[] norm = { Vector3.up, Vector3.up }; readonly Transform[] fin = new Transform[2], thu = new Transform[2]; readonly Quaternion[] rf = new Quaternion[2], rt = new Quaternion[2]; readonly float[] curl = new float[2]; float l1, l2; float eat; Vector3 eyeWas; int mask = ~(1 << 2); bool init;
        public void EatNow() => eat = 1;
        float snatch; Vector3 snatchAt; /// <summary>One hand shoots out to a place, and both bring it to the mouth.</summary>
        public void Snatch(Vector3 at) { snatch = 1; snatchAt = at; eat = 0; }

        void Start()
        {
            var t = new Dictionary<string, Transform>(); foreach (var x in GetComponentsInChildren<Transform>()) t[x.name] = x; int k = 0;
            foreach (var s in new[] { ".L", ".R" }) { a[k] = t["armU" + s]; b[k] = t["armL" + s]; c[k] = t["hand" + s]; ra[k] = Quaternion.Inverse(transform.rotation) * a[k].rotation; rb[k] = Quaternion.Inverse(transform.rotation) * b[k].rotation; rc[k] = Quaternion.Inverse(transform.rotation) * c[k].rotation; if (t.TryGetValue("fingers" + s, out fin[k])) rf[k] = fin[k].localRotation; if (t.TryGetValue("thumb" + s, out thu[k])) rt[k] = thu[k].localRotation; k++; }
            for (int i = 0; i < 2; i++) { a[i].SetParent(transform, true); a[i].localScale *= size; } l1 = Vector3.Distance(a[0].position, b[0].position); l2 = Vector3.Distance(b[0].position, c[0].position);
            skin.sharedMesh = Cut(skin.sharedMesh, skin.bones, trim); skin.updateWhenOffscreen = true; if (fur) Fur.Dress(skin, fur, 26, (big > 1 ? .021f : .024f) * big, strands); foreach (var r in GetComponentsInChildren<Renderer>()) if (r != skin) r.enabled = false; gameObject.AddComponent<SkyProbe>().up = .7f; init = true;
        }
        public static Mesh Cut(Mesh m, Transform[] bones, float trim = 0)
        {
            var o = Instantiate(m); var w = m.boneWeights; var keep = new bool[w.Length]; for (int i = 0; i < w.Length; i++) { float s = 0; void A(int b, float v) { if (bones[b].name.StartsWith("arm") || bones[b].name.StartsWith("hand") || bones[b].name.StartsWith("fingers") || bones[b].name.StartsWith("thumb")) s += v; } A(w[i].boneIndex0, w[i].weight0); A(w[i].boneIndex1, w[i].weight1); A(w[i].boneIndex2, w[i].weight2); A(w[i].boneIndex3, w[i].weight3); keep[i] = s > .5f; }
            if (trim > 0)
            {   // loose skin is drawn in to the arm, so that the arm stays round; the hand keeps its shape
                var at = new Dictionary<string, Vector3>(); var bp = m.bindposes; for (int i = 0; i < bones.Length; i++) at[bones[i].name] = bp[i].inverse.MultiplyPoint3x4(Vector3.zero); var v = m.vertices;
                for (int i = 0; i < v.Length; i++) if (keep[i]) { float best = 1e9f; Vector3 on = v[i]; float max = 1; bool hand = false; foreach (var e in new[] { ".L", ".R" }) { Vector3 a = at["armU" + e], b = at["armL" + e], c = at["hand" + e]; float l = (a - b).magnitude + (b - c).magnitude; void Near(Vector3 p, Vector3 q, float r0, float r1) { float t = Mathf.Clamp01(Vector3.Dot(v[i] - p, q - p) / (q - p).sqrMagnitude); Vector3 o2 = p + (q - p) * t; float d = (v[i] - o2).magnitude; if (d < best) { best = d; on = o2; max = Mathf.Lerp(r0, r1, t) * l; } } Near(a, b, trim * 1.5f, trim); Near(b, c, trim, trim * .6f); hand |= Vector3.Dot(v[i] - c, (c - b).normalized) > -.02f * l && (v[i] - c).magnitude < .5f * l; } if (!hand && best > max) v[i] = on + (v[i] - on) / best * max; } o.vertices = v; o.RecalculateNormals();
            }
            // only arm bones may move what is left
            for (int i = 0; i < w.Length; i++) if (keep[i]) { var q = w[i]; float t = 0; float F(int b, float v) { bool arm = bones[b].name.StartsWith("arm") || bones[b].name.StartsWith("hand") || bones[b].name.StartsWith("fingers") || bones[b].name.StartsWith("thumb"); t += arm ? v : 0; return arm ? v : 0; } q.weight0 = F(q.boneIndex0, q.weight0); q.weight1 = F(q.boneIndex1, q.weight1); q.weight2 = F(q.boneIndex2, q.weight2); q.weight3 = F(q.boneIndex3, q.weight3); q.weight0 /= t; q.weight1 /= t; q.weight2 /= t; q.weight3 /= t; w[i] = q; }
            var tr = m.triangles; var n = new List<int>(); for (int i = 0; i < tr.Length; i += 3) if (keep[tr[i]] && keep[tr[i + 1]] && keep[tr[i + 2]]) { n.Add(tr[i]); n.Add(tr[i + 1]); n.Add(tr[i + 2]); } o.boneWeights = w; o.triangles = n.ToArray(); return o;
        }
        void LateUpdate()
        {
            IWalker w = wader ? wader : digger ? digger : (IWalker)who; if (!init || w == null || !w.Cam) return; float dt = Time.deltaTime; Vector3 moved = w.Eye - eyeWas; eyeWas = w.Eye; if (!w.Grounded) { hand[0] += moved; hand[1] += moved; } var cam = w.Cam.transform; Vector3 up = Vector3.Slerp(w.Up, cam.up, .25f).normalized, f = Vector3.ProjectOnPlane(w.Fwd, up).normalized, r = Vector3.Cross(up, f); eat = Mathf.MoveTowards(eat, 0, dt * .75f); if (snatch > 0 && (snatch -= dt * 4.5f) <= 0) eat = .8f;
            float go = Mathf.Clamp01(w.Speed / 5), half = (w.Running ? .62f : .34f) * big; if (held) held.SetActive(eat > .25f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1, ph = Mathf.Repeat(w.Stride + (w.Running ? i * .14f : i * .5f), 1), duty = .58f; Vector3 home = w.Feet + f * (1.08f * big) + r * (s * .21f * big); float raise = 0, x = 0; Vector3 n = w.Up, at;
                if (w.Grounded)
                {
                    if (go > .05f) { if (ph < duty) x = Mathf.Lerp(half, -half, ph / duty); else { float u = (ph - duty) / (1 - duty); x = Mathf.Lerp(-half, half, Mathf.SmoothStep(0, 1, u)); raise = Mathf.Sin(u * Mathf.PI); } }
                    at = home + f * (x * go * .8f); if (Physics.Raycast(at + up * (.9f * big), -up, out var h, 1.9f * big, mask, QueryTriggerInteraction.Ignore)) { at = h.point; n = h.normal; } at += up * ((raise * .22f * go + .085f) * big);
                }
                else at = w.Eye + cam.forward * big + r * (s * .24f * big) - cam.up * (.42f * big);
                float grab = 0; if (who is Ape ape)
                {   // the ape's hands: on what they hold, or reaching for it
                    var h = ape.hand[i]; if (h.on) { n = Vector3.Slerp(h.N, -cam.forward, .25f).normalized; at = h.P + n * .35f; grab = 1; raise = 0; } else if (h.wants) { at = w.Eye + cam.forward * (big * 1.35f) + r * (s * .16f * big) - cam.up * (.12f * big); n = -cam.forward; grab = .25f; raise = 0; }
                }
                curl[i] = Mathf.MoveTowards(curl[i], grab, dt * 7);
                if (w.Claw > 0)
                {   // digging: one paw reaches out and tears down while the other swings back
                    float q = w.Claw * Mathf.PI * 2 + i * Mathf.PI; at = w.Eye + cam.forward * (big * (1.02f + .22f * Mathf.Cos(q))) + r * (s * big * (.26f + .05f * Mathf.Sin(q))) + cam.up * (big * (-.30f + .24f * Mathf.Sin(q))); n = Vector3.Slerp(cam.up, -cam.forward, .35f + .35f * Mathf.Sin(q)); raise = .5f + .5f * Mathf.Sin(q);
                }
                if (snatch > 0 && i == 1) { float e = Mathf.Sin(Mathf.Clamp01(1 - snatch) * Mathf.PI * .8f + .4f); at = Vector3.Lerp(at, Vector3.MoveTowards(w.Eye, snatchAt, 1.9f * big), e); n = Vector3.Slerp(n, -cam.forward, e * .6f); }
                if (eat > 0) { float e = Mathf.Sin(Mathf.Clamp01(eat * 1.6f) * Mathf.PI * .5f); at = Vector3.Lerp(at, w.Eye + cam.forward * (.62f * big) - cam.up * ((.30f + Mathf.Sin(Time.time * 22) * .012f) * big) + r * (s * .10f * big), e); n = Vector3.Slerp(n, (r * -s + up * .2f).normalized, e); }
                hand[i] = dt <= 0 || (hand[i] - at).sqrMagnitude > 9 ? at : Vector3.Lerp(hand[i], at, 1 - Mathf.Exp(-dt * (w.Grounded ? 42 : 14) * (w.Claw > 0 ? .55f : 1))); norm[i] = Vector3.Slerp(norm[i], n, 1 - Mathf.Exp(-dt * 16)).normalized;
                Vector3 sh = cam.position - cam.up * (.44f * big) - cam.forward * (.26f * big) + r * (s * .22f * big) /* always just out of sight below the eyes */, d = hand[i] - sh; float D = Mathf.Clamp(d.magnitude, .1f, 10); d /= D; float k = Mathf.Max(1, D / ((l1 + l2) * .97f)), L1 = l1 * k, L2 = l2 * k, cs = Mathf.Clamp((L1 * L1 + D * D - L2 * L2) / (2 * L1 * D), -1, 1); // a long reach stretches a little, unseen
                Vector3 el = sh + d * (cs * L1) + Vector3.ProjectOnPlane(-up + r * (s * .35f), d).normalized * (Mathf.Sqrt(1 - cs * cs) * L1); var baseRot = Quaternion.LookRotation(f, up); a[i].position = sh; a[i].rotation = baseRot * ra[i]; b[i].rotation = baseRot * rb[i];
                a[i].rotation = Quaternion.FromToRotation(b[i].position - a[i].position, el - sh) * a[i].rotation; b[i].position = el; b[i].rotation = Quaternion.FromToRotation(c[i].position - b[i].position, hand[i] - el) * b[i].rotation; c[i].position = hand[i];
                c[i].rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(f + r * (s * .12f), norm[i]), norm[i]) * Quaternion.AngleAxis(raise * go * 38, Vector3.right) * rc[i];
                if (fin[i]) { fin[i].localRotation = rf[i]; fin[i].rotation = Quaternion.AngleAxis(curl[i] * 62, c[i].rotation * Quaternion.Inverse(rc[i]) * Vector3.right) * fin[i].rotation; } if (thu[i]) { thu[i].localRotation = rt[i]; thu[i].rotation = Quaternion.AngleAxis(curl[i] * 34, c[i].rotation * Quaternion.Inverse(rc[i]) * Vector3.right) * thu[i].rotation; }
            }
            if (held) held.transform.position = (hand[0] + hand[1]) * .5f + cam.forward * .05f;
        }
    }
    public static class Fur
    {
        public static void Dress(SkinnedMeshRenderer r, Shader s, int layers, float len, float strands)
        {
            var m = r.sharedMesh; if (m.colors32.Length == 0) { m = Object.Instantiate(m); Mark(m, r.bones); r.sharedMesh = m; } var src = r.sharedMaterial; var a = new Material[layers];
            for (int i = 0; i < layers; i++) { a[i] = new Material(s); a[i].SetTexture("_MainTex", src.GetTexture("_MainTex")); a[i].SetColor("_Tint", src.GetColor("_Tint")); a[i].SetFloat("_Shell", i / (float)(layers - 1)); a[i].SetFloat("_Len", len); a[i].SetFloat("_Dens", strands); a[i].renderQueue = 2450 + i; if (i > 0) a[i].SetShaderPassEnabled("ShadowCaster", false); } r.materials = a;
        }
        static void Mark(Mesh m, Transform[] bones)
        {   // bare: toes, nose tip, ears are short
            var v = m.vertices; var w = m.boneWeights; var c = new Color[v.Length]; var bp = m.bindposes; for (int i = 0; i < v.Length; i++) { string n = bones[w[i].boneIndex0].name; float f = 1; Vector3 l = bp[w[i].boneIndex0].MultiplyPoint3x4(v[i]); if (n.StartsWith("hand") || n.StartsWith("foot")) f = Mathf.Clamp01(1 - Mathf.Abs(l.y) * 12f / Mathf.Max(.01f, m.bounds.size.z)) * w[i].weight0 * .75f + (1 - w[i].weight0) * .8f; else if (n == "head") f = .4f; else if (n.StartsWith("tail")) f = .45f; c[i] = new Color(f, 0, 0, 1); } m.colors = c;
        }
    }
}
