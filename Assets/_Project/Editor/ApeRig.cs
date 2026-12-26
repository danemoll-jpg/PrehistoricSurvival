using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Prehistoric.EditorTools
{
    public static partial class GameRig
    {
        /// <summary>Flakes of ash that sink through the leaves.</summary>
        static ParticleSystem AshFall(Transform parent)
        {
            var m = new Material(AssetDatabase.LoadAssetAtPath<Material>(Gen + "Mote.mat")); var g = new GameObject("Falling ash"); g.transform.SetParent(parent, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var a = p.main; a.maxParticles = 5000; a.simulationSpace = ParticleSystemSimulationSpace.World; a.playOnAwake = true; a.loop = true; a.startLifetime = 9; a.startSpeed = 0; a.startSize = new ParticleSystem.MinMaxCurve(.12f, .42f); a.startColor = new ParticleSystem.MinMaxGradient(new Color(.42f, .41f, .40f, .85f), new Color(.62f, .60f, .57f, .9f)); a.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); var e = p.emission; e.rateOverTime = 0; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(110, 10, 110); var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f); v.y = new ParticleSystem.MinMaxCurve(-8, -5); v.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f); var r = g.GetComponent<ParticleSystemRenderer>(); var path = Gen + "AshFlake.mat"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; return p;
        }
        /// <summary>You, your group and the hunters of the ape's forest.</summary>
        public static void AddApe(Woods w)
        {
            Import(); var you = new GameObject("You") { layer = 2 }; you.transform.position = w.place[w.home] + Vector3.up; var c = new GameObject("Eyes").AddComponent<Camera>(); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .12f; c.farClipPlane = 3200; c.fieldOfView = 74; c.transform.position = you.transform.position; var d = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.TemporalAntiAliasing;
            var me = you.AddComponent<Ape>(); me.cam = c; var sk = Skin("Animals", "ekembo", .35f); var own = Creature("ekembo", sk, Vector3.zero, null, 5, .35f); own.own = true; own.name = "Your shadow"; foreach (var r in own.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; r.gameObject.layer = 2; } me.body = own;
            var arms = new GameObject("Hands"); arms.transform.SetParent(you.transform, false); var am = Creature("ekembo", sk, Vector3.zero, null, 5, .35f); var inner = am.transform.GetChild(0); inner.SetParent(arms.transform, false); Object.DestroyImmediate(am.gameObject); var paws = arms.AddComponent<Paws>(); paws.who = me; paws.size = 1; paws.big = 4.4f; paws.skin = inner.GetComponentInChildren<SkinnedMeshRenderer>(); paws.skin.shadowCastingMode = ShadowCastingMode.Off; foreach (var t in arms.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            Animal Kin(string n, float size) { var a = Creature("ekembo", sk, Vector3.zero, null, 5, .35f); a.name = n; a.transform.localScale = Vector3.one * size; return a; }
            Cousin One(string n, float size) { var a = Kin(n, size); var q = a.gameObject.AddComponent<Cousin>(); q.body = a; q.size = size; a.gameObject.AddComponent<SkyProbe>().up = 6; return q; }
            float[] sz = { 1.15f, 1, .92f, .98f, .88f }; var g = new GameObject("The group").AddComponent<Cousins>(); g.all = new Cousin[sz.Length]; for (int i = 0; i < sz.Length; i++) { g.all[i] = One("One of the group " + i, sz[i]); g.all[i].pace = 13 + i; } var kid = One("The child", .5f); kid.child = true; kid.pace = 13; g.child = kid;
            var hb = Creature("hyainailouros", Skin("Animals", "hyainailouros", .4f), Vector3.zero, null, 14, 1.6f); hb.name = "Hyainailouros"; hb.gameObject.AddComponent<SkyProbe>().up = 9; var hy = hb.gameObject.AddComponent<Hyain>(); hy.body = hb;
            var ea = Creature("bird", Skin("Animals", "bird", .35f), Vector3.zero, null, 3, .3f); ea.name = "Eagle"; ea.transform.localScale = Vector3.one * 2.9f; var eagle = ea.gameObject.AddComponent<BigEagle>(); eagle.model = ea.transform.GetChild(0); Object.DestroyImmediate(ea); { var pv = new GameObject("pivot").transform; pv.SetParent(eagle.transform, false); eagle.model.SetParent(pv, true); eagle.model = pv; eagle.centre = eagle.transform.InverseTransformPoint(System.Linq.Enumerable.First(pv.GetComponentsInChildren<Transform>(), q => q.name == "chest").position); }
            var ru = new GameObject("Rules"); var R = ru.AddComponent<ApeRules>(); R.kin = g; R.child = kid; R.hunter = hy; R.eagle = eagle; ru.AddComponent<ApeHud>(); var fr = Bite("fruit", ru.transform, .6f); fr.name = "Ripe fruit"; { var b = new Bounds(); bool any = false; foreach (var r in fr.GetComponentsInChildren<Renderer>()) { if (any) b.Encapsulate(r.bounds); else b = r.bounds; any = true; } fr.transform.localScale *= 1.9f / Mathf.Max(.01f, b.size.magnitude); } fr.SetActive(false); R.fruit = fr; R.ashFall = AshFall(ru.transform); ru.AddComponent<ApeCheck>(); Debug.Log("[Animals] the ape's forest ready");
        }
    }
}
