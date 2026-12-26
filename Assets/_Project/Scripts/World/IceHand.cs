using UnityEngine;

namespace Prehistoric
{
    /// <summary>What you hold in the Ice Age: the spear, the torch, wood under your arm, meat, flint and fool's gold to strike sparks, a piece of charcoal.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class IceHand : MonoBehaviour
    {
        public static IceHand I { get; private set; } public Upright who; public GameObject spear, torch, wood, meat, flint, pyrite, coal, tinder, ember; public Vector3 Tip { get; private set; } public Vector3 Tinder { get; set; } public float Glow;
        void Awake() { I = this;  }
        void LateUpdate()
        {
            var S = IceRules.I; var P = Strider.I; if (!S || !P) return; var a = who.act; bool fire = S.Kindling, draw = S.Painting; var h = who.held; bool tor = S.D.torch > 0 && !fire, sp = S.D.spear && !fire && !draw && !tor && a is Upright.Act.Spear or Upright.Act.Aim or Upright.Act.Hurl && !(a == Upright.Act.Hurl && who.actT > .55f) && !tor && !fire && S.D.spear; bool aim = a is Upright.Act.Aim or Upright.Act.Hurl;
            spear.SetActive(S.D.spear && !fire && !draw && (aim ? !(a == Upright.Act.Hurl && who.actT > .55f) : !tor && a == Upright.Act.Spear)); torch.SetActive(tor && !aim && a is not Upright.Act.Drink || draw); wood.SetActive(S.D.arms > 0 && !fire); meat.SetActive(S.Roasting); meat.transform.localScale = Vector3.one * (S.Roasting ? .5f : 1); flint.SetActive(fire); pyrite.SetActive(fire); coal.SetActive(draw && !S.Hands_); tinder.SetActive(fire); who.stick = spear.activeSelf || torch.activeSelf;
            if (spear.activeSelf) spear.transform.SetPositionAndRotation(h.position, h.rotation); if (draw) { Vector3 o = P.Feet + Vector3.Cross(Vector3.up, P.Fwd) * 8.5f - P.Fwd * 1.5f; torch.transform.SetPositionAndRotation(ValleyLand.On(o) + Vector3.up * 5, Quaternion.LookRotation(new Vector3(.08f, 1, .05f))); } /* stuck in the ground beside you */ else if (torch.activeSelf) torch.transform.SetPositionAndRotation(h.position, h.rotation); Transform rh = who.Bone("hand.R"), lh = who.Bone("hand.L"); if (rh && lh && who.transform.InverseTransformPoint(rh.position).x < who.transform.InverseTransformPoint(lh.position).x && !draw) (rh, lh) = (lh, rh);
            if (fire) { flint.transform.position = h.position; pyrite.SetActive(S.Kind == 1); flint.SetActive(S.Kind == 1); pyrite.transform.position = lh.position + transform.right * .35f + Vector3.up * .25f; Tip = pyrite.transform.position; tinder.transform.position = Tinder; ember.SetActive(Glow > .03f); ember.transform.localScale = Vector3.one * (.25f + .9f * Glow) * (1 + .12f * Mathf.Sin(Time.time * 9)); } if (draw) coal.transform.position = S.Point; if (S.D.arms > 0) for (int i = 0; i < wood.transform.childCount; i++) wood.transform.GetChild(i).gameObject.SetActive(i < S.D.arms);
        }
    }
}
