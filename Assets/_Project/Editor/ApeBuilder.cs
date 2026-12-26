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
    // The forest of the early ape: the kinds of tree of the treetops chapter at full size (an ape is ten times as long as Teilhardina), and thin branches between them that bend under you.
    public static partial class WorldBuilder
    {
        public const string ApeScene = "Assets/_Project/Scenes/Ape.unity"; const float ApeBig = 2.3f, ApeHalf = 210, ApeEnd = 1190;
        public static float ApeY(float x, float z) => 6 + Nz.N(x * .004f, 3, z * .004f) * 16 + Nz.N(x * .013f, 7, z * .013f) * 6 + Nz.N(x * .05f, 1, z * .05f) * 1.6f + Nz.N(x * .16f, 5, z * .16f) * .4f + Mathf.Max(0, Mathf.Abs(x) - 240) * .10f;

        public static void ApeMake() { Forest18(); Title(); ProjectSetup.Build(); }
        public static void Forest18()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); void Log(string s) => Debug.Log($"[World] {clock.Elapsed.TotalSeconds:0.0}s {s}"); rnd = new System.Random(1800); limbs.Clear(); Directory.CreateDirectory(Gen); ProjectSetup.Run();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); root = new GameObject("World").transform; AssetDatabase.DeleteAsset(Gen + "ApeMeshes.asset"); var holder = ScriptableObject.CreateInstance<MeshHolder>(); AssetDatabase.CreateAsset(holder, Gen + "ApeMeshes.asset"); store = new MeshStore { main = holder }; Mats(); var pale = AssetDatabase.LoadAssetAtPath<Material>(Gen + "PaleBark.mat");
            var K = new Dictionary<string, TreeKind>(); void Add(TreeKind k) { K[k.name] = k; Object.DestroyImmediate(k.tmp); Physics.SyncTransforms(); Log($"{k.name}: {k.nodes.Count} places"); }
            Add(Broad("Broad A", 4.6f, 128, 8, 30, Leaf.Plane, pale, 1, .02f)); Add(Broad("Broad B", 5.4f, 142, 9, 33, Leaf.Laurel, mossy, 1, .02f)); Add(Broad("Laurel A", 3.9f, 112, 9, 27, Leaf.Laurel, mossy, 1.15f, .02f)); Add(Leaner()); Add(Palm("Palm A", 60, 1.75f, 5));
            // ---- the ground
            var gr = new GameObject("Ground").transform; gr.SetParent(root); gr.gameObject.isStatic = true; void Patch(float x0, float z0, float wx, float wz, float c, bool hole, float drop, string name)
            {
                int n = Mathf.RoundToInt(wx / c), k = Mathf.RoundToInt(wz / c); var m = new MeshBits(); var ix = new int[(n + 1) * (k + 1)]; for (int z = 0; z <= k; z++) for (int x = 0; x <= n; x++) { float X = x0 + x * c, Z = z0 + z * c, y = ApeY(X, Z) - drop; Vector3 nn = V(ApeY(X - 1, Z) - ApeY(X + 1, Z), 2, ApeY(X, Z - 1) - ApeY(X, Z + 1)).normalized; ix[x + z * (n + 1)] = m.Add(V(X, y, Z), nn, Vector3.right, Vector3.forward, V4(X, y, Z, Mathf.Clamp(.72f + Nz.Fbm(V(X, y, Z), .02f) * .5f, .4f, 1)), new Color(0, 0, 0, .55f)); }
                for (int z = 0; z < k; z++) for (int x = 0; x < n; x++) { float X = x0 + (x + .5f) * c, Z = z0 + (z + .5f) * c; if (hole && Mathf.Abs(X) < 300 && Z > -300 && Z < 1300) continue; m.Quad(ix[x + z * (n + 1)], ix[x + (z + 1) * (n + 1)], ix[x + 1 + (z + 1) * (n + 1)], ix[x + 1 + z * (n + 1)]); } Put(gr, m.ToMesh(name), ground, true);
            }
            for (int j = 0; j < 8; j++) for (int i = 0; i < 3; i++) Patch(-300 + i * 200, -300 + j * 200, 200, 200, 4, false, 0, $"Ground {i} {j}"); Patch(-1500, -1500, 3000, 4200, 25, true, .8f, "Ground far"); Log("ground");
            // ---- the trees
            var at = new List<(Vector3 p, float yaw, float size, TreeKind k)> { (V(0, 0, 0), 20, ApeBig * 1.08f, K["Broad B"]) }; for (int t = 0; t < 40000 && at.Count < 66; t++)
            {
                float x = R(-ApeHalf, ApeHalf), z = R(-130, ApeEnd); if (z > 780 && z < 1000) continue; /* open ground before the last trees */ double q = rnd.NextDouble(); var k = K[q < .30 ? "Broad A" : q < .58 ? "Broad B" : q < .80 ? "Laurel A" : q < .90 ? "Leaner" : "Palm A"]; float s = k.name[0] == 'P' ? R(1.7f, 2.1f) : ApeBig * R(.9f, 1.1f), gap = k.name[0] == 'P' ? 52 : 88; if (at.Any(o => new Vector2(o.p.x - x, o.p.z - z).sqrMagnitude < gap * gap)) continue; at.Add((V(x, 0, z), R(0, 360), s, k));
            }
            var tg = new GameObject("Trees").transform; tg.SetParent(root); var N = new List<Vector3>(); var U = new List<Vector3>(); var kd = new List<int>(); var walk = new List<Vector2Int>(); var first = new List<int>(); var ends = new List<(Vector3 p, Vector3 d, int tree)>();
            for (int i = 0; i < at.Count; i++)
            {
                var (p, yaw, size, k) = at[i]; p.y = ApeY(p.x, p.z) - .8f; at[i] = (p, yaw, size, k); var o = new GameObject(k.name + " " + i) { isStatic = true }; o.transform.SetParent(tg); o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); o.transform.localScale = Vector3.one * size; Stand(o, k, true); first.Add(N.Count); foreach (var (a, b) in k.walk) walk.Add(new Vector2Int(N.Count + a, N.Count + b)); foreach (var (q, n, t) in k.nodes) { N.Add(o.transform.TransformPoint(q)); U.Add(o.transform.rotation * n); kd.Add(t); }
            }
            first.Add(N.Count); Physics.SyncTransforms(); Log($"{at.Count} trees, {N.Count} places");
            // ---- the thin branches: the cheapest net that ties every tree to the rest, and some more for choice
            var pairs = new List<(float d, int i, int j, int a, int b)>(); for (int i = 0; i < at.Count; i++) for (int j = i + 1; j < at.Count; j++)
            {
                float far = new Vector2(at[i].p.x - at[j].p.x, at[i].p.z - at[j].p.z).magnitude; if (far > 230 || (at[i].p.z > 890) != (at[j].p.z > 890)) continue; float bd = 1e9f; int ba = -1, bb = -1; for (int a = first[i]; a < first[i + 1]; a++) if (kd[a] != 1 && N[a].y > 78 && N[a].y < 235) for (int b = first[j]; b < first[j + 1]; b++) if (kd[b] != 1 && N[b].y > 78 && N[b].y < 235) { float dy = N[a].y - N[b].y; if (Mathf.Abs(dy) > 26) continue; float d = (N[a] - N[b]).magnitude + Mathf.Abs(dy) * .6f; if (d < bd) { bd = d; ba = a; bb = b; } } if (ba >= 0) pairs.Add((bd, i, j, ba, bb));
            }
            pairs.Sort((x, y) => x.d.CompareTo(y.d)); var set = Enumerable.Range(0, at.Count).ToArray(); int Root(int i) { while (set[i] != i) i = set[i]; return i; } var links = new List<Vector4>(); int nb = 0, extra = 0; var lg = new GameObject("Thin branches").transform; lg.SetParent(root); var made = new List<Limber>();
            foreach (var (d, i, j, a, b) in pairs)
            {
                bool need = Root(i) != Root(j); if (!need && (extra >= 40 || d > 95)) continue; if (d > 150) continue; if (need) set[Root(i)] = Root(j); else extra++; links.Add(new Vector4(a, b, i, j)); float gap = (N[a] - N[b]).magnitude; if (gap < 14) continue; bool up = N[a].y >= N[b].y; int from = up ? a : b, to = up ? b : a;
                if (gap < 62) made.Add(Thin(lg, nb++, N[from] - U[from] * .4f, N[to] + Vector3.up * (3 + gap * .10f), gap > 14 ? .90f : .7f, extra % 3 == 1 && !need)); else { made.Add(Thin(lg, nb++, N[from] - U[from] * .4f, N[to] + Vector3.up * 14, .54f, false)); made.Add(Thin(lg, nb++, N[to] - U[to] * .4f, N[from] + Vector3.up * 8, .54f, false)); }
            }
            Log($"{nb} thin branches, {Enumerable.Range(0, at.Count).Select(Root).Distinct().Count()} parts of the forest, longest {(links.Count > 0 ? links.Max(l => (N[(int)l.x] - N[(int)l.y]).magnitude) : 0):0}");
            // ---- the forest beyond, and what grows on the ground
            var fg = new GameObject("Far forest").transform; fg.SetParent(root); var fr = new List<Vector2>(); for (int t = 0; t < 30000 && fr.Count < 240; t++) { float x = R(-900, 900), z = R(-800, 1800); if (Mathf.Abs(x) < ApeHalf + 45 && z > -175 && z < ApeEnd + 45 || z > 770 && z < 1010 && Mathf.Abs(x) < 520) continue; var p = new Vector2(x, z); if (fr.Any(q => (q - p).sqrMagnitude < 74 * 74)) continue; fr.Add(p); var k = K[new[] { "Broad A", "Broad B", "Laurel A" }[rnd.Next(3)]]; var o = new GameObject("Far tree") { isStatic = true }; o.transform.SetParent(fg); o.transform.SetPositionAndRotation(V(x, ApeY(x, z) - 2, z), Quaternion.Euler(0, R(0, 360), 0)); o.transform.localScale = Vector3.one * ApeBig * R(.85f, 1.15f); Stand(o, k, false); }
            { var near = new Cards(110); for (int i = 0; i < 5200; i++) { float x = R(-280, 280), z = R(-260, 1240), y = ApeY(x, z); if (Nz.N(x * .012f, 9, z * .012f) < -.15f || Physics.Raycast(V(x, y + 30, z), Vector3.down, 28)) continue; bool cy = rnd.NextDouble() < .25; int n = cy ? 12 : 8; float len = cy ? R(14, 26) : R(6, 15), sh = R(.55f, .95f); var p = V(x, y - .4f, z); for (int j = 0; j < n; j++) { float a = j * 6.283f / n + R(-.3f, .3f); near.Add(cy ? Leaf.Cycad : Leaf.Fern, p, V(Mathf.Cos(a), R(.5f, 1.4f), Mathf.Sin(a)).normalized, Vector3.up, len * R(.8f, 1.1f), R(.8f, 1.4f), .8f, sh * R(.8f, 1.1f), 0, .5f, p - V(0, len, 0), 4); } } var g = new GameObject("Undergrowth").transform; g.SetParent(root); foreach (var m in near.Build("Undergrowth")) { var o = Put(g, m, leaf, false); o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.16f, new Renderer[] { o.GetComponent<MeshRenderer>() }) }); lod.RecalculateBounds(); } }
            foreach (var k in K.Values) { foreach (var m in k.hi) store.Add(m); foreach (var m in new[] { k.mid, k.low, k.moss, k.leaves, k.far, k.twigs }) if (m) store.Add(m); }
            // ---- what the game needs to know, light, animals
            var go = new GameObject("Game"); var W = go.AddComponent<Woods>(); W.place = N.ToArray(); W.up = U.ToArray(); W.kind = kd.Select(k => (byte)k).ToArray(); W.first = first.ToArray(); W.walk = walk.ToArray(); W.trunk = at.Select(a => a.p).ToArray(); W.link = links.ToArray(); W.limbers = made.ToArray(); { int h = Enumerable.Range(first[0], first[1] - first[0]).Where(i => kd[i] == 0 && N[i].y > 90 && U[i].y > .7f).OrderBy(i => Mathf.Abs(new Vector2(N[i].x, N[i].z).magnitude - 24) + Mathf.Abs(N[i].y - 125) * .3f).First(); W.home = h; }
            var sun = new GameObject("Sun").AddComponent<UnityEngine.Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.gameObject.AddComponent<UniversalAdditionalLightData>(); var sky = Mat("Sky", "PS/Sky"); RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = .3f;
            var dl = go.AddComponent<Daylight>(); dl.sun = sun; dl.sky = sky; dl.hour = 7.5f; dl.minutesPerDay = 14; dl.bright = 2.3f; dl.Apply(); var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProjectSetup.Set + "Look.asset"); GameRig.AddApe(W);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, GameObjectUtility.GetStaticEditorFlags(t.gameObject) & ~StaticEditorFlags.BatchingStatic);
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include)) if (mf.sharedMesh && !AssetDatabase.Contains(mf.sharedMesh)) store.Add(mf.sharedMesh); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, ApeScene); Log("DONE");
        }
        /// <summary>Only the living things again, then a build.</summary>
        public static void ApeAgain()
        {
            var sc = EditorSceneManager.OpenScene(ApeScene); ProjectSetup.Run(); Mats(); var W = Object.FindAnyObjectByType<Woods>(); foreach (var g in sc.GetRootGameObjects()) if (g.name is not ("World" or "Game" or "Sun" or "Look")) Object.DestroyImmediate(g); while (W.transform.childCount > 0) Object.DestroyImmediate(W.transform.GetChild(0).gameObject); GameRig.AddApe(W); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(sc); Title(); ProjectSetup.Build();
        }

        /// <summary>One thin branch from a limb towards a place, as a chain of pieces that can bend.</summary>
        static Limber Thin(Transform parent, int id, Vector3 a, Vector3 b, float part, bool weak)
        {
            Vector3 d = (b - a) * part; float L = d.magnitude; int n = Mathf.Clamp(Mathf.RoundToInt(L / 6.5f), 3, 9); float r0 = Mathf.Clamp(L * .022f, .5f, 1.1f) * (weak ? .75f : 1), r1 = .16f; var o = new GameObject("Thin branch " + id + (weak ? " weak" : "")); o.transform.SetParent(parent); o.transform.SetPositionAndRotation(a, Quaternion.LookRotation(d)); var l = o.AddComponent<Limber>(); l.weak = weak; l.hold = weak ? .95f : 1.7f; l.seg = new Transform[n]; l.len = new float[n]; var up = o.transform; float s = L / n; Vector3 side = Vector3.Cross(Vector3.up, d.normalized).normalized; float yaw = R(-3, 3);
            for (int i = 0; i < n; i++)
            {
                var g = new GameObject("Piece " + i).transform; g.SetParent(up, false); g.localPosition = i == 0 ? Vector3.zero : V(0, 0, s); g.localRotation = Quaternion.Euler(i == 0 ? -7 : 14f / n * .9f, yaw * Mathf.Sin(i * 1.3f), 0); l.seg[i] = g; l.len[i] = s; up = g; float ra = Mathf.Lerp(r0, r1, (float)i / n), rb = Mathf.Lerp(r0, r1, (i + 1f) / n); var m = new MeshBits(); const int S = 9; int[] ring = new int[3 * (S + 1)];
                for (int k = 0; k < 3; k++) for (int j = 0; j <= S; j++) { float t = j * Mathf.PI * 2 / S, z = s * (k / 2f) + (k == 0 ? -.12f : k == 2 ? .12f : 0), w = Mathf.Lerp(ra, rb, k / 2f) * (1 + .09f * Mathf.Sin(t * 3 + i * 2 + k)); Vector3 nn = V(Mathf.Cos(t), Mathf.Sin(t), 0); ring[k * (S + 1) + j] = m.Add(nn * w + V(0, 0, z), nn, Vector3.right, Vector3.forward, V4(Mathf.Cos(t) * w, Mathf.Sin(t) * w, i * s + z, .9f), new Color(Mathf.Clamp01(nn.y * .6f), 0, 0, .8f)); }
                for (int k = 0; k < 2; k++) for (int j = 0; j < S; j++) m.Quad(ring[k * (S + 1) + j], ring[k * (S + 1) + j + 1], ring[(k + 1) * (S + 1) + j + 1], ring[(k + 1) * (S + 1) + j]); Put(g, m.ToMesh($"Thin {id} {i}"), weak ? AssetDatabase.LoadAssetAtPath<Material>(Gen + "PaleBark.mat") : mossy, false).isStatic = false;
                var c = new GameObject("Hold").AddComponent<CapsuleCollider>(); c.transform.SetParent(g, false); c.direction = 2; c.radius = Mathf.Max(.34f, (ra + rb) / 2); c.height = s + 2 * c.radius; c.center = V(0, 0, s / 2);
                if (i >= n / 2 - 1 || weak && i > 0) { var cards = new Cards(1e4f); var tw = new MeshBits(); int kk = weak ? 1 : 3; for (int q = 0; q < kk; q++) { float z = R(0, s); Vector3 dd = V(R(-1f, 1), R(-.1f, .6f), R(.1f, .9f)).normalized; SprayY(cards, tw, Leaf.Laurel, V(0, 0, z), dd, R(4, 7), 7, 1.9f, .85f, weak ? .8f : .05f); } if (i == n - 1) SprayY(cards, tw, Leaf.Laurel, V(0, 0, s), V(0, .1f, 1), 6, 9, 2, .85f, weak ? .8f : .05f); foreach (var cm in cards.Build($"Thin leaves {id} {i}")) Put(g, cm, leaf, false).isStatic = false; if (tw.v.Count > 0) Put(g, tw.ToMesh($"Thin twigs {id} {i}"), mossy, false).isStatic = false; }
            }
            return l;
        }
    }
}
