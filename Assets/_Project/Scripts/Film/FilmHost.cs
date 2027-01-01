using System.Collections;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The last shot: you are the cat, and the man who has been whispering all the time kneels in the grass with his back to you.
    public sealed partial class Film
    {
        IEnumerator S_narrator() => Host(false); /// <summary>The new ending: closer, and the leap is seen: both forelegs, claws out, and then him.</summary>
        IEnumerator S_lunge() => Host(true);
        IEnumerator Host(bool lunge)
        {
            var S = CatRules.I; var P = Prowler.I; var L = ValleyLand.I; S.Card = null; S.D.health = 1; S.Enter(0, true); S.Black = 0; yield return W(1); S.enabled = false; foreach (var x in S.herds) x.gameObject.SetActive(false); if (S.monkeys) S.monkeys.gameObject.SetActive(false); Daylight.I.hour = 17.6f;
            // where the grass is high and even
            Vector3 best = L.field, way = Vector3.forward; float bs = -1e9f; for (int i = 0; i < 240; i++) { float a = i * 2.4f, r = 12 * Mathf.Sqrt(i); Vector3 q = L.field + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r; foreach (float w in new[] { 0f, 90, 180, 270 }) { Vector3 d = Quaternion.Euler(0, w, 0) * Vector3.forward; float s = 0; bool ok = true; for (int k = 0; k <= (lunge ? 14 : 8); k++) { Vector3 z = q - d * (k * 9); float g = L.Grass(z); if (!L.Free(z, 5)) ok = false; s += -Mathf.Abs(g - 7); } s -= L.Grass(q + d * 2) * .6f; s += Vector3.Dot(d, -Flat(Daylight.I.sun.transform.forward).normalized) * 6; if (ok && s > bs) { bs = s; best = q; way = d; } } } Debug.Log($"[Film] host at {best:0} looks {way:0.0}, grass {L.Grass(best):0.0}, score {bs:0.0}");
            var h = Instantiate(Resources.Load<GameObject>("Film/Host")); h.transform.SetPositionAndRotation(ValleyLand.On(best), Quaternion.LookRotation(way) * Quaternion.Euler(0, 8, 0)); Contact(false); /* it makes stains on his back */ S.troop.gameObject.SetActive(false); foreach (var a in S.troop.all) a.gameObject.SetActive(false); Transform B(string n) => h.GetComponentsInChildren<Transform>().First(x => x.name == n); Transform sp = B("spine"), hd = B("head"), nk = B("neck"); Quaternion s0 = sp.localRotation, h0 = hd.localRotation, n0 = nk.localRotation; var hud = gameObject.AddComponent<FilmHud>(); Vector3 from = best - way * (lunge ? 126.4f : 80) + Vector3.Cross(Vector3.up, way) * 3; if (lunge) { yield return Lunge(h, hd, nk, sp, hud, from, best, way); Destroy(hud); Destroy(h); yield break; } bool snap = false, leapt = false; float still = 0;
            yield return Roll("18_the_narrator", 15.4f, t =>
            {
                hud.t = t; if (t < 0) { P.Place(from, way); Pad.SFreeze = true; Pad.SMove = Vector2.zero; } P.Aim(h.transform.position + Vector3.up * 8.5f); c.fieldOfView = Mathf.Lerp(66, 54, S_(0, 11, t)); float live = 1 - S_(10.25f, 10.35f, t); still += Time.deltaTime * live; sp.localRotation = s0 * Quaternion.Euler(1.3f * Mathf.Sin(still * 1.7f), 0, 1.2f * Mathf.Sin(still * .6f)); nk.localRotation = n0 * Quaternion.Euler(0, 7 * Mathf.Sin(still * .7f), 0); hd.localRotation = h0 * Quaternion.Euler(2.4f * Mathf.Sin(still * 2.3f), 9 * Mathf.Sin(still * .7f - .4f), 0);
                Pad.SFreeze = t < 14.5f; Pad.SMove = t > .4f && (t < 4.9f || t > 5.6f && t < 10.2f) ? Vector2.up * .8f : Vector2.zero; if (t > 10.22f && !snap) { snap = true; Sfx.Play("branch_crack", .8f, .02f); } if (t > 14.55f && !leapt) { leapt = true; P.Leap(); }
            });
            Destroy(hud); Destroy(h); Pad.SMove = Vector2.zero; Pad.SFreeze = false;
        }
        IEnumerator Lunge(GameObject h, Transform hd, Transform nk, Transform sp, FilmHud hud, Vector3 from, Vector3 best, Vector3 way)
        {
            var P = Prowler.I; P.stoop = 5.9f; /* over the grass, so that he is seen from the start */ hud.clean = true; Quaternion s0 = sp.localRotation, h0 = hd.localRotation, n0 = nk.localRotation; var arms = Instantiate(Resources.Load<GameObject>("Film/Cat")).AddComponent<FilmClaws>(); arms.Make(); arms.Show(false); float still = 0; Vector3 p0 = Vector3.zero, a0 = Vector3.zero; bool off = false; Transform B(string n) => h.GetComponentsInChildren<Transform>().First(x => x.name == n); Transform sl = B("armU.L"), sr = B("armU.R"); Vector3 rt = Vector3.Cross(Vector3.up, way);
            yield return Roll("18b_lunge", 16.5f, t =>
            {
                hud.t = t; if (t < 0) { P.Place(from, way); Pad.SFreeze = true; Pad.SMove = Vector2.zero; } float live = 1 - S_(9.3f, 9.4f, t), turn = S_(14.3f, 14.95f, t); still += Time.deltaTime * live;
                sp.localRotation = s0 * Quaternion.Euler(1.3f * Mathf.Sin(still * 1.7f), 0, 1.2f * Mathf.Sin(still * .6f)); nk.localRotation = n0 * Quaternion.Euler(0, 7 * Mathf.Sin(still * .7f), 0); hd.localRotation = h0 * Quaternion.Euler(2.4f * Mathf.Sin(still * 2.3f), 9 * Mathf.Sin(still * .7f - .4f), 0); foreach (var (b, g) in new[] { (sp, 22f), (nk, 26f), (hd, 40f) }) b.rotation = Quaternion.AngleAxis(g * turn, Vector3.up) * b.rotation;
                if (t < 14.6f)
                {
                    P.Aim(h.transform.position + Vector3.up * 8.5f); c.fieldOfView = Mathf.Lerp(44, 54, S_(0, 9.3f, t)); bool go = t >= 0 && t < 9.25f; Pad.SFreeze = true; Pad.SMove = go ? Vector2.up : Vector2.zero; float gap = Flat(hd.position - P.Eye).magnitude, want = Mathf.Lerp(120, 30, t / 9.3f); if (go) P.Push(P.Fwd * Mathf.Clamp((gap - want) * .35f, -.15f, .15f)); if (t > 14.55f) { p0 = c.transform.position; a0 = p0 + c.transform.forward * 30; } return;
                }
                if (!off) { off = true; P.enabled = false; arms.Show(true); Debug.Log($"[Film] leap from {Flat(hd.position - p0).magnitude:0.0} units"); }
                float u = Mathf.Clamp01((t - 14.6f) / 1f), e = u * u * (1.9f - .9f * u); Vector3 end = hd.position - way * 5.2f + Vector3.up * 1.1f + rt * .4f, at = Vector3.Lerp(a0, hd.position - Vector3.up * 1.3f, S_(0, .35f, u)), p = Vector3.Lerp(p0, end, e) + Vector3.up * (2.6f * Mathf.Sin(e * Mathf.PI)); See(p, at, Mathf.Lerp(54, 66, S_(0, .5f, u)), 3 * Mathf.Sin(u * 5)); arms.Pose(c.transform, u, sl.position, sr.position);
            });
            Destroy(arms.gameObject); P.enabled = true; Pad.SMove = Vector2.zero; Pad.SFreeze = false;
        }
    }
    /// <summary>What the game would show in the last shot: the goal, and the eye with what he has noticed.</summary>
    public sealed class FilmHud : Paint
    {
        public float t = -1; public bool clean; Texture2D eye; protected override void Awake() { base.Awake(); eye = Draw((x, y) => { float lid = .58f * (1 - x * x * 1.1f); bool rim = Mathf.Abs(x) < .95f && Mathf.Abs(Mathf.Abs(y) - lid) < .09f, ball = x * x + y * y < .13f; return rim && lid > 0 || ball ? 1 : 0; }); }
        static float F(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        void OnGUI()
        {
            if (t < 0 || Event.current.type != EventType.Repaint) return; float W = Begin(), H = 1080, show = F(1.2f, 2.1f, t) * (1 - F(14.5f, 14.65f, t)); var full = new Rect(0, 0, W, H); Box(full, new Color(.02f, .02f, 0, .42f), vig); if (clean) { if (t >= 15.6f) Box(full, Color.black); return; }
            if (show > 0)
            {
                Box(new Rect(W / 2 - 560, 54, 1120, 120), new Color(0, 0, 0, .55f * show), soft); Text(new Rect(W / 2 - 640, 84, 1280, 56), "New goal: eat the narrator.", big, new Color(1, .90f, .66f, show));
                float e = F(2.4f, 2.9f, t) * show; string s = t < 5.5f ? "The narrator has not noticed you" : t < 8.2f ? "The narrator notices something" : "The narrator is uneasy"; var k = Color.Lerp(new Color(.96f, .92f, .82f), t < 8.2f ? new Color(1, .84f, .45f) : new Color(1, .66f, .46f), F(5.5f, 5.7f, t)); k.a = e; float r = 30 + 5 * Mathf.Clamp01(1 - Mathf.Min(Mathf.Abs(t - 5.6f), Mathf.Abs(t - 8.3f)) / .25f); Box(new Rect(W / 2 - 420, H - 262, 840, 150), new Color(0, 0, 0, .55f * e), soft); Box(new Rect(W / 2 - r, H - 246 - (r - 30), r * 2, r * 2), k, eye); Text(new Rect(W / 2 - 500, H - 178, 1000, 46), s, mid, k);
            }
            float b = F(14.9f, 15.02f, t); if (b > 0) Box(full, new Color(0, 0, 0, b));
        }
    }
}
