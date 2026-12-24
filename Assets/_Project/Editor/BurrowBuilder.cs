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
    // Builds the dry land of the burrower chapter: a riverbed with two waterholes, banks of soft earth, stone, and the dead trees of the world before. All of it can be dug.
    public static partial class WorldBuilder
    {
        public const string BurrowScene = "Assets/_Project/Scenes/Burrow.unity"; static Material earthMat, deadWood; const int LN = 481; const float L0 = -240;
        static readonly (float x, float r, float floor)[] Holes = { (-95, 31, -9.2f), (112, 25, -8.0f) }; static readonly (float x, float z, float r, float h)[] Crags = { (96, 118, 26, 7), (-152, 98, 30, 9), (30, -104, 24, 6), (-60, -128, 34, 8), (176, -70, 32, 9), (150, 176, 30, 8) };
        static readonly Vector2 HomeHill = new Vector2(-15, 122), HighHill = new Vector2(34, 178); static readonly Vector3 DenAt = new Vector3(-15, 0, 86);
        static float Bedline(float x) => 30 * Mathf.Sin(x * .012f + .4f) + 13 * Mathf.Sin(x * .029f + 1) - 14;
        static float Hump(float x, float z, Vector2 c, float r) { float d = new Vector2(x - c.x, z - c.y).magnitude / r; return Mathf.Exp(-d * d); }
        static float Stone(float x, float z) { float m = 0; foreach (var c in Crags) m = Mathf.Max(m, SS(c.r, c.r * .55f, new Vector2(x - c.x, z - c.z).magnitude + Nz.N(x * .06f, 9, z * .06f) * 13)); return m * Mathf.Clamp01((new Vector2(x - DenAt.x, z - DenAt.z).magnitude - 34) / 8); }
        public static float LandY(float x, float z)
        {
            float d = Mathf.Abs(z - Bedline(x) + Nz.N(x * .03f, 2, z * .03f) * 9), side = z > Bedline(x) ? 1 : -1, bend = Mathf.Cos(x * .012f + .4f), w = 25 + 7 * Mathf.Sin(x * .021f), bank = Mathf.Lerp(30, 13, .5f + .5f * side * Mathf.Sin(x * .024f + 1)); float land = 7.6f + Nz.N(x * .008f, 3, z * .008f) * 4.5f + Nz.N(x * .024f, 7, z * .024f) * 2 + 7.5f * Hump(x, z, HomeHill, 46) + 12 * Hump(x, z, HighHill, 44), edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); land += Mathf.Max(0, edge - 195) * .10f * (1 + Nz.N(x * .012f, 21, z * .012f));
            float bar = Nz.N(x * .034f, 5, z * .05f), bed = -3.2f + Mathf.Max(0, bar) * 2.6f + Nz.N(x * .11f, 6, z * .11f) * .35f; float k = SS(w, w + bank, d), h = Mathf.Lerp(bed, land, k); foreach (var o in Holes) { float e = new Vector2((x - o.x) * .8f, z - Bedline(o.x)).magnitude / o.r + Nz.N(x * .05f, 14, z * .05f) * .16f; h = Mathf.Lerp(o.floor, h, SS(.25f, 1.12f, e)); }
            float s = Stone(x, z); if (s > 0) { float t = h + s * 7.5f + Nz.N(x * .09f, 1, z * .09f) * 2.2f * s; t = Mathf.Lerp(t, Mathf.Floor(t / 1.7f) * 1.7f + 1.7f * Mathf.SmoothStep(0, 1, Mathf.Clamp01((t / 1.7f - Mathf.Floor(t / 1.7f)) * 2.6f - .8f)), .75f); h = Mathf.Lerp(h, t, s); }
            return h + Nz.N(x * .075f, 1, z * .075f) * .55f * (.35f + .65f * k) + Nz.N(x * .24f, 5, z * .24f) * .13f;
        }
        static Vector3 Ld(float x, float z, float up = 0) => V(x, LandY(x, z) + up, z);
        static Vector3 LandN(float x, float z, float e = .8f) => V(LandY(x - e, z) - LandY(x + e, z), 2 * e, LandY(x, z - e) - LandY(x, z + e)).normalized;
        static Color32 Soil(float x, float z, float y)
        {
            float d = Mathf.Abs(z - Bedline(x)), n1 = Nz.Fbm(V(x, 0, z), .05f), n2 = Nz.Fbm(V(x, 40, z), .032f), low = Mathf.Clamp01(1.25f - (y + 3.2f) * .45f); float hole = 9; foreach (var o in Holes) hole = Mathf.Min(hole, new Vector2((x - o.x) * .8f, z - Bedline(o.x)).magnitude / o.r);
            float crack = Mathf.Clamp01(low * (1.1f + n2 * 1.6f)) + Mathf.Clamp01(1.7f - hole) * .9f + Mathf.Clamp01(n2 * 2.4f - .75f) * .8f, gravel = Mathf.Clamp01(n1 * 2.6f - .15f) * Mathf.Clamp01(1.4f - Mathf.Abs(y + 1.6f) * .28f) + Mathf.Clamp01(Stone(x, z) * 3 * (1 - Stone(x, z)) * 1.3f), green = Mathf.Clamp01(.55f + n1 * .9f + Mathf.Clamp01(6 - y) * .05f); return new Color(Mathf.Clamp01(crack - gravel), green, Mathf.Clamp01(gravel), Stone(x, z));
        }

        public static void Burrow()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); void Log(string s) => Debug.Log($"[World] {clock.Elapsed.TotalSeconds:0.0}s {s}"); rnd = new System.Random(2519); limbs.Clear(); Directory.CreateDirectory(Gen); ProjectSetup.Run();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); root = new GameObject("World").transform; AssetDatabase.DeleteAsset(Gen + "BurrowMeshes.asset"); var holder = ScriptableObject.CreateInstance<MeshHolder>(); AssetDatabase.CreateAsset(holder, Gen + "BurrowMeshes.asset"); store = new MeshStore { main = holder }; Mats();
            earthMat = Mat("Earth", "PS/Earth"); foreach (var (a, b) in new[] { ("Sand", "sand"), ("Dry", "cracked"), ("Stone", "gravel"), ("Green", "moss"), ("Earth", "earth"), ("Rock", "rock") }) { earthMat.SetTexture("_" + a + "A", T(b + "_a")); earthMat.SetTexture("_" + a + "N", T(b + "_n")); }
            deadWood = Mat("DeadWood", "PS/Surface"); foreach (var (a, b) in new[] { ("Base", "bark"), ("Moss", "sand"), ("In", "wood_inside"), ("Nest", "nest") }) { deadWood.SetTexture("_" + a + "A", T(b + "_a")); deadWood.SetTexture("_" + a + "N", T(b + "_n")); } deadWood.SetColor("_Tint", new Color(1.12f, 1.02f, .90f)); deadWood.SetColor("_MossTint", new Color(.9f, .86f, .8f)); deadWood.SetVector("_Scale", V4(.17f, .10f, .22f, .16f)); waterMat = Mat("Water", "PS/Water");
            var go = new GameObject("Game"); var E = go.AddComponent<Earth>(); LandMesh(E); Log("land"); var hard = Boulders(); Log("stones"); var trees = Snags(hard); Log("dead trees"); Physics.SyncTransforms(); var lush = Dry(hard); Log("plants");
            var w = new Mesh { name = "Water" }; w.vertices = new[] { V(-1400, 0, -1400), V(1400, 0, -1400), V(1400, 0, 1400), V(-1400, 0, 1400) }; w.triangles = new[] { 0, 2, 1, 0, 3, 2 }; w.RecalculateBounds(); var wo = Put(root, w, waterMat, false); wo.isStatic = false; wo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var W = go.AddComponent<DryLand>(); W.surface = wo.transform; W.lush = lush; W.dead = GameObject.Find("Dry ferns"); W.holes = Holes.Select(h => Ld(h.x, Bedline(h.x))).ToArray(); W.holeR = Holes.Select(h => h.r).ToArray(); W.den = Ld(DenAt.x, DenAt.z); W.high = Ld(HighHill.x, HighHill.y - 6); W.hard = hard.Select(q => new Vector3(q.x, q.z, q.w)).ToArray();
            var sun = new GameObject("Sun").AddComponent<UnityEngine.Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.gameObject.AddComponent<UniversalAdditionalLightData>(); var sky = Mat("Sky", "PS/Sky"); RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = .35f;
            var dl = go.AddComponent<Daylight>(); dl.sun = sun; dl.sky = sky; dl.minutesPerDay = 9; dl.haze = .42f; dl.desert = 1; dl.Apply(); var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProjectSetup.Set + "Look.asset"); W.Apply(); GameRig.AddBurrow(W);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, GameObjectUtility.GetStaticEditorFlags(t.gameObject) & ~StaticEditorFlags.BatchingStatic);
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include)) if (mf.sharedMesh && !AssetDatabase.Contains(mf.sharedMesh)) store.Add(mf.sharedMesh); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, BurrowScene); Log("DONE");
        }
        public static void BurrowMake() { Burrow(); Title(); ProjectSetup.Build(); }
        /// <summary>Only the living things of the dry land again, without rebuilding it, then a build.</summary>
        public static void BurrowAgain()
        {
            var sc = EditorSceneManager.OpenScene(BurrowScene); ProjectSetup.Run(); Mats(); var W = Object.FindAnyObjectByType<DryLand>(); foreach (var g in sc.GetRootGameObjects()) if (g.name is not ("World" or "Game" or "Sun" or "Look")) Object.DestroyImmediate(g); foreach (var t in new[] { typeof(BurrowRules), typeof(BurrowHud), typeof(BurrowCheck), typeof(BurrowAir) }) Object.DestroyImmediate(W.GetComponent(t)); while (W.transform.childCount > 0) Object.DestroyImmediate(W.transform.GetChild(0).gameObject);
            W.GetComponent<Daylight>().Apply(); W.Apply(); GameRig.AddBurrow(W); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(sc); Title(); ProjectSetup.Build();
        }

        static void LandMesh(Earth E)
        {
            var g = new GameObject("Ground").transform; g.SetParent(root); g.gameObject.isStatic = true; var H = new float[LN * LN]; var so = new byte[LN * LN * 4]; System.Threading.Tasks.Parallel.For(0, LN, j => { for (int i = 0; i < LN; i++) { float x = L0 + i, z = L0 + j, y = LandY(x, z); int k = i + j * LN; H[k] = y; var c = Soil(x, z, y); so[k * 4] = c.r; so[k * 4 + 1] = c.g; so[k * 4 + 2] = c.b; so[k * 4 + 3] = c.a; } });
            E.height = H; E.soil = so; E.n = LN; E.x0 = E.z0 = L0; E.mat = earthMat; E.across = 10; var ps = new List<MeshFilter>(); const int P = Earth.Patch, w = P + 1; var tri = new int[P * P * 6]; for (int z = 0, q = 0; z < P; z++) for (int x = 0; x < P; x++) { int a = x + z * w; tri[q++] = a; tri[q++] = a + w; tri[q++] = a + w + 1; tri[q++] = a; tri[q++] = a + w + 1; tri[q++] = a + 1; }
            for (int j = 0; j < 10; j++) for (int i = 0; i < 10; i++)
            {
                var v = new Vector3[w * w]; var nn = new Vector3[w * w]; var c = new Color32[w * w]; var uv = new Vector2[w * w]; for (int z = 0; z < w; z++) for (int x = 0; x < w; x++) { int a = i * P + x, b = j * P + z, k = a + b * LN, q = x + z * w; float X = L0 + a, Z = L0 + b; v[q] = V(X, H[k], Z); nn[q] = E.Normal(X, Z); c[q] = new Color32(so[k * 4], so[k * 4 + 1], so[k * 4 + 2], 255); uv[q] = new Vector2(0, so[k * 4 + 3] / 255f); }
                var m = new Mesh { name = $"Land {i} {j}", vertices = v, normals = nn, colors32 = c, uv = uv, triangles = tri }; m.RecalculateBounds(); ps.Add(Put(g, m, earthMat, true).GetComponent<MeshFilter>());
            }
            E.patches = ps.ToArray();
            // the land beyond
            { const float c = 12; int n = Mathf.RoundToInt(2400 / c); var v = new List<Vector3>(); var nn = new List<Vector3>(); var cl = new List<Color32>(); var uv = new List<Vector2>(); var t = new List<int>(); float Far(float x, float z) { float e = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); return LandY(x, z) + Mathf.Max(0, e - 330) * (.05f + .13f * Mathf.Max(0, Nz.N(x * .0035f, 2, z * .0035f) + .25f)) - (e < 246 ? 1.5f : 0); } for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++) { float X = -1200 + x * c, Z = -1200 + z * c, y = Far(X, Z); v.Add(V(X, y, Z)); nn.Add(V(Far(X - 6, Z) - Far(X + 6, Z), 12, Far(X, Z - 6) - Far(X, Z + 6)).normalized); var s = Soil(X, Z, y); float steep = Mathf.Clamp01((.93f - nn[^1].y) * 9); cl.Add(new Color32(s.r, s.g, s.b, 255)); uv.Add(new Vector2(0, Mathf.Max(steep, Mathf.Clamp01((y - 55) * .02f)))); }
              for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { float X = -1200 + (x + .5f) * c, Z = -1200 + (z + .5f) * c; if (Mathf.Abs(X) < 234 && Mathf.Abs(Z) < 234) continue; int a = x + z * (n + 1); t.Add(a); t.Add(a + n + 1); t.Add(a + n + 2); t.Add(a); t.Add(a + n + 2); t.Add(a + 1); } var m = new Mesh { name = "Land beyond", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(nn); m.SetColors(cl); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); Put(g, m, earthMat, false); }
        }
        static Mesh Boulder(int seed)
        {
            // a cube blown up into a ball, then weathered: flat faces, rounded edges
            const int S = 14; var v = new List<Vector3>(); var t = new List<int>(); var ix = new Dictionary<Vector3Int, int>(); var cut = new Vector3[9]; var cd = new float[9]; for (int i = 0; i < 9; i++) { cut[i] = V(R(-1, 1), R(-.6f, 1), R(-1, 1)).normalized; cd[i] = R(.62f, .92f); }
            int At(Vector3Int q) { if (ix.TryGetValue(q, out int k)) return k; Vector3 p = ((Vector3)q / S * 2 - Vector3.one).normalized; for (int i = 0; i < 9; i++) { float d = Vector3.Dot(p, cut[i]); if (d > cd[i]) p -= cut[i] * ((d - cd[i]) * .88f); } p *= 1 + Nz.N(p.x * 2.2f + seed * 7, p.y * 2.2f, p.z * 2.2f) * .12f + Nz.N(p.x * 6, p.y * 6 + seed, p.z * 6) * .035f; p.y *= .78f; k = v.Count; v.Add(p); ix[q] = k; return k; }
            void Face(Func<int, int, Vector3Int> f, bool flip) { for (int a = 0; a < S; a++) for (int b = 0; b < S; b++) { int p = At(f(a, b)), q = At(f(a + 1, b)), r = At(f(a + 1, b + 1)), s = At(f(a, b + 1)); if (flip) { t.Add(p); t.Add(q); t.Add(r); t.Add(p); t.Add(r); t.Add(s); } else { t.Add(p); t.Add(r); t.Add(q); t.Add(p); t.Add(s); t.Add(r); } } }
            Face((a, b) => new Vector3Int(a, b, 0), false); Face((a, b) => new Vector3Int(a, b, S), true); Face((a, b) => new Vector3Int(a, 0, b), true); Face((a, b) => new Vector3Int(a, S, b), false); Face((a, b) => new Vector3Int(0, a, b), false); Face((a, b) => new Vector3Int(S, a, b), true);
            var m = new Mesh { name = "Boulder " + seed }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); if (Vector3.Dot(m.normals[0], v[0]) < 0) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); } m.SetColors(v.Select(p => new Color32(0, 120, 0, (byte)(255 * Mathf.Clamp01(.55f + p.y * .6f)))).ToList()); m.SetUVs(0, v.Select(_ => new Vector2(0, 1)).ToList()); m.RecalculateBounds(); return m;
        }
        static List<Vector4> Boulders()
        {
            var g = new GameObject("Stones").transform; g.SetParent(root); var kinds = Enumerable.Range(0, 6).Select(Boulder).ToArray(); foreach (var m in kinds) store.Add(m); var o = new List<Vector4>(); int n = 0;
            for (int i = 0; i < 6000 && n < 150; i++)
            {
                float x = R(-215, 215), z = R(-215, 215), s = Stone(x, z), y = LandY(x, z); bool big = s > .15f; if (!big && rnd.NextDouble() > .05f) continue; if (Mathf.Abs(x - DenAt.x) < 22 && Mathf.Abs(z - DenAt.z) < 26) continue; float r = big ? R(1.2f, 6.5f) * R(.6f, 1) : R(.5f, 2.4f); if (o.Any(q => new Vector2(q.x - x, q.z - z).magnitude < (q.w + r) * .8f) || Holes.Any(h => new Vector2(h.x - x, Bedline(h.x) - z).magnitude < h.r * .8f)) continue;
                var b = Put(g, kinds[rnd.Next(6)], earthMat, true); b.name = "Boulder"; b.transform.SetPositionAndRotation(V(x, y + r * .02f, z), Quaternion.Euler(R(-14, 14), R(0, 360), R(-14, 14))); b.transform.localScale = V(r * R(.85f, 1.3f), r * R(.7f, 1.1f), r); o.Add(V4(x, y, z, r)); n++;
            }
            return o;
        }
        /// <summary>The Glossopteris forests died with almost everything else. Their trunks still stand.</summary>
        static int Snags(List<Vector4> hard)
        {
            var g = new GameObject("Dead trees").transform; g.SetParent(root); var kinds = new List<(Mesh hi, Mesh low, float r)>(); for (int k = 0; k < 6; k++)
            {
                bool lies = k >= 4; float h = lies ? R(30, 42) : R(34, 88), r = lies ? 1.9f : R(1.7f, 3.0f); var s = new Solid { name = "Snag " + k }; Vector3 P(float t, float dx, float dz) => lies ? V(dx, 1.2f + dz * .3f, (t - .5f) * h) : V(dx, t * h - 3, dz); s.Add(new[] { P(-.04f, 0, 0), P(.15f, R(-.5f, .5f), R(-.5f, .5f)), P(.55f, R(-2, 2), R(-2, 2)), P(1, R(-4, 4), R(-4, 4)) }, new[] { r * 1.5f, r, r * .72f, r * R(.12f, .45f) }, .1f, .42f); if (!lies) Roots(s, V(0, 0, 0), r, 5, r * 2.6f);
                int nb = lies ? 4 : 7; for (int i = 0; i < nb; i++) { float f = R(.35f, .92f), a = i * 2.4f + R(-.4f, .4f), l = R(3, 15) * (1.2f - f); var at = P(f, 0, 0); Vector3 d = lies ? V(Mathf.Cos(a), Mathf.Abs(Mathf.Sin(a)), R(.1f, .6f)) : V(Mathf.Cos(a), R(.1f, .7f), Mathf.Sin(a)); s.Add(new[] { at, at + d * l * .5f + V(0, R(-.5f, 1), 0), at + d * l + V(R(-2, 2), R(-1, 2), R(-2, 2)) }, new[] { r * .34f, r * .2f, .1f }, .1f, .3f); }
                var hi = s.Build(V(-22, -6, -30), V(22, h + 8, 30), .6f, 1e5f)[0]; var low = s.Build(V(-22, -6, -30), V(22, h + 8, 30), 1.5f, 1e5f)[0]; foreach (var m in new[] { hi, low }) { var c = m.colors; for (int i = 0; i < c.Length; i++) { c[i].r *= .5f; c[i].a = .9f; } m.colors = c; } store.Add(hi); store.Add(low); kinds.Add((hi, low, r));
            }
            var used = new List<Vector2>(); int n = 0; for (int i = 0; i < 9000 && n < 150; i++)
            {
                bool nr = n < 52; float x = nr ? R(-222, 222) : R(-620, 620), z = nr ? R(-222, 222) : R(-620, 620); if (!nr && Mathf.Abs(x) < 240 && Mathf.Abs(z) < 240) continue; float y = LandY(x, z); var p = new Vector2(x, z); bool lies = n % 4 == 3; if (y < (lies ? -3.5f : 3.4f) || y < 4 && !lies || nr && Stone(x, z) > .3f || used.Any(q => (q - p).magnitude < (nr ? 19 : 30)) || (p - new Vector2(DenAt.x, DenAt.z)).magnitude < 26 || (p - HighHill).magnitude < 16 || Holes.Any(h => new Vector2(h.x - x, Bedline(h.x) - z).magnitude < h.r * 1.1f) || hard.Any(q => new Vector2(q.x - x, q.z - z).magnitude < q.w + 4)) continue; used.Add(p);
                var (hi, low, r) = kinds[lies ? 4 + rnd.Next(2) : rnd.Next(4)]; var o = new GameObject("Snag " + n++) { isStatic = true }; o.transform.SetParent(g); var nn = LandN(x, z, 5); var q0 = lies ? Quaternion.FromToRotation(Vector3.up, nn) : Quaternion.Euler(R(-5, 5), 0, R(-5, 5)); o.transform.SetPositionAndRotation(V(x, y - (lies ? .4f : .3f), z), q0 * Quaternion.Euler(0, R(0, 360), 0)); o.transform.localScale = Vector3.one * R(.75f, 1.15f); var a = Put(o.transform, hi, deadWood, false); var b = Put(o.transform, low, deadWood, nr); var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.35f, new Renderer[] { a.GetComponent<MeshRenderer>() }), new LOD(.004f, new Renderer[] { b.GetComponent<MeshRenderer>() }) }); lod.RecalculateBounds();
                if (nr && !lies) hard.Add(V4(x, y, z, r * 1.6f)); else if (nr) { var f = o.transform.forward; for (int k = -2; k <= 2; k++) hard.Add(V4(x + f.x * k * 7, y, z + f.z * k * 7, 2.6f)); }
            }
            return n;
        }
        /// <summary>What still grows, thin and mostly dead; and, kept back until the rains, everything that comes up afterwards.</summary>
        static GameObject Dry(List<Vector4> hard)
        {
            var g = new GameObject("Plants").transform; g.SetParent(root); var gone = new GameObject("Dry ferns").transform; gone.SetParent(root); var low = new Cards(44); var fern = new Cards(44); int a1 = 0, a2 = 0; bool Free(float x, float z, float m) => !hard.Any(h => new Vector2(h.x - x, h.z - z).magnitude < h.w + m) && new Vector2(x - DenAt.x, z - DenAt.z).magnitude > 7;
            for (int i = 0; i < 26000; i++)
            {
                float x = R(-232, 232), z = R(-232, 232), y = LandY(x, z), hole = 9; foreach (var h in Holes) hole = Mathf.Min(hole, new Vector2(h.x - x, Bedline(h.x) - z).magnitude / h.r); float cl = Nz.N(x * .05f, 21, z * .05f); if (Stone(x, z) > .25f) continue; var p = V(x, y, z);
                if (hole > .62f && hole < 1.35f && y > -5.4f && cl > -.15f && rnd.NextDouble() < .55f && Free(x, z, .3f))
                {   // horsetails where there is still water in the ground
                    int n = rnd.Next(3, 7); for (int j = 0; j < n; j++) { Vector3 q = p + V(R(-1.2f, 1.2f), -.2f, R(-1.2f, 1.2f)), sd = V(R(-1, 1), 0, R(-1, 1)).normalized; float len = R(.8f, 2.7f), dry = R(.1f, .55f); Vector3 d = V(R(-.12f, .12f), 1, R(-.12f, .12f)); for (int c = 0; c < 2; c++) low.Add(Leaf.Redwood, q, d, c == 0 ? sd : Vector3.Cross(d, sd), len, .12f, .9f, R(.45f, .75f), dry, .16f, q - V(0, 2, 0), 3); } a1++;
                }
                else if (y > 1 && cl > .16f && rnd.NextDouble() < .16f && Free(x, z, .4f))
                {   // the dry crowns of ferns
                    int n = rnd.Next(5, 9); float len = R(1.2f, 3.2f), sh = R(.65f, 1.0f); for (int j = 0; j < n; j++) { float b = j * 6.283f / n + R(-.3f, .3f); fern.Add(rnd.NextDouble() < .5 ? Leaf.DeadRedwood : Leaf.Fern, p - V(0, .1f, 0), V(Mathf.Cos(b), R(.3f, 1.2f), Mathf.Sin(b)), V(-Mathf.Cos(b), .6f, -Mathf.Sin(b)), len * R(.7f, 1.1f), R(.8f, 1.9f), .9f, sh, 1, .22f, p - V(0, len * .4f, 0), 3); } a2++;
                }
            }
            var lit = new Cards(44); foreach (var h in hard) for (int i = 0; i < 9; i++) { float x = h.x + R(-9, 9), z = h.z + R(-9, 9); if (Mathf.Abs(x) > 235 || Mathf.Abs(z) > 235 || (x - DenAt.x) * (x - DenAt.x) + (z - DenAt.z) * (z - DenAt.z) < 60) continue; var n = LandN(x, z, .6f); lit.Add(rnd.NextDouble() < .6 ? Leaf.DeadRedwood : Leaf.Fibre, Ld(x, z) + n * .05f, Vector3.Cross(n, UnityEngine.Random.onUnitSphere).normalized, n, R(.8f, 2.6f), -.3f * R(-.2f, 1), .85f, R(.55f, .95f), .6f, 0, null, 2); }
            foreach (var c in new[] { low, fern, lit }) foreach (var m in c.Build(c == fern ? "DryFern" : "Dry")) { var o = Put(c == fern ? gone : g, m, leaf, false); if (c == lit) o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.12f, new Renderer[] { o.GetComponent<MeshRenderer>() }) }); lod.RecalculateBounds(); }
            var after = new GameObject("After the rain"); after.transform.SetParent(root); var fresh = new Cards(44); int a3 = 0; for (int i = 0; i < 16000; i++)
            {
                float x = R(-215, 215), z = R(-100, 235), y = LandY(x, z), cl = Nz.N(x * .05f, 21, z * .05f); if (y < 2 || Stone(x, z) > .4f || cl < -.25f || rnd.NextDouble() > .35f || !Free(x, z, .2f) || (new Vector2(x, z) - HighHill).magnitude < 13) continue; var p = V(x, y, z); float len = R(.9f, 3.4f), sh = R(.8f, 1.15f); if (rnd.NextDouble() < .6) { int n = rnd.Next(5, 9); for (int j = 0; j < n; j++) { float b = j * 6.283f / n + R(-.3f, .3f); fresh.Add(Leaf.Fern, p - V(0, .1f, 0), V(Mathf.Cos(b), R(.7f, 1.8f), Mathf.Sin(b)), V(-Mathf.Cos(b), .6f, -Mathf.Sin(b)), len * R(.7f, 1.1f), R(.6f, 1.4f), .95f, sh, 0, .25f, p - V(0, len * .4f, 0), 3); } }
                else { Vector3 sd = V(R(-1, 1), 0, R(-1, 1)).normalized, d = V(R(-.12f, .12f), 1, R(-.12f, .12f)); for (int c = 0; c < 2; c++) fresh.Add(Leaf.Redwood, p, d, c == 0 ? sd : Vector3.Cross(d, sd), len, .12f, .95f, sh, 0, .16f, p - V(0, 2, 0), 3); } a3++;
            }
            foreach (var m in fresh.Build("Fresh")) { var o = Put(after.transform, m, leaf, false); var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.12f, new Renderer[] { o.GetComponent<MeshRenderer>() }) }); lod.RecalculateBounds(); } after.SetActive(false); Debug.Log($"[World] plants: horsetails {a1}, dry ferns {a2}, after the rain {a3}, cards {low.Count + fern.Count + lit.Count + fresh.Count}"); return after;
        }
    }
    public static partial class GameRig
    {
        public static void AddBurrow(DryLand w)
        {
            Import(); Shader fur = Shader.Find("PS/Fur"); var game = w.gameObject; var you = new GameObject("You") { layer = 2 }; you.transform.position = w.den; var c = new GameObject("Eyes").AddComponent<Camera>(); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .06f; c.farClipPlane = 1900; c.fieldOfView = 75; c.transform.position = w.den; var d = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.TemporalAntiAliasing;
            var me = you.AddComponent<Digger>(); me.cam = c; var th = Skin("Animals", "thrinaxodon", .35f); var own = Creature("thrinaxodon", th, Vector3.zero, null, 2.7f, .3f); own.own = true; own.name = "Your shadow"; foreach (var r in own.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; r.gameObject.layer = 2; } me.body = own;
            var arms = new GameObject("Paws"); arms.transform.SetParent(you.transform, false); var am = Creature("thrinaxodon", th, Vector3.zero, null, 3, .3f); var inner = am.transform.GetChild(0); inner.SetParent(arms.transform, false); Object.DestroyImmediate(am.gameObject); var paws = arms.AddComponent<Paws>(); paws.digger = me; paws.big = 1.45f; paws.strands = 820; paws.size = 1.25f; paws.skin = inner.GetComponentInChildren<SkinnedMeshRenderer>(); paws.skin.shadowCastingMode = ShadowCastingMode.Off; paws.fur = fur;
            var pm = Skin("Animals", "proterosuchus", .55f); var hunters = new[] { 1f, 1.18f }.Select((s, i) => { var a = Creature("proterosuchus", pm, Vector3.zero, null, 13, .32f); a.name = "Proterosuchus " + (i + 1); a.transform.localScale = Vector3.one * s; a.transform.position = w.holes[i]; a.gameObject.AddComponent<SkyProbe>().up = 6; var q = a.gameObject.AddComponent<Protero>(); q.body = a; q.hole = i; q.size = s; return q; }).ToArray();
            var ka = Creature("thrinaxodon", th, Vector3.zero, null, 3, .3f); ka.name = "Another of your kind"; ka.transform.position = w.high; var kin = ka.gameObject.AddComponent<Kin>(); kin.body = ka; kin.skin = ka.GetComponentInChildren<SkinnedMeshRenderer>(); kin.fur = fur; kin.doze = .15f; kin.big = 1.3f; ka.gameObject.SetActive(false);
            var tpl = new GameObject("Food models").transform; tpl.SetParent(game.transform, false); var models = new[] { "grub", "worm", "beetle", "millipede" }.Select((n, i) => { var g = new GameObject(n); g.transform.SetParent(tpl, false); var b = Bite(n, g.transform, .75f); if (n is "worm" or "millipede") Turn(b, g.transform); g.transform.localScale = Vector3.one * (i == 0 ? 1.7f : i == 1 ? 1.25f : i == 2 ? 1.3f : 1.1f); g.SetActive(false); return g; }).ToArray();
            Material Mo(string n, float lf, float fire, float dst) { var p = Gen + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("PS/Mote")); AssetDatabase.CreateAsset(m, p); } m.SetFloat("_Leaf", lf); m.SetFloat("_Fire", fire); m.SetFloat("_Dst", dst); EditorUtility.SetDirty(m); return m; }
            var ru = game.AddComponent<BurrowRules>(); ru.hunters = hunters; ru.models = models; ru.kin = ka.gameObject; game.AddComponent<BurrowHud>(); var air = game.AddComponent<BurrowAir>(); air.soft = Mo("Mote", 0, 0, 10); game.AddComponent<BurrowCheck>(); Debug.Log("[Animals] dry land ready");
        }
    }
}
