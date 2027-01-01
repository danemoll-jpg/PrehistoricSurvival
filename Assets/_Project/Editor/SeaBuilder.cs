using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Prehistoric.EditorTools
{
    // Builds the sea of the Dorudon chapter: a wide lagoon with meadows of sea grass behind a sand ridge, one channel out, an outer bank full of rocks, and the edge where the bottom falls away. The shore lies towards -z.
    public static partial class WorldBuilder
    {
        public const string SeaScene = "Assets/_Project/Scenes/Sea.unity"; const float SeaX = 1150; static readonly Vector2 SGap = new Vector2(200, 950); static Vector4[] sMeadows = new Vector4[0], sRocks = new Vector4[0];
        public static float SeaY(float x, float z)
        {
            if (mega) return MegaY(x, z); float c = z - 45 - Nz.N(x * .004f, 3, 1) * 90 - Nz.N(x * .017f, 7, 2) * 18, w = Nz.N(x * .0035f, 11, z * .0035f), f = Nz.N(x * .014f, 13, z * .014f), h;
            if (c < 0) h = Mathf.Min(26, -c * .075f + Mathf.Max(0, f) * -c * .05f); else h = -Mathf.Min(c * .26f, 60 + w * 16 + f * 5);
            float gap = SS(150, 60, Mathf.Abs(x - SGap.x)) * SS(700, 800, z); h = Mathf.Lerp(h, -88 + f * 5, gap); float rz = 950 + Nz.N(x * .005f, 21, 4) * 46, r = Mathf.Exp(-Mathf.Pow((z - rz) / 48, 2)); h = Mathf.Lerp(h, -21 + f * 6 + w * 5, r * (1 - gap)); 
            float o = SS(rz + 20, rz + 190, z); if (o > 0) h = Mathf.Lerp(h, Mathf.Lerp(-104, -146, Mathf.InverseLerp(1100, 2000, z)) + w * 34 + f * 11, o); float e = z - SeaLand.Edge - Nz.N(x * .004f, 31, 6) * 70; if (e > 0) h -= Mathf.Min(420, e * .75f + e * e * .001f); return h + Nz.N(x * .05f, 1, z * .05f) * 1.6f;
        }
        static Vector3 OceanAt(float x, float z, float up = 0) => V(x, SeaY(x, z) + up, z);
        public static void SeaMake() { Sea(); Title(); ProjectSetup.Build(); }
        public static void SeaAgain()
        {
            var sc = EditorSceneManager.OpenScene(SeaScene); ProjectSetup.Run(); Mats(); var W = Object.FindAnyObjectByType<SeaLand>(); foreach (var g in sc.GetRootGameObjects()) if (g.name is not ("World" or "Game" or "Sun" or "Look")) Object.DestroyImmediate(g); foreach (var t in new[] { typeof(SeaRules), typeof(SeaHud), typeof(SeaCheck), typeof(RiverAir), typeof(Spray) }) foreach (var old in W.GetComponents(t)) Object.DestroyImmediate(old); while (W.transform.childCount > 0) Object.DestroyImmediate(W.transform.GetChild(0).gameObject);
            SeaLight(W.GetComponent<Daylight>()); SeaWater(W.GetComponent<River>()); W.GetComponent<River>().Apply(); GameRig.AddSea(W); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(sc); Title(); ProjectSetup.Build();
        }
        /// <summary>A slim silver fish, .84 long: a round body from nose to tail root, a forked tail, small fins.</summary>
        internal static Mesh Herring()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); float[] zs = { .42f, .40f, .35f, .27f, .16f, .03f, -.10f, -.21f, -.29f, -.33f }, hs = { .004f, .020f, .046f, .072f, .092f, .094f, .076f, .050f, .026f, .021f }; const int N = 10;
            for (int i = 0; i < zs.Length; i++) for (int k = 0; k <= N; k++) { float a = k * Mathf.PI * 2 / N - Mathf.PI / 2, y = Mathf.Sin(a); v.Add(new Vector3(Mathf.Cos(a) * hs[i] * .46f, y * hs[i] + (y < 0 ? -.006f : 0), zs[i])); uv.Add(new Vector2((.42f - zs[i]) / .84f, .5f + .49f * y)); }
            for (int i = 0; i + 1 < zs.Length; i++) for (int k = 0; k < N; k++) { int a = i * (N + 1) + k, b = a + N + 1; tr.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            void Fin(float shade, params Vector3[] p) { for (int s = 0; s < 2; s++) { int o = v.Count; foreach (var q in p) { v.Add(q); uv.Add(new Vector2(.6f, shade)); } for (int i = 1; i + 1 < p.Length; i++) tr.AddRange(s == 0 ? new[] { o, o + i, o + i + 1 } : new[] { o, o + i + 1, o + i }); } }
            Vector3 F(float y, float z, float x = 0) => new Vector3(x, y, z); Fin(.66f, F(.018f, -.32f), F(.115f, -.43f), F(.085f, -.425f), F(.004f, -.365f), F(-.004f, -.32f)); Fin(.66f, F(-.018f, -.32f), F(-.120f, -.43f), F(-.088f, -.425f), F(-.004f, -.365f), F(.004f, -.32f)); Fin(.68f, F(.088f, .06f), F(.142f, .015f), F(.105f, -.03f), F(.082f, -.05f)); Fin(.60f, F(-.060f, -.14f), F(-.092f, -.19f), F(-.045f, -.22f)); for (int s = -1; s < 2; s += 2) Fin(.60f, F(-.060f, .22f, s * .022f), F(-.095f, .13f, s * .060f), F(-.066f, .16f, s * .026f));
            var m = new Mesh { name = "Sea fish" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateNormals(); var n = m.normals; for (int i = 0; i < zs.Length; i++) { int a = i * (N + 1); n[a] = n[a + N] = (n[a] + n[a + N]).normalized; } m.normals = n; m.RecalculateBounds(); return m;
        }
        static void SeaLight(Daylight d) { d.minutesPerDay = 12; d.haze = .045f; d.nightEyes = 1.6f; d.bright = 1.1f; d.Apply(); } static void SeaWater(River r) { r.sea = 1; r.fade = .0075f; r.murk = .0088f; r.tint = new Vector3(.11f, .36f, .37f); }
        static void Sea()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); void Log(string s) => Debug.Log($"[World] {clock.Elapsed.TotalSeconds:0.0}s {s}"); rnd = new System.Random(3711); limbs.Clear(); Directory.CreateDirectory(Gen); ProjectSetup.Run();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); root = new GameObject("World").transform; AssetDatabase.DeleteAsset(Gen + "SeaMeshes.asset"); var holder = ScriptableObject.CreateInstance<MeshHolder>(); AssetDatabase.CreateAsset(holder, Gen + "SeaMeshes.asset"); store = new MeshStore { main = holder }; Mats();
            bedMat = Mat("SeaBed", "PS/Bed"); foreach (var (a, b) in new[] { ("Mud", "sand"), ("Stone", "gravel"), ("Leaf", "rock"), ("Green", "moss"), ("Dry", "sand") }) { bedMat.SetTexture("_" + a + "A", T(b + "_a")); bedMat.SetTexture("_" + a + "N", T(b + "_n")); } bedMat.SetVector("_Scale", V4(.030f, .034f, .036f, .08f)); waterMat = Mat("Water", "PS/Water"); var earth = Mat("SeaRock", "PS/Earth"); foreach (var (a, b) in new[] { ("Sand", "sand"), ("Dry", "gravel"), ("Stone", "gravel"), ("Green", "moss"), ("Earth", "earth"), ("Rock", "rock") }) { earth.SetTexture("_" + a + "A", T(b + "_a")); earth.SetTexture("_" + a + "N", T(b + "_n")); }
            // ---------------------------------------------------------------- where things are: meadows in the lagoon, rocks outside, shoals in deeper water
            var md = new List<Vector4>(); void Meadow(float x, float z, float r) { var p = OceanAt(x, z); md.Add(new Vector4(x, p.y, z, r)); } Meadow(60, 760, 78); Meadow(-190, 700, 70); Meadow(400, 740, 74); for (int i = 0; i < 4000 && md.Count < 17; i++) { float x = R(-900, 900), z = R(170, 850), y = SeaY(x, z), r = R(48, 82); if (y > -26 || y < -68 || Mathf.Abs(x - SGap.x) < 130 + r && z > 640 || md.Any(m => new Vector2(m.x - x, m.z - z).magnitude < m.w + r + 45)) continue; Meadow(x, z, r); } sMeadows = md.ToArray();
            var rk = new List<Vector4>(); var pods = new[] { V(-40, 0, 330), V(250, 0, 1420), V(-120, 0, 2060) }; for (int i = 0; i < 9000 && rk.Count < 46; i++) { bool lag = rk.Count >= 38; float x = R(-1050, 1050), z = lag ? R(200, 800) : R(1110, 2110), y = SeaY(x, z), r = lag ? R(9, 17) : R(24, 50); if (lag && md.Any(m => new Vector2(m.x - x, m.z - z).magnitude < m.w + r)) continue; if (rk.Any(q => new Vector2(q.x - x, q.z - z).magnitude < q.w + r + 88) || pods.Any(p => new Vector2(p.x - x, p.z - z).magnitude < 95 + r) || Mathf.Abs(x - SGap.x) < 110 + r && z < 1300) continue; rk.Add(new Vector4(x, y + r * .30f, z, r)); } sRocks = rk.ToArray();
            var sh = new List<Vector3>(); void Shoal(float x, float z, float y) => sh.Add(V(x, y, z)); Shoal(-150, 420, -28); Shoal(330, 480, -30); Shoal(-520, 560, -30); Shoal(700, 440, -30); Shoal(-120, 1330, -42); Shoal(560, 1500, -45); Shoal(-560, 1600, -45); Shoal(60, 1790, -48); Shoal(-160, 2330, -52); Shoal(420, 2300, -52); Shoal(-640, 2420, -52); for (int i = 0; i < sh.Count; i++) for (int t = 0; t < 80 && rk.Any(q => new Vector2(q.x - sh[i].x, q.z - sh[i].z).magnitude < q.w + 60); t++) sh[i] += V(R(-22, 22), 0, R(-22, 22));
            var go = new GameObject("Game"); var W = go.AddComponent<SeaLand>(); var Rv = go.AddComponent<River>(); W.meadows = sMeadows; W.pods = pods; W.shoals = sh.ToArray(); W.start = V(60, 0, 190); W.channel = V(SGap.x, 0, SGap.y); W.mateAt = V(140, -14, 2440); W.deep = V(80, -12, 2640);
            SeaGround(); Log("bottom"); SeaStones(earth); W.rocks = sRocks; Log($"{sRocks.Length} rocks"); Physics.SyncTransforms(); SeaGrass(); Log($"{sMeadows.Length} meadows"); SeaShore(); Log("shore");
            var w = new Mesh { name = "Water" }; w.vertices = new[] { V(-7000, 0, -2500), V(7000, 0, -2500), V(7000, 0, 10000), V(-7000, 0, 10000) }; w.triangles = new[] { 0, 2, 1, 0, 3, 2 }; w.RecalculateBounds(); var wo = Put(root, w, waterMat, false); wo.isStatic = false; wo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; Rv.surface = wo.transform; SeaWater(Rv);
            const float C = 7; Rv.cell = C; Rv.x0 = -1260; Rv.z0 = -200; Rv.nx = 361; Rv.nz = 480; Rv.bed = new float[Rv.nx * Rv.nz]; for (int j = 0; j < Rv.nz; j++) for (int i = 0; i < Rv.nx; i++) Rv.bed[i + j * Rv.nx] = SeaY(Rv.x0 + i * C, Rv.z0 + j * C); Rv.lo = new Vector2(-1050, 60); Rv.hi = new Vector2(1050, 2900); Rv.wallows = new Vector3[0]; Rv.pools = pods.Select((p, i) => new River.Pool { at = new Vector2(p.x, p.z), r = new Vector2(300, 300), name = SeaLand.Names[i], hide = V(0, -900, 0), hideDir = Vector3.forward }).ToArray();
            var sun = new GameObject("Sun").AddComponent<UnityEngine.Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.gameObject.AddComponent<UniversalAdditionalLightData>(); var sky = Mat("Sky", "PS/Sky"); RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = .35f;
            var dl = go.AddComponent<Daylight>(); dl.sun = sun; dl.sky = sky; dl.hour = 7.6f; SeaLight(dl); var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProjectSetup.Set + "Look.asset"); Rv.Apply(); GameRig.AddSea(W);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, GameObjectUtility.GetStaticEditorFlags(t.gameObject) & ~StaticEditorFlags.BatchingStatic);
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include)) if (mf.sharedMesh && !AssetDatabase.Contains(mf.sharedMesh)) store.Add(mf.sharedMesh); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, SeaScene); Log($"shoals {string.Join(" ", sh.Select(q => $"{q.x:0},{q.z:0} deep {-SeaY(q.x, q.z):0}"))}"); Log("DONE");
        }
        static void SeaGround()
        {
            var g = new GameObject("Ground").transform; g.SetParent(root); void Patch(float x0, float z0, float wx, float wz, float c, bool hole, string name)
            {
                int n = Mathf.RoundToInt(wx / c), k = Mathf.RoundToInt(wz / c); var m = new MeshBits(); var ix = new int[(n + 1) * (k + 1)]; var near = sMeadows.Where(q => q.x > x0 - 100 && q.x < x0 + wx + 100 && q.z > z0 - 100 && q.z < z0 + wz + 100).ToArray(); var rk = sRocks.Where(q => q.x > x0 - 100 && q.x < x0 + wx + 100 && q.z > z0 - 100 && q.z < z0 + wz + 100).ToArray();
                for (int z = 0; z <= k; z++) for (int x = 0; x <= n; x++)
                {
                    float X = x0 + x * c, Z = z0 + z * c, y = SeaY(X, Z) - (hole ? 2 : 0), e = c * .5f; Vector3 nn = V(SeaY(X - e, Z) - SeaY(X + e, Z), 2 * e, SeaY(X, Z - e) - SeaY(X, Z + e)).normalized; float n1 = Nz.Fbm(V(X, 0, Z), .018f), n2 = Nz.Fbm(V(X, 40, Z), .010f), green = 0, stone = 0, vis = 1; foreach (var q in near) { float d = new Vector2(q.x - X, q.z - Z).magnitude; green = Mathf.Max(green, Mathf.Clamp01((q.w - d) / 16 + n1)); } foreach (var q in rk) { float d = new Vector2(q.x - X, q.z - Z).magnitude; stone = Mathf.Max(stone, Mathf.Clamp01(1.9f - d / q.w + n1)); vis = Mathf.Min(vis, Mathf.Clamp01(.35f + (d - q.w * .6f) / q.w)); }
                    float outer = SS(1000, 1200, Z), gravel = Mathf.Clamp01(stone * .8f + n2 * 1.5f * outer + Mathf.Clamp01(1.2f - Mathf.Abs(Z - 950) / 60) * (.3f + n1)), rock = Mathf.Clamp01(outer * (n1 * 1.6f + n2) - .15f + (1 - nn.y) * 3 * outer); if (y > 2) { green = Mathf.Clamp01((y - 4) * .15f + n1); gravel *= .3f; } if (mega) { if (new Vector2(X - MHaul.x, Z - MHaul.y).magnitude < 160) rock = 1; green = y > -2 ? 0 : green * .8f; if (y > 2) rock = Mathf.Clamp01((1 - nn.y) * 2.6f + n1 * .5f - .25f); }
                    ix[x + z * (n + 1)] = m.Add(V(X, y, Z), nn, Vector3.right, Vector3.forward, V4(X, y, Z, 1), new Color(green * .55f, rock, gravel, vis));
                }
                for (int z = 0; z < k; z++) for (int x = 0; x < n; x++) { float X = x0 + (x + .5f) * c, Z = z0 + (z + .5f) * c; if (hole && Mathf.Abs(X) < SeaX - 20 && Z > -230 && Z < 3030) continue; m.Quad(ix[x + z * (n + 1)], ix[x + (z + 1) * (n + 1)], ix[x + 1 + (z + 1) * (n + 1)], ix[x + 1 + z * (n + 1)]); } Put(g, m.ToMesh(name), bedMat, !hole);
            }
            for (int j = 0; j < 11; j++) for (int i = 0; i < 8; i++) { float w = SeaX * 2 / 8, z0 = -250 + j * 300; Patch(-SeaX + i * w, z0, w, 300, z0 > 2100 ? 12.5f : w / 46, false, $"Bottom {i} {j}"); } Patch(-3000, -900, 6000, 4500, 50, true, "Bottom beyond");
        }
        /// <summary>Rocks on the outer bank, higher than a whale is long, each of one or two stones with rubble round it.</summary>
        static void SeaStones(Material mat)
        {
            var g = new GameObject("Rocks").transform; g.SetParent(root); var kinds = Enumerable.Range(20, 6).Select(Boulder).ToArray(); foreach (var m in kinds) store.Add(m); int n = 0; void One(Vector3 p, float r, bool hit) { var b = Put(g, kinds[rnd.Next(6)], mat, hit); b.name = "Rock " + ++n; b.transform.SetPositionAndRotation(p, Quaternion.Euler(R(-16, 16), R(0, 360), R(-16, 16))); b.transform.localScale = V(r * R(.95f, 1.15f), r * R(1.15f, 1.7f), r * R(.95f, 1.1f)); }
            foreach (var q in sRocks) { One(V(q.x, q.y, q.z), q.w, true); int c = q.w > 20 ? 4 : 2; for (int i = 0; i < c; i++) { float a = R(0, 6.283f), d = q.w * R(.95f, 1.5f), x = q.x + Mathf.Cos(a) * d, z = q.z + Mathf.Sin(a) * d, r = q.w * R(.12f, .38f); One(OceanAt(x, z, r * .2f), r, r > 6); } } for (int i = 0; i < 420; i++) { float x = R(-1100, 1100), z = R(960, 2300); if (Nz.N(x * .01f, 61, z * .01f) < .05f) continue; float r = R(1, 5) * R(.5f, 1.2f); One(OceanAt(x, z, r * .1f), r, false); }
        }
        static void SeaGrass()
        {
            var g = new GameObject("Sea grass").transform; g.SetParent(root); var gr = new Cards(60); foreach (var q in sMeadows) for (int i = 0; i < q.w * q.w * .30f; i++) { float a = R(0, 6.283f), r = q.w * Mathf.Sqrt(R(0, 1)), x = q.x + Mathf.Cos(a) * r, z = q.z + Mathf.Sin(a) * r; if (r > q.w * .8f && Nz.N(x * .05f, 71, z * .05f) < 0) continue; Tuft(gr, OceanAt(x, z, -.3f), rnd.Next(4, 6), R(9, 17) * Mathf.Lerp(1.05f, .6f, r / q.w)); }
            for (int i = 0; i < 16000; i++) { float x = R(-1000, 1000), z = R(110, 1050), y = SeaY(x, z); if (y > -9 || y < -85 || Nz.N(x * .022f, 71, z * .022f) < .16f) continue; Tuft(gr, OceanAt(x, z, -.3f), 3, R(4, 9)); } for (int i = 0; i < 5000; i++) { var q = sRocks[rnd.Next(sRocks.Length)]; float a = R(0, 6.283f), d = q.w * R(.9f, 2.1f), x = q.x + Mathf.Cos(a) * d, z = q.z + Mathf.Sin(a) * d; Tuft(gr, OceanAt(x, z, -.3f), 3, R(5, 13)); }
            foreach (var m in gr.Build("Sea grass")) { var o = Put(g, m, leaf, false); o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; var l = o.AddComponent<LODGroup>(); l.SetLODs(new[] { new LOD(.075f, new Renderer[] { o.GetComponent<MeshRenderer>() }) }); l.RecalculateBounds(); } Debug.Log($"[World] blades of sea grass {gr.Count}");
            void Tuft(Cards c, Vector3 p, int n, float len) { for (int j = 0; j < n; j++) { Vector3 q = p + V(R(-1.6f, 1.6f), 0, R(-1.6f, 1.6f)), sd = V(R(-1, 1), 0, R(-1, 1)).normalized; c.Add(Leaf.Laurel, q, V(R(-.22f, .22f), 1, R(-.22f, .22f)), sd, len * R(.7f, 1.15f), R(.15f, .5f), .95f, R(.55f, .95f), R(0, .35f), .85f, q - V(0, 4, 0), 3, .13f); } }
        }
        static void SeaShore()
        {
            var K = new List<TreeKind> { Palm("S Palm A", 62, 1.8f, 9), Palm("S Palm B", 84, 2f, -7), Palm("S Palm C", 40, 1.7f, 14) }; foreach (var k in K) Object.DestroyImmediate(k.tmp); var tg = new GameObject("Palms").transform; tg.SetParent(root); var used = new List<Vector2>(); for (int i = 0; i < 40000 && used.Count < 230; i++) { float x = R(-1500, 1500), z = R(-420, 60), y = SeaY(x, z); if (y < 3) continue; var p = new Vector2(x, z); if (Nz.N(x * .012f, 51, z * .012f) < -.05f || used.Any(q => (q - p).sqrMagnitude < 23 * 23)) continue; used.Add(p); int k = rnd.Next(3); var o = new GameObject(K[k].name) { isStatic = true }; o.transform.SetParent(tg); o.transform.SetPositionAndRotation(V(x, y - .5f, z), Quaternion.Euler(0, R(0, 360), 0)); o.transform.localScale = Vector3.one * R(.9f, 1.25f); Stand(o, K[k], false); o.GetComponent<LODGroup>().localReferencePoint = V(0, 40, 0); }
            foreach (var k in K) { foreach (var m in k.hi) store.Add(m); foreach (var m in new[] { k.mid, k.low, k.moss, k.leaves, k.far, k.twigs }.Distinct()) if (m) store.Add(m); }
        }
    }
    public static partial class GameRig
    {
        /// <summary>You, your mother, the family, the one you meet, the calf, Basilosaurus, the shoals, rules and screen of the open sea.</summary>
        public static void AddSea(SeaLand w)
        {
            Import(); var R = w.GetComponent<River>(); var game = w.gameObject; var skin = Skin("Animals", "dorudon", .72f); var you = new GameObject("You") { layer = 2 }; you.transform.position = w.start; var c = new GameObject("Eyes").AddComponent<Camera>(); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .25f; c.farClipPlane = 5000; c.fieldOfView = 76; c.transform.position = you.transform.position; var d = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.TemporalAntiAliasing;
            var me = you.AddComponent<Fluke>(); me.cam = c; Animal Whale(string model, string name, float size, Material m) { var a = Creature(model, m, Vector3.zero, null, 8, 0); a.name = name; a.transform.localScale = Vector3.one * size; return a; }
            var own = Whale("dorudon", "Your body", 1, skin); foreach (var r in own.GetComponentsInChildren<Renderer>()) r.gameObject.layer = 2; me.body = own; own.gameObject.AddComponent<WhaleSnout>().who = me; Debug.Log($"[Animals] dorudon head bone {own.GetComponentsInChildren<Transform>().First(t => t.name == "head").position:0.0}");
            SeaKin Other(string name, float size) { var a = Whale("dorudon", name, size, skin); var q = a.gameObject.AddComponent<SeaKin>(); q.body = a; q.size = size; return q; } var ru = game.AddComponent<SeaRules>(); ru.mother = Other("Mother", 1.06f); ru.kin = new[] { Other("Family 1", 1), Other("Family 2", .94f), Other("Family 3", .78f) }; ru.mate = Other("Another of your kind", 1.02f); ru.calf = Other("Your calf", .42f);
            var ta = Whale("basilosaurus", "Basilosaurus", 1, Skin("Animals", "basilosaurus", .72f)); var ti = ta.gameObject.AddComponent<Titan>(); ti.body = ta; ti.size = 1; ti.middle = 9; ru.titan = ti;
            var fish = WorldBuilder.Herring(); var fp = Gen + "SeaFish.asset"; AssetDatabase.DeleteAsset(fp); AssetDatabase.CreateAsset(fish, fp);
            var fmat = AssetDatabase.LoadAssetAtPath<Material>(Gen + "SeaFish.mat"); if (!fmat) { fmat = new Material(Shader.Find("PS/Fish")); AssetDatabase.CreateAsset(fmat, Gen + "SeaFish.mat"); } fmat.enableInstancing = true; fmat.SetVector("_Bend", new Vector4(.055f, 7, 15, 0)); fmat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture>(Art + "Food/herring/herring_a.png")); EditorUtility.SetDirty(fmat);
            ru.balls = w.shoals.Select((p, i) => { var b = new GameObject("Shoal " + i).AddComponent<BaitBall>(); b.home = p; b.water = SeaLand.WaterAt(p); b.count = 150 + 25 * b.water; b.mesh = fish; b.mat = fmat; b.transform.position = p; return b; }).ToArray();
            game.AddComponent<SeaHud>(); var soft = AssetDatabase.LoadAssetAtPath<Material>(Gen + "Mote.mat"); var air = game.AddComponent<RiverAir>(); air.soft = soft; air.wide = 3.4f; game.AddComponent<Spray>().soft = soft; game.AddComponent<SeaCheck>(); Debug.Log("[Animals] open sea ready");
        }
    }
}
