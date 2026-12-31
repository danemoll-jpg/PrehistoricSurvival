using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Prehistoric.EditorTools
{
    // Everything that lives in the T. rex chapter: you, your young one, the herd, the rival, the old bull, the small mammal and the star.
    public static partial class GameRig
    {
        /// <summary>The same model in another colour.</summary>
        static Material Tinted(string kind, string n, float smooth, Color c) { var src = Skin("Animals", kind, smooth); var p = Gen + "P_" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(src); AssetDatabase.CreateAsset(m, p); } m.CopyPropertiesFromMaterial(src); m.SetColor("_Tint", c); EditorUtility.SetDirty(m); return m; }
        public static void AddRex(ValleyLand w, RexLand n)
        {
            Import(); foreach (var o in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (o && o.parent == null && o.name == "The living") Object.DestroyImmediate(o.gameObject); var A = new GameObject("The living").transform; const float K = .328f; /* from 10 cm to 30 cm to the unit */
            var own1 = Tinted("rex", "rex_you", .42f, new Color(.98f, .90f, .80f)); Animal Big(string kind, string nm, Material m, float size, float up) { var a = Creature(kind, m, Vector3.zero, A, 15, .3f); a.name = nm; a.transform.localScale = Vector3.one * size; a.gameObject.AddComponent<SkyProbe>().up = up; return a; }
            var you = new GameObject("You") { layer = 2 }; you.transform.SetParent(A, false); you.transform.position = w.home; var me = you.AddComponent<Tyrant>(); var c = new GameObject("Eyes").AddComponent<Camera>(); c.transform.SetParent(A, false); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .12f; c.farClipPlane = 4600; c.fieldOfView = 70; c.transform.position = you.transform.position + Vector3.up * 15; var d = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.TemporalAntiAliasing; me.cam = c;
            var own = Big("rex", "Your body", own1, K, 14); foreach (var r in own.GetComponentsInChildren<Renderer>()) { r.gameObject.layer = 2; r.shadowCastingMode = ShadowCastingMode.Off; } own.gameObject.AddComponent<RexSnout>().who = me; me.body = own; var sh = Big("rex", "Your shadow", own1, K, 14); foreach (var r in sh.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; me.shade = sh;
            var y = Big("rex", "Your young one", Tinted("rex", "rex_young", .38f, new Color(1.25f, 1.02f, .74f)), K * .56f, 8).gameObject.AddComponent<Youngster>(); y.body = y.GetComponent<Animal>(); y.wide = 3.4f; y.stepWalk = 9; y.stepRun = 16; y.loud = .22f;
            var rv = Big("rex", "The other T. rex", Tinted("rex", "rex_rival", .46f, new Color(1.12f, .80f, .64f)), K * 1.04f, 14).gameObject.AddComponent<Rival>(); rv.body = rv.GetComponent<Animal>(); rv.wide = 5; rv.stepWalk = 15.5f; rv.stepRun = 24; rv.loud = .7f;
            var bl = Big("trike", "The old bull", Skin("Animals", "trike", .5f), K * 1.08f, 11).gameObject.AddComponent<Threehorn>(); bl.body = bl.GetComponent<Animal>(); bl.places = n.bullWalk; bl.wide = 6; bl.stepWalk = 10; bl.stepRun = 19; bl.loud = .6f;
            var hd = new GameObject("The herd").AddComponent<Duckbills>(); hd.transform.SetParent(A, false); hd.places = n.graze; var l = new List<Duckbill>(); for (int i = 0; i < 6; i++) { bool weak = i == 5; var b = Big("edmonto", "Duck-bill " + (i + 1), Skin("Animals", "edmonto", .5f), K * (weak ? .80f : i == 4 ? .72f : 1.02f - i * .03f), 11); b.transform.SetParent(hd.transform, false); var q = b.gameObject.AddComponent<Duckbill>(); q.body = b; q.herd = hd; q.weak = weak; q.wide = 5; q.stepWalk = 13; q.stepRun = 22; q.loud = .35f; l.Add(q); } hd.all = l.ToArray();
            var ms = Creature("mammal", Skin("Animals", "mammal", .35f), Vector3.zero, A, 1.4f, .3f); ms.name = "The small one"; ms.transform.localScale = Vector3.one * .8f; ms.gameObject.AddComponent<SkyProbe>().up = 1;
            var st = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(st.GetComponent<Collider>()); st.name = "The new star"; st.transform.SetParent(A, false); st.transform.position = n.drink + (n.drinkLook + Vector3.up * .46f + Vector3.forward * .12f).normalized * 2600; var sm = Mote("Mote_star", 0, 1, 1); var sr = st.GetComponent<MeshRenderer>(); sr.sharedMaterial = sm; sr.shadowCastingMode = ShadowCastingMode.Off; sr.receiveShadows = false; { var m = Object.Instantiate(st.GetComponent<MeshFilter>().sharedMesh); m.name = "Star"; m.colors = Enumerable.Repeat(new Color(1, .93f, .80f, 1), m.vertexCount).ToArray(); st.GetComponent<MeshFilter>().sharedMesh = m; } st.transform.localScale = Vector3.one * RexRules.Star;
            var rg = new GameObject("Rules"); rg.transform.SetParent(A, false); var ru = rg.AddComponent<RexRules>(); ru.herd = hd; ru.young = y; ru.rival = rv; ru.bull = bl; ru.star = st.transform; ru.mouse = ms.transform; rg.AddComponent<RexHud>(); rg.AddComponent<RexCheck>();
        }
    }
}
