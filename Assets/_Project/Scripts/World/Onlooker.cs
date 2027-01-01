using UnityEngine;

namespace Prehistoric
{
    /// <summary>Somebody who only stands there and looks at you.</summary>
    public sealed class Onlooker : MonoBehaviour { public Upright body; void Update() { transform.position = ValleyLand.On(transform.position); if (Matriarch.I) body.lookAt = Matriarch.I.Head; } }
}
