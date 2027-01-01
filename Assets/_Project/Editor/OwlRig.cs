using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Prehistoric.EditorTools
{
    // Everything that lives in the owl's wood: you, your young, what you hunt, the climbing hunter and the other owl.
    public static partial class GameRig
    {
        static OwlBody OwlOf(string name, Material m, Transform parent, float size)
        {
            var a = Creature("owl", m, Vector3.zero, null, 3, .3f); var g = a.gameObject; g.name = name; var b = g.AddComponent<OwlBody>(); var x = g.transform.GetChild(0); Object.DestroyImmediate(a); var pv = new GameObject("pivot").transform; pv.SetParent(g.transform, false); x.SetParent(pv, true); b.model = pv; b.centre = g.transform.InverseTransformPoint(pv.GetComponentsInChildren<Transform>().First(q => q.name == "chest").position); g.transform.SetParent(parent, false); g.transform.localScale = Vector3.one * size; foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) { var bs = s.localBounds; bs.Expand(12); s.localBounds = bs; } return b;
        }
        public static void AddOwl(OwlLand w)
        {
            Import(); foreach (var o in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (o && o.parent == null && o.name == "The living") Object.DestroyImmediate(o.gameObject); var A = new GameObject("The living").transform; Vector3 start = w.perches.p[w.porch];
            var you = new GameObject("You") { layer = 2 }; you.transform.SetParent(A, false); you.transform.position = start; var me = you.AddComponent<Flier>(); var c = new GameObject("Eyes").AddComponent<Camera>(); c.transform.SetParent(A, false); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .12f; c.farClipPlane = 2200; c.fieldOfView = 78; c.transform.position = start + Vector3.up * 5; var d = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.TemporalAntiAliasing; me.cam = c;
            var skin = Skin("Animals", "owl", .3f); var own = OwlOf("Your body", skin, A, 1); own.own = true; foreach (var r in own.GetComponentsInChildren<Renderer>()) r.gameObject.layer = 2; own.gameObject.AddComponent<SkyProbe>().up = 3; me.body = own;
            var young = new[] { .62f, .58f }.Select((k, i) => { var b = OwlOf("Young " + (i + 1), Tinted("owl", "owl_young", .2f, new Color(1.28f, 1.24f, 1.2f)), A, k); b.gameObject.AddComponent<SkyProbe>().up = 2; var y = b.gameObject.AddComponent<OwlYoung>(); y.body = b; return y; }).ToArray();
            var rb = OwlOf("The other owl", Tinted("owl", "owl_dark", .3f, new Color(.74f, .68f, .64f)), A, 1.05f); rb.gameObject.AddComponent<SkyProbe>().up = 3; var rival = rb.gameObject.AddComponent<OwlRival>(); rival.body = rb;
            var mm = Skin("Animals", "mammal", .3f); var th = Skin("Animals", "teilhardina", .3f); OwlPrey Food(int i, bool tree, Vector3 home, float range) { var a = Creature(tree ? "teilhardina" : "mammal", tree ? th : mm, Vector3.zero, A, tree ? 2.6f : 2.2f, .3f); a.name = (tree ? "Primate " : "Small mammal ") + (i + 1); a.transform.localScale = Vector3.one * (tree ? 1.15f : 1.1f); a.gameObject.AddComponent<SkyProbe>().up = 1; var p = a.gameObject.AddComponent<OwlPrey>(); p.body = a; p.tree = tree; p.home = home; p.range = range; return p; }
            Vector3 G(int i) => new Vector3(w.glades[i].x, 0, w.glades[i].z); var prey = new System.Collections.Generic.List<OwlPrey>(); for (int i = 0; i < 4; i++) prey.Add(Food(i, false, G(0), w.glades[0].y * .62f)); for (int i = 4; i < 8; i++) prey.Add(Food(i, false, G(i < 6 ? 1 : 2), 42)); for (int i = 0; i < 3; i++) prey.Add(Food(i, true, G(i) + Vector3.up * 70 - G(i).normalized * w.glades[i].y, 40));
            var va = Creature("vulpavus", Skin("Animals", "vulpavus", .3f), Vector3.zero, A, 4.4f, .4f); va.name = "The Vulpavus"; va.transform.localScale = Vector3.one * 1.35f; va.gameObject.AddComponent<SkyProbe>().up = 2; var raid = va.gameObject.AddComponent<OwlRaider>(); raid.body = va;
            var rg = new GameObject("Rules"); rg.transform.SetParent(A, false); var ru = rg.AddComponent<OwlRules>(); ru.prey = prey.ToArray(); ru.raider = raid; ru.rival = rival; ru.young = young; ru.you = own; rg.AddComponent<OwlHud>(); var air = rg.AddComponent<OwlAir>(); air.soft = Mote("Mote", 0, 0, 10); air.glow = Mote("Mote_fire", 0, 1, 1); rg.AddComponent<OwlCheck>(); Debug.Log("[Animals] owl's wood ready");
        }
    }
}
