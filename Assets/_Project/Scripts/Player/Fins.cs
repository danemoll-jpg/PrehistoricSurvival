using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // The player's own front fins: they row and steer in the water, and on land they are planted one after the other and carry the weight.
    public sealed class Fins : MonoBehaviour
    {
        public Swimmer who; public SkinnedMeshRenderer skin; public float size = 1.1f; readonly Transform[] a = new Transform[2], b = new Transform[2], c = new Transform[2]; readonly Quaternion[] ra = new Quaternion[2], rb = new Quaternion[2], rc = new Quaternion[2]; readonly Vector3[] hand = new Vector3[2], plant = new Vector3[2]; readonly bool[] down = new bool[2]; float l1, l2; Vector3 was; int mask = ~(1 << 2); bool init;
        void Start()
        {
            var t = new Dictionary<string, Transform>(); foreach (var x in GetComponentsInChildren<Transform>()) t[x.name] = x; int k = 0; var back = Quaternion.Inverse(transform.rotation);
            foreach (var s in new[] { ".L", ".R" }) { a[k] = t["armU" + s]; b[k] = t["armL" + s]; c[k] = t["hand" + s]; ra[k] = back * a[k].rotation; rb[k] = back * b[k].rotation; rc[k] = back * c[k].rotation; k++; }
            for (int i = 0; i < 2; i++) { a[i].SetParent(transform, true); a[i].localScale *= size; } l1 = Vector3.Distance(a[0].position, b[0].position); l2 = Vector3.Distance(b[0].position, c[0].position); skin.sharedMesh = Paws.Cut(skin.sharedMesh, skin.bones); skin.updateWhenOffscreen = true; foreach (var r in GetComponentsInChildren<Renderer>()) if (r != skin) r.enabled = false; init = true;
        }
        void LateUpdate()
        {
            if (!init || !who) return; float dt = Time.deltaTime; if (dt <= 0) return; var cam = who.cam.transform; Vector3 moved = who.Eye - was; was = who.Eye; Vector3 up = who.OnLand ? who.GroundUp : cam.up, f = who.OnLand ? Vector3.ProjectOnPlane(who.Fwd, up).normalized : cam.forward, r = Vector3.Cross(up, f).normalized; float go = Mathf.Clamp01(who.Speed / 10), t = Time.time;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1, raise = 0; Vector3 at, n = up; float ph = Mathf.Repeat(who.Stroke + i * .5f, 1);
                if (who.OnLand)
                {   // planted while the body heaves past it, then swung round and forward
                    Vector3 home = who.transform.position + f * 1.75f + r * (s * 1.05f); bool plan = ph < .55f; if (plan && !down[i] || (plant[i] - home).sqrMagnitude > 3) { plant[i] = home + f * .55f; } down[i] = plan; if (plan) at = Vector3.Lerp(home, plant[i], who.Speed > .3f ? 1 : .5f); else { float u = Mathf.SmoothStep(0, 1, (ph - .55f) / .45f); raise = Mathf.Sin(u * Mathf.PI); at = Vector3.Lerp(plant[i], home + f * .55f, u) + r * (s * raise * .35f); }
                    if (Physics.Raycast(at + up * 1.6f, -up, out var h, 3.4f, mask, QueryTriggerInteraction.Ignore)) { at = h.point; n = h.normal; } at += up * (.12f + raise * .42f);
                }
                else
                {   // spread like wings; slow rowing when it hangs in the water, laid back at speed
                    float row = Mathf.Sin(t * 1.7f + i * .5f) * (1 - go), dive = Mathf.Clamp(who.Vel.y / 12, -1, 1); at = who.Eye + f * (1.45f - go * .28f + row * .10f) + r * (s * (1.22f - go * .10f)) - up * (.80f + row * .13f - dive * .08f); n = Quaternion.AngleAxis(s * (-24 + row * 16), f) * Quaternion.AngleAxis(-dive * 25 + go * 8, r) * up; down[i] = false; hand[i] += moved;
                }
                if (who.Bite > 0) at += f * (Mathf.Sin(who.Bite * Mathf.PI) * -.3f); hand[i] = (hand[i] - at).sqrMagnitude > 4 ? at : Vector3.Lerp(hand[i], at, 1 - Mathf.Exp(-dt * (who.OnLand ? 26 : 9)));
                Vector3 sh = cam.position - up * (.72f) - f * .10f + r * (s * .62f), d = hand[i] - sh; float D = Mathf.Clamp(d.magnitude, .1f, 10); d /= D; float k = Mathf.Max(1, D / ((l1 + l2) * .97f)), L1 = l1 * k, L2 = l2 * k, cs = Mathf.Clamp((L1 * L1 + D * D - L2 * L2) / (2 * L1 * D), -1, 1); Vector3 el = sh + d * (cs * L1) + Vector3.ProjectOnPlane(up * .8f + r * s, d).normalized * (Mathf.Sqrt(1 - cs * cs) * L1); var q = Quaternion.LookRotation(f, up);
                a[i].position = sh; a[i].rotation = q * ra[i]; b[i].rotation = q * rb[i]; a[i].rotation = Quaternion.FromToRotation(b[i].position - a[i].position, el - sh) * a[i].rotation; b[i].position = el; b[i].rotation = Quaternion.FromToRotation(c[i].position - b[i].position, hand[i] - el) * b[i].rotation; c[i].position = hand[i];
                Vector3 toe = Vector3.ProjectOnPlane(f * .75f + r * (s * .7f), n).normalized; c[i].rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(f, n), n) * Quaternion.AngleAxis(raise * 40, Vector3.right) * rc[i];
            }
        }
    }
}
