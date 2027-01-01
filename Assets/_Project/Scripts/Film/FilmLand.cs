using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Prehistoric
{
    // The shots on land. Somebody with amber eyes stands in the background of each, a little nearer every time.
    public sealed partial class Film
    {
        static void Kill(params Behaviour[] b) { foreach (var x in b) if (x) x.enabled = false; }
        /// <summary>Walks an animal over what is really there.</summary>
        static void Step(Animal a, ref Vector3 p, Vector3 d, float speed, float stride, float up = 3) { float dt = Time.deltaTime; p += d * (speed * dt); p = Ground(p, up); a.transform.position = p; if (d.sqrMagnitude > .01f) a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(Flat(d)), 1 - Mathf.Exp(-dt * 9)); a.speed = Mathf.Abs(speed); a.strideLength = stride; a.stride += speed * dt / stride; }
        // ---------------------------------------------------------------- the forest
        void Forest(float hour) { var S = Survival.I; var P = Climber.I; P.enabled = false; Daylight.I.running = false; Daylight.I.hour = hour; foreach (var r in FindObjectsByType<Paws>()) r.gameObject.SetActive(false); Hide(P.body); S.thief.Hold(1e6f); S.bird.Hold(1e6f); S.raptor.gameObject.SetActive(false); S.D.health = 1; }
        IEnumerator S_dawn()
        {
            Forest(6.9f); Daylight.I.haze = 1.25f; Grade(1.15f, 22, 8); Vector3 a = new Vector3(-64, 0, -150), b = new Vector3(6, 0, 30); a = Ground(a, 40) + Vector3.up * 11; b = Ground(b, 40) + Vector3.up * 30; var P = Climber.I; P.transform.position = a + Vector3.up * 60;
            yield return Roll("01_dawn", 7, t => { float u = Mathf.Max(0, t); Vector3 d = (b - a).normalized; See(a + d * (u * 5.2f) + Hand(u, .5f), b + Vector3.up * (u * .8f), 46); });
        }
        IEnumerator S_hole()
        {
            Forest(8.3f); Grade(.55f, 4); var k = FindObjectsByType<Kin>().First(x => x.gameObject.activeInHierarchy); k.enabled = false; var a = k.body; a.crouch = 0; foreach (var x in FindObjectsByType<Kin>()) if (x != k) x.gameObject.SetActive(false); var P = Climber.I; P.transform.position = new Vector3(0, 190, 0);
            Vector3 p0 = Ground(new Vector3(.3f, 119.5f, 1), 2), p = p0; Vector3 cam = Ground(new Vector3(-1.2f, 120, 15.5f), 4) + Vector3.up * 1.6f, hl = p0; float fall = 0; var lamp = new GameObject("Morning light").AddComponent<Light>(); lamp.type = LightType.Point; lamp.color = new Color(1, .86f, .68f); lamp.range = 26; lamp.intensity = 90; lamp.transform.position = cam + new Vector3(3, 2.5f, -1); a.transform.rotation = Quaternion.identity; float last = 0;
            yield return Roll("02_out_of_the_hole", 5.2f, t =>
            {
                if (t < 0) { p = p0; a.transform.position = p; a.speed = 0; a.transform.rotation = Quaternion.identity; } float u = t; Vector3 d = Vector3.forward; float v = 0; if (u > 0 && u < .8f) v = 4.2f; else if (u > 1 && u < 1.5f) v = 4; else if (u > 3.5f) { v = 22; d = new Vector3(.95f, 0, .55f); }
                if (u > 3.5f) { if (last <= 3.5f) fall = 9; fall -= 34 * Time.deltaTime; p += (new Vector3(1, 0, .12f) * 21 + Vector3.up * fall) * Time.deltaTime; a.airborne = u > 3.56f; a.transform.position = p; a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(new Vector3(1, .1f, .12f)), .45f); a.speed = 21; a.strideLength = 5; a.stride += 21 * Time.deltaTime / 5; } else if (t >= 0) Step(a, ref p, d, v, 3, 2); a.crouch = v > 10 ? 0 : Mathf.Lerp(a.crouch, u > 3 ? .55f : .1f, .1f); a.lookAt = u < 1.3f ? p + new Vector3(Mathf.Sin(u * 2) * 3, 1, 9) : u < 2.5f ? c.transform.position : u < 3.5f ? c.transform.position + c.transform.right * -7 + Vector3.up * 2.5f - c.transform.forward * 8 : (Vector3?)null;
                if (u > 3.5f && last <= 3.5f) Sfx.At("squeal", p, .5f, 60); last = u; Vector3 h = a.Bone("head").position; if (u <= 3.5f) hl = h; See(cam + Hand(u, .12f), Vector3.Lerp(new Vector3(.2f, 120.4f, 4), hl, .95f) + new Vector3(.5f * S(3.5f, 4, u), .15f, 0), 12); Focus((cam - hl).magnitude, 2.8f, 60);
            });
        }
        // ---------------------------------------------------------------- night
        IEnumerator S_owl()
        {
            var S = OwlRules.I; var N = OwlLand.I; S.D.health = 1; S.Enter(4, true); S.Card = null; yield return W(1); Kill(S.rival, Flier.I, S); S.Black = 0; var b = S.rival.body; Hide(S.you); foreach (var r in b.GetComponentsInChildren<Renderer>(true)) r.enabled = true; b.fold = 1; b.beat = 0; b.claws = 0; b.Snap(); Grade(.45f, 4); Daylight.I.hour = 21.3f; Vector3 seat = N.perches.p[N.way[6]] + Vector3.up * 2.8f, f = new Vector3(.2f, 0, 1).normalized; b.transform.SetPositionAndRotation(seat, Quaternion.LookRotation(f)); var e = MakeEyes(1.1f, 2.6f);
            yield return Roll("07_owl", 6.5f, t => { float u = Mathf.Max(0, t); b.turn = Mathf.Lerp(118, -22, S_(.7f, 2, u)) - 8 * S_(4, 4.5f, u); Vector3 cam = seat + f * 11.5f + Vector3.Cross(Vector3.up, f) * -4.5f + Vector3.up * 1.3f; See(cam + Hand(u, .25f), seat + Vector3.up * .8f + c.transform.right * 2.4f, 34); Vector3 q = seat - f * 64 + c.transform.right * 15 - Vector3.up * 3; e.open = Blink(u, 3.3f, 5) * S_(2.3f, 2.7f, u); e.At(q, c); Focus(11, 2.4f, 60); });
        }
        static float S_(float a, float b, float t) => S(a, b, t);
        IEnumerator S_claws()
        {
            var S = OwlRules.I; var N = OwlLand.I; S.D.health = 1; S.Enter(4, true); S.Card = null; yield return W(1); var m = S.prey.First(x => !x.tree && x.Open); Kill(S.rival, Flier.I, S, m); S.Black = 0; var b = S.rival.body; Hide(S.you); foreach (var r in b.GetComponentsInChildren<Renderer>(true)) r.enabled = true; Daylight.I.hour = 21.0f; b.fold = 0; b.beat = 0; b.claws = 1; b.reach = 1; b.Snap(); Vector3 g = OwlLand.On(N.glades[0]), d = new Vector3(-.3f, 0, -1).normalized, r0 = Vector3.Cross(Vector3.up, d); m.transform.position = g; m.transform.rotation = Quaternion.LookRotation(d); m.body.speed = 0; m.body.crouch = .4f; foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.enabled = true; m.body.enabled = true; Vector3 mp = g;
            yield return Roll("13_claws", 3, t => { float u = Mathf.Max(0, t); Vector3 p = g - d * Mathf.Max(-4, 62 - 40 * u) + Vector3.up * (Mathf.Max(3.2f, 30 - 18.5f * u)); b.claws = S_(.5f, 1.1f, u); b.beat = u > 1.25f ? 1 : 0; b.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d + Vector3.down * .25f)); if (u > 1.2f) Step(m.body, ref mp, (d + r0 * .5f).normalized, 30, 5, 3); See(g + d * 17 + r0 * 6 + Vector3.up * 2.2f, Vector3.Lerp(g + Vector3.up * 3, p, .5f), 52); });
        }
        // ---------------------------------------------------------------- the tyrant
        RexRules Rex(int step, float hour) { var S = RexRules.I; S.Card = null; S.D.health = 1; S.Enter(step, true); S.Black = 0; var P = Tyrant.I; P.enabled = false; Hide(P.body); foreach (var x in P.GetComponentsInChildren<Renderer>(true)) x.enabled = false; foreach (var x in FindObjectsByType<RexSnout>()) Hide(x); Daylight.I.hour = hour; return S; }
        IEnumerator S_drink()
        {
            var S = Rex(0, 19.15f); var N = RexLand.I; yield return W(.5f); S.enabled = false; var R = S.rival; R.enabled = false; Hide(S.young); S.young.enabled = false; Vector3 f = Flat(N.drinkLook).normalized, r = Vector3.Cross(Vector3.up, f), p = ValleyLand.On(N.drink - f * 6); for (int i = 0; i < 60 && River.I.Depth(p + f * 15) < .5f; i++) p = ValleyLand.On(p + f); R.Put(p, Quaternion.LookRotation(f).eulerAngles.y); Tyrant.I.transform.position = p + f * 60; var a = R.body; var e = MakeEyes(2.3f, 4.6f); float dip = 1, back = 0, ring = 0; Debug.Log($"[Film] rex drinks at {p:0.0} towards {f:0.00}");
            Grade(.5f, 6); Vector3 cam = p + f * 47 - r * 15; var lamp = new GameObject("Evening light").AddComponent<Light>(); lamp.type = LightType.Point; lamp.color = new Color(1, .72f, .5f); lamp.range = 160; lamp.intensity = 2600; lamp.transform.position = p + f * 42 - r * 34 + Vector3.up * 22; cam.y = River.I.level + 4.5f; Vector3 ep = ValleyLand.On(p - f * 30 + r * 27) + Vector3.up * 5.5f;
            yield return Roll("08_drinking", 6.6f, t =>
            {
                float u = Mathf.Max(0, t); dip = 1 - S_(1.1f, 2.5f, u); a.lunge = dip * .95f; a.lookAt = dip > .5f ? p + f * 24 - Vector3.up * 14 : Vector3.Lerp(p + f * 60 + Vector3.up * 14, cam - r * 46 + Vector3.up * 6, S_(2.5f, 3.2f, u)); a.jawOpen = dip > .9f ? .14f + .12f * Mathf.Sin(u * 7) : 0; Vector3 h = a.Bone("head").position + f * 6;
                if (u < 1.2f && (ring -= Time.deltaTime) < 0) { ring = .55f; River.I.Ring(new Vector3(h.x, River.I.level, h.z), 1.2f); Sfx.At("drink", h, .7f, 300); } if (u > 4 && u < 5.5f) { float v = 7 * S_(4, 4.4f, u) * (1 - S_(5.1f, 5.5f, u)); Vector3 q = ValleyLand.On(a.transform.position - f * v * Time.deltaTime); a.transform.position = q; a.speed = v; a.strideLength = 16; a.stride -= v * Time.deltaTime / 16; } else a.speed = 0;
                e.open = Blink(u, 4.3f) * S_(2.2f, 2.6f, u); e.At(ep, c); See(cam + Hand(u, .8f), p + f * 8 + Vector3.up * Mathf.Lerp(8, 13, S_(1.3f, 2.8f, u)) + r * 3, 36);
            });
        }
        IEnumerator S_charge()
        {
            var S = Rex(0, 17.3f); var N = RexLand.I; yield return W(.5f); S.enabled = false; var R = S.rival; R.enabled = false; Hide(S.young); S.young.enabled = false; var D = S.herd.all[0]; S.herd.enabled = false; foreach (var x in S.herd.all) { x.enabled = false; if (x != D) x.Show(false); } Vector3 g = S.herd.Centre, f = Flat(Tyrant.I.Fwd); f = Flat(g - N.ambush).normalized; Vector3 r = Vector3.Cross(Vector3.up, f), d0 = ValleyLand.On(g - f * 40), r0 = ValleyLand.On(g - f * 118), dp = d0, rp = r0; Vector3 cam = ValleyLand.On(g + f * 46 + r * 15) + Vector3.up * 5; Tyrant.I.transform.position = g; float roar = 1;
            yield return Roll("14_charge", 4, t => { if (t < 0) { dp = d0; rp = r0; } else { Step(D.body, ref dp, f, 44, 22, 30); Step(R.body, ref rp, f, 66, 26, 30); if (roar > 0) { roar = 0; Sfx.At("titan_charge", rp, 1, 900); } } D.body.lift = R.body.lift = .42f; D.body.lookAt = dp + f * 40 + Vector3.up * 12; R.body.lookAt = dp + Vector3.up * 8; R.body.jawOpen = S_(.3f, .9f, t); R.body.lunge = .12f; See(cam + Hand(t, 1.6f), Vector3.Lerp(dp, rp, .5f) + Vector3.up * 11, 44); });
        }
        // ---------------------------------------------------------------- snow
        IEnumerator S_ring()
        {
            var S = TuskRules.I; S.Card = null; S.Enter(2, true); S.Black = 0; var P = Matriarch.I; foreach (var b in new[] { P.body, P.shade }) b.gameObject.SetActive(false); Hide(P); yield return W(2); S.enabled = false; P.enabled = false; foreach (var l in S.lions) { l.enabled = false; l.Show(false); if (l.eyes) l.eyes.SetActive(false); } Daylight.I.hour = 9.2f; Vector3 f = S.standGap.normalized, r = Vector3.Cross(Vector3.up, f), m = S.stand; int i = 0; var start = new List<System.Action>(); foreach (var h in S.herd) { float a = (i - (S.herd.Length - 1) * .5f) * 46; Vector3 o = Quaternion.Euler(0, a, 0) * f; Vector3 to = ValleyLand.On(m + o * 30 - f * 6), look = (o + f).normalized, far = ValleyLand.On(to - f * 34 + Vector3.Cross(Vector3.up, o) * (i - 1) * 8), side = (to - far).normalized; var hh = h; start.Add(() => { hh.Put(far, Quaternion.LookRotation(side).eulerAngles.y); hh.StandAt(to, look); }); i++; } S.calf.Put(ValleyLand.On(m + f * 6 - r * 11), Quaternion.LookRotation(f).eulerAngles.y); S.calf.enabled = false; P.transform.position = m + f * 170; var e = MakeEyes(.75f, 1.35f); var cat = Instantiate(Resources.Load<GameObject>("Film/Cat")).GetComponent<Animal>(); cat.transform.SetPositionAndRotation(ValleyLand.On(m - r * 46 - f * 1), Quaternion.LookRotation(f + r * .25f)); cat.speed = 0; cat.strideLength = 12; cat.crouch = 1.2f; Vector3 cam = ValleyLand.On(m + f * 104 - r * 20) + Vector3.up * 6;
            var rocks = ValleyLand.I.hard.OrderBy(q => Mathf.Abs(new Vector2(q.x - m.x, q.y - m.z).magnitude - 70)).Take(4); foreach (var q in rocks) Debug.Log($"[Film] rock {q:0} from the ring {m:0} gap {f:0.00}");
            yield return Roll("09_ring", 7.5f, t => { float u = Mathf.Max(0, t); if (t < 0) foreach (var s in start) s(); See(cam + f * (-u * 1.6f) + Hand(u, .7f), m + f * 14 - r * 11 + Vector3.up * 11, 42); e.open = Blink(u, 3.1f, 6) * S_(1.6f, 2.2f, u); var hb = cat.Bone("head"); cat.lookAt = cam; cat.crouch = Mathf.Lerp(6, 1, S_(1.5f, 2.6f, u)); Vector3 hp = hb.position + (cam - hb.position).normalized * 3.1f + Vector3.up * .7f + c.transform.right * .45f; e.At(hp, c); });
        }
        IEnumerator S_lioness()
        {
            var S = LionRules.I; S.Card = null; S.Enter(0, true); S.Black = 0; var P = Prowler.I; yield return W(1); S.enabled = false; P.enabled = false; foreach (var b in new[] { P.body, P.shade }) b.gameObject.SetActive(false); foreach (var q in S.cubs) q.gameObject.SetActive(false); Daylight.I.hour = 18.7f; var a = S.mate.body; S.mate.enabled = false; Vector3 f = S.denLook.normalized, r = Vector3.Cross(Vector3.up, f), p = ValleyLand.On(S.den + f * 62); S.mate.Put(p, Quaternion.LookRotation(f).eulerAngles.y); P.transform.position = p + f * 40; Vector3 cam = ValleyLand.On(p + f * 31 - r * 6) + Vector3.up * 6.5f; float sp = 0, said = -1; var gf = FindAnyObjectByType<GrassField>(); var tuft = new GameObject("Tuft", typeof(MeshFilter), typeof(MeshRenderer)).transform; tuft.GetComponent<MeshFilter>().sharedMesh = gf.near[0]; tuft.GetComponent<MeshRenderer>().sharedMaterial = gf.mat;
            yield return Roll("10_lioness", 7, t => { float u = Mathf.Max(0, t); a.crouch = Mathf.Lerp(.6f, 2.1f, S_(1, 2.4f, u)); a.lookAt = cam + r * 13 + Vector3.down * 2; a.jawOpen = Mathf.Lerp(0, .75f, S_(1.3f, 1.9f, u)) * (1 - .35f * S_(3.4f, 4, u)) + .05f * Mathf.Sin(u * 21) * S_(1.3f, 1.9f, u); if (u > 1.3f && said < 1.3f) Sfx.At("lion_growl", p, 1, 400); if (u > 4 && said < 4) Sfx.At("lion_growl", p, .8f, 400); said = u; sp = 5.5f * S_(3.6f, 4.3f, u); Vector3 q = ValleyLand.On(a.transform.position - f * sp * Time.deltaTime); a.transform.position = q; a.speed = sp; a.strideLength = 13; a.lift = .25f; a.stride -= sp * Time.deltaTime / 13; See(cam + Hand(u, .5f), a.transform.position + f * 8 + Vector3.up * Mathf.Lerp(8.6f, 6.5f, S_(1, 4.5f, u)), 38); float stir = S_(4.1f, 4.4f, u) * (1 - S_(6, 6.7f, u)); tuft.position = ValleyLand.On(cam - f * 9.5f - r * 6.3f) - Vector3.up * .2f; tuft.localScale = new Vector3(.8f, .95f, .8f); tuft.rotation = Quaternion.Euler(stir * 7 * Mathf.Sin(u * 11), 40, stir * (9 * Mathf.Sin(u * 7.3f) + 6)); });
        }
        // ---------------------------------------------------------------- small ones
        IEnumerator S_cell()
        {
            var S = CellRules.I; var P = Floater.I; S.hunter.Away(1e6f); S.D.stage = 1; S.D.meals = 0; S.D.cells = 1; S.D.health = 1; S.Setup(); S.hunter.Away(1e6f); P.Place(new Vector3(0, 14, 0), Vector3.forward); yield return W(3); var s = P.Sister(3, 5); Vector3 o = new Vector3(0, 15, 16); s.transform.position = o; var E = S.hunter; P.enabled = false; Hide(P); Vector3 h0 = o + new Vector3(-15, 1, 3);
            bool go = false; yield return Roll("11_swallowed", 4.5f, t => { if (t < 0) { E.Put(h0); s.transform.position = o; } else if (!go) { go = true; E.Swallow(s.transform, 2); Sfx.Play("engulf", .8f); } See(o + new Vector3(-3, 2, -19) + Hand(Mathf.Max(0, t), .5f), o + new Vector3(-4, 0, 0), 46); });
        }
        IEnumerator S_mud()
        {
            var S = RiverRules.I; var V = River.I; var P = Swimmer.I; Daylight.I.day = 1; S.D.day = 1; Daylight.I.hour = 8.2f; V.level = River.LevelAt(S.Time01); V.Apply(); foreach (var r in FindObjectsByType<Fins>()) r.gameObject.SetActive(false); P.enabled = false; S.enabled = false; P.transform.position = new Vector3(0, V.level - 2, -100); var k = GameObject.Find("Tiktaalik 1").GetComponent<Fish>(); foreach (var x in k.GetComponents<MonoBehaviour>()) if (x != k) x.enabled = false; Vector3 mid = new Vector3(V.pools[0].at.x, 0, V.pools[0].at.y); float an = .9f; Vector3 d = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)), b = mid; for (float q = 20; q < 400; q += 1) { b = mid + d * q; if (V.Depth(b) < 1) break; } Vector3 r1 = Vector3.Cross(Vector3.up, d); float at = 0;
            yield return Roll("12_fins_over_mud", 4, t => { float u = Mathf.Max(0, t), ph = u * 1.15f * Mathf.PI * 2; at = -2 + u * 2.1f + .35f * Mathf.Sin(ph); k.raise = .34f + .16f * Mathf.Sin(ph); k.speed = 0; k.turn = .5f * Mathf.Sin(ph * .5f); Vector3 p = b + d * at; p.y = V.Bed(p.x, p.z) + 1.35f + .22f * Mathf.Sin(ph + 1); k.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, 9 * Mathf.Sin(ph * .5f), 0) * d, V.Normal(p)))); See(b + d * 13 + r1 * 6.5f + Vector3.up * (V.Bed(b.x + d.x * 13, b.z + d.z * 13) - b.y + 1.7f), p + d * 4 + Vector3.up * .4f, 34); });
        }
        /// <summary>Over the mud between two ponds, through her own eyes.</summary>
        IEnumerator S_crawl()
        {
            var S = RiverRules.I; var V = River.I; var P = Swimmer.I; Daylight.I.day = 4; S.D.day = 4; Daylight.I.hour = 9.5f; yield return null; V.level = River.LevelAt(S.Time01); V.Apply(); foreach (var h in S.hunters) h.hold = Time.time + 1e6f; S.D.food = S.D.health = 1; int k = 0;
            foreach (var (from, to) in new[] { (new Vector3(12, 0, 122), new Vector3(20, 1, 260)), (new Vector3(-4, 0, 385), new Vector3(0, 1, 300)) })
            { Vector3 q = from; q.y = Mathf.Max(V.Bed(q.x, q.z) + 1, V.level); bool set = false; yield return Roll($"12_mud_{++k}", 4, t => { if (!set) { set = true; P.Place(q, to - q); P.Aim(P.Eye + Flat(to - q).normalized * 10 + Vector3.down * 2.6f); } S.D.food = S.D.health = 1; Pad.SMove = Vector2.up; }); Pad.SMove = Vector2.zero; }
        }
        IEnumerator S_hand()
        {
            var S = IceRules.I; var N = IceLand.I; S.Card = null; S.D.drawn = 3; S.Enter(9, true); S.Black = 0; yield return W(1.5f); var P = Strider.I; P.enabled = false; S.enabled = false; foreach (var x in P.GetComponentsInChildren<Renderer>(true)) x.enabled = false; Hide(P.body); var h = N.hand; h.view.enabled = true; float said = -1;
            yield return Roll("16_hand", 8, t => { float u = Mathf.Max(0, t); h.view.material.SetFloat("_Show", Mathf.Lerp(0, 1.1f, S_(.6f, 3.6f, u))); if (u > .5f && said < .5f) Sfx.At("ochre", h.at, 1, 100); said = u; See(h.at + h.normal * Mathf.Lerp(11, 8.2f, S_(0, 7, u)) + Hand(u, .12f), h.at, 46); });
        }
    }
}
