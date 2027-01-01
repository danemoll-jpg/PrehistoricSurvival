using System;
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
    // Builds the river scene from nothing: a big pool, a run that falls dry, a small pool, a way over land with wet hollows, and the lake that lasts. The sun rises over the lake (+z).
    public static partial class WorldBuilder
    {
        public const string RiverScene = "Assets/_Project/Scenes/River.unity", TitleScene = "Assets/_Project/Scenes/Title.unity"; static Material bedMat, waterMat;
        static readonly (Vector2 at, Vector2 r, float deep, float edge)[] Pools = { (new Vector2(0, 0), new Vector2(112, 140), 24, 0), (new Vector2(20, 292), new Vector2(76, 70), 15.5f, 0), (new Vector2(0, 748), new Vector2(210, 160), 27, -5) };
        static readonly Vector2[] Run1 = { new Vector2(8, 100), new Vector2(-6, 165), new Vector2(18, 250) }, Way = { new Vector2(22, 335), new Vector2(-8, 405), new Vector2(12, 478), new Vector2(-4, 548), new Vector2(6, 620) }, Hollows = { new Vector2(-8, 405), new Vector2(12, 478), new Vector2(-4, 545) };
        static float SS(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static float Along(Vector2[] p, Vector2 q) { float b = 1e9f; for (int i = 0; i < p.Length - 1; i++) { Vector2 ab = p[i + 1] - p[i]; float t = Mathf.Clamp01(Vector2.Dot(q - p[i], ab) / ab.sqrMagnitude); b = Mathf.Min(b, (q - p[i] - ab * t).magnitude); } return b; }
        public static float RiverY(float x, float z)
        {
            var q = new Vector2(x + Nz.N(x * .021f, 3, z * .021f) * 16, z + Nz.N(x * .021f, 11, z * .021f) * 16); float land = 8.5f + Nz.N(x * .008f, 3, z * .008f) * 7 + Nz.N(x * .03f, 7, z * .03f) * 3 + Mathf.Max(0, Mathf.Abs(x) - 190) * .03f, h = land;
            foreach (var (at, r, deep, edge) in Pools) { Vector2 e = (q - at) / r; float m = e.magnitude, s = m < 1 ? edge - 3 * SS(1, .86f, m) - (deep - 3) * SS(.9f, .38f, m) : edge + (m - 1) * Mathf.Min(r.x, r.y) * .17f; h = Solid.SMin(h, s, 2.5f); }
            float d = Along(Run1, q); h = Solid.SMin(h, d < 24 ? -2.6f + d * d / 576f * 2.6f : (d - 24) * .2f, 2); d = Along(Way, q); h = Solid.SMin(h, 2.1f + Nz.N(x * .05f, 5, z * .05f) * .9f + (d < 26 ? d * d / 676f * 1.6f : 1.6f + (d - 26) * .16f), 2.5f);
            h += Nz.N(x * .085f, 1, z * .085f) * .75f + Nz.N(x * .26f, 5, z * .26f) * .20f; foreach (var w in Hollows) { float k = new Vector2(x - w.x, z - w.y).magnitude; h = Mathf.Lerp(h, 2.0f - 1.3f * Mathf.Exp(-k * k / 52f) * 1.1f, Mathf.Clamp01(1.5f - k / 11f)); } return h;
        }
        static Vector3 Rv(float x, float z, float up = 0) => V(x, RiverY(x, z) + up, z);

        public static void River()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); void Log(string s) => Debug.Log($"[World] {clock.Elapsed.TotalSeconds:0.0}s {s}"); rnd = new System.Random(3750); limbs.Clear(); Directory.CreateDirectory(Gen); ProjectSetup.Run();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); root = new GameObject("World").transform; AssetDatabase.DeleteAsset(Gen + "RiverMeshes.asset"); var holder = ScriptableObject.CreateInstance<MeshHolder>(); AssetDatabase.CreateAsset(holder, Gen + "RiverMeshes.asset"); store = new MeshStore { main = holder }; Mats();
            bedMat = Mat("Bed", "PS/Bed"); foreach (var (a, b) in new[] { ("Mud", "mud"), ("Stone", "gravel"), ("Leaf", "litter"), ("Green", "moss"), ("Dry", "cracked") }) { bedMat.SetTexture("_" + a + "A", T(b + "_a")); bedMat.SetTexture("_" + a + "N", T(b + "_n")); } waterMat = Mat("Water", "PS/Water");
            BedMesh(); Log("bed"); var go = new GameObject("Game"); var R = go.AddComponent<River>(); var pools = Logs(R); Log("logs"); Physics.SyncTransforms(); Light(); Log("light"); Growth(pools.Select(p => p.hide).ToArray()); Log("plants"); FirstForest(); Log("forest");
            var w = new Mesh { name = "Water" }; w.vertices = new[] { V(-1400, 0, -1100), V(1400, 0, -1100), V(1400, 0, 2300), V(-1400, 0, 2300) }; w.triangles = new[] { 0, 2, 1, 0, 3, 2 }; w.RecalculateBounds(); var wo = Put(root, w, waterMat, false); wo.isStatic = false; wo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; R.surface = wo.transform;
            foreach (var h in Hollows) { var c = new Mesh { name = "Puddle" }; var v = new List<Vector3> { Vector3.zero }; var t = new List<int>(); for (int i = 0; i <= 24; i++) { float a = i * Mathf.PI / 12; v.Add(V(Mathf.Cos(a) * 12, 0, Mathf.Sin(a) * 12)); if (i > 0) { t.Add(0); t.Add(i + 1); t.Add(i); } } c.SetVertices(v); c.SetTriangles(t, 0); c.RecalculateBounds(); var o = Put(root, c, waterMat, false); o.transform.position = Rv(h.x, h.y, .78f); o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
            const float C = 2.5f; R.cell = C; R.x0 = -260; R.z0 = -230; R.nx = 209; R.nz = 485; R.bed = new float[R.nx * R.nz]; for (int j = 0; j < R.nz; j++) for (int i = 0; i < R.nx; i++) R.bed[i + j * R.nx] = RiverY(R.x0 + i * C, R.z0 + j * C); R.lo = new Vector2(-150, -150); R.hi = new Vector2(150, 880); R.wallows = Hollows.Select(q => Rv(q.x, q.y, .6f)).ToArray(); R.nest = Rv(68, 640, 1.2f); R.pools = pools;
            var spots = new List<River.Spot>(); for (int i = 0; i < 4000 && spots.Count < 44; i++) { float x = R0(-130, 130), z = R0(-150, 700), y = RiverY(x, z); bool worm = spots.Count % 2 == 0; if (worm ? y < -1.2f || y > 2.6f : y < .8f || y > 6.5f) continue; if (spots.Any(s => (s.pos - V(x, y, z)).magnitude < 22)) continue; spots.Add(new River.Spot { kind = worm ? Food.Grub : Food.Beetle, pos = V(x, y, z), normal = Vector3.up }); } R.spots = spots.ToArray(); Log($"food on land {spots.Count}, nest {R.nest:0.0}, hides {string.Join(" ", pools.Select(p => p.hide.ToString("0.0")))}");
            var sun = new GameObject("Sun").AddComponent<UnityEngine.Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.gameObject.AddComponent<UniversalAdditionalLightData>(); var sky = Mat("Sky", "PS/Sky"); RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = .35f;
            var dl = go.AddComponent<Daylight>(); dl.sun = sun; dl.sky = sky; dl.minutesPerDay = 10; dl.haze = .55f; dl.Apply(); var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProjectSetup.Set + "Look.asset"); R.Apply(); GameRig.AddRiver(R);
            // batching would store a copy of the mesh for every tree
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, GameObjectUtility.GetStaticEditorFlags(t.gameObject) & ~StaticEditorFlags.BatchingStatic);
            foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include)) if (mf.sharedMesh && !AssetDatabase.Contains(mf.sharedMesh)) store.Add(mf.sharedMesh); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, RiverScene); Log("DONE");
        }
        static float R0(float a, float b) => R(a, b);
        public static void RiverMake() { River(); Title(); ProjectSetup.Build(); }
        /// <summary>Only the living things of the river again, without rebuilding it, then a build.</summary>
        public static void RiverAgain()
        {
            var sc = EditorSceneManager.OpenScene(RiverScene); ProjectSetup.Run(); Mats(); var R = UnityEngine.Object.FindAnyObjectByType<River>(); foreach (var g in sc.GetRootGameObjects()) if (g.name is not ("World" or "Game" or "Sun" or "Look")) UnityEngine.Object.DestroyImmediate(g); foreach (var t in new[] { typeof(RiverRules), typeof(RiverHud), typeof(RiverCheck), typeof(RiverAir) }) UnityEngine.Object.DestroyImmediate(R.GetComponent(t)); while (R.transform.childCount > 0) UnityEngine.Object.DestroyImmediate(R.transform.GetChild(0).gameObject);
            R.GetComponent<Daylight>().Apply(); R.Apply(); GameRig.AddRiver(R); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(sc); Title(); ProjectSetup.Build();
        }
        public static void TitleMake() { Title(); ProjectSetup.Build(); }
        static void Title()
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var c = new GameObject("Eyes").AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.cullingMask = 0; c.gameObject.AddComponent<AudioListener>(); c.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false; var t = new GameObject("Title").AddComponent<Title>();
            Texture2D P(string n) { var p = "Assets/_Project/Art/Title/" + n + ".jpg"; var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null) return null; if (ti.mipmapEnabled || ti.maxTextureSize != 2048) { ti.mipmapEnabled = false; ti.maxTextureSize = 2048; ti.npotScale = TextureImporterNPOTScale.None; ti.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            t.poster = P("poster"); t.stream = P("stream"); t.mouth = P("estuary"); t.sea = P("sea"); t.valley = P("valley"); t.cat = P("cat"); t.ape = P("ape"); t.lake = P("lake"); t.ice = P("ice"); t.swamp = P("swamp"); t.owl = P("owl"); t.giant = P("giant"); t.mammoth = P("mammoth"); t.lion = P("lion"); t.gorgon = P("gorgon"); t.dawn = P("dawn"); t.mega = P("mega"); t.glide = P("glide"); EditorSceneManager.SaveScene(sc, TitleScene); EditorBuildSettings.scenes = ProjectSetup.Scenes.Where(File.Exists).Select(s => new EditorBuildSettingsScene(s, true)).ToArray();
        }

        static void BedMesh()
        {
            var g = new GameObject("Ground").transform; g.SetParent(root); g.gameObject.isStatic = true;
            void Patch(float x0, float z0, float wx, float wz, float c, bool hole, float drop, string name)
            {
                int n = Mathf.RoundToInt(wx / c), k = Mathf.RoundToInt(wz / c); var m = new MeshBits(); var ix = new int[(n + 1) * (k + 1)]; for (int z = 0; z <= k; z++) for (int x = 0; x <= n; x++)
                {
                    float X = x0 + x * c, Z = z0 + z * c, y = RiverY(X, Z) - drop; float e = hole ? 4 : .6f; Vector3 nn = V(RiverY(X - e, Z) - RiverY(X + e, Z), 2 * e, RiverY(X, Z - e) - RiverY(X, Z + e)).normalized; float n1 = Nz.Fbm(V(X, 0, Z), .05f), n2 = Nz.Fbm(V(X, 40, Z), .032f), run = Mathf.Min(Along(Run1, new Vector2(X, Z)), Along(Way, new Vector2(X, Z)));
                    float green = Mathf.Clamp01((y - 1.8f) * .30f + n1 * 1.3f - .1f) * Mathf.Clamp01(run / 26 - .3f), leaves = Mathf.Clamp01((y - 3.6f) * .22f + n2 * 1.4f + .1f) * Mathf.Clamp01(run / 30 - .3f), stone = Mathf.Clamp01(n2 * 2.2f - .35f) * Mathf.Clamp01(1.2f - Mathf.Abs(y + 2) * .11f) + Mathf.Clamp01(1.1f - run / 14) * Mathf.Clamp01(n1 * 1.8f + .15f); ix[x + z * (n + 1)] = m.Add(V(X, y, Z), nn, Vector3.right, Vector3.forward, V4(X, y, Z, 1), new Color(green, leaves, Mathf.Clamp01(stone), .85f));
                }
                for (int z = 0; z < k; z++) for (int x = 0; x < n; x++) { float X = x0 + (x + .5f) * c, Z = z0 + (z + .5f) * c; if (hole && Mathf.Abs(X) < 252 && Z > -222 && Z < 972) continue; m.Quad(ix[x + z * (n + 1)], ix[x + (z + 1) * (n + 1)], ix[x + 1 + (z + 1) * (n + 1)], ix[x + 1 + z * (n + 1)]); } Put(g, m.ToMesh(name), bedMat, true);
            }
            for (int j = 0; j < 12; j++) for (int i = 0; i < 5; i++) Patch(-260 + i * 104, -230 + j * 101, 104, 101, i is > 0 and < 4 ? 1 : 2.6f, false, 0, $"Ground {i} {j}"); Patch(-1106, -1034, 2212, 2954, 14, true, .5f, "Ground -1080");
        }
        static River.Pool[] Logs(River water)
        {
            var spot = new (float x, float z, float yaw)[] { (-60, 6, 8), (52, 300, 70), (-62, 652, 40) }; var P = new River.Pool[3];
            for (int i = 0; i < 3; i++)
            {
                var (x, z, yaw) = spot[i]; Vector3 d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; float ya = RiverY(x + d.x * 12, z + d.z * 12), yb = RiverY(x - d.x * 12, z - d.z * 12); Vector3 c = V(x, 0, z), a = c + d * 14 + V(0, ya + 3.1f, 0), b = c - d * 14 + V(0, yb + 3.1f, 0), m = (a + b) / 2; m.y = Mathf.Max(m.y, RiverY(x, z) + 3.1f);
                var s = new Solid { name = "Hollow log " + i }; var l = s.Add(new[] { b - d * 3, m, a + d * 3 }, new[] { 5.4f, 5.7f, 5.0f }, .5f, .34f); s.Add(new[] { m + V(0, 3, 0), m + V(d.z * 5, 9, -d.x * 5), m + V(d.z * 8, 13, -d.x * 8) }, new[] { 1.5f, 1f, .4f }, .5f); var hole = new Branch(new[] { b - d * 8, m, a + d * 8 }, new[] { 4.0f, 3.5f, 3.9f }); s.hollow = q => hole.BoxDist(q) > 3 ? 9 : hole.Dist(q, out _, out _) + Nz.Fbm(q, .25f) * .6f;
                var g = new GameObject("Hollow log").transform; g.SetParent(root); g.gameObject.isStatic = true; foreach (var mesh in s.Build(m - V(26, 12, 26), m + V(26, 17, 26), .5f)) Put(g, mesh, mossy, true); P[i] = new River.Pool { at = Pools[i].at, r = Pools[i].r, hide = m, hideDir = (a - b).normalized, name = i == 0 ? "The big pool" : i == 1 ? "The small pool" : "The lake" };
            }
            // sunken trunks and branches, a few shapes used many times
            var kinds = new List<List<Mesh>>(); for (int k = 0; k < 4; k++) { var s = new Solid { name = "Driftwood " + k }; float L = k < 2 ? 26 : 14; s.Add(new[] { V(0, 0, -L), V(R(-2, 2), R(0, 2), 0), V(R(-3, 3), R(-1, 2), L) }, new[] { 2.6f - k * .35f, 2.2f - k * .3f, 1.1f }, .55f, .3f); for (int i = 0; i < 3 + k; i++) { float z = R(-.5f, .9f) * L, a = R(.2f, 2.9f), l = R(5, 14); Vector3 d = V(Mathf.Cos(a), Mathf.Sin(a) * .8f, R(.2f, .9f)); s.Add(new[] { V(0, .5f, z), V(0, .5f, z) + d * l * .5f, V(0, 0, z) + d * l + V(0, R(-1, 2), 0) }, new[] { 1f, .6f, .2f }, .5f, .2f); } kinds.Add(s.Build(V(-22, -6, -L - 4), V(22, 18, L + 4), .55f, 1e5f)); }
            var dw = new GameObject("Driftwood").transform; dw.SetParent(root); int n = 0; var used = new List<Vector2>(); for (int i = 0; i < 3000 && n < 46; i++)
            {
                float x = R(-140, 140), z = R(-150, 760), y = RiverY(x, z); if (y > 3.5f || y < -20) continue; if (Along(Way, new Vector2(x, z)) < 12 && z > 330 && z < 640 || Along(Run1, new Vector2(x, z)) < 26 && z > 88 || used.Any(u => (u - new Vector2(x, z)).magnitude < 24) || P.Any(p => new Vector2(p.hide.x - x, p.hide.z - z).magnitude < 34) || new Vector2(x - 68, z - 640).magnitude < 22) continue; used.Add(new Vector2(x, z));
                var o = new GameObject("Driftwood " + n) { isStatic = true }; o.transform.SetParent(dw); Vector3 nn = V(RiverY(x - 6, z) - RiverY(x + 6, z), 12, RiverY(x, z - 6) - RiverY(x, z + 6)).normalized; var f = Vector3.ProjectOnPlane(Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward, nn).normalized; o.transform.SetPositionAndRotation(V(x, y + .6f, z), Quaternion.LookRotation(f, nn) * Quaternion.Euler(R(-6, 6), 0, 0)); foreach (var m in kinds[n % 4]) Put(o.transform, m, mossy, true); n++;
            }
            foreach (var l in kinds) foreach (var m in l) { var c = m.colors; for (int i = 0; i < c.Length; i++) c[i].a = .8f; m.colors = c; } return P;
        }
        static void Growth(Vector3[] hides)
        {
            var g = new GameObject("Leaves").transform; g.SetParent(root); var big = new Cards(52); var low = new Cards(40); int a1 = 0, a2 = 0, a3 = 0;
            for (int i = 0; i < 60000; i++)
            {
                float x = R(-190, 190), z = R(-200, 940), y = RiverY(x, z); var p = V(x, y, z); float clump = Nz.N(x * .045f, 21, z * .045f), way = Along(Way, new Vector2(x, z)), run = Along(Run1, new Vector2(x, z)); if (way < 10 || run < 12 && y > -2.4f || Hollows.Any(h => (h - new Vector2(x, z)).magnitude < 12) || hides.Any(h => new Vector2(h.x - x, h.z - z).magnitude < 17)) continue; bool nest = new Vector2(x - 68, z - 640).magnitude < 26;
                if (y > 1.4f && y < 14 && clump > -.05f && rnd.NextDouble() < .20f)
                {   // Rhacophyton: sprawling, bushy, waist high to a fish... that is, over your head
                    int n = rnd.Next(6, 10); float len = R(4, 9), sh = R(.62f, 1.05f); for (int j = 0; j < n; j++) { float b = j * 6.283f / n + R(-.3f, .3f); Vector3 d = V(Mathf.Cos(b), R(.6f, 1.7f), Mathf.Sin(b)); big.Add(Leaf.Fern, p - V(0, .3f, 0), d, V(-Mathf.Cos(b), .6f, -Mathf.Sin(b)), len * R(.75f, 1.15f), R(.7f, 1.6f), .9f, sh, rnd.NextDouble() < .1 ? .5f : 0, .3f, p - V(0, len * .4f, 0), 4); } a1++;
                }
                else if (y > -2.2f && y < 3.2f && clump < .02f && rnd.NextDouble() < .24f)
                {   // clubmosses at the water's edge, straight up
                    int n = rnd.Next(2, 6); for (int j = 0; j < n; j++) { Vector3 q = p + V(R(-1.4f, 1.4f), -.2f, R(-1.4f, 1.4f)), sd = V(R(-1, 1), 0, R(-1, 1)).normalized; float len = R(1.6f, 4.6f), sh = R(.7f, 1.1f); Vector3 d = V(R(-.14f, .14f), 1, R(-.14f, .14f)); for (int c = 0; c < 2; c++) low.Add(Leaf.Redwood, q, d, c == 0 ? sd : Vector3.Cross(d, sd), len, .15f, .95f, sh, .12f, .16f, q - V(0, 2, 0), 3); } a2++;
                }
                else if (y < -2 && y > -15 && (nest || Nz.N(x * .06f, 33, z * .06f) > .12f) && rnd.NextDouble() < (nest ? .8f : .42f))
                {   // stoneworts and weed that sway in the water
                    int n = rnd.Next(4, 9); for (int j = 0; j < n; j++) { Vector3 q = p + V(R(-1.2f, 1.2f), -.2f, R(-1.2f, 1.2f)), sd = V(R(-1, 1), 0, R(-1, 1)).normalized; float len = R(1.2f, Mathf.Min(4.2f, -y * .5f)); low.Add(Leaf.Redwood, q, V(R(-.3f, .3f), 1, R(-.3f, .3f)), sd, len, .3f, .9f, R(.36f, .62f), R(.25f, .7f), .75f, q - V(0, 2, 0), 4); } a3++;
                }
            }
            var lit = new Cards(40); for (int i = 0; i < 9000; i++) { float x = R(-170, 170), z = R(-190, 700), y = RiverY(x, z); if (y < -13 || Nz.N(x * .05f, 3, z * .05f) < -.05f && y < 1) continue; var n = V(RiverY(x - .6f, z) - RiverY(x + .6f, z), 1.2f, RiverY(x, z - .6f) - RiverY(x, z + .6f)).normalized; lit.Add(rnd.NextDouble() < .7 ? Leaf.DeadRedwood : Leaf.Fibre, V(x, y, z) + n * .07f, Vector3.Cross(n, UnityEngine.Random.onUnitSphere).normalized, n, R(1.2f, 3.2f), -.5f * R(-.2f, 1), .8f, R(.35f, .75f), 0, 0, null, 2); }
            foreach (var m in big.Build("Fronds")) Put(g, m, leaf, false); foreach (var c in new[] { low, lit }) foreach (var m in c.Build("Low")) { var o = Put(g, m, leaf, false); if (c == lit) o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.17f, new Renderer[] { o.GetComponent<MeshRenderer>() }) }); lod.RecalculateBounds(); }
            Debug.Log($"[World] plants: bushes {a1}, clubmoss {a2}, water plants {a3}, cards {big.Count + low.Count + lit.Count}");
        }
        /// <summary>Archaeopteris, the first tall trees: a trunk like a conifer's, branches like flat fern fronds.</summary>
        static void FirstForest()
        {
            var g = new GameObject("First forest").transform; g.SetParent(root); var kinds = new List<(Mesh hi, Mesh low, List<Mesh> leaves, Mesh twig)>(); for (int k = 0; k < 5; k++)
            {
                limbs.Clear(); float r = R(2.6f, 5f), h = R(120, 215); var s = new Solid { name = "Archaeopteris " + k }; s.Add(new[] { V(0, -6, 0), V(R(-1, 1), 8, R(-1, 1)), V(R(-4, 4), h * .5f, R(-4, 4)), V(R(-7, 7), h, R(-7, 7)) }, new[] { r * 1.6f, r * 1.05f, r * .72f, r * .1f }, .35f, .35f); Roots(s, Vector3.zero, r, 5, r * 2.6f); int nb = 20; for (int i = 0; i < nb; i++) { float f = .30f + .68f * i / nb, a = i * 2.4f; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); float l = Mathf.Lerp(46, 10, Mathf.Pow((f - .3f) / .7f, 1.2f)) * R(.8f, 1.1f); limbs.Add((s, s.Add(new[] { V(0, h * f - 3, 0), V(0, h * f + l * .10f, 0) + d * l * .45f, V(0, h * f + l * .04f, 0) + d * l }, new[] { 1.3f - f * .7f, .8f - f * .4f, .15f }, .3f, .15f), "crown")); }
                var hi = s.Build(V(-60, -8, -60), V(60, h + 12, 60), 1.2f, 1e5f)[0]; var low = s.Build(V(-60, -8, -60), V(60, h + 12, 60), 2.6f, 1e5f)[0]; foreach (var m in new[] { hi, low }) { var v = m.vertices; var c = m.colors; for (int i = 0; i < c.Length; i++) c[i].a = Mathf.Lerp(.65f, .85f, v[i].y / h); m.colors = c; }
                var cards = new Cards(1e4f); var tw = new MeshBits(); foreach (var (_, b, _) in limbs) for (int i = 0; i < 7; i++) { float f = .22f + .78f * i / 6f; var p = b.At(f, out _); int seg = Mathf.Min((int)(f * (b.p.Length - 1)), b.p.Length - 2); Vector3 z = b.Z[seg], side = Vector3.Cross(Vector3.up, z).normalized; for (int sd = -1; sd <= 1; sd += 2) { if (i == 6 && sd > 0) break; Vector3 d = i == 6 ? z : (side * sd + z * R(.5f, .9f)).normalized; float len = b.s[^1] * R(.30f, .42f) * (1.15f - f * .5f); Vector3 q = p + d * len; Twig(tw, p, p + d * len * .5f, q, .14f); for (int j = 0; j < 4; j++) { float e = .15f + j * .25f; Vector3 at = p + d * len * e, s2 = Vector3.Cross(Vector3.up, d).normalized; cards.Add(Leaf.Fern, at, (d + s2 * (j % 2 == 0 ? .8f : -.8f)).normalized, (Vector3.up + V(R(-.3f, .3f), 0, R(-.3f, .3f))).normalized, len * R(.55f, .8f), R(.35f, .9f), .85f, R(.72f, 1.08f), rnd.NextDouble() < .07 ? .5f : 0, .35f, p - V(0, len, 0), 3); } cards.Add(Leaf.Fern, at_(p, d, len * .8f), d, Vector3.up, len * .7f, .7f, .85f, R(.8f, 1.1f), 0, .4f, p - V(0, len, 0), 3); } }
                kinds.Add((hi, low, cards.Build("Archaeopteris leaves " + k), tw.ToMesh("Archaeopteris twigs " + k)));
            }
            var placed = new List<Vector2>(); int n = 0; for (int i = 0; i < 9000 && n < 170; i++)
            {
                bool near = n < 95; float x = near ? R(-200, 200) : R(-620, 620), z = near ? R(-190, 940) : R(-560, 1500), y = RiverY(x, z); if (y < (near ? 3.4f : 5)) continue; var p = new Vector2(x, z); if (Along(Way, p) < 21 || Along(Run1, p) < 27 || placed.Any(q => (q - p).magnitude < (near ? 26 : 44))) continue; if (Mathf.Abs(x) < 70 && z > 905) continue; placed.Add(p); var (hi, low, lv, tw) = kinds[rnd.Next(5)]; var o = new GameObject("Tree " + n++) { isStatic = true }; o.transform.SetParent(g); Vector3 lean = V(RiverY(x + 9, z) - RiverY(x - 9, z), 0, RiverY(x, z + 9) - RiverY(x, z - 9)) * -.007f; o.transform.SetPositionAndRotation(V(x, y - .6f, z), Quaternion.FromToRotation(Vector3.up, (Vector3.up + lean).normalized) * Quaternion.Euler(0, R(0, 360), 0)); o.transform.localScale = Vector3.one * R(.62f, 1.12f);
                var a = Put(o.transform, hi, mossy, near); var b = Put(o.transform, low, mossy, false); var rs = lv.Select(m => (Renderer)Put(o.transform, m, leaf, false).GetComponent<MeshRenderer>()).ToList(); var tr = Put(o.transform, tw, mossy, false).GetComponent<MeshRenderer>(); var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(1.0f, rs.Append(a.GetComponent<MeshRenderer>()).Append(tr).ToArray()), new LOD(.005f, rs.Append(b.GetComponent<MeshRenderer>()).ToArray()) }); lod.RecalculateBounds();
            }
            limbs.Clear(); Debug.Log($"[World] trees {n}, each {kinds[0].hi.triangles.Length / 3} / {kinds[0].low.triangles.Length / 3} + leaves {kinds[0].leaves.Sum(m => m.triangles.Length / 3)}");
        }
        static Vector3 at_(Vector3 p, Vector3 d, float l) => p + d * l;
    }
    public static partial class GameRig
    {
        static Fish Swims(string n, Material m, Transform parent, string mid, float length)
        {
            var a = Creature(n, m, Vector3.zero, parent, 3, .3f); var g = a.gameObject; Object.DestroyImmediate(a); var x = g.transform.GetChild(0); x.position -= g.GetComponentsInChildren<Transform>().First(t => t.name == mid).position; var f = g.AddComponent<Fish>(); f.length = length; return f;
        }
        public static void AddRiver(River w)
        {
            Import(); var game = w.gameObject; var you = new GameObject("You") { layer = 2 }; you.transform.position = w.pools[0].hide; var c = new GameObject("Eyes").AddComponent<Camera>(); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .06f; c.farClipPlane = 1800; c.fieldOfView = 76; c.transform.position = w.pools[0].hide; var d = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.TemporalAntiAliasing;
            var me = you.AddComponent<Swimmer>(); me.cam = c; var tik = Skin("Animals", "tiktaalik", .75f); var own = Swims("tiktaalik", tik, null, "chest", 9); own.name = "Your shadow"; foreach (var r in own.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; me.body = own;
            var arms = new GameObject("Fins"); arms.transform.SetParent(you.transform, false); var am = Creature("tiktaalik", tik, Vector3.zero, null, 3, .3f); var inner = am.transform.GetChild(0); inner.SetParent(arms.transform, false); Object.DestroyImmediate(am.gameObject); var fins = arms.AddComponent<Fins>(); fins.who = me; fins.skin = inner.GetComponentInChildren<SkinnedMeshRenderer>(); fins.skin.shadowCastingMode = ShadowCastingMode.Off;
            // the hunters: a big one, a smaller one in the small pool, and the biggest in the lake
            var hunters = new[] { 1f, .72f, 1.15f }.Select((s, i) => { var f = Swims("hyneria", Skin("Animals", "hyneria", .7f), null, "spine", 30 * s); f.name = "Hyneria " + (i + 1); f.transform.localScale = Vector3.one * s; f.transform.position = new Vector3(w.pools[i].at.x, -9, w.pools[i].at.y); f.gameObject.AddComponent<SkyProbe>().up = 6; var b = f.gameObject.AddComponent<BigFish>(); b.body = f; b.pool = i; b.size = s; return b; }).ToArray();
            // others of your kind, in the lake
            for (int i = 0; i < 2; i++) { var f = Swims("tiktaalik", tik, null, "chest", 14); f.name = "Tiktaalik " + (i + 1); f.transform.localScale = Vector3.one * (1.5f - i * .2f); f.speed = .5f; f.transform.SetPositionAndRotation(w.nest + new Vector3(i == 0 ? -7 : 8, i == 0 ? .8f : 1.2f, i == 0 ? 5 : 9), Quaternion.Euler(0, i == 0 ? 130 : 230, 0)); f.gameObject.AddComponent<SkyProbe>().up = 3; }
            var tpl = new GameObject("Food models").transform; tpl.SetParent(game.transform, false); var minnow = new GameObject("minnow"); minnow.transform.SetParent(tpl, false); var mm = Bite("minnow", minnow.transform, .8f); Turn(mm, minnow.transform); minnow.SetActive(false);
            var shoals = new List<Shoal>(); foreach (var (pool, n) in new[] { (0, 6), (1, 5), (2, 7) }) for (int i = 0; i < n; i++) { var s = new GameObject($"Shoal {pool} {i}").AddComponent<Shoal>(); s.pool = pool; s.model = minnow; s.count = 7 + i % 3; shoals.Add(s); }
            var crawl = w.spots.Select((s, i) => { bool worm = s.kind == Food.Grub; var g = new GameObject((worm ? "Worm " : "Millipede ") + i); g.transform.position = s.pos; var b = Bite(worm ? "worm" : "millipede", g.transform, .7f); Turn(b, g.transform); var q = g.AddComponent<Crawler>(); q.worm = worm; return q; }).ToArray();
            var ru = game.AddComponent<RiverRules>(); ru.hunters = hunters; ru.shoals = shoals.ToArray(); ru.crawlers = crawl; game.AddComponent<RiverHud>(); var air = game.AddComponent<RiverAir>(); Material Mo(string n, float lf) { var p = Gen + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("PS/Mote")); AssetDatabase.CreateAsset(m, p); } m.SetFloat("_Leaf", lf); m.SetFloat("_Fire", 0); m.SetFloat("_Dst", 10); EditorUtility.SetDirty(m); return m; } air.soft = Mo("Mote", 0); game.AddComponent<RiverCheck>(); Debug.Log($"[Animals] river: {shoals.Count} shoals, {crawl.Length} on the banks");
        }
        /// <summary>Bakes a food model so that its own axes are the world's, nose along +z: the swimming bend in the shader works along z.</summary>
        static readonly Dictionary<string, Mesh> turned = new Dictionary<string, Mesh>();
        static void Turn(GameObject g, Transform root)
        {
            var f = g.GetComponentInChildren<MeshFilter>(); var p = Gen + g.name + "_turned.asset"; var old = f.sharedMesh; if (!turned.TryGetValue(g.name, out var m) || !m) { turned[g.name] = m = new Mesh { name = g.name }; var M = root.worldToLocalMatrix * f.transform.localToWorldMatrix; m.vertices = old.vertices.Select(v => M.MultiplyPoint3x4(v)).ToArray(); m.normals = old.normals.Select(v => M.MultiplyVector(v).normalized).ToArray(); m.tangents = old.tangents.Select(v => { var q = M.MultiplyVector(v).normalized; return new Vector4(q.x, q.y, q.z, v.w); }).ToArray(); m.uv = old.uv; m.triangles = old.triangles; m.RecalculateBounds(); AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); Debug.Log($"[Animals] {m.name}: {m.bounds.size:0.00}"); }
            f.sharedMesh = m; f.transform.SetParent(root, false); f.transform.localPosition = Vector3.zero; f.transform.localRotation = Quaternion.identity; f.transform.localScale = Vector3.one; if (g != f.gameObject) Object.DestroyImmediate(g);
        }
    }
}
