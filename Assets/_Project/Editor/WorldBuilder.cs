using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Prehistoric.EditorTools
{
    // Builds the whole forest scene from nothing (re-runnable, about a minute). 1 unit = 10 cm. The home tree stands at the origin, the hollow is 12 m up
    // and opens towards +z, where the sun rises. All meshes go into Assets/_Project/Generated (not committed: rebuilt by this).
    public static partial class WorldBuilder
    {
        const string Gen = "Assets/_Project/Generated/", Art = "Assets/_Project/Art/";
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static System.Random rnd; static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static Material redwood, mossy, ground, leaf; static MeshStore store; static Transform root; static readonly List<(Solid s, Branch b, string tag)> limbs = new List<(Solid, Branch, string)>();
        sealed class MeshStore { public UnityEngine.Object main; public void Add(Mesh m) { AssetDatabase.AddObjectToAsset(m, main); } }

        public static void Run()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); void Log(string s) => Debug.Log($"[World] {clock.Elapsed.TotalSeconds:0.0}s {s}");
            rnd = new System.Random(6600); limbs.Clear(); Directory.CreateDirectory(Gen); ProjectSetup.Run();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); root = new GameObject("World").transform;
            AssetDatabase.DeleteAsset(Gen + "Meshes.asset"); var holder = ScriptableObject.CreateInstance<MeshHolder>(); AssetDatabase.CreateAsset(holder, Gen + "Meshes.asset"); store = new MeshStore { main = holder };
            Mats();
            // ---------------------------------------------------------------- the trees you can climb
            var home = HomeTree(); var home2 = root;
            var solids = new List<(Solid s, Material m, List<(Vector3, Vector3, float)> boxes)>
            {
                (home, redwood, new List<(Vector3, Vector3, float)> { (V(-15, 104, -13), V(15, 136, 16), .16f), (V(-52, 104, 15.9f), V(56, 132, 96), .26f), (V(-42, -10, -42), V(42, 104.6f, 42), .75f), (V(-15, 104, -30), V(15, 136, -12.4f), .5f), (V(-60, 135.4f, -60), V(60, 432, 60), .8f) }),
                (Laurel(), mossy, new List<(Vector3, Vector3, float)> { (V(-125, -10, 70), V(-38, 240, 168), .5f) }),
                (Ginkgo(), mossy, new List<(Vector3, Vector3, float)> { (V(34, -10, 66), V(132, 250, 160), .5f) }),
                (Plane(), mossy, new List<(Vector3, Vector3, float)> { (V(-54, -10, 128), V(66, 270, 216), .5f) }),
                (FallenLog(), mossy, new List<(Vector3, Vector3, float)> { (V(18, -8, -8), V(112, 22, 60), .4f) }),
            };
            int tris = 0;
            foreach (var (s, m, boxes) in solids)
            {
                var g = new GameObject(s.name).transform; g.SetParent(root); g.gameObject.isStatic = true;
                foreach (var (a, b, c) in boxes) foreach (var mesh in s.Build(a, b, c)) { Put(g, mesh, m, true); tris += mesh.triangles.Length / 3; }
                Log($"{s.name}: total {tris} triangles");
            }
            Ground(); Log("ground");
            Physics.SyncTransforms(); Light(); Log("light inside the hollow and under the limbs baked");
            Leaves(home); Log("leaves"); Backdrop(); Log("far forest");
            var info = Info(home); Log($"food spots {info.spots.Length}"); Rig(info);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh && !AssetDatabase.Contains(mf.sharedMesh)) store.Add(mf.sharedMesh);
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, ProjectSetup.Scene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ProjectSetup.Scene, true) };
            Log("DONE");
        }

        static Material Mat(string file, string shader) { var p = Gen + file + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); } m.shader = Shader.Find(shader); m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
        static Texture T(string n) => AssetDatabase.LoadAssetAtPath<Texture>(ProjectSetup.Tex + n + ".png");
        static void Mats()
        {
            void Fill(Material m, string b) { m.SetTexture("_BaseA", T(b + "_a")); m.SetTexture("_BaseN", T(b + "_n")); m.SetTexture("_MossA", T("moss_a")); m.SetTexture("_MossN", T("moss_n")); m.SetTexture("_InA", T("wood_inside_a")); m.SetTexture("_InN", T("wood_inside_n")); m.SetTexture("_NestA", T("nest_a")); m.SetTexture("_NestN", T("nest_n")); m.SetColor("_MossTint", new Color(.62f, .66f, .50f)); }
            redwood = Mat("Redwood", "PS/Surface"); Fill(redwood, "bark"); redwood.SetColor("_Tint", new Color(.80f, .78f, .76f)); redwood.SetVector("_Scale", V4(.20f, .36f, .22f, .16f));
            mossy = Mat("Mossy", "PS/Surface"); Fill(mossy, "bark_moss"); mossy.SetColor("_Tint", new Color(.82f, .80f, .74f)); mossy.SetVector("_Scale", V4(.17f, .36f, .22f, .16f));
            ground = Mat("Ground", "PS/Surface"); Fill(ground, "litter"); ground.SetColor("_Tint", new Color(.85f, .82f, .78f)); ground.SetVector("_Scale", V4(.10f, .22f, .22f, .16f));
            leaf = Mat("Leaves", "PS/Leaf"); leaf.SetTexture("_MainTex", T("leaves_a")); leaf.SetColor("_Tint", new Color(.88f, .90f, .80f));
        }
        static Vector4 V4(float a, float b, float c, float d) => new Vector4(a, b, c, d);
        static GameObject Put(Transform p, Mesh m, Material mat, bool collide)
        { var g = new GameObject(m.name) { isStatic = true }; g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; if (collide) g.AddComponent<MeshCollider>().sharedMesh = m; return g; }

        // ---------------------------------------------------------------- shapes
        static void Roots(Solid s, Vector3 c, float r, int n, float reach)
        { for (int i = 0; i < n; i++) { float a = (i + R(-.3f, .3f)) * Mathf.PI * 2 / n; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)), e = Quaternion.Euler(0, R(-35, 35), 0) * d; s.Add(new[] { c + d * r * .55f + V(0, r * 1.5f, 0), c + d * r * 1.15f + V(0, r * .45f, 0), c + d * r * 1.3f + e * reach * .4f + V(0, .5f, 0), c + d * r * 1.3f + e * reach + V(0, -4f, 0) }, new[] { r * .32f, r * .34f, r * .22f, r * .09f }, .9f); } }

        static readonly Vector3[] HomeLimb = { new Vector3(0, 113.5f, 1), new Vector3(0, 115.4f, 9), new Vector3(.8f, 116.2f, 18), new Vector3(3.5f, 117.4f, 30), new Vector3(4, 117.2f, 42), new Vector3(1.5f, 117.6f, 52), new Vector3(-10, 118.4f, 63), new Vector3(-26, 117.4f, 75), new Vector3(-40, 117.6f, 86) };
        static Solid HomeTree()
        {
            var s = new Solid { name = "Home tree", blend = 2.2f }; var t = s.Add(new[] { V(0, -8, 0), V(0, 8, 0), V(.5f, 30, -.5f), V(0, 70, 0), V(0, 120, 0), V(-1, 200, 1), V(1, 310, 0), V(0, 430, 0) }, new[] { 18f, 15f, 12.2f, 11f, 10f, 8.6f, 6f, 2f }, .35f, .62f); t.freq = .42f; t.lump = .9f;
            Roots(s, Vector3.zero, 14, 7, 30);
            limbs.Add((s, s.Add(HomeLimb, new[] { 3.4f, 3.3f, 2.9f, 2.6f, 2.4f, 2.1f, 1.7f, 1.35f, .7f }, 1.05f, .30f), "home"));
            limbs.Add((s, s.Add(new[] { V(3.4f, 117.2f, 45), V(12, 118.6f, 55), V(28, 120.2f, 67), V(42, 119.2f, 78), V(52, 118.4f, 86) }, new[] { 1.7f, 1.6f, 1.35f, 1.1f, .6f }, 1.05f), "home"));
            limbs.Add((s, s.Add(new[] { V(-2, 148, -2), V(-14, 153, 5), V(-30, 156, 9), V(-50, 160, 8) }, new[] { 2.6f, 2.3f, 1.6f, .6f }, .9f), "home"));
            limbs.Add((s, s.Add(new[] { V(2, 171, 0), V(16, 177, 10), V(33, 180, 24), V(48, 183, 40) }, new[] { 2.5f, 2.1f, 1.4f, .5f }, .9f), "home"));
            for (int i = 0; i < 16; i++) { float y = 205 + i * 13, a = i * 2.4f, l = Mathf.Lerp(52, 20, i / 16f); Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); limbs.Add((s, s.Add(new[] { V(0, y, 0), V(0, y + 4, 0) + d * l * .35f, V(0, y + 5, 0) + d * l }, new[] { 2f, 1.4f, .3f }, .6f), "crown")); }
            // the hollow: a round room with a flat-ish floor, a bent oval way out, a swollen lip of healed bark round it
            Func<Vector3, float> room = q => { float n = Nz.Fbm(q, .22f) * .9f + Nz.N(q.x * .9f, q.y * .12f, q.z * .9f) * .35f; Vector3 e = q - V(-.3f, 121.6f, -.6f); float d = (V(e.x / 6.9f, e.y / 5.3f, e.z / 6.9f).magnitude - 1) * 5.6f + n; float floor = 118.0f + .035f * (e.x * e.x + e.z * e.z) * .9f + Nz.Fbm(q, .35f) * .22f; return -Solid.SMin(-d, -(floor - q.y), 1.2f); };
            Func<Vector3, float> way = q => { float k = Mathf.InverseLerp(3, 14, q.z); Vector3 c = V(Mathf.Lerp(.2f, .5f, k), Mathf.Lerp(121.0f, 121.4f, k), q.z); float rx = 2.15f + .5f * k, ry = 2.75f + .5f * k; float d = (new Vector2((q.x - c.x) / rx, (q.y - c.y) / ry).magnitude - 1) * 2.3f + Nz.Fbm(q, .4f) * .32f; return Mathf.Max(d, 2.5f - q.z); };
            s.hollow = q => q.y < 112 || q.y > 131 || Mathf.Abs(q.x) > 12 || q.z < -11 || q.z > 15 ? 9 : Solid.SMin(room(q), way(q), 1.5f);
            s.extra = q => { if (q.z < 5 || q.z > 15 || Mathf.Abs(q.x) > 8 || q.y < 114 || q.y > 129) return 9; float a = new Vector2((q.x - .4f) / 3.3f, (q.y - 121.3f) / 3.9f).magnitude; return new Vector2((a - 1) * 3.5f, q.z - 9.6f + .12f * (q.x * q.x) * .6f).magnitude - 1.05f; };
            s.nest = q => { Vector3 e = q - V(-1, 118.4f, -2f); return Mathf.Clamp01(1.5f - V(e.x / 4.6f, e.y / 2.5f, e.z / 3.8f).magnitude + Nz.Fbm(q, .5f) * .5f); };
            return s;
        }
        static Solid Tree(string n, Vector3 b, float r, float h, float moss)
        { var s = new Solid { name = n }; var t = s.Add(new[] { b + V(0, -8, 0), b + V(R(-1, 1), 10, R(-1, 1)), b + V(R(-3, 3), h * .35f, R(-3, 3)), b + V(R(-4, 4), h * .7f, R(-4, 4)), b + V(R(-6, 6), h, R(-6, 6)) }, new[] { r * 1.5f, r * 1.05f, r * .85f, r * .6f, r * .15f }, moss, .3f); Roots(s, b, r, 5, r * 2); return s; }
        static void Crown(Solid s, Vector3 b, float h, float from, int n, float len) { for (int i = 0; i < n; i++) { float f = from + (1 - from) * i / n, a = i * 2.4f + 1; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); float l = len * (1.1f - f * .7f); limbs.Add((s, s.Add(new[] { b + V(0, h * f - 6, 0), b + V(0, h * f + l * .1f, 0) + d * l * .4f, b + V(0, h * f + l * .35f, 0) + d * l }, new[] { 2.2f - f, 1.3f - f * .5f, .3f }, .5f), "crown")); } }
        static Solid Laurel() { var b = V(-84, 0, 122); var s = Tree("Laurel tree", b, 7, 225, .55f); limbs.Add((s, s.Add(new[] { V(-83, 98, 121), V(-70, 107, 110), V(-57, 112, 100), V(-44, 113.4f, 91) }, new[] { 2.6f, 2.1f, 1.5f, .7f }, .8f), "laurel")); limbs.Add((s, s.Add(new[] { V(-84, 84, 122), V(-74, 90, 134), V(-62, 94, 143), V(-52, 95.5f, 149) }, new[] { 2.4f, 2f, 1.4f, .7f }, .8f), "laurel")); limbs.Add((s, s.Add(new[] { V(-84, 126, 122), V(-94, 132, 112), V(-108, 134, 100) }, new[] { 2.2f, 1.7f, .6f }, .8f), "laurel")); Crown(s, b, 225, .62f, 9, 46); return s; }
        static Solid Ginkgo() { var b = V(90, 0, 114); var s = Tree("Ginkgo tree", b, 7.5f, 235, .45f); limbs.Add((s, s.Add(new[] { V(89, 100, 113), V(77, 109, 104), V(65, 113.5f, 96), V(55, 114, 89.5f) }, new[] { 2.6f, 2.1f, 1.5f, .7f }, .8f), "ginkgo")); limbs.Add((s, s.Add(new[] { V(90, 86, 114), V(80, 92, 128), V(68, 95, 140), V(58, 96, 149) }, new[] { 2.4f, 2f, 1.4f, .7f }, .8f), "ginkgo")); limbs.Add((s, s.Add(new[] { V(90, 130, 114), V(100, 137, 102), V(112, 140, 88) }, new[] { 2.1f, 1.6f, .6f }, .7f), "ginkgo")); Crown(s, b, 235, .62f, 9, 44); return s; }
        static Solid Plane() { var b = V(6, 0, 176); var s = Tree("Plane tree", b, 8, 250, .4f); limbs.Add((s, s.Add(new[] { V(5, 84, 176), V(-10, 91, 170), V(-28, 94, 160), V(-45, 93, 152) }, new[] { 2.7f, 2.2f, 1.6f, .7f }, .8f), "plane")); limbs.Add((s, s.Add(new[] { V(6, 86, 176), V(22, 92, 170), V(38, 95, 160), V(51, 94.5f, 152) }, new[] { 2.7f, 2.2f, 1.6f, .7f }, .8f), "plane")); Crown(s, b, 250, .6f, 9, 50); return s; }
        static Solid FallenLog()
        {
            var s = new Solid { name = "Fallen log" }; var l = s.Add(new[] { V(30, 4.4f, 44), V(48, 5.2f, 35), V(70, 6.2f, 23), V(96, 8.4f, 8) }, new[] { 6.6f, 6.3f, 5.6f, 4.8f }, 1.1f, .4f); limbs.Add((s, l, "log")); s.Add(new[] { V(62, 9, 28), V(64, 16, 34), V(63, 20, 38) }, new[] { 1.6f, 1.1f, .5f }, .8f);
            var hole = new Branch(new[] { V(20, 4.2f, 49), V(44, 4.8f, 37), V(58, 5.4f, 29.5f) }, new[] { 4.4f, 3.9f, 2.6f }); s.hollow = q => hole.BoxDist(q) > 3 ? 9 : hole.Dist(q, out _, out _) + Nz.Fbm(q, .25f) * .8f; return s;
        }
        public static float GroundY(float x, float z)
        {
            float y = Nz.N(x * .006f, 3, z * .006f) * 16 + Nz.N(x * .021f, 7, z * .021f) * 4.5f + Nz.N(x * .08f, 1, z * .08f) * 1.1f + Nz.N(x * .3f, 5, z * .3f) * .3f; float near = Mathf.Clamp01(1.3f - Mathf.Sqrt(x * x + z * z) / 130); y = Mathf.Lerp(y, y * .35f, near);
            foreach (var t in Mounds) { float d = new Vector2(x - t.x, z - t.z).magnitude; y += t.y * Mathf.Exp(-d * d / 900f); } return y;
        }
        static readonly Vector3[] Mounds = { new Vector3(0, 3, 0), new Vector3(-84, 2, 122), new Vector3(90, 2, 114), new Vector3(6, 2, 176) };
        static void Ground()
        {
            var g = new GameObject("Ground").transform; g.SetParent(root); g.gameObject.isStatic = true;
            void Patch(float x0, float z0, float w, float c, float hx, float hz, float hw, float drop)
            {
                int n = Mathf.RoundToInt(w / c); var m = new MeshBits(); var ix = new int[(n + 1) * (n + 1)];
                for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++)
                { float X = x0 + x * c, Z = z0 + z * c, y = GroundY(X, Z) - drop; Vector3 nn = V(GroundY(X - .5f, Z) - GroundY(X + .5f, Z), 1, GroundY(X, Z - .5f) - GroundY(X, Z + .5f)).normalized; var p = V(X, y, Z);
                  ix[x + z * (n + 1)] = m.Add(p, nn, Vector3.right, Vector3.forward, V4(X, y, Z, Mathf.Clamp(.85f + Nz.Fbm(p, .02f) * .5f, .5f, 1.15f)), new Color(Mathf.Clamp01(Nz.Fbm(p, .035f) * 1.5f + .12f), 0, 0, .55f)); }
                for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { float X = x0 + (x + .5f) * c, Z = z0 + (z + .5f) * c; if (hw > 0 && Mathf.Abs(X - hx) < hw && Mathf.Abs(Z - hz) < hw) continue; m.Quad(ix[x + z * (n + 1)], ix[x + (z + 1) * (n + 1)], ix[x + 1 + (z + 1) * (n + 1)], ix[x + 1 + z * (n + 1)]); }
                Put(g, m.ToMesh($"Ground {x0} {z0}"), ground, true);
            }
            for (int i = 0; i < 4; i++) Patch(-216 + (i & 1) * 216, -126 + (i >> 1) * 216, 216, 1.5f, 0, 0, 0, 0);
            Patch(-1080, -990, 2160, 12, 0, 90, 204, .6f);
        }

        // how much sky each vertex can see, by rays: this is what makes the hollow dark and warm and the undersides deep
        static void Light()
        {
            const int N = 20; var dirs = new Vector3[N]; for (int i = 0; i < N; i++) { float y = 1 - (i + .5f) / N, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f; dirs[i] = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (m.name.StartsWith("Ground -1080")) continue; var v = m.vertices; var n = m.normals; var c = m.colors; var cmd = new NativeArray<RaycastCommand>(v.Length * N, Allocator.TempJob); var hit = new NativeArray<RaycastHit>(v.Length * N, Allocator.TempJob); var q = new QueryParameters(~0, false, QueryTriggerInteraction.Ignore, false);
                var w = new float[v.Length * N];
                for (int i = 0; i < v.Length; i++) for (int k = 0; k < N; k++) { Vector3 d = dirs[k]; d = (d * 1f + n[i] * .75f).normalized; w[i * N + k] = Mathf.Max(0, Vector3.Dot(d, n[i])); cmd[i * N + k] = new RaycastCommand(v[i] + n[i] * .12f, d, q, 60); }
                RaycastCommand.ScheduleBatch(cmd, hit, 512).Complete();
                for (int i = 0; i < v.Length; i++) { float s = 0, t = 1e-4f; for (int k = 0; k < N; k++) { float ww = w[i * N + k]; t += ww; var h = hit[i * N + k]; if (h.colliderEntityId == default) s += ww; else s += ww * Mathf.Clamp01(h.distance / 60) * .5f; } c[i].a = Mathf.Clamp01(s / t); }
                cmd.Dispose(); hit.Dispose(); m.colors = c;
            }
        }
        static float Sky(Vector3 p) { int f = 0; for (int i = 0; i < 9; i++) { float a = i * 2.4f; if (!Physics.Raycast(p, V(Mathf.Cos(a) * .7f, .75f, Mathf.Sin(a) * .7f), 50)) f++; } return .2f + .8f * f / 9f; }

        // ---------------------------------------------------------------- leaves, moss, litter
        static Leaf Kind(string solid) => solid.StartsWith("Laurel") ? Leaf.Laurel : solid.StartsWith("Ginkgo") ? Leaf.Ginkgo : solid.StartsWith("Plane") ? Leaf.Plane : Leaf.Redwood;
        static void Twig(MeshBits m, Vector3 a, Vector3 b, Vector3 c, float r)
        { var br = new Branch(new[] { a, b, c }, new[] { r, r * .7f, r * .25f }, 4); int k = m.v.Count, S = 7; for (int i = 0; i < br.p.Length; i++) for (int j = 0; j <= S; j++) { float t = j * Mathf.PI * 2 / S; Vector3 n = br.X[i] * Mathf.Cos(t) + br.Y[i] * Mathf.Sin(t); m.Add(br.p[i] + n * br.r[i], n, br.X[i], br.Z[i], V4(Mathf.Cos(t) * br.r[i], Mathf.Sin(t) * br.r[i], br.s[i], .9f), new Color(.1f, 0, 0, .8f)); }
          for (int i = 0; i < br.p.Length - 1; i++) for (int j = 0; j < S; j++) { int q = k + i * (S + 1) + j; m.Quad(q, q + 1, q + S + 2, q + S + 1); } }
        static void Spray(Cards c, MeshBits tw, Leaf k, Vector3 at, Vector3 dir, float len, int n, float size, float vis)
        {
            Vector3 mid = at + dir * len * .55f + V(0, len * .06f, 0), end = at + dir * len + V(0, -len * .10f, 0); Twig(tw, at - dir * .5f, mid, end, Mathf.Clamp(len * .022f, .10f, .5f)); var ctr = (at + end) / 2 - V(0, len * .5f, 0);
            for (int i = 0; i < n; i++) { float f = (i + 1f) / n; Vector3 p = f < .55f ? Vector3.Lerp(at, mid, f / .55f) : Vector3.Lerp(mid, end, (f - .55f) / .45f); Vector3 side = Vector3.Cross(Vector3.up, dir).normalized * (i % 2 == 0 ? 1 : -1); Vector3 d = i == n - 1 ? dir : (dir * R(.4f, .9f) + side * R(.6f, 1f) + V(0, R(-.25f, .3f), 0)).normalized;
                c.Add(k, p, d, (Vector3.up + V(R(-.5f, .5f), 0, R(-.5f, .5f))).normalized, size * R(.75f, 1.25f), R(.3f, .9f), vis, R(.72f, 1.1f), rnd.NextDouble() < .06 ? R(.3f, .9f) : 0, .22f + size * .03f, ctr); }
        }
        static void Leaves(Solid home)
        {
            var near = new Cards(60); var small = new Cards(36); var tw = new MeshBits(); var g = new GameObject("Leaves").transform; g.SetParent(root);
            foreach (var (s, b, tag) in limbs)
            {
                if (tag == "log") continue; var k = Kind(s.name); float L = b.s[^1]; bool crown = tag == "crown"; int n = Mathf.RoundToInt(L / (crown ? 3.2f : 3.4f));
                for (int i = 0; i < n; i++)
                {
                    float f = (i + R(0, 1)) / n; if (f < (crown ? .3f : s == home ? .30f : .22f)) continue; var p = b.At(f, out float r); int seg = Mathf.Clamp((int)(f * (b.p.Length - 1)), 0, b.p.Length - 2); Vector3 z = b.Z[seg], side = Vector3.Cross(Vector3.up, z).normalized * (rnd.NextDouble() < .5 ? 1 : -1);
                    Vector3 d = (side * R(.7f, 1) + z * R(-.1f, .9f) + V(0, crown ? R(-.3f, .4f) : R(-.35f, .55f), 0)).normalized; float len = crown ? R(10, 22) : R(5, 12) * Mathf.Lerp(1, .7f, f); Spray(near, tw, k, p + d * r * .8f, d, len, crown ? 9 : 8, crown ? R(6, 9) : k == Leaf.Redwood ? R(2.2f, 3.4f) : R(2.6f, 3.8f), crown ? .85f : Sky(p + V(0, r + 1, 0)));
                }
                if (!crown) for (int i = 0; i < 2; i++) { var d = (b.Z[^1] + V(R(-.4f, .4f), R(-.2f, .3f), R(-.4f, .4f))).normalized; Spray(near, tw, k, b.p[^1], d, R(5, 9), 7, 3, .8f); }
            }
            // moss, lichen and fallen leaves on the limbs, thick near home
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.transform.parent.name is "Ground" or "Leaves") continue; var m = mf.sharedMesh; var v = m.vertices; var nn = m.normals; var c = m.colors; var t = m.triangles; bool tree = mf.transform.parent.name != "Fallen log";
                for (int i = 0; i < t.Length; i += 3)
                {
                    int a = t[i]; Vector3 p = v[a]; if (tree && (p.y < 70 || p.y > 190)) continue; float area = Vector3.Cross(v[t[i + 1]] - p, v[t[i + 2]] - p).magnitude * .5f, dist = Vector3.Distance(p, V(2, 118, 24)); Vector3 n = nn[a]; float mo = c[a].r, dens = Mathf.Lerp(4.2f, .7f, Mathf.InverseLerp(25, 90, dist));
                    if (mo > .42f && c[a].g < .3f && n.y > -.1f && rnd.NextDouble() < area * dens * 1.7f * Mathf.InverseLerp(.42f, .9f, mo)) { Vector3 q = p + (v[t[i + 1]] - p) * R(0, .6f) + (v[t[i + 2]] - p) * R(0, .4f), sd = Vector3.Cross(n, UnityEngine.Random.onUnitSphere).normalized; for (int cr = 0; cr < 2; cr++) small.Add(Leaf.Moss, q - n * .07f, (n + V(R(-.35f, .35f), .3f, R(-.35f, .35f))).normalized, cr == 0 ? sd : Vector3.Cross(n, sd), R(.16f, .38f), .3f, c[a].a, R(.55f, .85f), R(0, .06f), .02f, q - n * .5f, 1); }
                    else if (tree && n.y < -.45f && c[a].g < .2f && rnd.NextDouble() < area * .05f) small.Add(Leaf.Lichen, p, (Vector3.down + n * .3f).normalized, UnityEngine.Random.onUnitSphere, R(1.2f, 3.2f), .1f, c[a].a, R(.7f, .95f), 0, .16f);
                    else if (n.y > .62f && c[a].g < .3f && rnd.NextDouble() < area * .06f) small.Add((Leaf)(8 + rnd.Next(3)), p + n * .06f, Vector3.Cross(n, UnityEngine.Random.onUnitSphere).normalized, n, R(.9f, 1.9f), -.5f * R(0, 1), c[a].a, R(.45f, .8f), 0, 0);
                    else if (c[a].g > .5f && n.y > .5f && rnd.NextDouble() < area * (c[a].b > .4f ? 3.4f : .5f)) { bool fib = c[a].b > .3f && rnd.NextDouble() < .8; Vector3 dd = Vector3.Cross(n, UnityEngine.Random.onUnitSphere).normalized; small.Add(fib ? Leaf.Fibre : (Leaf)(8 + rnd.Next(3)), p + n * R(.02f, .22f) - dd * .5f, (dd + n * R(-.05f, .4f)).normalized, n, fib ? R(.8f, 1.7f) : R(.7f, 1.2f), R(-.2f, .8f), c[a].a, fib ? R(.45f, .75f) : R(.4f, .7f), 0, 0); }
                }
            }
            // forest floor: ferns, cycads, fallen leaves
            for (int i = 0; i < 2600; i++)
            {
                float a = R(0, 6.283f), rr = 16 + 400 * Mathf.Sqrt((float)rnd.NextDouble()); float x = Mathf.Cos(a) * rr, z = 60 + Mathf.Sin(a) * rr; if (Nz.N(x * .02f, 9, z * .02f) < -.12f) continue; var p = V(x, 60, z); if (!Physics.Raycast(p, Vector3.down, out var h, 90) || h.normal.y < .7f || h.collider.transform.parent.name != "Ground") continue; if (Path(x, z) < 11) continue;
                bool cy = rnd.NextDouble() < .10; int n = cy ? 13 : 8; float len = cy ? R(9, 15) : R(4, 9), sky = Sky(h.point + V(0, 1, 0)) * .8f, sh = R(.6f, 1f); for (int j = 0; j < n; j++) { float b = j * 6.283f / n + R(-.3f, .3f); Vector3 d = V(Mathf.Cos(b), R(.7f, 1.5f), Mathf.Sin(b)); near.Add(cy ? Leaf.Cycad : Leaf.Fern, h.point - V(0, .3f, 0), d, V(-Mathf.Cos(b), .6f, -Mathf.Sin(b)), len * R(.8f, 1.15f), R(1f, 1.7f), sky, sh, 0, .3f, h.point - V(0, len * .4f, 0), 4); }
            }
            for (int i = 0; i < 9000; i++) { float a = R(0, 6.283f), rr = 190 * Mathf.Sqrt((float)rnd.NextDouble()); var p = V(Mathf.Cos(a) * rr, 60, 50 + Mathf.Sin(a) * rr); if (!Physics.Raycast(p, Vector3.down, out var h, 90) || h.normal.y < .6f) continue; small.Add((Leaf)(8 + rnd.Next(3)), h.point + h.normal * .08f, Vector3.Cross(h.normal, UnityEngine.Random.onUnitSphere).normalized, h.normal, R(1.1f, 2.4f), -.6f * R(-.2f, 1), .6f, R(.4f, .85f), 0, 0, null, 2); }
            foreach (var m in near.Build("Leaves")) Put(g, m, leaf, false); foreach (var m in small.Build("Small")) { var o = Put(g, m, leaf, false); o.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.16f, new Renderer[] { o.GetComponent<MeshRenderer>() }) }); lod.RecalculateBounds(); }
            Put(g, tw.ToMesh("Twigs"), mossy, false); Debug.Log($"[World] cards {near.Count} + {small.Count}");
        }
        static float Path(float x, float z) { float best = 1e9f; var p = new Vector2(x, z); for (int i = 0; i < Raptor.Length; i++) { Vector2 a = new Vector2(Raptor[i].x, Raptor[i].z), b = new Vector2(Raptor[(i + 1) % Raptor.Length].x, Raptor[(i + 1) % Raptor.Length].z); float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude); best = Mathf.Min(best, (a + (b - a) * t - p).magnitude); } return best; }
        public static readonly Vector3[] Raptor = { new Vector3(-40, 0, 40), new Vector3(-10, 0, 75), new Vector3(30, 0, 92), new Vector3(50, 0, 60), new Vector3(105, 0, 40), new Vector3(120, 0, 80), new Vector3(60, 0, 140), new Vector3(-20, 0, 130), new Vector3(-55, 0, 95), new Vector3(-90, 0, 60) };

        // ---------------------------------------------------------------- the forest beyond
        static void Backdrop()
        {
            var g = new GameObject("Far forest").transform; g.SetParent(root); var kinds = new List<(Mesh trunk, Mesh low, List<Mesh> leaves, Mesh twig)>(); var save = limbs.ToList();
            for (int k = 0; k < 6; k++)
            {
                limbs.Clear(); float r = R(5.5f, 9.5f), h = R(290, 430); var s = Tree("Far " + k, Vector3.zero, r, h, .45f); s.b[0].furrow = .5f; Crown(s, Vector3.zero, h, .36f, 15, 62); var bits = s.Build(V(-70, -10, -70), V(70, h + 30, 70), 1.5f, 1e5f)[0]; var low = s.Build(V(-70, -10, -70), V(70, h + 30, 70), 3.1f, 1e5f)[0];
                foreach (var m in new[] { bits, low }) { var v = m.vertices; var c = m.colors; for (int i = 0; i < c.Length; i++) c[i].a = Mathf.Lerp(.38f, .8f, v[i].y / h); m.colors = c; }
                var cards = new Cards(1e4f); var tw = new MeshBits(); var kind = k < 4 ? Leaf.Redwood : k == 4 ? Leaf.Plane : Leaf.Laurel;
                foreach (var (_, b, _) in limbs) for (int i = 0; i < 7; i++) { float f = R(.25f, 1); var p = b.At(f, out _); float a = R(0, 6.28f); Spray(cards, tw, kind, p, V(Mathf.Cos(a), R(-.35f, .2f), Mathf.Sin(a)).normalized, R(16, 30), 7, R(11, 17), .8f); }
                kinds.Add((bits, low, cards.Build("Far leaves " + k), tw.ToMesh("Far twigs " + k)));
            }
            limbs.Clear(); limbs.AddRange(save); var placed = new List<Vector2> { new Vector2(0, 0), new Vector2(-84, 122), new Vector2(90, 114), new Vector2(6, 176) }; int n = 0;
            for (int tries = 0; tries < 4000 && n < 105; tries++)
            {
                float a = R(0, 6.283f), d = 85 + 640 * Mathf.Pow((float)rnd.NextDouble(), .75f); var p = new Vector2(Mathf.Cos(a) * d, 70 + Mathf.Sin(a) * d); if (placed.Any(q => (q - p).magnitude < (n < 30 ? 58 : 50))) continue;
                if (Mathf.Abs(p.x - p.y * .06f) < 30 && p.y > 190 && p.y < 330) continue; if (Path(p.x, p.y) < 20 || new Vector2(p.x - 62, (p.y - 26)).magnitude < 52) continue;
                float gi = p.x + p.y * .15f; if (Mathf.Abs(p.y - 250) < 26 && Mathf.Abs(p.x) < 420) continue; // the giants' road
                placed.Add(p); var (t, low, lv, tw) = kinds[rnd.Next(6)]; var o = new GameObject("Tree " + n++) { isStatic = true }; o.transform.SetParent(g); o.transform.SetPositionAndRotation(V(p.x, GroundY(p.x, p.y) - .5f, p.y), Quaternion.Euler(0, R(0, 360), 0)); o.transform.localScale = Vector3.one * R(.8f, 1.15f);
                var hi = Put(o.transform, t, redwood, true); var lo = Put(o.transform, low, redwood, false); var rs = lv.Select(m => (Renderer)Put(o.transform, m, leaf, false).GetComponent<MeshRenderer>()).ToList(); var tr = Put(o.transform, tw, mossy, false).GetComponent<MeshRenderer>();
                var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(1.1f, rs.Append(hi.GetComponent<MeshRenderer>()).Append(tr).ToArray()), new LOD(.005f, rs.Append(lo.GetComponent<MeshRenderer>()).ToArray()) }); lod.RecalculateBounds();
            }
            Debug.Log($"[World] far trees {n}, each {kinds[0].trunk.triangles.Length / 3} / {kinds[0].low.triangles.Length / 3} triangles + leaves {kinds[0].leaves.Sum(m => m.triangles.Length / 3)}");
        }

        // ---------------------------------------------------------------- what the game needs to know
        static WorldInfo Info(Solid home)
        {
            var go = new GameObject("Game"); var w = go.AddComponent<WorldInfo>(); var l = new List<WorldInfo.Spot>();
            void On(Branch b, float f, Food k, float spread) { var p = b.At(f, out float r); int seg = Mathf.Min((int)(f * (b.p.Length - 1)), b.p.Length - 2); Vector3 side = Vector3.Cross(Vector3.up, b.Z[seg]).normalized, d = (Vector3.up + side * R(-spread, spread)).normalized; if (Physics.Raycast(p + d * (r + 3), -d, out var h, r + 5)) l.Add(new WorldInfo.Spot { kind = k, pos = h.point, normal = h.normal }); }
            foreach (var (s, b, tag) in limbs)
            {
                if (tag == "crown") continue; Food k = tag == "laurel" ? Food.Fruit : tag == "ginkgo" ? Food.GinkgoSeed : tag == "log" ? Food.Grub : Food.Cone; int n = tag == "home" ? 3 : tag == "log" ? 6 : 6;
                for (int i = 0; i < n; i++) On(b, R(tag == "home" ? .35f : .25f, .95f), k, .5f); if (tag is "home" or "plane") On(b, R(.3f, .9f), Food.Beetle, .8f);
            }
            for (int i = 0; i < 60; i++) { float a = R(0, 6.283f), d = R(20, 150); var p = V(Mathf.Cos(a) * d, 40, 60 + Mathf.Sin(a) * d); if (Physics.Raycast(p, Vector3.down, out var h, 80) && h.normal.y > .8f) { var near = new Vector2(p.x - 90, p.z - 114).magnitude < 45 ? Food.GinkgoSeed : new Vector2(p.x + 84, p.z - 122).magnitude < 45 ? Food.Fruit : (Food)(i % 3 == 0 ? 1 : 3 + i % 2); l.Add(new WorldInfo.Spot { kind = near, pos = h.point, normal = h.normal }); } }
            w.spots = l.ToArray(); w.raptorPath = Raptor.Select(p => V(p.x, GroundY(p.x, p.z), p.z)).ToArray(); w.giantPath = Enumerable.Range(0, 21).Select(i => { float x = -500 + i * 50; return V(x, GroundY(x, 250), 250); }).ToArray(); w.refuge = new[] { V(38, 3, 40) };
            // the snake's way along the top of the laurel limb that nearly touches home
            var sb = limbs.First(x => x.tag == "laurel").b; var tr = new List<Vector3>(); var up = new List<Vector3>(); for (float f = .16f; f < .97f; f += .9f / sb.s[^1]) { var p = sb.At(f, out float r); if (Physics.Raycast(p + Vector3.up * (r + 2.5f), Vector3.down, out var h, r + 4)) { tr.Add(h.point); up.Add(h.normal); } }
            for (int it = 0; it < 3; it++) for (int i = 1; i < tr.Count - 1; i++) { up[i] = (up[i - 1] + up[i] * 2 + up[i + 1]).normalized; tr[i] = (tr[i - 1] + tr[i] * 2 + tr[i + 1]) / 4; } w.snakeTrack = tr.ToArray(); w.snakeUp = up.ToArray(); return w;
        }
        static void Rig(WorldInfo w)
        {
            var sun = new GameObject("Sun").AddComponent<UnityEngine.Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.gameObject.AddComponent<UniversalAdditionalLightData>();
            var sky = Mat("Sky", "PS/Sky"); RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = .35f;
            var d = w.gameObject.AddComponent<Daylight>(); d.sun = sun; d.sky = sky; d.Apply();
            var vol = new GameObject("Look").AddComponent<UnityEngine.Rendering.Volume>(); vol.isGlobal = true; vol.sharedProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(ProjectSetup.Set + "Look.asset");
            GameRig.Add(w);
        }
    }
}
