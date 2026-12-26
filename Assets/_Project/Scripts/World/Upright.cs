using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Moves a rigged Australopithecus without recorded animations: the feet are planted on the ground and the legs bend to reach them, the arms swing, and the hands go where they are needed.
    public sealed class Upright : MonoBehaviour
    {
        public enum Act { None, Eat, Throw, Dig, Climb, Carry, Raise, Point, Drink, Swing, Torch, Knap } public Act act; /* 0..1 through a throw or a blow */ public float actT; public float speed, stride, crouch, sit, fall, lean; public bool dangle, own; /* how much longer its legs are than those of Australopithecus, for which all lengths here were set */ public float big = 1; public Vector3? lookAt; public Transform held; /* a stick or a stone */ public bool stick; public System.Action<Vector3> FootDown;
        sealed class Limb { public Transform a, b, c; public float l1, l2, side, turn; public Quaternion cRest; public Vector3 rest, now; public bool up, set; } readonly Limb[] leg = new Limb[2], arm = new Limb[2]; readonly Dictionary<Transform, (Vector3 p, Quaternion q)> rest = new Dictionary<Transform, (Vector3, Quaternion)>(); readonly Dictionary<string, Transform> t = new Dictionary<string, Transform>();
        Transform hips, spine, chest, neck, head; Vector3 headDir; float hipY, digNow; const int Mask = ~(1 << 2); public Transform Bone(string n) => t.TryGetValue(n, out var x) ? x : null; public Vector3 Head => head ? head.position + transform.up * (1.2f * transform.lossyScale.y) : transform.position; public Vector3 Hand => arm[1].c.position; public Vector3 Chest => chest.position + transform.forward * (1.3f * transform.lossyScale.y); public float Leg => leg[0].l1 + leg[0].l2;
        void Awake()
        {
            foreach (var x in GetComponentsInChildren<Transform>()) { t[x.name] = x; if (x != transform) rest[x] = (x.localPosition, x.localRotation); } hips = Bone("hips"); spine = Bone("spine"); chest = Bone("chest"); neck = Bone("neck"); head = Bone("head"); hipY = transform.InverseTransformPoint(hips.position).y / big;
            for (int i = 0; i < 2; i++) { string s = i == 0 ? ".L" : ".R"; Limb M(string a, string b, string c) { var l = new Limb { a = Bone(a + s), b = Bone(b + s), c = Bone(c + s) }; l.l1 = Vector3.Distance(l.a.position, l.b.position); l.l2 = Vector3.Distance(l.b.position, l.c.position); l.rest = transform.InverseTransformPoint(l.c.position); l.cRest = Quaternion.Inverse(transform.rotation) * l.c.rotation; l.side = Mathf.Sign(transform.InverseTransformPoint(l.c.position).x); return l; } leg[i] = M("legU", "legL", "foot"); arm[i] = M("armU", "armL", "hand"); } if (arm[1].side < 0) (arm[0], arm[1]) = (arm[1], arm[0]);
        }
        /// <summary>The head out of the way of your own eyes; its shadow is drawn by another copy.</summary>
        public void Headless() { own = true; }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; foreach (var r in rest) { r.Key.localPosition = r.Value.p; r.Key.localRotation = r.Value.q; } Vector3 up = transform.up, f = transform.forward, rt = transform.right; float z = transform.lossyScale.y * big, go = Mathf.Clamp01(speed / (7 * z)) * (1 - sit), run = Mathf.InverseLerp(16 * z, 26 * z, speed), ph = stride * Mathf.PI * 2, legs = leg[0].l1 + leg[0].l2;
            // the trunk: sinks when it ducks or sits, leans into a run, turns a little against the hips
            digNow = Mathf.Lerp(digNow, act == Act.Dig ? 1 : act == Act.Drink ? 1.25f : 0, 1 - Mathf.Exp(-dt * (own ? 6 : 9))); float dig = digNow, low = Mathf.Max(crouch, dig * .75f); hips.position += up * (-low * legs * .36f - sit * (hipY * z - 1.5f * z) + Mathf.Abs(Mathf.Sin(ph)) * (.16f + .3f * run) * go * z - go * .28f * z - run * .25f * z + Mathf.Sin(Time.time * 1.5f) * .03f * z); hips.position += rt * (Mathf.Sin(ph) * .12f * go * z) - f * (low * .9f * z + sit * .1f * z);
            float bend = 3 + go * 3 + run * 9 + low * 30 + lean - sit * 4; hips.Rotate(rt, bend * .55f, Space.World); spine.Rotate(rt, bend * .30f + sit * 8 + dig * 12, Space.World); chest.Rotate(rt, bend * .15f + dig * 12, Space.World); chest.Rotate(up, Mathf.Sin(ph) * (7 + 5 * run) * go + (act is Act.Throw or Act.Swing ? Mathf.Lerp(-34, 30, Wind) * Mathf.Clamp01(actT * 6) : 0), Space.World);
            Vector3 d = f; if (lookAt.HasValue) d = Vector3.RotateTowards(f, (lookAt.Value - head.position).normalized, 1.25f, 0); headDir = Vector3.Slerp(headDir == Vector3.zero ? f : headDir, d, 1 - Mathf.Exp(-dt * 5)); var to = Quaternion.FromToRotation(f, headDir); foreach (var n in new[] { neck, head }) { n.rotation = Quaternion.AngleAxis(-bend * .45f - dig * 10, rt) * Quaternion.Slerp(Quaternion.identity, to, .5f) * n.rotation; } if (own) head.localScale = Vector3.one * .001f;
            if (fall > 0) { hips.position -= up * (fall * (hipY - 1.6f) * z); hips.Rotate(rt, -78 * fall, Space.World); }
            for (int i = 0; i < 2; i++)
            {   // legs
                var l = leg[i]; float p = Mathf.Repeat(stride + i * .5f, 1), duty = Mathf.Lerp(.60f, .36f, run), half = (speed > .5f ? Mathf.Lerp(3.0f, 5.2f, run) : 0) * go * z, raise = 0, pitch = 0; Vector3 home = transform.TransformPoint(new Vector3(l.rest.x * .72f, l.rest.y, l.rest.z)), foot = home + f * (low * .5f * z);
                if (act == Act.Climb) { float w = Mathf.Sin(ph + i * Mathf.PI); foot = hips.position + rt * (l.side * 1.6f * z) + f * (1.9f * z) - up * ((2.9f + w * 1.1f) * z); pitch = -35; }
                else if (sit > .5f) { foot = hips.position + rt * (l.side * (dangle ? 1.0f : 1.35f) * z) + f * ((dangle ? .86f : 1.12f) * l.l1) - up * (dangle ? l.l2 * .84f : 1.1f * z); pitch = dangle ? 14 : -6; }
                else if (fall > 0) foot = Vector3.Lerp(foot, hips.position + f * (legs * .8f) + rt * (l.side * 1.2f * z) + up * (.4f * z), fall);
                else if (go > .03f) { float x = p < duty ? Mathf.Lerp(half, -half, p / duty) : Mathf.Lerp(-half, half, Mathf.SmoothStep(0, 1, (p - duty) / (1 - duty))); foot += f * x; if (p >= duty) { float q = (p - duty) / (1 - duty); raise = Mathf.Sin(q * Mathf.PI) * Mathf.Lerp(.8f, 2.2f, run) * z; pitch = Mathf.Lerp(48, -16, q); } else pitch = Mathf.Lerp(-14, 0, p / duty * 4) + Mathf.Max(0, p / duty - .7f) * 90; bool down = p < duty; if (down && !l.up) FootDown?.Invoke(foot); l.up = down; }
                if (act != Act.Climb && sit < .5f && fall <= 0) { float ank = l.rest.y * z / big; if (River.I) { float g = Ground(foot); foot.y = Mathf.Max(foot.y, g + ank); if (raise <= 0) foot.y = g + ank; } foot += up * raise; } Reach(l, foot, f + rt * (l.side * .12f)); l.c.rotation = Quaternion.AngleAxis(pitch, rt) * transform.rotation * l.cRest;
            }
            for (int i = 0; i < 2; i++)
            {   // arms: where each hand wants to be, seen from the shoulder in arm lengths (side, up, forward)
                var l = arm[i]; bool r = l.side > 0; float L = l.l1 + l.l2, sw = Mathf.Sin(ph + (r ? 0 : Mathf.PI)) * Mathf.Lerp(24, 42, run) * go; Vector3 q = Quaternion.Euler(-sw, 0, 0) * new Vector3(.17f * l.side, -Mathf.Lerp(.95f, .70f, run), .05f + .22f * run); if (sit > .5f) q = new Vector3(-.02f * l.side, -.52f, .52f); if (low > .4f) q = new Vector3(.05f * l.side, -.70f, .45f);
                switch (act)
                {
                    case Act.Eat: if (r) { Vector3 m = Local(head.position + f * (.95f * z) + up * (.25f * z), l) / L; q = Vector3.Lerp(m, new Vector3(-.05f, -.42f, .5f), own ? .66f - .16f * Mathf.Cos(Time.time * 5) /* not into your own eyes */ : .35f - .35f * Mathf.Cos(Time.time * 5)); } break; case Act.Drink: q = new Vector3(-.10f * l.side, -.62f + .10f * Mathf.Sin(Time.time * 3), .62f); break;
                    case Act.Throw: if (r) q = Vector3.Lerp(new Vector3(.38f, .52f, -.42f), new Vector3(-.12f, .10f, .92f), Wind); else q = new Vector3(-.12f, .1f, .7f) * (1 - .6f * Wind); break; case Act.Swing: q = Vector3.Lerp(new Vector3(r ? .12f : -.32f, .62f, .1f), new Vector3(r ? -.3f : .02f, -.28f, .74f), Wind); break;
                    case Act.Dig: q = new Vector3(r ? -.18f : .06f, -.44f - .16f * Mathf.Sin(Time.time * 7), .66f); break; case Act.Climb: q = new Vector3(.12f * l.side, .62f + .28f * Mathf.Sin(ph + (r ? 0 : Mathf.PI)), .46f); break;
                    case Act.Torch: if (r) q = new Vector3(.20f, -.12f + .02f * Mathf.Sin(Time.time * 1.7f), .60f); break; case Act.Knap: if (r) q = Vector3.Lerp(new Vector3(.02f, .02f, .52f), new Vector3(-.14f, -.30f, .60f), actT <= 0 ? 0 : Mathf.Sin(Mathf.Clamp01(actT * 1.6f) * Mathf.PI)); else q = new Vector3(.20f, -.40f, .62f); break; case Act.Carry: q = new Vector3(-.26f * l.side, -.44f, .38f); break; case Act.Raise: q = new Vector3(.22f * l.side, .80f + .10f * Mathf.Sin(Time.time * 8 + l.side), .18f); break; case Act.Point: if (r) q = new Vector3(.05f, .12f, .95f); break;
                }
                if (fall > 0) q = Vector3.Lerp(q, new Vector3(.6f * l.side, .4f, -.1f), fall); if (!l.set) { l.now = q; l.set = true; } l.now = Vector3.Lerp(l.now, q, 1 - Mathf.Exp(-dt * (act is Act.Throw or Act.Swing or Act.Knap ? 26 : 11))); Vector3 s = l.a.position; Reach(l, s + (rt * l.now.x + up * l.now.y + f * l.now.z) * L, -f * .6f - up * .45f + rt * (l.side * .55f)); l.turn = Mathf.Lerp(l.turn, act == Act.None && sit < .5f && low < .4f && fall <= 0 ? 1 : 0, 1 - Mathf.Exp(-dt * 8)); if (l.turn > .01f) { /* a hanging hand turns its palm to the thigh: half of it in the forearm, half in the wrist */ Vector3 ax = (l.b.position - l.c.position).normalized; l.b.rotation = Quaternion.AngleAxis(-l.side * 38 * l.turn, ax) * l.b.rotation; l.c.rotation = Quaternion.AngleAxis(-l.side * 40 * l.turn, ax) * l.c.rotation; }
            }
            if (held) { var h = arm[1].c; Vector3 pal = h.position + (h.position - arm[1].b.position).normalized * (.75f * z); if (stick) { Vector3 way = act == Act.Dig ? (-up + f * .35f) : act == Act.Torch ? (up + f * .42f) : act is Act.Swing or Act.Raise ? (up + f * .9f) : (f * 1.0f + up * .22f); held.SetPositionAndRotation(pal, Quaternion.LookRotation(way.normalized, up)); } else held.position = pal; }
        }
        float Wind => Mathf.SmoothStep(0, 1, (actT - .5f) / .2f); Vector3 Local(Vector3 p, Limb l) { Vector3 d = p - l.a.position; return new Vector3(Vector3.Dot(d, transform.right), Vector3.Dot(d, transform.up), Vector3.Dot(d, transform.forward)); } static float Ground(Vector3 p) => River.I.Bed(p.x, p.z);
        static void Reach(Limb l, Vector3 target, Vector3 pole)
        {
            Vector3 a = l.a.position, d = target - a; float D = Mathf.Clamp(d.magnitude, .2f * l.l1, (l.l1 + l.l2) * .992f); d.Normalize(); float cos = Mathf.Clamp((l.l1 * l.l1 + D * D - l.l2 * l.l2) / (2 * l.l1 * D), -1, 1), sin = Mathf.Sqrt(1 - cos * cos); Vector3 side = Vector3.ProjectOnPlane(pole, d); side = side.sqrMagnitude < 1e-5f ? Vector3.Cross(d, Vector3.right) : side.normalized; Vector3 k = a + d * (cos * l.l1) + side * (sin * l.l1);
            l.a.rotation = Quaternion.FromToRotation(l.b.position - a, k - a) * l.a.rotation; l.b.rotation = Quaternion.FromToRotation(l.c.position - l.b.position, a + d * D - l.b.position) * l.b.rotation;
        }
    }
}
