using UnityEngine;

namespace Prehistoric
{
    /// <summary>What you hold: a stone when you are about to throw, what you eat while you eat it, otherwise your stick.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class InHand : MonoBehaviour
    {
        public Upright who; public GameObject stick, stone; public Transform[] foods;
        void Update() { var S = ValleyRules.I; if (!S) return; bool th = who.act == Upright.Act.Throw; stone.SetActive(th && who.actT < .62f && S.D.stones > 0); bool k = S.D.stick && !th && who.act is not (Upright.Act.Climb or Upright.Act.Eat or Upright.Act.Carry or Upright.Act.Drink) && who.sit < .3f; stick.SetActive(k); who.stick = k; }
        void LateUpdate()
        {   // on the palm, which is turned to your eyes; it gets smaller with each bite
            var S = ValleyRules.I; if (!S || foods == null) return; bool eat = who.act == Upright.Act.Eat && who.actT < .92f; for (int i = 0; i < foods.Length; i++) if (foods[i]) { bool on = eat && i == (int)S.Mouthful; foods[i].gameObject.SetActive(on); if (!on) continue; Vector3 e = Strider.I.Eye - who.held.position; foods[i].SetPositionAndRotation(who.held.position + e.normalized * .62f, Quaternion.LookRotation(transform.forward + transform.right * .7f)); foods[i].localScale = Vector3.one * (who.actT < .4f ? 1 : who.actT < .7f ? .75f : .45f); }
        }
    }
}
