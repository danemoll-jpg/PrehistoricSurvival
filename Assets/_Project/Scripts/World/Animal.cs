using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Moves a rigged animal (Tools/Blender/rig.py) without recorded animations: feet are planted on what is really under them and the legs bend to reach them;
    // the spine, neck and tail follow. Works for four legs, two legs, and the player's own forepaws.
    public sealed class Animal : MonoBehaviour
    {
        public float speed, stride, crouch; public bool airborne, own; public float strideLength = 3f, lift = .35f; public Vector3? lookAt; public float jawOpen, lunge; /* for mouths that were modelled open: how far to close them */ public float jawRest; public float turn; /* 0..1 a walking whale in the water: the back rolls up and down, the feet paddle */ public float swim; /* how much the back bends from side to side with every step, in degrees: lizards, salamanders */ public float wriggle;
        public System.Action<Vector3> FootDown;
        sealed class Leg { public Transform a, b, c, d; public float l1, l2, phase; public Vector3 rest, plant; public Quaternion cRest; public bool fore, up; }
        readonly List<Leg> legs = new List<Leg>(); readonly Dictionary<string, Transform> t = new Dictionary<string, Transform>(); readonly Dictionary<Transform, (Vector3 p, Quaternion q)> rest = new Dictionary<Transform, (Vector3, Quaternion)>();
        List<Transform> tail = new List<Transform>(), neck = new List<Transform>(); Transform hips, model; float bodyLag; bool biped; int mask = ~(1 << 2);
        /* where head and hips are when it just stands, seen from its own feet */ public Vector3 HeadRest { get; private set; } public Vector3 HipsRest { get; private set; } public Transform Bone(string n) => t.TryGetValue(n, out var x) ? x : null;

        void Awake()
        {
            model = transform.GetChild(0); foreach (var x in GetComponentsInChildren<Transform>()) { t[x.name] = x; rest[x] = (x.localPosition, x.localRotation); }
            hips = Bone("hips"); if (hips) HipsRest = transform.InverseTransformPoint(hips.position); if (Bone("head")) HeadRest = transform.InverseTransformPoint(Bone("head").position); for (int i = 1; i < 6; i++) if (Bone("tail" + i)) tail.Add(Bone("tail" + i)); foreach (var n in new[] { "neck", "neck2", "head" }) if (Bone(n)) neck.Add(Bone(n)); biped = Bone("meta.L") != null;
            foreach (var s in new[] { ".L", ".R" })
            {
                bool L = s == ".L"; if (biped) Add("legU", "legL", "meta", s, L ? 0 : .5f, false); else { Add("armU", "armL", "hand", s, L ? 0 : .5f, true); Add("legU", "legL", "foot", s, L ? .55f : .05f, false); }
            }
        }
        void Add(string a, string b, string c, string s, float ph, bool fore)
        { var l = new Leg { a = Bone(a + s), b = Bone(b + s), c = Bone(c + s), d = Bone("foot" + s), phase = ph, fore = fore }; if (!l.a || !l.b || !l.c) return; l.l1 = Vector3.Distance(l.a.position, l.b.position); l.l2 = Vector3.Distance(l.b.position, l.c.position); l.rest = transform.InverseTransformPoint(l.c.position); l.cRest = Quaternion.Inverse(transform.rotation) * l.c.rotation; l.plant = l.c.position; legs.Add(l); }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; foreach (var r in rest) if (r.Key != transform) { r.Key.localPosition = r.Value.p; r.Key.localRotation = r.Value.q; }
            float scale = transform.lossyScale.x, sc = own ? 1 : strideLength / 3f, go = Mathf.Clamp01(speed / (strideLength * .5f)), gallop = own ? Mathf.InverseLerp(12, 22, speed) : 0; Vector3 up = transform.up, fwd = transform.forward, right = transform.right;
            // body: breathing, bobbing, sinking down when still and hidden
            hips.position += up * ((Mathf.Sin(stride * Mathf.PI * 4) * .035f * go + Mathf.Sin(Time.time * 1.6f) * .008f - crouch * .22f) * sc); hips.Rotate(right, Mathf.Sin(stride * Mathf.PI * 2) * 5 * gallop, Space.World);
            if (lunge > 0) { hips.position += fwd * lunge * sc * .8f - up * lunge * sc * .45f; hips.Rotate(right, (biped ? 34 : 14) * lunge, Space.World); }
            for (int i = 0; i < tail.Count; i++) { float w = Mathf.Sin(Time.time * .9f - i * .7f) * 3 + Mathf.Sin(stride * Mathf.PI * 2 - i * .6f) * 5 * go - turn * 5; tail[i].Rotate(up, w, Space.World); tail[i].Rotate(right, Mathf.Sin(Time.time * .6f - i * .5f) * 1.5f, Space.World); }
            if (wriggle > 0 && hips) { float a = wriggle * Mathf.Clamp01(speed / (strideLength * .5f)), w = stride * Mathf.PI * 2; hips.Rotate(up, Mathf.Sin(w) * a, Space.World); var c1 = Bone("spine"); var c2 = Bone("chest"); if (c1) c1.Rotate(up, -Mathf.Sin(w) * a * .9f, Space.World); if (c2) c2.Rotate(up, -Mathf.Sin(w) * a * .9f, Space.World); if (neck.Count > 0) neck[0].Rotate(up, Mathf.Sin(w) * a * .7f, Space.World); for (int i = 0; i < tail.Count; i++) tail[i].Rotate(up, Mathf.Sin(w - .7f - i * .9f) * a * 1.15f, Space.World); }
            if (swim > 0) { float a = 3 + 7 * swim, w = stride * Mathf.PI * 2; foreach (var (n, k) in Back) { var b = Bone(n); if (b) b.Rotate(right, Mathf.Sin(w - k) * a * (k < 0 ? .35f : .75f + k * .22f), Space.World); } }
            if (biped) foreach (var s in new[] { ".L", ".R" }) if (Bone("armU" + s)) Bone("armU" + s).Rotate(right, Mathf.Sin(stride * 6.283f) * 5 * go + 3 * Mathf.Sin(Time.time * 1.3f), Space.World);
            if (biped) foreach (var s in new[] { ".L", ".R" }) if (Bone("hand" + s)) Bone("hand" + s).Rotate(right, Mathf.Lerp(48, 10, lunge) + 4 * Mathf.Sin(stride * 6.283f), Space.World); // wings folded back, opened to strike
            if (neck.Count > 0)
            {
                Vector3 d = fwd; if (lookAt.HasValue) { var q = (lookAt.Value - neck[^1].position).normalized; d = Vector3.RotateTowards(fwd, q, 1.15f, 0); } bodyLag = Mathf.Lerp(bodyLag, 1, dt); headDir = Vector3.Slerp(headDir == Vector3.zero ? fwd : headDir, d, 1 - Mathf.Exp(-dt * 4));
                var turnTo = Quaternion.FromToRotation(fwd, headDir); foreach (var n in neck) n.rotation = Quaternion.Slerp(Quaternion.identity, turnTo, 1f / neck.Count) * n.rotation; if (!own) neck[0].Rotate(right, Mathf.Sin(stride * Mathf.PI * 4) * 3 * go, Space.World);
            }
            foreach (var l in legs)
            {
                float ph = Mathf.Repeat(stride + (gallop > .5f ? (l.fore ? l.phase * .35f : .5f + l.phase * .3f) : l.phase), 1), duty = Mathf.Lerp(.62f, .42f, gallop); Vector3 home = transform.TransformPoint(l.rest), foot; float raise = 0;
                if (airborne) { foot = home + fwd * ((l.fore ? .55f : -.45f) * sc) - up * (.05f * sc); raise = .1f; if (swim > 0) { float w = stride * Mathf.PI * 2 + (l.fore ? 1.6f : 0) + (l.a.name.EndsWith("L") ? .5f : 0); foot = home + fwd * (((l.fore ? -.35f : -.75f) + Mathf.Sin(w) * (l.fore ? .3f : .55f) * swim) * sc) + up * ((l.fore ? .55f : .7f) * sc); } }
                else if (go < .05f) foot = home;
                else { float half = strideLength * duty * .5f * go; float x = ph < duty ? Mathf.Lerp(half, -half, ph / duty) : Mathf.Lerp(-half, half, Mathf.SmoothStep(0, 1, (ph - duty) / (1 - duty))); foot = home + fwd * x; if (ph >= duty) raise = Mathf.Sin((ph - duty) / (1 - duty) * Mathf.PI); }
                bool down = ph < duty; if (down && !l.up && go > .05f && !airborne) FootDown?.Invoke(foot); l.up = down;
                float ankle = Vector3.Dot(foot - transform.position, up); float reach = 1.6f * sc; Vector3 n = up; if (!airborne && Physics.Raycast(foot + up * (reach - ankle), -up, out var h, reach * 2, mask, QueryTriggerInteraction.Ignore)) { foot = h.point + up * ankle; n = Vector3.Slerp(up, h.normal, .8f); }
                foot += up * (raise * lift * sc); Reach(l, foot, l.fore ? -fwd : biped ? fwd : fwd); var tilt = Quaternion.FromToRotation(up, n) * Quaternion.AngleAxis(raise * (l.fore ? 48 : biped ? 30 : 35), right); l.c.rotation = tilt * transform.rotation * l.cRest;
                if (biped && l.d) l.d.Rotate(right, -raise * 10, Space.World);
            }
            var jaw = Bone("jaw"); if (jaw) jaw.Rotate(right, (jawOpen + jawRest) * 30, Space.World);
        }
        Vector3 headDir; static readonly (string, float)[] Back = { ("spine", -.7f), ("chest", -1.4f), ("tail1", .5f), ("tail2", 1.1f), ("tail3", 1.7f), ("tail4", 2.3f) };
        static void Reach(Leg l, Vector3 target, Vector3 pole)
        {
            Vector3 a = l.a.position, d = target - a; float D = Mathf.Clamp(d.magnitude, .05f * l.l1, (l.l1 + l.l2) * .995f); d.Normalize(); float cos = Mathf.Clamp((l.l1 * l.l1 + D * D - l.l2 * l.l2) / (2 * l.l1 * D), -1, 1), sin = Mathf.Sqrt(1 - cos * cos);
            Vector3 k0 = l.b.position - a, side = Vector3.ProjectOnPlane(k0, d); if (side.sqrMagnitude < 1e-6f) side = Vector3.ProjectOnPlane(pole, d); side = (side.normalized * .7f + Vector3.ProjectOnPlane(pole, d).normalized * .3f).normalized; Vector3 knee = a + d * (cos * l.l1) + side * (sin * l.l1);
            l.a.rotation = Quaternion.FromToRotation(l.b.position - a, knee - a) * l.a.rotation; l.b.rotation = Quaternion.FromToRotation(l.c.position - l.b.position, a + d * D - l.b.position) * l.b.rotation;
        }
    }
}
