using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Prehistoric
{
    // The rules: hunger, wounds, what is in your cheeks, the store in the hollow, days and nights. Saves by itself.
    public sealed class Survival : MonoBehaviour
    {
        public static Survival I { get; private set; }
        public const int Cheeks = 4; public static readonly string[] Names = { "Ginkgo seed", "Cone", "Laurel fruit", "Beetle", "Grub" }; static readonly float[] Fill = { .20f, .15f, .13f, .17f, .24f }; static readonly bool[] Keeps = { true, true, false, false, false };
        [System.Serializable] public sealed class Data { public int day = 1, stored, best; public float hour = 7.1f, food = .72f, health = 1; public bool seen, sniffed; public int gathered, lives = 1; }
        public Data D = new Data(); public readonly List<Food> Mouth = new List<Food>(); public bool Dead { get; private set; } public bool Asleep { get; private set; } public string Prompt { get; private set; } public string Note { get; private set; } public float NoteT { get; private set; } public float HurtT { get; private set; } public float Black { get; private set; } public string Card { get; private set; }
        public Raptor raptor; public Snake snake; public Giant rex, trike; public Giant[] herd; public Thief thief; public Bird bird; public Material pileMat; public Light glow; WorldInfo W; Climber P; sealed class Bit { public GameObject g; public Food k; public int spot; public float bounce; } readonly List<Bit> bits = new List<Bit>(); readonly List<GameObject> pile = new List<GameObject>(); Bit near; float giantT = 24, cardT, hurtWait, chew, sleepT; bool warnedDusk; string file; public bool Paused { get; private set; } float rainT = 200, rainWant;
        AudioSource aForest, aNight, aRain, aDen, aHeart, aWind;
        public bool Safe => W.InDen(P.transform.position); public int Need => 5 + D.day; public bool Hungry => D.food < .25f;

        void Awake() { I = this; file = Path.Combine(GameArgs.Value("-psCheck") ?? GameArgs.Value("-racerTestSave") ?? Application.persistentDataPath, "save.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } }
        void Start()
        {
            W = WorldInfo.I; P = Climber.I; Daylight.I.hour = D.hour; Daylight.I.day = D.day; P.Place(W.den + new Vector3(-1.6f, .3f, -3.6f), new Vector3(.35f, 0, 1)); Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked;
            P.Stepped = s => Sfx.Play(P.Ground == "litter" ? "step_litter" : P.Ground == "nest" ? "step_nest" : "step_bark", (P.Running ? .5f : .28f) * (P.Ground == "litter" ? 1.2f : 1), .15f); P.Jumped = () => Sfx.Play("jump", .4f); P.Landed = h => { Sfx.Play("land", Mathf.Clamp01(.2f + h / 90)); if (h > 66) Hurt((h - 66) * .012f, "You fell too far.", Vector3.up); };
            var c = P.cam.transform; aForest = Sfx.Loop("forest_day", c); aNight = Sfx.Loop("forest_night", c); aRain = Sfx.Loop("rain", c); aDen = Sfx.Loop("den", c); aHeart = Sfx.Loop("heart", c); aWind = Sfx.Loop("wind", c); Grow(); Pile(); if (!D.seen) { Card = "MONTANA, 66 MILLION YEARS AGO\nYou are Cimolodon, small enough to fit in a hand.\nFill the store before dark. Stay off the ground when you can."; cardT = 9; D.seen = true; } else Say($"Day {D.day}. The night takes {Need - 1} from the store."); Black = 1;
        }
        public void TestStore(int n) { D.stored = n; Pile(); } public void TestRain(bool on = true) { rainWant = on ? .9f : 0; rainT = 100; }
        /// <summary>Food still out there, for the sense of smell.</summary>
        public int Bits => bits.Count; public bool BitAt(int i, out Food k, out Vector3 p) { var b = bits[i]; k = b.k; p = b.g ? b.g.transform.position : Vector3.zero; return b.g; } public static bool KeepsWell(Food k) => Keeps[(int)k];
        public float Sniffing { get; private set; } float smellHint = 5;
        void Smell(float dt) { Sniffing = Mathf.Max(0, Sniffing - dt); if (Pad.Sniff && Sniffing < 5.2f) { Sniffing = 6; D.sniffed = true; Sfx.Play("sniff", .7f); } if (!D.sniffed && !Safe && Card == null && NoteT <= 0 && (smellHint -= dt) < 0) { smellHint = 40; Say($"{Pad.N("Right bumper", "R")}: sniff the air for food"); } }
        void Say(string s) { Note = s; NoteT = 6; }
        public void Tell(string s) => Say(s);
        /// <summary>One item out of the store, if there is one.</summary>
        public bool Steal() { if (D.stored <= 0) return false; D.stored--; Pile(); return true; }
        public void Hunted() { Say("It has seen you. Climb!"); }
        public void Thump(float k) { if (k > .15f) Pad.Rumble(k, 0); rumble = .16f; } float rumble;
        void Grow()
        {
            foreach (var b in bits) if (b.g) Destroy(b.g); bits.Clear(); near = null; var r = new System.Random(D.day * 77 + 5); float share = Mathf.Max(.42f, .74f - .05f * D.day);
            for (int i = 0; i < W.spots.Length; i++) { if (r.NextDouble() > share) continue; var s = W.spots[i]; var g = Instantiate(W.foodModels[(int)s.kind], transform); g.SetActive(true); g.transform.SetPositionAndRotation(s.pos, Quaternion.FromToRotation(Vector3.up, s.normal) * Quaternion.Euler(0, r.Next(360), 0)); g.transform.localScale *= .9f + .35f * (float)r.NextDouble(); bits.Add(new Bit { g = g, k = s.kind, spot = i }); }
        }
        void Pile()
        {   // what is in the store, really lying there
            foreach (var g in pile) Destroy(g); pile.Clear(); var r = new System.Random(9); Vector3 c = W.den + new Vector3(3.3f, 0, 2.6f);
            for (int i = 0; i < Mathf.Min(D.stored, 40); i++) { int lay = i < 16 ? 0 : i < 30 ? 1 : 2; float a = i * 2.4f, d = (lay == 0 ? .28f * Mathf.Sqrt(i + .5f) : lay == 1 ? .24f * Mathf.Sqrt(i - 15.5f) : .16f * Mathf.Sqrt(i - 29.5f)); Vector3 p = c + new Vector3(Mathf.Cos(a) * d, 2.5f, Mathf.Sin(a) * d); if (Physics.Raycast(p, Vector3.down, out var h, 6, ~(1 << 2), QueryTriggerInteraction.Ignore)) p = h.point + Vector3.up * (.02f + lay * .27f); var g = Instantiate(W.foodModels[i % 3 == 2 ? 1 : 0], transform); g.SetActive(true); g.transform.SetPositionAndRotation(p, Quaternion.Euler(r.Next(-35, 35), r.Next(360), r.Next(-35, 35))); foreach (var q in g.GetComponentsInChildren<Renderer>()) q.material.SetFloat("_Vis", .14f); pile.Add(g); }
        }
        public void Hurt(float d, string how, Vector3 from)
        {
            if (Dead || hurtWait > 0 || Asleep) return; D.health -= d; hurtWait = 1.1f; HurtT = 1; P.Shake = .9f; Sfx.Play("squeal", .8f); Pad.Rumble(.7f, .7f); rumble = .3f; if (Mouth.Count > 0 && d > .3f) { Mouth.RemoveAt(Mouth.Count - 1); }
            if (D.health <= 0) { Dead = true; P.Locked = true; D.best = Mathf.Max(D.best, D.day); Card = $"{how}\nYou lived to see day {D.day}.\nAnother of your family takes over the hollow."; cardT = 6.5f; }
        }
        void NewLife() { Dead = false; D.health = 1; D.food = .7f; D.stored /= 2; D.lives++; Mouth.Clear(); Pile(); raptor.Restart(); thief.Gone(); bird.Hold(90); P.Locked = false; P.Place(W.den + new Vector3(-1.6f, .3f, -3.6f), new Vector3(.35f, 0, 1)); Daylight.I.hour = 6.9f; Save(); }
        void Save() { D.hour = Daylight.I.hour; D.day = Daylight.I.day; try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } }
        void OnApplicationQuit() { if (!Dead) Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p && !Dead) Save(); }

        void Update()
        {
            if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) Application.Quit(); return; }
            float dt = Time.deltaTime, h = Daylight.I.hour; NoteT -= dt; HurtT -= dt * 1.2f; hurtWait -= dt; if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0);
            if (Card != null && (cardT -= dt) < 0) { Card = null; if (Dead) NewLife(); } Black = Mathf.MoveTowards(Black, Dead && cardT < 5.6f || Asleep && sleepT > .4f ? 1 : 0, dt * .8f); if (Asleep) { Sleep(dt); return; } if (Dead) { Sounds(dt); return; }
            float effort = P.Running ? 2.6f : P.Speed > 1 ? 1.4f : 1; D.food = Mathf.Max(0, D.food - dt * effort / 420f); if (D.food <= 0) { D.health -= dt / 70f; if (D.health <= 0) { D.health = .001f; Hurt(1, "You starved.", Vector3.up); } } else if (D.food > .35f) D.health = Mathf.Min(1, D.health + dt * (Safe ? .02f : .006f));
            if (chew > 0) chew -= dt; Smell(dt); Reach(); if (h > 18 && !warnedDusk) { warnedDusk = true; Say(D.stored < Need ? $"It is getting dark. The store has {D.stored} of {Need}." : "It is getting dark. Go home and sleep."); } Weather(dt); Visitors(dt); Sounds(dt);
        }
        void Reach()
        {
            Prompt = null; Bit best = null; float bd = 1e9f; Vector3 e = P.Eye, f = P.cam.transform.forward; foreach (var b in bits) { if (!b.g) continue; Vector3 d = b.g.transform.position - e; float m = d.magnitude; if (m > 3.4f) continue; float a = m + Vector3.Angle(f, d) * .03f; if (a < bd) { bd = a; best = b; } }
            if (thief.CanBite) { if (near != null) { Glow(near, 0); near = null; } Prompt = $"{Pad.N("X", "E")}  Bite its nose"; if (Pad.Use) thief.Bitten(); return; }
            if (best != near) { Glow(near, 0); near = best; Glow(near, 1); } string use = Pad.N("X", "E"), eat = Pad.N("Y", "Q"); bool usePressed = Pad.Use;
            if (near != null) { if (Mouth.Count >= Cheeks) Prompt = Safe ? null : "Cheeks full. Take it home"; else { Prompt = $"{use}  Take the {Names[(int)near.k].ToLower()}"; if (usePressed) { Mouth.Add(near.k); Destroy(near.g); bits.Remove(near); near = null; D.gathered++; Sfx.Play("pickup", .7f); if (Mouth.Count == Cheeks) Say("Your cheeks are full. Take it home."); usePressed = false; } } }
            else if (Safe)
            {
                int keep = Mouth.FindAll(k => Keeps[(int)k]).Count; if (Mouth.Count > 0) { Prompt = keep > 0 ? $"{use}  Put {Count(keep)} in the store" : "Fruit and insects will not keep. Eat them"; if (usePressed && keep > 0) { Mouth.RemoveAll(k => Keeps[(int)k]); D.stored += keep; Pile(); Sfx.Play("store", .8f); Say(D.stored >= Need ? $"The store has {D.stored}. That is enough for tonight." : $"The store has {D.stored} of the {Need} you want before dark."); Save(); } }
                else if (Daylight.I.hour > 17.6f || Daylight.I.Night) { Prompt = $"{use}  Curl up and sleep till dawn"; if (usePressed) { Asleep = true; sleepT = 0; P.Locked = true; Sfx.Play("curl", .6f); } }
            }
            bool can = Mouth.Count > 0 || (Safe && D.stored > 0); if (can && D.food < .92f && chew <= 0) { if (Prompt == null) Prompt = $"{eat}  Eat"; if (Pad.Eat) { Food k; if (Mouth.Count > 0) { int i = Mouth.FindLastIndex(x => !Keeps[(int)x]); if (i < 0) i = Mouth.Count - 1; k = Mouth[i]; Mouth.RemoveAt(i); } else { k = Food.GinkgoSeed; D.stored--; Pile(); } D.food = Mathf.Min(1, D.food + Fill[(int)k]); chew = 1.4f; Sfx.Play("eat", .8f); var pw = FindAnyObjectByType<Paws>(); if (pw) pw.EatNow(); } }
        }
        static string Count(int n) => n == 1 ? "it" : "all " + n; static void Glow(Bit b, float v) { if (b != null && b.g) foreach (var r in b.g.GetComponentsInChildren<Renderer>()) r.material.SetFloat("_Glow", v); }
        void Sleep(float dt)
        {
            sleepT += dt; if (sleepT < 2.6f) return; Asleep = false; P.Locked = false; bool wrapped = Daylight.I.hour > 12; Daylight.I.hour = 6.5f; if (wrapped) Daylight.I.day++; D.day = Daylight.I.day; int eaten = Mathf.Min(D.stored, Need - 1), want = Need - 1; D.stored -= eaten; float k = want == 0 ? 1 : eaten / (float)want; D.food = Mathf.Lerp(.08f, .75f, k); D.health = Mathf.Clamp(D.health + Mathf.Lerp(-.35f, .5f, k), .15f, 1); D.best = Mathf.Max(D.best, D.day); warnedDusk = false; giantT = 40; rainT = D.day % 2 == 0 ? 60 : 400; rainWant = 0; Grow(); Pile(); Save();
            Card = $"DAY {D.day}\n" + (k >= 1 ? "The family ate well and slept warm." : k > 0 ? "There was not enough for everyone. You wake hungry." : "The store was empty. The night was long and cold."); cardT = 5; raptor.Restart();
        }
        void Weather(float dt) { rainT -= dt; if (rainT < 0) { rainWant = rainWant > 0 ? 0 : Random.Range(.6f, 1); rainT = rainWant > 0 ? Random.Range(60, 120) : Random.Range(240, 480); if (rainWant > 0) Say("Rain. It covers your sound and your scent."); } Daylight.I.rain = Mathf.MoveTowards(Daylight.I.rain, rainWant, dt / 14); }
        void Visitors(float dt) { if (Safe && D.day == 1 && D.gathered == 0) return; giantT -= dt; if (giantT < 0 && !rex.Walking && !trike.Walking && !herd[0].Walking) { int r = visits++ % 3; if (r == 1) foreach (var g in herd) g.Go(150); else (r == 0 ? rex : trike).Go(visits == 1 ? 260 : 60); giantT = Random.Range(120, 210); } } int visits;
        void Sounds(float dt)
        {
            float n = Mathf.Clamp01(Daylight.I.Night ? 1 : Daylight.I.hour > 18.4f ? (Daylight.I.hour - 18.4f) / 1.5f : 0), din = Safe ? .32f : 1, r = Daylight.I.rain, fear = Mathf.Max(raptor.Alert > .3f ? raptor.Alert : 0, snake && snake.State == "warn" ? .8f : 0, bird.Fear, thief.Here && (thief.Head - P.Eye).magnitude < 22 ? .7f : 0, D.health < .35f ? .6f : 0); void V(AudioSource a, float v) => a.volume = Mathf.MoveTowards(a.volume, v, dt * .7f);
            V(aForest, (1 - n) * .5f * din * (1 - r * .6f)); V(aNight, n * .45f * din); V(aRain, r * .7f * din); V(aDen, Safe ? .3f : 0); V(aHeart, fear * .75f); V(aWind, Safe ? .02f : Mathf.Clamp01((P.transform.position.y - 60) / 120) * .22f + (P.Grounded ? 0 : .25f));
        }
    }
}
