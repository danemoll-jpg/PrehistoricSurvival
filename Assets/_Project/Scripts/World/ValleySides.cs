using UnityEngine;

namespace Prehistoric
{
    /// <summary>The valley is played from two sides: this wakes the one that was chosen and puts the other away.</summary>
    [DefaultExecutionOrder(-500)]
    public sealed class ValleySides : MonoBehaviour { public GameObject ape, cat; void Awake() { ape.SetActive(!Chapters.AsCat); cat.SetActive(Chapters.AsCat); } }
}
