using UnityEngine;

namespace Prehistoric
{
    public enum Food { GinkgoSeed, Cone, Fruit, Beetle, Grub }
    // What the world builder knows and the game needs: where things grow, the den, places to look from.
    public sealed class WorldInfo : MonoBehaviour
    {
        public static WorldInfo I { get; private set; }
        [System.Serializable] public struct Spot { public Food kind; public Vector3 pos, normal; }
        public Spot[] spots; public Vector3 den = new Vector3(0, 118.4f, 0); public Vector3[] raptorPath, giantPath, refuge; public GameObject[] foodModels; /* by Food */ public Vector3[] snakeTrack, snakeUp; public Vector3 logA = new Vector3(24, 4.2f, 47), logB = new Vector3(58, 5.4f, 29.5f);
        void Awake() => I = this;
        void OnEnable() => I = this;
        public bool InLog(Vector3 p) { Vector3 ab = logB - logA; float t = Mathf.Clamp01(Vector3.Dot(p - logA, ab) / ab.sqrMagnitude); return (p - logA - ab * t).magnitude < 4.6f; }
        public bool InDen(Vector3 p) => (p - den).sqrMagnitude < 7.5f * 7.5f && p.z < 8.2f;
    }
}
