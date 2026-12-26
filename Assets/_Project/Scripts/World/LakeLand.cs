using UnityEngine;

namespace Prehistoric
{
    // What only the lake of the Homo erectus chapter has: the camp among its rocks, the lava, the tree the lightning strikes, dry wood, shade, and the round the antelopes run.
    // Trunks, grass and the shape of the ground are in ValleyLand and River, as in the valley.
    public sealed class LakeLand : MonoBehaviour
    {
        public static LakeLand I { get; private set; } public Vector3 camp, hearth, drink, lava, tree, treeTop, carcass, pond, gate, volcano; public Vector3[] wood, shade, graze, burn; /* where the struck tree burns */ public Transform[] woodViews; public float width, depth;
        void Awake() => I = this; void OnEnable() => I = this;
        /// <summary>The nearest of some places that is still there.</summary>
        public static int Nearest(Vector3[] a, Vector3 p, float within, System.Func<int, bool> ok = null) { int b = -1; float bd = within * within; for (int i = 0; i < a.Length; i++) { if (ok != null && !ok(i)) continue; float x = a[i].x - p.x, z = a[i].z - p.z, d = x * x + z * z; if (d < bd) { bd = d; b = i; } } return b; }
        public Vector3 Shade(Vector3 p) { int i = Nearest(shade, p, 1e5f); return shade[i]; }
    }
}
