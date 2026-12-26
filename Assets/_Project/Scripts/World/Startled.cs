using UnityEngine;

namespace Prehistoric
{
    /// <summary>On the side of the apes: the horses run from the cat too, and so give it away.</summary>
    public sealed class Startled : MonoBehaviour { public Horses herd; public Sabre by; void Start() => herd.cat = by; }
}
