using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Prehistoric.EditorTools
{
    public static partial class GameRig
    {
        /// <summary>You, your kind, the owl, the climbing hunter, food, rules and screen of the treetops.</summary>
        public static void AddCanopy(Canopy w)
        {
            Import(); Shader fur = Shader.Find("PS/Fur"); var game = w.gameObject; var you = new GameObject("You") { layer = 2 }; you.transform.position = w.dens[0] + Vector3.up; var c = new GameObject("Eyes").AddComponent<Camera>(); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .06f; c.farClipPlane = 1500; c.fieldOfView = 78; c.transform.position = you.transform.position; var d = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.TemporalAntiAliasing;
            var me = you.AddComponent<Leaper>(); me.cam = c; var th = Skin("Animals", "teilhardina", .3f); var own = Creature("teilhardina", th, Vector3.zero, null, 2.6f, .3f); own.own = true; own.name = "Your shadow"; foreach (var r in own.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; r.gameObject.layer = 2; } me.body = own;
            var arms = new GameObject("Paws"); arms.transform.SetParent(you.transform, false); var am = Creature("teilhardina", th, Vector3.zero, null, 3, .3f); var inner = am.transform.GetChild(0); inner.SetParent(arms.transform, false); Object.DestroyImmediate(am.gameObject); var paws = arms.AddComponent<Paws>(); paws.who = me; paws.size = 1.2f; paws.skin = inner.GetComponentInChildren<SkinnedMeshRenderer>(); paws.skin.shadowCastingMode = ShadowCastingMode.Off; paws.fur = fur;
            var kin = w.kinAt.Select((p, i) => { var a = Creature("teilhardina", th, p, null, 2.6f, .3f); a.name = "Your kind " + (i + 1); a.transform.localScale = Vector3.one * (i == 2 ? .8f : 1); var k = a.gameObject.AddComponent<Kin>(); k.body = a; k.skin = a.GetComponentInChildren<SkinnedMeshRenderer>(); k.fur = fur; k.doze = .25f; k.layers = 9; return k; }).ToArray();
            var la = Creature("teilhardina", th, w.lost[0], null, 2.6f, .3f); la.name = "The lost young one"; la.transform.localScale = Vector3.one * .55f; la.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(w.dens[1] - w.lost[0], w.lost[1]), w.lost[1]); var lost = la.gameObject.AddComponent<Kin>(); lost.body = la; lost.skin = la.GetComponentInChildren<SkinnedMeshRenderer>(); lost.fur = fur; lost.doze = .35f; lost.big = .8f; lost.layers = 10; la.gameObject.SetActive(false);
            // the owl and the climbing hunter: the owner's own two pictures; without the models two animals of the forest chapter stand in
            bool Real(string n) => File.Exists($"{Art}Animals/{n}/{n}.fbx"); string on = Real("owl") ? "owl" : "bird", sn = Real("vulpavus") ? "vulpavus" : "didelphodon"; Debug.Log($"[Animals] owl: {on}, climbing hunter: {sn}");
            var oa = Creature(on, Skin("Animals", on, .3f), Vector3.zero, null, 3, .3f); oa.name = "Owl"; oa.transform.localScale = Vector3.one * (on == "owl" ? 1 : 1.15f); var owl = oa.gameObject.AddComponent<Owl>(); owl.model = oa.transform.GetChild(0); Object.DestroyImmediate(oa); { var pv = new GameObject("pivot").transform; pv.SetParent(owl.transform, false); owl.model.SetParent(pv, true); owl.model = pv; owl.centre = owl.transform.InverseTransformPoint(pv.GetComponentsInChildren<Transform>().First(q => q.name == "chest").position); }
            var sa = Creature(sn, Skin("Animals", sn, .3f), Vector3.zero, null, sn == "vulpavus" ? 4.4f : 5, .4f); sa.name = "Climbing hunter"; if (sn != "vulpavus") sa.transform.localScale = Vector3.one * .62f; var st = sa.gameObject.AddComponent<Stalker>(); st.body = sa; st.skin = sa.GetComponentInChildren<SkinnedMeshRenderer>(); st.fur = fur;
            var hm = Skin("Animals", "sifrhippus", .3f); var herd = game.AddComponent<Herd>(); herd.herd = new[] { 1f, .94f, 1.04f, .9f, .55f }.Select((k, i) => { var a = Creature("sifrhippus", hm, Vector3.zero, null, 2.6f, .3f); a.name = "Horse " + (i + 1); a.transform.localScale = Vector3.one * k; return a; }).ToArray();
            var tpl = new GameObject("Food models").transform; tpl.SetParent(game.transform, false); var models = new GameObject[3]; for (int i = 0; i < 2; i++) { var g = new GameObject(i == 0 ? "fruit" : "beetle"); g.transform.SetParent(tpl, false); Bite(g.name, g.transform, i == 0 ? .6f : .9f); g.transform.localScale = Vector3.one * (i == 0 ? 1.05f : 1.05f); g.SetActive(false); models[i] = g; } models[2] = Moth(tpl);
            Material Mo(string n, float lf, float fire, float dst) { var p = Gen + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("PS/Mote")); AssetDatabase.CreateAsset(m, p); } m.SetFloat("_Leaf", lf); m.SetFloat("_Fire", fire); m.SetFloat("_Dst", dst); EditorUtility.SetDirty(m); return m; }
            var ru = game.AddComponent<CanopyRules>(); ru.owl = owl; ru.stalkers = new[] { st }; ru.kin = kin; ru.lost = lost; ru.models = models; game.AddComponent<CanopyHud>(); var air = game.AddComponent<CanopyAir>(); air.soft = Mo("Mote", 0, 0, 10); air.glow = Mo("Mote_fire", 0, 1, 1); air.tongue = Mo("Mote_flame", 0, 2, 1); game.AddComponent<CanopyCheck>(); Debug.Log("[Animals] treetops ready");
        }

        /// <summary>A moth as big as your hand: a furry body and two wings that beat, painted here.</summary>
        static GameObject Moth(Transform parent)
        {
            string png = Gen + "moth.png", mp = Gen + "Moth.asset"; const int S = 128; var t = new Texture2D(S, S, TextureFormat.RGBA32, false); for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {   // x: from the body to the wing's edge, y: from the back edge to the front
                float u = x / 127f, v = y / 127f, n = Mathf.PerlinNoise(u * 30 + 3, v * 30) * .25f + .85f; Color c = Color.Lerp(new Color(.62f, .55f, .42f), new Color(.80f, .74f, .60f), Mathf.PerlinNoise(u * 5, v * 7)); float band = Mathf.Abs(u - .55f - .05f * Mathf.Sin(v * 12)); if (band < .04f) c *= .55f; if (Mathf.Abs(u - .82f - .03f * Mathf.Sin(v * 20)) < .02f) c *= .6f; if (u > .95f) c *= .5f; float e = new Vector2(u - .68f, (v - .62f) * .8f).magnitude; if (e < .10f) c = e < .05f ? new Color(.12f, .09f, .07f) : new Color(.88f, .80f, .58f); if (Mathf.Repeat(v * 9 + u * 1.5f, 1) < .10f) c *= .86f; if (u < .12f) c = new Color(.50f, .42f, .31f) * n; c *= n; c.a = 1; t.SetPixel(x, y, c);
            }
            File.WriteAllBytes(png, t.EncodeToPNG()); AssetDatabase.ImportAsset(png); var mat = AssetDatabase.LoadAssetAtPath<Material>(Gen + "P_moth.mat"); if (!mat) { mat = new Material(Shader.Find("PS/Prop")); AssetDatabase.CreateAsset(mat, Gen + "P_moth.mat"); } mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(png)); mat.SetFloat("_Smooth", .15f); mat.SetFloat("_Vis", 1); EditorUtility.SetDirty(mat);
            AssetDatabase.DeleteAsset(mp); Mesh Keep(Mesh m) { m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); if (File.Exists(mp)) AssetDatabase.AddObjectToAsset(m, mp); else AssetDatabase.CreateAsset(m, mp); return m; }
            Mesh Wing(float s)
            {   // fore and hind wing as one outline, seen from both sides
                var o = new[] { new Vector2(.03f, .24f), new Vector2(.42f, .46f), new Vector2(.80f, .52f), new Vector2(.86f, .40f), new Vector2(.70f, .10f), new Vector2(.62f, -.02f), new Vector2(.58f, -.24f), new Vector2(.40f, -.40f), new Vector2(.18f, -.36f), new Vector2(.03f, -.12f) }; var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); for (int side = 0; side < 2; side++) { int b = v.Count; v.Add(new Vector3(s * .30f, .015f, .05f)); uv.Add(new Vector2(.34f, .5f)); foreach (var q in o) { v.Add(new Vector3(s * q.x, 0, q.y)); uv.Add(new Vector2(Mathf.Clamp01(q.x / .87f), (q.y + .42f) / .96f)); } for (int i = 0; i < o.Length; i++) { int i1 = b + 1 + i, i2 = b + 1 + (i + 1) % o.Length; bool f = side == 0 == s > 0; tr.Add(b); tr.Add(f ? i1 : i2); tr.Add(f ? i2 : i1); } }
                return Keep(new Mesh { name = s < 0 ? "Wing L" : "Wing R", vertices = v.ToArray(), uv = uv.ToArray(), triangles = tr.ToArray() });
            }
            var bv = new List<Vector3>(); var bu = new List<Vector2>(); var bt = new List<int>(); for (int i = 0; i <= 7; i++) { float f = i / 7f, z = Mathf.Lerp(-.38f, .34f, f), r = .085f * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(f * 2 - 1.15f, 2) * .72f)) * (f > .55f ? 1.25f : 1); if (i is 0 or 7) r = .01f; for (int j = 0; j < 8; j++) { float a = j * Mathf.PI / 4; bv.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z)); bu.Add(new Vector2(.05f, f)); if (i < 7) { int q = i * 8 + j, q2 = i * 8 + (j + 1) % 8; bt.Add(q); bt.Add(q2); bt.Add(q + 8); bt.Add(q2); bt.Add(q2 + 8); bt.Add(q + 8); } } }
            var g = new GameObject("moth"); g.transform.SetParent(parent, false); void Part(string n, Mesh m) { var p = new GameObject(n); p.transform.SetParent(g.transform, false); p.AddComponent<MeshFilter>().sharedMesh = m; p.AddComponent<MeshRenderer>().sharedMaterial = mat; } Part("Body", Keep(new Mesh { name = "Body", vertices = bv.ToArray(), uv = bu.ToArray(), triangles = bt.ToArray() })); Part("L", Wing(-1)); Part("R", Wing(1)); g.transform.localScale = Vector3.one * .72f; g.SetActive(false); return g;
        }
    }
}
