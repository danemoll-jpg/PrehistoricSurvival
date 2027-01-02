using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Prehistoric
{
    // The rules: hunger, wounds, what is in your cheeks, the store in the hollow, days and nights. Saves by itself.
    public sealed partial class Survival : MonoBehaviour
    {
        public static Survival I { get; private set; }
        public static readonly string[] Names = { "Ginkgo seed", "Cone", "Laurel fruit", "Beetle", "Grub" }; static readonly float[] Fill = { .20f, .15f, .13f, .17f, .24f }; static readonly bool[] Keeps = { true, true, false, false, false };
        [System.Serializable] public sealed class Data { public int day = 1, stored, best; public float hour = 7.1f, food = .72f, health = 1; public bool seen, sniffed; public int gathered, lives = 1, raidDay = 2, young, fed, fedToday, generation = 1, traits, buried, morning, survivors, line = 1, plan; /* 2: eight days; saves from the time of twelve days have 0 */ public bool ended, offer; /* the first day the rival may come again */ }
        public Data D = new Data(); public readonly List<Food> Mouth = new List<Food>(); public bool Dead { get; private set; } public bool Asleep { get; private set; } public string Prompt { get; private set; } public string Note { get; private set; } public float NoteT { get; private set; } public float HurtT { get; private set; } public float Black { get; private set; } public string Card { get; private set; }
        public Raptor raptor; public Snake snake; public Giant rex, trike; public Giant[] herd; public Thief thief; public Bird bird; public Material pileMat; public Light glow; WorldInfo W; Climber P; sealed class Bit { public GameObject g; public Food k; public int spot; public float bounce; } readonly List<Bit> bits = new List<Bit>(); readonly List<GameObject> pile = new List<GameObject>(); Bit near; float giantT = 24, cardT, hurtWait, chew, sleepT; bool warnedDusk; string file; public bool Paused { get; private set; } float rainT = 200, rainWant;
        AudioSource aForest, aNight, aRain, aDen, aHeart, aWind;
        public bool Safe => W.InDen(P.transform.position); public int Need => Tonight(D.day); public bool Hungry => D.food < .25f;

        /// <summary>A save from the time when the chapter had twelve days: the same season in the shorter one.</summary>
        public static void Eight(Data D) { if (D.plan != 0) return; D.plan = 2; if (D.day <= 1) return; D.day = D.morning = D.day >= 12 ? LastDay : D.day >= 10 ? BurrowDay : (D.day - 1) / 3 * SeasonDays + Mathf.Min((D.day - 1) % 3, 1) + 1; D.raidDay = D.day + 1; }
        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "save.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.morning == 0) D.morning = D.day; Eight(D); if (D.day > LastDay) D.day = LastDay; }
        void Start()
        {
            W = WorldInfo.I; P = Climber.I; Daylight.I.hour = D.hour; Daylight.I.day = D.day; P.Place(W.den + new Vector3(-1.6f, .3f, -3.6f), new Vector3(.35f, 0, 1)); Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked;
            P.Stepped = s => Sfx.Play(P.Ground == "litter" ? "step_litter" : P.Ground == "nest" ? "step_nest" : "step_bark", (P.Running ? .5f : .28f) * (P.Ground == "litter" ? 1.2f : 1), .15f); P.Jumped = () => Sfx.Play("jump", .4f); P.Landed = h => { Sfx.Play("land", Mathf.Clamp01(.2f + h / 90)); if (h > (P.grip ? 78 : 66)) Hurt((h - (P.grip ? 78 : 66)) * .012f, "You died from the fall.", Vector3.up); };
            var c = P.cam.transform; aForest = Sfx.Loop("forest_day", c); aNight = Sfx.Loop("forest_night", c); aRain = Sfx.Loop("rain", c); aDen = Sfx.Loop("den", c); aHeart = Sfx.Loop("heart", c); aWind = Sfx.Loop("wind", c); Grow(); Pile(); Traited(); if (D.offer) MakeOffer(); if (D.ended) { D.ended = false; Finish(true); return; } if (!D.seen) { Card = "MONTANA, 66 MILLION YEARS AGO\nYou are Cimolodon, small enough to fit in a hand.\nFill the store before dark. Stay off the ground when you can.\nIn eight days your family has to get through autumn and winter."; cardT = 9; D.seen = true; } else Say($"Day {D.day} of {LastDay}. {Goal}."); Black = 1;
        }
        public void TestStore(int n) { D.stored = n; Pile(); } public void TestRain(bool on = true) { rainWant = on ? .9f : 0; rainT = 100; }
        /// <summary>Food still out there, for the sense of smell.</summary>
        public int Bits => bits.Count; public bool BitAt(int i, out Food k, out Vector3 p) { var b = bits[i]; k = b.k; p = b.g ? b.g.transform.position : Vector3.zero; return b.g; } public static bool KeepsWell(Food k) => Keeps[(int)k];
        public float Sniffing { get; private set; } float smellHint = 5;
        void Smell(float dt) { Sniffing = Mathf.Max(0, Sniffing - dt); if (Pad.Sniff && Sniffing < 5.2f) { Sniffing = 6; D.sniffed = true; Sfx.Play("sniff", .7f); } if (!D.sniffed && !Safe && Card == null && NoteT <= 0 && (smellHint -= dt) < 0) { smellHint = 40; Say($"{Pad.N("Right bumper", "R")}: sniff the air for food"); } }
        void Say(string s) { Note = s; NoteT = 6; Words.Say(s, 6); }
        public void Tell(string s) => Say(s);
        /// <summary>One item out of the store, if there is one.</summary>
        public bool Steal() { if (D.stored <= 0) return false; D.stored--; Pile(); return true; }
        public void Hunted() { Say("It has seen you. Climb!"); }
        public void Thump(float k) { if (k > .15f) Pad.Rumble(k, 0); rumble = .16f; } float rumble;
        void Grow()
        {
            foreach (var b in bits) if (b.g) Destroy(b.g); bits.Clear(); near = null; var r = new System.Random(D.day * 77 + 5); var share = Share[(int)Now];
            for (int i = 0; i < W.spots.Length; i++) { var s = W.spots[i]; if (r.NextDouble() > share[(int)s.kind]) continue; var g = Instantiate(W.foodModels[(int)s.kind], transform); g.SetActive(true); g.transform.SetPositionAndRotation(s.pos, Quaternion.FromToRotation(Vector3.up, s.normal) * Quaternion.Euler(0, r.Next(360), 0)); g.transform.localScale *= .9f + .35f * (float)r.NextDouble(); bits.Add(new Bit { g = g, k = s.kind, spot = i }); }
        }
        void Pile()
        {   // what is in the store, really lying there
            foreach (var g in pile) Destroy(g); pile.Clear(); var r = new System.Random(9); Vector3 c = W.den + new Vector3(3.3f, 0, 2.6f);
            for (int i = 0; i < Mathf.Min(D.stored, 40); i++) { int lay = i < 16 ? 0 : i < 30 ? 1 : 2; float a = i * 2.4f, d = (lay == 0 ? .28f * Mathf.Sqrt(i + .5f) : lay == 1 ? .24f * Mathf.Sqrt(i - 15.5f) : .16f * Mathf.Sqrt(i - 29.5f)); Vector3 p = c + new Vector3(Mathf.Cos(a) * d, 2.5f, Mathf.Sin(a) * d); if (Physics.Raycast(p, Vector3.down, out var h, 6, ~(1 << 2), QueryTriggerInteraction.Ignore)) p = h.point + Vector3.up * (.02f + lay * .27f); var g = Instantiate(W.foodModels[i % 3 == 2 ? 1 : 0], transform); g.SetActive(true); g.transform.SetPositionAndRotation(p, Quaternion.Euler(r.Next(-35, 35), r.Next(360), r.Next(-35, 35))); foreach (var q in g.GetComponentsInChildren<Renderer>()) q.material.SetFloat("_Vis", .14f); pile.Add(g); }
        }
        public void Hurt(float d, string how, Vector3 from)
        {
            if (Dead || hurtWait > 0 || Asleep || Epilogue) return; if (Has(Trait.Fur)) d *= .7f; D.health -= d; hurtWait = 1.1f; HurtT = 1; P.Shake = .9f; Sfx.Play("squeal", .8f); Pad.Rumble(.7f, .7f); rumble = .3f; if (Mouth.Count > 0 && d > .3f) { Mouth.RemoveAt(Mouth.Count - 1); }
            if (D.health <= 0) { Dead = true; P.Locked = true; D.best = Mathf.Max(D.best, D.day); Card = $"{how}\nYou lived to see day {D.day}.\nAnother of your family wakes. Your store is safe: " + (D.stored == 0 ? "nothing in it yet." : D.stored + " in it."); cardT = 6.5f; }
        }
        /// <summary>The heat of the last day.</summary>
        public void Burn() { if (Dead) return; Dead = true; P.Locked = true; Card = "The heat reached you before the burrow did.\nTry that day again."; cardT = 6; Sfx.Play("squeal", .8f); }
        void NewLife() { if (impact.Running) { impact.Retry(); Dead = false; D.health = 1; Mouth.Clear(); Pile(); P.Locked = false; P.Place(W.den + new Vector3(-1.6f, .3f, -3.6f), new Vector3(.35f, 0, 1)); Say("You are back to just before it happened. The food you buried is safe."); return; } Dead = false; D.health = 1; D.food = Mathf.Max(.7f, D.food); D.lives++; warnedDusk = false; giantT = 40; Mouth.Clear(); Pile(); raptor.Restart(); thief.Gone(); bird.Hold(90); P.Locked = false; P.Place(W.den + new Vector3(-1.6f, .3f, -3.6f), new Vector3(.35f, 0, 1)); Daylight.I.hour = 6.9f; Grow(); Save(); }
        void Save() { if (impact && impact.Running || Dead) return; D.hour = Daylight.I.hour; if (D.ended) D.day = LastDay; else D.day = D.morning; try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } }
        void OnApplicationQuit() { if (!Dead) Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p && !Dead) Save(); }

        void Update()
        {
            if (Guide.Over(Paused)) return; if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) Chapters.Open(null); return; }
            Daylight.I.minutesPerDay = impact.Running ? 14 : 10; float dt = Time.deltaTime, h = Daylight.I.hour; NoteT -= dt; HurtT -= dt * 1.2f; hurtWait -= dt; if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0);
            if (!Epilogue && Card != null && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) { Card = null; if (Dead) NewLife(); } if (!Epilogue) Black = Mathf.MoveTowards(Black, Dead && cardT < 5.6f || Asleep && sleepT > .4f ? 1 : 0, dt * .8f); if (Reel(dt)) return; if (Asleep) { Sleep(dt); return; } if (Choosing) { Choose3(); Sounds(dt); return; } if (Dead) { Sounds(dt); return; } h = Daylight.I.hour;
            if (D.day == LastDay && h >= Impact.Hour && h < 20 && !impact.Running && !D.ended) impact.Begin(); if (!Asleep && Daylight.I.day > D.morning && h >= 6.5f) Morning(false); bool cold = Now == Season.Winter && !Safe && !Has(Trait.Fur);
            float effort = P.Running ? 2.6f : P.Speed > 1 ? 1.4f : 1; D.food = Mathf.Max(0, D.food - dt * effort * (cold ? 1.6f : 1) / 420f); if (D.food <= 0) { D.health -= dt / 70f; if (D.health <= 0) { D.health = .001f; Hurt(1, "You starved.", Vector3.up); } } else if (D.food > .35f && !cold && !(impact.Running && impact.T > 95)) D.health = Mathf.Min(1, D.health + dt * (Safe ? .02f : .006f));
            if (chew > 0) chew -= dt; Smell(dt); Reach(); if (h > 18 && !warnedDusk) { warnedDusk = true; Say(D.stored < Need ? $"It is getting dark. The store has {D.stored} of {Need}." : "It is getting dark. Go home and sleep."); } if (!impact.Running) { Weather(dt); Visitors(dt); } Sounds(dt);
        }
        void Reach()
        {
            Prompt = null; Bit best = null; float bd = 1e9f; Vector3 e = P.Eye, f = P.cam.transform.forward; foreach (var b in bits) { if (!b.g) continue; Vector3 d = b.g.transform.position - e; float m = d.magnitude; if (m > 3.4f) continue; float a = m + Vector3.Angle(f, d) * .03f; if (a < bd) { bd = a; best = b; } }
            if (thief.CanBite) { if (near != null) { Glow(near, 0); near = null; } Prompt = $"{Pad.N("X", "E")}  Bite the Didelphodon"; if (Pad.Use) thief.Bitten(); return; }
            if (best != near) { Glow(near, 0); near = best; Glow(near, 1); } string use = Pad.N("X", "E"), eat = Pad.N("Y", "Q"); bool usePressed = Pad.Use, eatPressed = Pad.Eat, hungry = D.food < .97f; Choose();
            string fam = null; bool below = Burrow && W.InLog(P.transform.position) && (impact.Running || Mouth.Exists(q => Keeps[(int)q])); if (below) { Glow(near, 0); if (Family(ref usePressed, eatPressed, use)) return; Glow(near, 1); Prompt = null; }
            if (near != null && !(chosenOf > 0 && hungry))
            {   // straight off the branch: take it along, or eat it on the spot
                string name = Names[(int)near.k].ToLower(); bool room = Mouth.Count < Cheeks; Prompt = room ? $"{use}  Take the {name}" + (hungry ? $"      {eat}  Eat it" : "") : hungry ? $"{eat}  Eat the {name}      Cheeks full" : Safe ? null : "Cheeks full. Take it home";
                if (room && usePressed) { Mouth.Add(near.k); Off(); D.gathered++; Sfx.Play("pickup", .7f); if (Mouth.Count == Cheeks) Say("Your cheeks are full. Take it home."); } else if (hungry && eatPressed && chew <= 0) { var k = near.k; Off(); Swallow(k); } return;
            }
            if (!below && Family(ref usePressed, eatPressed, use)) return; fam = Prompt; if (Safe)
            {
                int keep = Mouth.FindAll(k => Keeps[(int)k]).Count; if (Mouth.Count > 0 && Time.time - tookAt > 5 && !impact.Running) { Prompt = keep > 0 ? $"{use}  Put {Count(keep)} in the store" : fam ?? (D.young > 0 && D.fedToday < FeedADay ? "Fruit and insects will not keep. Eat them, or feed the young" : "Fruit and insects will not keep. Eat them"); if (usePressed && keep > 0) { Mouth.RemoveAll(k => Keeps[(int)k]); D.stored += keep; Pile(); Sfx.Play("store", .8f); Say(D.stored >= Need ? $"The store has {D.stored}. That is enough for tonight." : $"The store has {D.stored} of the {Need} you want before dark."); Save(); } }
                else if (Mouth.Count == 0 && !impact.Running && (Daylight.I.hour > 17.6f || Daylight.I.Night || EnoughToday || SleepsToSpring)) { Prompt = SleepsToSpring ? $"{use}  Curl up and sleep until spring" : Daylight.I.hour > 17.6f || Daylight.I.Night ? $"{use}  Curl up and sleep till dawn" : $"{use}  Enough for today. Sleep till tomorrow"; if (usePressed) { Asleep = true; sleepT = 0; P.Locked = true; Sfx.Play("curl", .6f); } }
            }
            Choose(); if (!hungry || chew > 0 || (Mouth.Count == 0 && !(Safe && D.stored > 0))) return; string what = Mouth.Count > 0 ? "the " + Names[(int)Mouth[Next]].ToLower() : "from the store"; if (D.food < .9f || Mouth.Count > 0) Prompt = (Prompt == null ? "" : Prompt + "      ") + $"{eat}  Eat {what}";
            if (eatPressed) { if (Mouth.Count > 0) { var k = Mouth[Next]; Mouth.RemoveAt(Next); Swallow(k); } else { D.stored--; Pile(); Swallow(Food.GinkgoSeed); } }
        }
        /// <summary>Which of the things in your cheeks is eaten next: what will not keep goes first, unless you choose another.</summary>
        public int Next { get; private set; } int chosenOf = -1;
        void Choose() { int d = Pad.Pick; if (Mouth.Count == 0) { Next = 0; chosenOf = -1; return; } if (d != 0) { Next = (Next + d + Mouth.Count) % Mouth.Count; chosenOf = Mouth.Count; } else if (chosenOf != Mouth.Count) { chosenOf = -1; int i = Mouth.FindIndex(k => !Keeps[(int)k]); Next = i < 0 ? 0 : i; } }
        void Off() { Destroy(near.g); bits.Remove(near); near = null; }
        void Swallow(Food k) { D.food = Mathf.Min(1, D.food + Fill[(int)k] * (Has(Trait.Belly) ? 1.35f : 1)); chew = 1.4f; Sfx.Play("eat", .8f); var pw = FindAnyObjectByType<Paws>(); if (pw) pw.EatNow(); }
        static string Count(int n) => n == 1 ? "it" : "all " + n; static void Glow(Bit b, float v) { if (b != null && b.g) foreach (var r in b.g.GetComponentsInChildren<Renderer>()) r.material.SetFloat("_Glow", v); }
        void Sleep(float dt)
        {
            sleepT += dt; if (sleepT < 2.6f) return; Asleep = false; P.Locked = false; bool wrapped = Daylight.I.hour > 6.4f, spring = SleepsToSpring; Daylight.I.hour = 6.5f; if (spring) { D.stored -= UntilSpring - Tonight(WinterEnd); D.day = WinterEnd; Daylight.I.day = WinterEnd + 1; if (D.young > 0) D.fed = Mathf.Max(D.fed, GrownAt); } else if (wrapped) Daylight.I.day = D.day + 1; Morning(true);
        }
        void Weather(float dt) { rainT -= dt; if (rainT < 0) { rainWant = rainWant > 0 ? 0 : Random.Range(.6f, 1); rainT = rainWant > 0 ? Random.Range(60, 120) : Random.Range(240, 480); if (rainWant > 0) Say("Rain. It covers your sound and your scent."); } Daylight.I.rain = Mathf.MoveTowards(Daylight.I.rain, rainWant, dt / 14); }
        void Visitors(float dt) { if (Safe && D.day == 1 && D.gathered == 0) return; giantT -= dt; if (giantT < 0 && !rex.Walking && !trike.Walking && !herd[0].Walking) { int r = visits++ % 3; if (r == 1) foreach (var g in herd) g.Go(150); else (r == 0 ? rex : trike).Go(visits == 1 ? 260 : 60); giantT = Random.Range(120, 210); } } int visits;
        void Sounds(float dt)
        {
            float quietNow = impact.Running || Epilogue ? 0 : Now == Season.Winter ? .3f : 1; float n = Mathf.Clamp01(Daylight.I.Night ? 1 : Daylight.I.hour > 18.4f ? (Daylight.I.hour - 18.4f) / 1.5f : 0), din = Safe ? .32f : 1, r = Daylight.I.rain, fear = Mathf.Max(raptor.Alert > .3f ? raptor.Alert : 0, snake && snake.State == "warn" ? .8f : 0, bird.Fear, thief.Here && (thief.Head - P.Eye).magnitude < 22 ? .7f : 0, D.health < .35f ? .6f : 0); void V(AudioSource a, float v) => a.volume = Mathf.MoveTowards(a.volume, v, dt * .7f);
            V(aForest, quietNow * (1 - n) * .5f * din * (1 - r * .6f)); V(aNight, quietNow * n * .45f * din); V(aRain, r * .7f * din); V(aDen, Safe ? .3f : 0); V(aHeart, fear * .75f); V(aWind, Safe ? .02f : Mathf.Clamp01((P.transform.position.y - 60) / 120) * .22f + (P.Grounded ? 0 : .25f) + (Now == Season.Winter && !Safe ? .25f : 0));
        }
    }
}
