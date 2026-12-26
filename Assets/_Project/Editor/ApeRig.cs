using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Prehistoric.EditorTools
{
    public static partial class GameRig
    {
        /// <summary>You, your group and the hunters of the ape's forest.</summary>
        public static void AddApe(Woods w)
        {
            Import(); var you = new GameObject("You") { layer = 2 }; you.transform.position = w.place[w.home] + Vector3.up; var c = new GameObject("Eyes").AddComponent<Camera>(); c.tag = "MainCamera"; c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .12f; c.farClipPlane = 3200; c.fieldOfView = 74; c.transform.position = you.transform.position; var d = c.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.TemporalAntiAliasing;
            var me = you.AddComponent<Ape>(); me.cam = c; var sk = Skin("Animals", "ekembo", .35f); var own = Creature("ekembo", sk, Vector3.zero, null, 5, .35f); own.own = true; own.name = "Your shadow"; foreach (var r in own.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; r.gameObject.layer = 2; } me.body = own;
            var arms = new GameObject("Hands"); arms.transform.SetParent(you.transform, false); var am = Creature("ekembo", sk, Vector3.zero, null, 5, .35f); var inner = am.transform.GetChild(0); inner.SetParent(arms.transform, false); Object.DestroyImmediate(am.gameObject); var paws = arms.AddComponent<Paws>(); paws.who = me; paws.size = 1; paws.big = 4.4f; paws.skin = inner.GetComponentInChildren<SkinnedMeshRenderer>(); paws.skin.shadowCastingMode = ShadowCastingMode.Off; foreach (var t in arms.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            var ru = new GameObject("Rules"); ru.AddComponent<ApeCheck>(); Debug.Log("[Animals] the ape's forest ready");
        }
    }
}
