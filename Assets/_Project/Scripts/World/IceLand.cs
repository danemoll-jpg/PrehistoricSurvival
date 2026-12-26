using UnityEngine;

namespace Prehistoric
{
    // What only the valley of the last chapter has: the camp under the cliff, the ice over the river, the places out of the wind, the painted cave and its walls.
    // Trees, rocks and the shape of the ground are in ValleyLand and River, as in the other valleys.
    public sealed class IceLand : MonoBehaviour
    {
        /// <summary>A piece of wall with a picture: where its middle is, which way it faces, and the picture itself, which can be drawn bit by bit.</summary>
        [System.Serializable] public struct Panel { public string name; public Vector3 at, normal, right, stand; public float wide, high; public MeshRenderer view; }
        public static IceLand I { get; private set; } public Vector3 camp, hearth, bear, bridge, mouth, gallery, arch; public Vector3[] wood, graze, mammoths, lee, passage; public float[] deep; public Panel[] draw, old; public Panel hand;
        void Awake() => I = this; void OnEnable() => I = this;
        /// <summary>0 outside .. 1 where no daylight comes any more.</summary>
        public float Dark(Vector3 p) { if (p.x > mouth.x + 4) return 0; float b = 1e9f, d = 0; for (int i = 0; i < passage.Length; i++) { float x = passage[i].x - p.x, z = passage[i].z - p.z, m = x * x + z * z; if (m < b) { b = m; d = deep[i]; } } return b > 70 * 70 ? 0 : Mathf.Clamp01(d / 95); }
        public float Inside(Vector3 p) { if (p.x > mouth.x + 4) return 0; float b = 1e9f, d = 0; for (int i = 0; i < passage.Length; i++) { float x = passage[i].x - p.x, z = passage[i].z - p.z, m = x * x + z * z; if (m < b) { b = m; d = deep[i]; } } return b > 70 * 70 ? 0 : d; }
    }
}
