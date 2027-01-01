using UnityEngine;

namespace Prehistoric
{
    /// <summary>Whatever an owl's feet can strike.</summary>
    public abstract class OwlTarget : MonoBehaviour { public abstract Vector3 At { get; } public abstract bool Open { get; } public virtual float Wide => 4.5f; public virtual float Far => 78; /* false: it is not carried off */ public abstract bool Struck(); }
}
