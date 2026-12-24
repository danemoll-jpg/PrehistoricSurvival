using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Prehistoric.EditorTools
{
    // Puts everything that lives into the forest: you, your family, the hunters, the giants, food, the rules and the screen.
    public static class GameRig
    {
        const string Art = "Assets/_Project/Art/", Gen = "Assets/_Project/Generated/"; static readonly string[] FoodNames = { "ginkgo_seed", "cone", "fruit", "beetle", "grub" }; // order of enum Food

        static void Import()
        {
            foreach (var f in Directory.GetFiles(Art + "Animals", "*.png", SearchOption.AllDirectories).Concat(Directory.GetFiles(Art + "Food", "*.png", SearchOption.AllDirectories)))
            {
                var p = f.Replace('\\', '/'); var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (ti == null) continue; bool n = p.EndsWith("_n.png"), r = p.EndsWith("_r.png"); var want = n ? TextureImporterType.NormalMap : TextureImporterType.Default; int size = p.Contains("Food") ? 512 : r ? 1024 : 2048;
                if (ti.textureType == want && ti.sRGBTexture == !(n || r) && ti.maxTextureSize == size) continue; ti.textureType = want; ti.sRGBTexture = !(n || r); ti.maxTextureSize = size; ti.anisoLevel = 4; ti.wrapMode = p.Contains("snake") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
            }
            foreach (var f in Directory.GetFiles(Art, "*.fbx", SearchOption.AllDirectories))
            {
                var p = f.Replace('\\', '/'); var mi = (ModelImporter)AssetImporter.GetAtPath(p); if (mi.isReadable && mi.materialImportMode == ModelImporterMaterialImportMode.None && !mi.importAnimation) continue;
                mi.isReadable = true; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.animationType = p.Contains("Animals") ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar; mi.optimizeGameObjects = false; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.SaveAndReimport();
            }
        }
        static Material Skin(string dir, string n, float smooth, Color? tint = null)
        {
            var p = Gen + "P_" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("PS/Prop")); AssetDatabase.CreateAsset(m, p); } Texture T(string s) => AssetDatabase.LoadAssetAtPath<Texture>(Art + dir + "/" + n + "/" + n + s + ".png");
            m.SetTexture("_MainTex", T("_a")); m.SetTexture("_Nrm", T("_n")); if (T("_r")) m.SetTexture("_Rough", T("_r")); m.SetFloat("_Smooth", smooth); m.SetColor("_Tint", tint ?? Color.white); EditorUtility.SetDirty(m); return m;
        }
        // root (Animal) > model turned so that the head points along +z
        static Animal Creature(string n, Material m, Vector3 at, Transform parent, float stride, float lift)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false); var x = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}Animals/{n}/{n}.fbx"), g.transform); x.name = "model"; foreach (var an in x.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(an);
            Transform B(string s) => x.GetComponentsInChildren<Transform>().First(t => t.name == s); Vector3 f = B("head").position - B("hips").position; f.y = 0; x.transform.rotation = Quaternion.FromToRotation(f.normalized, Vector3.forward) * x.transform.rotation;
            var r = x.GetComponentInChildren<SkinnedMeshRenderer>(); r.sharedMaterial = m; r.updateWhenOffscreen = true; var bk = new Mesh(); r.BakeMesh(bk, true); var bn = new Bounds(r.transform.TransformPoint(bk.vertices[0]), Vector3.zero); foreach (var v in bk.vertices) bn.Encapsulate(r.transform.TransformPoint(v)); x.transform.position -= new Vector3(0, bn.min.y, 0); Debug.Log($"[Animals] {n}: size {bn.size:0.0} low {bn.min.y:0.00} faced {f.normalized:0.0} bones {r.bones.Length} triangles {r.sharedMesh.triangles.Length / 3}");
            g.transform.position = at; var a = g.AddComponent<Animal>(); a.strideLength = stride; a.lift = lift; return a;
        }
        static GameObject Bite(string n, Transform p, float smooth)
        {
            var g = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}Food/{n}/{n}.fbx"), p); g.name = n; foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Skin("Food", n, smooth); return g;
        }
        /// <summary>Only the living things and the rules again, without rebuilding the forest, then a build.</summary>
        public static void Again()
        {
            var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ProjectSetup.Scene); ProjectSetup.Run(); var w = Object.FindAnyObjectByType<WorldInfo>(); foreach (var g in sc.GetRootGameObjects()) if (g.name is not ("World" or "Game" or "Sun" or "Look")) Object.DestroyImmediate(g);
            foreach (var t in new[] { typeof(Survival), typeof(Hud), typeof(Check) }) Object.DestroyImmediate(w.GetComponent(t)); while (w.transform.childCount > 0) Object.DestroyImmediate(w.transform.GetChild(0).gameObject); Physics.SyncTransforms(); Add(w); AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        }
        public static void Make() { Again(); ProjectSetup.Build(); }
        public static void Add(WorldInfo w)
        {
            Import(); var fur = Shader.Find("PS/Fur"); var game = w.gameObject;
            // your eyes
            var you = new GameObject("You"); you.layer = 2; you.transform.position = w.den + Vector3.up; var c = new GameObject("Eyes").AddComponent<Camera>(); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .06f; c.farClipPlane = 1600; c.fieldOfView = 74; c.transform.position = new Vector3(0, 119.6f, -2);
            var d = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.TemporalAntiAliasing;
            var me = you.AddComponent<Climber>(); me.cam = c; var mm = Skin("Animals", "mammal", .35f);
            var own = Creature("mammal", mm, w.den, null, 3, .3f); own.name = "Your shadow"; own.own = true; foreach (var r in own.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; me.body = own;
            var arms = new GameObject("Paws"); arms.transform.SetParent(you.transform, false); var am = Creature("mammal", mm, Vector3.zero, null, 3, .3f); var inner = am.transform.GetChild(0); inner.SetParent(arms.transform, false); Object.DestroyImmediate(am.gameObject); var paws = arms.AddComponent<Paws>(); paws.who = me; paws.skin = inner.GetComponentInChildren<SkinnedMeshRenderer>(); paws.skin.shadowCastingMode = ShadowCastingMode.Off; paws.fur = fur;
            var held = Bite("ginkgo_seed", you.transform, .5f); held.name = "Held food"; held.SetActive(false); paws.held = held;
            // the family
            var fam = new (Vector3 p, float yaw, float doze)[] { (new Vector3(-3.4f, 119, -3.6f), 55, .9f), (new Vector3(-1.2f, 119, -4.8f), 20, .6f) }; int k = 0;
            foreach (var (p, yaw, doze) in fam) { var a = Creature("mammal", mm, p, null, 3, .3f); a.name = "Family " + ++k; a.transform.rotation = Quaternion.Euler(0, yaw, 0); if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 5)) a.transform.position = h.point; a.transform.localScale = Vector3.one * (k == 1 ? 1.02f : .8f); var kin = a.gameObject.AddComponent<Kin>(); kin.body = a; kin.skin = a.GetComponentInChildren<SkinnedMeshRenderer>(); kin.fur = fur; kin.doze = doze; }
            // the hunter on the ground
            var rb = Creature("raptor", Skin("Animals", "raptor", .45f), w.raptorPath[4], null, 7.5f, .5f); rb.gameObject.AddComponent<SkyProbe>().up = 8; var raptor = rb.gameObject.AddComponent<Raptor>(); raptor.body = rb;
            // the giants beyond the trees
            Giant Big(string n, float stride, float pace, string voice, float weight) { var a = Creature(n, Skin("Animals", n, .5f), w.giantPath[0], null, stride, .3f); a.gameObject.AddComponent<SkyProbe>().up = 50; var g = new GameObject("Giant " + n).AddComponent<Giant>(); g.body = a; g.pace = pace; g.voice = voice; g.weight = weight; return g; }
            var rex = Big("rex", 48, 24, "rex_voice", 1); var trike = Big("trike", 30, 16, "trike_voice", .8f);
            // the snake in the laurel
            var sn = new GameObject("Snake").AddComponent<Snake>(); sn.track = w.snakeTrack; sn.normals = w.snakeUp; sn.mat = Skin("Animals", "snake", .55f); sn.half = JsonUtility.FromJson<Shape>(File.ReadAllText(Art + "Animals/snake/snake_shape.json")).halfWidth;
            // food to find
            var tpl = new GameObject("Food models").transform; tpl.SetParent(game.transform, false); w.foodModels = FoodNames.Select(n => { var g = Bite(n, tpl, n == "beetle" ? .9f : .6f); g.SetActive(false); return g; }).ToArray();
            Shelves();
            var su = game.AddComponent<Survival>(); su.raptor = raptor; su.rex = rex; su.trike = trike; su.snake = sn; var hud = game.AddComponent<Hud>(); hud.icons = FoodNames.Select((n, i) => Icon(n, w.foodModels[i])).ToArray(); game.AddComponent<Check>();
            // daylight coming in at the way out
            var gl = new GameObject("Light from the way out").AddComponent<Light>(); gl.type = LightType.Spot; gl.transform.SetPositionAndRotation(new Vector3(.4f, 122.6f, 9.6f), Quaternion.LookRotation(new Vector3(-.08f, -.22f, -1))); gl.spotAngle = 118; gl.innerSpotAngle = 60; gl.range = 26; gl.shadows = LightShadows.None; gl.gameObject.AddComponent<UniversalAdditionalLightData>(); var day = game.GetComponent<Daylight>(); day.door = gl; day.Apply();
            Debug.Log($"[Animals] in the scene; snake track {w.snakeTrack.Length} points");
        }
        [System.Serializable] sealed class Shape { public float[] halfWidth; }
        static void Shelves()
        {   // bracket fungus on the shady side of old wood
            var g = new GameObject("Fungus").transform; var r = new System.Random(4); int n = 0; for (int i = 0; i < 900 && n < 34; i++)
            { bool log = i % 2 == 0; Vector3 c = log ? Vector3.Lerp(new Vector3(34, 5, 42), new Vector3(90, 8, 11), (float)r.NextDouble()) : new Vector3(0, 0, 0) + new Vector3[] { new Vector3(-84, 20, 122), new Vector3(90, 20, 114), new Vector3(6, 20, 176) }[r.Next(3)] + Vector3.up * (float)r.NextDouble() * 60; float a = (float)r.NextDouble() * 6.283f; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); if (!Physics.Raycast(c + d * 24, -d, out var h, 24) || Mathf.Abs(h.normal.y) > .4f || h.collider.transform.parent.name == "Ground") continue; Vector3 o = Vector3.ProjectOnPlane(h.normal, Vector3.up).normalized; var f = Bite("fungus", g, .3f); f.transform.SetPositionAndRotation(h.point - o * .15f, Quaternion.LookRotation(o) * f.transform.rotation); f.transform.localScale *= .6f + (float)r.NextDouble() * .9f; n++; }
        }
        static Texture2D Icon(string n, GameObject model)
        {
            string p = Gen + "icon_" + n + ".png"; var at = new Vector3(0, -3000, 0); var g = Object.Instantiate(model); g.SetActive(true); g.transform.position = at; var b = g.GetComponentInChildren<Renderer>().bounds; var c = new GameObject("icon").AddComponent<Camera>(); c.orthographic = true; c.orthographicSize = b.extents.magnitude * .78f; c.nearClipPlane = .01f; c.farClipPlane = 20; c.allowHDR = false; c.clearFlags = CameraClearFlags.SolidColor; c.transform.position = b.center + new Vector3(.5f, .75f, 1).normalized * 5; c.transform.LookAt(b.center); var cd = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); cd.renderPostProcessing = false; cd.renderShadows = false;
            Shader.SetGlobalVector("_PsAmbTop", Vector4.one * 1.5f); Shader.SetGlobalVector("_PsAmbMid", Vector4.one * .9f); Shader.SetGlobalVector("_PsAmbLow", Vector4.one * .5f); Shader.SetGlobalVector("_MistP", new Vector4(0, .0035f, 0, .6f)); Shader.SetGlobalVector("_MistQ", new Vector4(300, 0, 0, 0));
            var rt = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); c.targetTexture = rt; Color[] Shot(Color bg) { c.backgroundColor = bg; c.Render(); c.Render(); RenderTexture.active = rt; var t = new Texture2D(128, 128, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 128, 128), 0, 0); return t.GetPixels(); }
            // the same picture on black and on white gives how solid each point is
            var A = Shot(Color.black); var W = Shot(Color.white); for (int i = 0; i < A.Length; i++) { float al = Mathf.Clamp01(1 - (W[i].g - A[i].g)); var q = al > .01f ? A[i] / al : Color.clear; q.a = al; A[i] = q; } var o = new Texture2D(128, 128, TextureFormat.RGBA32, false); o.SetPixels(A); File.WriteAllBytes(p, o.EncodeToPNG()); Object.DestroyImmediate(g); Object.DestroyImmediate(c.gameObject); AssetDatabase.ImportAsset(p); var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
    }
}
