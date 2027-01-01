using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The cat's own forelegs in the last shot of the promo: cut free of its body, thrown up in front of the eyes, claws out, and down on his shoulders.
    public sealed class FilmClaws : MonoBehaviour
    {
        readonly Transform[] a = new Transform[2], b = new Transform[2], c = new Transform[2]; readonly Quaternion[] ra = new Quaternion[2], rb = new Quaternion[2], rc = new Quaternion[2]; float l1, l2; const float Big = 1f;
        public void Make()
        {
            foreach (var m in GetComponentsInChildren<Animal>()) m.enabled = false; transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var t = new Dictionary<string, Transform>(); foreach (var x in GetComponentsInChildren<Transform>()) t[x.name] = x; var skin = GetComponentInChildren<SkinnedMeshRenderer>(); var full = new Mesh(); skin.BakeMesh(full, true); var v = full.vertices.Select(x => skin.transform.TransformPoint(x)).ToArray(); var w = skin.sharedMesh.boneWeights; var bones = skin.bones; int k = 0; var horn = Horn(); var mat = new Material(Shader.Find("PS/Prop")); mat.SetColor("_Tint", new Color(.42f, .34f, .24f)); mat.SetFloat("_Smooth", .7f);
            foreach (var s in new[] { ".L", ".R" })
            {
                a[k] = t["armU" + s]; b[k] = t["armL" + s]; c[k] = t["hand" + s]; var hb = c[k]; var paw = Enumerable.Range(0, v.Length).Where(i => w[i].weight0 > .5f && bones[w[i].boneIndex0].name.StartsWith("hand") && bones[w[i].boneIndex0].name.EndsWith(s)).Select(i => v[i]).ToArray(); float x0 = paw.Min(p => p.x), x1 = paw.Max(p => p.x), y0 = paw.Min(p => p.y), y1 = paw.Max(p => p.y); Debug.Log($"[Film] paw {s} {x1 - x0:0.00} wide, {y1 - y0:0.00} high, {paw.Max(p => p.z) - paw.Min(p => p.z):0.00} long");
                for (int i = 0; i < 4; i++) { float x = Mathf.Lerp(x0, x1, .17f + .22f * i), r = (x1 - x0) * .13f; var near = paw.Where(p => Mathf.Abs(p.x - x) < r).ToArray(); if (near.Length == 0) continue; float z = near.Max(p => p.z), y = near.Where(p => p.z > z - .15f).Average(p => p.y); var g = new GameObject("Claw"); g.AddComponent<MeshFilter>().sharedMesh = horn; g.AddComponent<MeshRenderer>().sharedMaterial = mat; g.transform.localScale = Vector3.one * (x1 - x0) * .5f; g.transform.SetPositionAndRotation(new Vector3(x, y + .05f, z - .10f), Quaternion.Euler(-12, (i - 1.5f) * 7, 0)); g.transform.SetParent(hb, true); }
                ra[k] = a[k].rotation; rb[k] = b[k].rotation; rc[k] = hb.rotation; k++;
            }
            for (int i = 0; i < 2; i++) { a[i].SetParent(transform, true); a[i].localScale *= Big; } l1 = Vector3.Distance(a[0].position, b[0].position); l2 = Vector3.Distance(b[0].position, c[0].position); skin.sharedMesh = Paws.Cut(skin.sharedMesh, skin.bones); skin.sharedMaterials = new[] { skin.sharedMaterials[0] }; /* the others, gums and teeth, would be drawn over all of it */ skin.updateWhenOffscreen = true;
        }
        /// <summary>A curved claw, one unit long, pointing forward and bending down.</summary>
        static Mesh Horn()
        {
            const int N = 8, R = 7; var v = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i <= N; i++) { float u = i / (float)N, an = u * 1.15f, r = .16f * Mathf.Pow(1 - u, .7f) + .004f; Vector3 m = new Vector3(0, -(1 - Mathf.Cos(an)) * .87f, Mathf.Sin(an) * .87f), up = new Vector3(0, Mathf.Cos(an), Mathf.Sin(an)); for (int j = 0; j < R; j++) { float q = j * Mathf.PI * 2 / R; v.Add(m + up * (Mathf.Cos(q) * r * 1.3f) + Vector3.right * (Mathf.Sin(q) * r * .8f)); } }
            for (int i = 0; i < N; i++) for (int j = 0; j < R; j++) { int p = i * R + j, q = i * R + (j + 1) % R; t.AddRange(new[] { p, p + R, q, q, p + R, q + R }); } var o = new Mesh(); o.SetVertices(v); o.SetTriangles(t, 0); o.RecalculateNormals(); o.RecalculateBounds(); return o;
        }
        public void Show(bool on) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        /// <summary>u: 0 they are still below the picture, .3 high and wide, 1 on his shoulders.</summary>
        public void Pose(Transform cam, float u, Vector3 left, Vector3 right)
        {
            Vector3 f = cam.forward, up = cam.up, r = cam.right;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1, late = i * .06f, rise = S(.02f + late, .34f + late, u), fall = S(.52f + late * .5f, .98f, u); Vector3 high = cam.position + f * 4.3f + r * (s * 2.2f) + up * .7f, low = cam.position + f * 2.6f + r * (s * 1.5f) - up * 5, hand = Vector3.Lerp(low, high, rise), on = (i == 0 ? left : right) + Vector3.up * 1.9f - f * .8f + r * (s * 1.1f); hand = Vector3.Lerp(hand, on, fall);
                float tip = Mathf.Lerp(Mathf.Lerp(-40, 62, rise), 4, fall); var hq = Quaternion.LookRotation(f, up) * Quaternion.Euler(-tip, -s * 9, -s * 8); Vector3 sh = cam.position - up * 4f - f * .8f + r * (s * 2f), d = hand - sh; float D = Mathf.Max(.1f, d.magnitude); d /= D; float k = Mathf.Max(1, D / ((l1 + l2) * .985f)), L1 = l1 * k, L2 = l2 * k, cs = Mathf.Clamp((L1 * L1 + D * D - L2 * L2) / (2 * L1 * D), -1, 1); Vector3 el = sh + d * (cs * L1) + Vector3.ProjectOnPlane(-up + r * (s * .5f), d).normalized * (Mathf.Sqrt(1 - cs * cs) * L1); var q = Quaternion.LookRotation(f, up);
                a[i].position = sh; a[i].rotation = q * ra[i]; b[i].rotation = q * rb[i]; a[i].rotation = Quaternion.FromToRotation(b[i].position - a[i].position, el - sh) * a[i].rotation; b[i].position = el; b[i].rotation = Quaternion.FromToRotation(c[i].position - b[i].position, hand - el) * b[i].rotation; c[i].position = hand; c[i].rotation = hq * rc[i];
            }
        }
    }
}
