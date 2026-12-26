using UnityEngine;

namespace Prehistoric
{
    /// <summary>What you hold: a stone when you are about to throw, otherwise your stick.</summary>
    public sealed class InHand : MonoBehaviour
    { public Upright who; public GameObject stick, stone; void Update() { var S = ValleyRules.I; if (!S) return; bool th = who.act == Upright.Act.Throw; stone.SetActive(th && who.actT < .62f && S.D.stones > 0); bool k = S.D.stick && !th && who.act is not (Upright.Act.Climb or Upright.Act.Eat or Upright.Act.Carry or Upright.Act.Drink) && who.sit < .3f; stick.SetActive(k); who.stick = k; } }
}
