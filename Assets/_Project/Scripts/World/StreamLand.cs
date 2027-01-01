using UnityEngine;

namespace Prehistoric
{
    // The stream of the Indohyus chapter: where trees stand in the way, thickets to hide in, and where food grows. The water and its bed are in River.cs.
    public sealed class StreamLand : MonoBehaviour
    {
        public static StreamLand I { get; private set; } public Vector3[] hard, fruit, fruitTrees, fungus, weed; /* hard: x, z, radius */ public Vector4[] cover; public Vector3 kinAt; public Mesh weedMesh; public Material weedMat;
        float[] foot = new float[0]; /* how wide each tree really is near the ground, where the roots flare out */ void Awake() { I = this; foot = System.Array.ConvertAll(hard, o => o.z * .8f); } void Start() { for (int i = 0; i < hard.Length; i++) { var o = hard[i]; Vector3 c = new Vector3(o.x, River.I.Bed(o.x, o.y) + 2.2f, o.y); float m = 0; int n = 0; for (int a = 0; a < 10; a++) { Vector3 d = new Vector3(Mathf.Cos(a * .6283f), 0, Mathf.Sin(a * .6283f)); float far = o.z * 2 + 5; if (Physics.Raycast(c + d * far, -d, out var h, far, ~(1 << 2), QueryTriggerInteraction.Ignore) && h.normal.y < .7f) { m += far - h.distance; n++; } } if (n > 4) foot[i] = Mathf.Max(foot[i], m / n); } } void OnEnable() => I = this;
        /// <summary>0..1: how well the ferns at this place hide you.</summary>
        public float Cover(Vector3 p) { float b = 0; foreach (var c in cover) { float d = new Vector2(p.x - c.x, p.z - c.z).magnitude; b = Mathf.Max(b, Mathf.Clamp01((c.w + 1 - d) / 2)); } return b; }
        /// <summary>How far it is to water deep enough for a big hunter.</summary>
        public static float Shore(Vector3 p, float need = 4.5f, float far = 30) { var R = River.I; if (R.Depth(p) > need) return 0; for (float r = 2; r < far; r += 2) for (int a = 0; a < 14; a++) { float x = p.x + Mathf.Cos(a * .4488f) * r, z = p.z + Mathf.Sin(a * .4488f) * r; if (R.level - R.Bed(x, z) > need) return r; } return far; }
        /// <summary>Turns a direction so that it leads round the trunks.</summary>
        public Vector3 Round(Vector3 me, Vector3 g, float wide)
        { Vector3 push = Vector3.zero; for (int i = 0; i < hard.Length; i++) { var o = hard[i]; Vector3 q = new Vector3(me.x - o.x, 0, me.z - o.y); float r = foot[i] + wide, d = q.magnitude; if (d > r + 9 || d < .01f) continue; float f = Mathf.Clamp01((r + 8 - d) / 8); if (Vector3.Dot(-q, g) > -1) { Vector3 s = Vector3.Cross(Vector3.up, q / d); if (Vector3.Dot(s, g) < 0) s = -s; push += s * (f * 1.3f) + q / d * (f * (d < r ? 1.3f : .3f)); } } foreach (var h in River.I.pools) { Vector3 q = me - h.hide; q.y = 0; float al = Vector3.Dot(q, h.hideDir); Vector3 ac = q - h.hideDir * al; float d = ac.magnitude; if (Mathf.Abs(al) > 20 || d > 11 + wide || d < 4.2f && Mathf.Abs(al) < 20) continue; Vector3 s = h.hideDir * (Vector3.Dot(g, h.hideDir) > 0 ? 1 : -1); push += (s + ac / d * .6f) * Mathf.Clamp01((11 + wide - d) / 5); } g = g + push; g.y = 0; return g.sqrMagnitude > 1e-4f ? g.normalized : Vector3.forward; }
    }
    /// <summary>Whoever the player is in a chapter with water, for the small things that live there.</summary>
    public static class Diver
    {
        static Lurker L => Lurker.I; static Fluke F => Fluke.I; static Fry Y => Fry.I; public static bool Here => Y || Swimmer.I || Wader.I || L || F; public static Vector3 Eye => Y ? Y.Eye : F ? F.Mouth : L ? L.Mouth : Swimmer.I ? Swimmer.I.Eye : Wader.I.Eye; public static Vector3 Fwd => Y ? Y.Look : F ? F.Look : L ? L.Fwd : Swimmer.I ? Swimmer.I.Fwd : Wader.I.Fwd; public static Camera Cam => Y ? Y.cam : F ? F.cam : L ? L.cam : Swimmer.I ? Swimmer.I.cam : Wader.I.cam; public static float Notice => Y ? Y.Notice : F ? F.Notice : L ? Mathf.Max(.1f, L.Notice) : Swimmer.I ? Swimmer.I.Notice : Wader.I.Notice; public static bool Dry => Y ? false : F ? F.Flying : L ? !L.Wet : Swimmer.I ? Swimmer.I.OnLand : !Wader.I.Wet; public static bool Under => Y ? true : F ? F.Under : L ? L.Under : Swimmer.I ? Swimmer.I.Under : Wader.I.Under; public static bool Puff => Y ? false : F ? F.Strike > .47f : L ? L.Strike > .5f : Swimmer.I ? Swimmer.I.Bite > .9f || Swimmer.I.Dart > .37f : Wader.I.Kick > .9f;
    }
}
