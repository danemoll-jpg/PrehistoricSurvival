using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Prehistoric.EditorTools
{
    // A build for filming the promo: with the man who whispers and the amber eyes, which are not in the game itself. They are put into a Resources folder for this one build and taken out again.
    public static partial class GameRig
    {
        const string Only = "Assets/_Project/FilmOnly", Pose = "spine:12,0,0 chest:10,0,0 legU.L:-92,0,0 legL.L:92,0,0 legU.R:-8,0,0 legL.R:92,0,0 foot.R:50,0,0 armU.L:-35,30,0 armL.L:-50,0,0 armU.R:-40,-35,0 armL.R:-85,0,0";
        public static void Film()
        {
            Directory.CreateDirectory(Only + "/Resources/Film"); AssetDatabase.Refresh(); Import();
            try
            {
                var m = new Material(Shader.Find("PS/Glow")); m.SetColor("_Color", new Color(1.9f, .80f, .07f)); AssetDatabase.CreateAsset(m, Only + "/Resources/Film/Eyes.mat"); var a = Creature("narrator", Skin("Animals", "narrator", .28f), Vector3.zero, null, 8, .2f); var g = a.gameObject; g.name = "Host"; var r = g.GetComponentInChildren<SkinnedMeshRenderer>();
                foreach (var t in Pose.Split(' ')) { var q = t.Split(':'); var v = q[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var b = g.GetComponentsInChildren<Transform>().First(x => x.name == q[0]); b.rotation = Quaternion.AngleAxis(-v[2], Vector3.up) * Quaternion.AngleAxis(v[1], Vector3.forward) * Quaternion.AngleAxis(v[0], Vector3.right) * b.rotation; }
                var bk = new Mesh(); r.BakeMesh(bk, true); float low = bk.vertices.Min(v => r.transform.TransformPoint(v).y); g.transform.GetChild(0).position -= Vector3.up * (low + .15f); Debug.Log($"[Film] the host kneels, lowered by {low:0.00}");
                // a microphone in his right hand
                var hand = g.GetComponentsInChildren<Transform>().First(x => x.name == "hand.R"); Material Plain(string n, Color c, float s) { var x = new Material(Shader.Find("PS/Prop")); x.SetColor("_Tint", c); x.SetFloat("_Smooth", s); AssetDatabase.CreateAsset(x, $"{Only}/{n}.mat"); return x; } var mic = new GameObject("Microphone").transform; mic.SetParent(hand, true); mic.position = hand.position + new Vector3(0, .5f, .7f); mic.rotation = Quaternion.Euler(-25, 0, 0); void Part(PrimitiveType p, Vector3 at, Vector3 s, Material x) { var o = GameObject.CreatePrimitive(p); Object.DestroyImmediate(o.GetComponent<Collider>()); o.transform.SetParent(mic, false); o.transform.localPosition = at; o.transform.localScale = s; o.GetComponent<Renderer>().sharedMaterial = x; } Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(.34f, .85f, .34f), Plain("Handle", new Color(.05f, .05f, .055f), .6f)); Part(PrimitiveType.Sphere, new Vector3(0, 1.15f, 0), new Vector3(.72f, .82f, .72f), Plain("Foam", new Color(.07f, .07f, .075f), .1f));
                Object.DestroyImmediate(a); g.AddComponent<SkyProbe>().up = 8; PrefabUtility.SaveAsPrefabAsset(g, Only + "/Resources/Film/Host.prefab"); Object.DestroyImmediate(g); var cat = Creature("dinofelis", Skin("Animals", "dinofelis", .5f), Vector3.zero, null, 9.5f, .3f).gameObject; cat.AddComponent<SkyProbe>().up = 7; PrefabUtility.SaveAsPrefabAsset(cat, Only + "/Resources/Film/Cat.prefab"); Object.DestroyImmediate(cat); AssetDatabase.SaveAssets(); Building = true; ProjectSetup.Build();
            }
            finally { AssetDatabase.DeleteAsset(Only); AssetDatabase.SaveAssets(); }
        }
        public static bool Building;
    }
}
