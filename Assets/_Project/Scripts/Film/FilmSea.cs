using System.Collections;
using UnityEngine;

namespace Prehistoric
{
    // The shots under water: the young megalodon over the sand, the ray, the one behind her, the jaws, the leap with a whale.
    public sealed partial class Film
    {
        Fluke K; MegaRules M; MegaLand ML;
        void Mega(int step) { K = Fluke.I; M = MegaRules.I; ML = MegaLand.I; M.D.health = 1; M.Enter(step, true); M.Card = null; K.Stamina = 1; K.body.GetComponent<WhaleSnout>().enabled = false; Pad.SMove = Pad.SLook = Vector2.zero; Pad.SRun = Pad.SFreeze = false; }
        float Bed(Vector3 p) => River.I.Bed(p.x, p.z); Vector3 Over(Vector3 p, float h) { p.y = Bed(p) + h; return p; }
        /// <summary>A fish that swims where the film wants it.</summary>
        static void Drive(SeaKin k, Vector3 p, Vector3 d, float speed, float jaw = 0) { k.enabled = false; k.Show(true); k.Put(p, d); var b = k.body; b.airborne = true; b.strideLength = 5 * k.size; b.swim = 0; b.wriggle = 3 + 4.5f * Mathf.Clamp01(speed / 60); b.speed = 10 * k.size; b.stride += Time.deltaTime * (.16f + speed / (k.beat * k.size)); b.jawOpen = jaw; }
        IEnumerator S_young()
        {
            Mega(0); Grade(.85f, 14, 4, .05f); Vector3 d = new Vector3(.35f, 0, 1).normalized, r = Vector3.Cross(Vector3.up, d), a = ML.bay; K.Place(Over(a - d * 120, 14), d); float s = K.size; Vector3 cam = Over(a + r * 13, 3.2f); Pad.SMove = Vector2.up;
            yield return Roll("03_young_glides_in", 7.5f, t => { Vector3 b = K.body.transform.TransformPoint(new Vector3(0, 7, 0)); if (t < 0) K.Place(Over(a - d * 120, 14), d); See(cam + Hand(t, .6f), b, 46); });
            Pad.SMove = Vector2.zero;
        }
        IEnumerator S_rays()
        {
            Mega(0); Grade(.85f, 14, 4, .05f); int i = 0; foreach (var q in M.rays) { q.enabled = false; Vector3 n = River.I.Normal(q.transform.position); q.transform.position = Over(q.transform.position, -.05f); q.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(q.transform.forward, n), n); }
            yield return Roll("rays", M.rays.Length * 4 / 30f, t => { var q = M.rays[Mathf.Clamp(n / 4, 0, M.rays.Length - 1)]; Vector3 p = q.transform.position, f = q.transform.forward, r = q.transform.right; See(p + f * 12 + r * 4 + Vector3.up * 5, p + Vector3.up * .5f, 40); i++; });
        }
        IEnumerator S_ray()
        {
            Mega(0); Grade(.85f, 14, 4, .05f); var q = M.rays[11]; q.enabled = false; q.transform.position = Over(q.transform.position, -.3f); q.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(q.transform.forward, River.I.Normal(q.transform.position)), River.I.Normal(q.transform.position)); Vector3 p = q.transform.position, f = q.transform.forward, r = q.transform.right; Debug.Log($"[Film] ray {p:0.00} bed {Bed(p):0.00} bounds {q.body.GetComponent<Renderer>().bounds.min.y:0.00} to {q.body.GetComponent<Renderer>().bounds.max.y:0.00}");
            var big = M.big; Vector3 way = (r + f * .3f).normalized; var sun = Daylight.I.sun;
            yield return Roll("04_ray_eyes", 7, t => { Drive(big, p - way * (150 - 42 * Mathf.Max(0, t)) + Vector3.up * 46, way, 42); See(p + f * (10 - .3f * t) + r * 3 + Vector3.up * 3.6f, p + f * 1.2f + Vector3.up * .8f, 33); Focus((c.transform.position - p - f * 3).magnitude, 2.8f, 60); });
            q.enabled = true; big.enabled = true; dof.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Off);
        }
        IEnumerator S_behind()
        {
            Mega(0); Grade(.85f, 14, 4, .05f); var q = M.rays[0]; q.enabled = false; Vector3 d = new Vector3(.2f, 0, 1).normalized, r = Vector3.Cross(Vector3.up, d), a = q.transform.position; K.Place(Over(a - d * 84, 11), d); var big = M.big; float gone = 0; Pad.SMove = Vector2.up * .42f; float back = 250, h0 = Daylight.I.bright;
            yield return Roll("05_the_one_behind", 9.5f, t => { float u = Mathf.Max(0, t); if (t < 0) { K.Place(Over(a - d * 84, 11), d); gone = 0; } Vector3 me = K.Eye; gone = Mathf.Lerp(back, 50, S(2.5f, 9.3f, u)); Daylight.I.bright = Mathf.Lerp(1, .62f, S(3, 6.5f, u)); Vector3 bp = me - d * gone + r * Mathf.Lerp(26, 9, S(3, 9, u)) + Vector3.up * Mathf.Lerp(26, 22, S(3, 9, u)); Drive(big, bp, (me + Vector3.up * 8 - bp).normalized, 24, .12f); See(me + d * Mathf.Lerp(36, 22, S(0, 7, u)) - r * 8 - Vector3.up * 4.5f + Hand(u, .5f), me - d * 12 + Vector3.up * Mathf.Lerp(1.5f, 6, S(3, 8, u)), 50); });
            Pad.SMove = Vector2.zero; Daylight.I.bright = 1; big.enabled = true;
        }
        IEnumerator S_jaws()
        {
            Mega(0); Grade(.7f, 14, 4, .05f); K.Place(Over(ML.bay + new Vector3(0, 0, -200), 12), Vector3.forward); var big = M.big; Vector3 a = Over(ML.bay, 24), d = new Vector3(-.3f, .05f, -1).normalized; Hide(K.body);
            yield return Roll("06_jaws", 4.2f, t => { float u = Mathf.Max(0, t), x = Mathf.Lerp(150, -6, u * u / (3.3f * 3.3f)); float jaw = 1.7f * S(1, 2.6f, u); if (u > 2.93f) Grade(-14); Drive(big, a - d * (x + 30 * big.size), d, 50, jaw); Vector3 m = big.Mouth; See(a + Hand(u, 1), Vector3.Lerp(m, a - d * 30, .4f), 58); });
            big.enabled = true;
        }
        IEnumerator S_leap()
        {
            Mega(4); var w = M.pod.all[0]; w.enabled = false; K.enabled = false; Vector3 o = ML.whales; o.y = 0; Vector3 side = new Vector3(1, 0, .15f).normalized; bool split = false, fell = false; Vector3 cam = o + side * 210 + Vector3.up * 9 + new Vector3(0, 0, 20); var b = K.body; foreach (var x in M.pod.all) if (x != w) x.gameObject.SetActive(false);
            // up out of the water, turning over, and back
            yield return Roll("15_leap", 4.5f, t =>
            {
                float u = t - .7f; float vy = 108, g = 62, y = -60 + vy * u - .5f * g * Mathf.Max(0, u) * Mathf.Max(0, u); if (u < 0) y = -60 + vy * u; Vector3 p = o + new Vector3(0, y, 0) + Vector3.forward * (u * 14); float tilt = Mathf.Lerp(78, -32, S(.5f, 2.6f, u)); var q = Quaternion.LookRotation(Vector3.forward) * Quaternion.Euler(-tilt, 0, S(.3f, 2.6f, u) * 75); b.transform.SetPositionAndRotation(p - q * Vector3.up * 8, q); b.airborne = true; b.wriggle = 6; b.speed = 10; b.stride += Time.deltaTime * .8f; b.jawOpen = .75f; Vector3 mouth = b.Bone("head").position + q * new Vector3(0, -1, 22); w.Put(mouth, q * new Vector3(1, .15f, .1f)); w.transform.rotation = Quaternion.LookRotation(q * new Vector3(1, .1f, 0), q * Vector3.up); w.transform.position = mouth - w.transform.up * (w.middle * w.size);
                Vector3 s = p; s.y = 0; if (!split && y > -20 && t > 0) { split = true; Spray.I.Crown(s, 3); River.I.Ring(s, 4); Sfx.At("sea_leap", s, 1, 900); } if (split && !fell && u > 1.5f && y < 8) { fell = true; Spray.I.Crown(s, 4); Spray.I.Crown(s + Vector3.forward * 30, 3); River.I.Ring(s, 5); Sfx.At("sea_crash", s, 1, 900); } See(cam + Hand(t, 2), o + Vector3.up * Mathf.Lerp(14, 34, S(.9f, 2, t)) + Vector3.forward * 10, 42);
            });
            K.enabled = true; w.enabled = true;
        }
    }
}
