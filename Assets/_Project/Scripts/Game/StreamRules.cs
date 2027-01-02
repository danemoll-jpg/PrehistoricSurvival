using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The rules of the Indohyus chapter. The first day with your mother, who shows you what to eat and where to go when the eagle comes: under the water. From the second day alone, and then the water has a hunter of its own.
    // Eat until you are full grown, go down the stream from trunk to trunk, cross the wide water to others of your kind; a year later it is you who shows it to a calf.
    public sealed class StreamRules : MonoBehaviour
    {
        public static StreamRules I { get; private set; } public const int Grown = 28;
        [System.Serializable] public sealed class Data { public int day = 1, strength, eaten, lives = 1, at, hits, step, dives; public float hour = 8, food = .6f, health = 1, under; public bool seen, done, sniffed, whaleSeen, wide; }
        public sealed class Meal { public int kind; public Vector3 at; public GameObject g; public float gone; }
        public static readonly string[] Names = { "fruit", "fungus", "water plant" }; public static readonly (string name, string what)[] Gifts = { ("Heavy bones", "Your children sink easily, and stay down"), ("A long breath", "Your children can hold their breath for longer"), ("Ears for the water", "Your children can hear where the hunter is under water") };
        public Data D = new Data(); public Grazer mother, calf; public Grazer[] kin; public Eagle eagle; public Ambulo whale; public GameObject[] models; public readonly List<Meal> meals = new List<Meal>();
        public bool Dead { get; private set; } public bool Resting { get; private set; } public bool Ending { get; private set; } public bool Later { get; private set; } public bool Hidden => P && V && V.InHide(P.transform.position + Vector3.up * 2) >= 0; public string Prompt { get; private set; } public string Note { get; private set; } public float NoteT { get; private set; } public string Card { get; private set; } public bool Summary { get; private set; } public float HurtT { get; private set; } public float Black { get; private set; } = 1; public bool Paused { get; private set; } public float Air { get; private set; } = 1; public float Sniffing { get; private set; } public bool Choosing { get; private set; } public int OfferAt { get; private set; } public float Fear { get; private set; }
        public bool Night => Daylight.I.Night; public int Pool => V.PoolAt(P.transform.position); public float Strong => Mathf.Clamp01(D.strength / (float)Grown); public bool WithMother => D.day == 1 && !Later; public bool EagleMay => !WithMother && !Later && !Ending && !whale.Hot && Card == null; /// <summary>Seconds under water with one breath.</summary>
        public float Lungs => Mathf.Lerp(40, 80, D.under / 260); public bool AtKin => (P.Feet - L.kinAt).magnitude < 17;
        Wader P; River V; StreamLand L; string file; float cardT, hurtWait, rumble, restT, hint = 16, splash, warnAir, bite, stepT, callT, below, laterT, soundT; int hints; bool warnedDusk, told, wentUnder; Vector3 tree, bank, deep; Meal weed; readonly Queue<(string s, float t)> reel = new Queue<(string, float)>(); AudioSource aUnder, aDay, aNight, aHeart, aDrip;

        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "stream.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.done) D = new Data { seen = true, sniffed = true }; }
        void Start()
        {
            P = Wader.I; V = River.I; L = StreamLand.I; Daylight.I.hour = D.hour; Daylight.I.day = D.day; Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; int kept = Chapters.Kept; if ((kept & 1 << (int)Trait.Legs) != 0) P.leg = 1.1f; if ((kept & 1 << (int)Trait.Breath) != 0) P.breath = .7f;
            void Add(int k, Vector3 at) { var g = Instantiate(models[k], transform); g.SetActive(true); g.transform.SetPositionAndRotation(at + Vector3.up * (k == 2 ? 0 : .12f), Quaternion.Euler(0, at.x * 37, 0)); if (k == 2) g.transform.localScale *= 1.15f; meals.Add(new Meal { kind = k, at = at, g = g }); } foreach (var f in L.fruit) Add(0, f); foreach (var f in L.fungus) Add(1, f); foreach (var f in L.weed) Add(2, f);
            var h = V.pools[0]; bank = h.hide - h.hideDir * 27; tree = L.fruitTrees.OrderBy(t => (t - bank).sqrMagnitude).First(); var dir = new Vector3(h.at.x, 0, h.at.y) - tree; dir.y = 0; dir.Normalize(); deep = tree; for (float r = 5; r < 150; r += 2) { deep = tree + dir * r; if (V.Depth(deep) > 7) break; } weed = meals.Where(m => m.kind == 2).OrderBy(m => (m.at - deep).sqrMagnitude).First();
            foreach (var k in kin) k.home = L.kinAt; Home(); mother.gameObject.SetActive(WithMother); if (WithMother) { mother.Put(h.hide - h.hideDir * 7 + Vector3.up * -2.4f, Quaternion.LookRotation(-h.hideDir).eulerAngles.y); if (D.step is 1 or 2) D.step = 0; } whale.Restart(P.Feet); whale.hold = WithMother ? 1e9f : Time.time + 12;
            P.Stepped = () => { bool w = V.Depth(P.Feet) > .3f; if (P.Wet) { if (Time.time > soundT) { soundT = Time.time + .5f; Sfx.Play("haul", .16f, .2f); } } else if (w) Sfx.Play("splash", .16f, .2f); else Sfx.Play("hoof_step", P.Running ? .5f : .3f, .14f); if (w && !P.Under) V.Ring(P.Feet, .35f); }; P.Jumped = () => Sfx.Play(P.Wet ? "dart" : "jump", .4f, .1f); P.Landed = () => { if (!P.Wet) Sfx.Play("land", .35f, .1f); };
            P.Dipped = inn => { if (splash <= 0) { splash = .6f; Sfx.Play("splash", .7f, .12f); V.Ring(P.Feet, 1.4f); } }; P.Surfaced = up => { V.Ring(P.Eye, .9f); if (up) { below = 0; if (Air < .85f) Sfx.Play("gulp", .7f, .1f); else Sfx.Play("surface", .35f, .15f); } else { D.dives++; Sfx.Play("dip", .4f, .15f); } };
            var c = P.cam.transform; aUnder = Sfx.Loop("under", c); aDay = Sfx.Loop("stream_day", c); aNight = Sfx.Loop("canopy_night", c); aHeart = Sfx.Loop("heart", c); aDrip = Sfx.Loop("den", c);
            if (!D.seen) { Card = "A FOREST STREAM, 48 MILLION YEARS AGO\nYou are Indohyus: as big as a cat, with hooves, and with bones so heavy that you sink.\nYour mother is awake already. Follow her."; cardT = 9; D.seen = true; } else Say($"Day {D.day}. " + Aim());
        }
        public string Aim() => WithMother ? "Stay close to your mother." : D.strength >= Grown ? "You are full grown. Cross the wide water and find others of your kind." : "Eat until you are full grown. The best fruit lies further down the stream.";
        void Home() { var h = V.pools[D.at]; P.Place(h.hide - Vector3.up * 2.3f, h.hideDir * (WithMother ? -1 : 1)); Air = 1; }
        void Say(string s, float t = 6) { Note = s; NoteT = t; Words.Say(s, t); } public void Tell(string s) => Say(s);
        // ---------------------------------------------------------------- what the hunters do
        public void Circling() { Say("An eagle above the trees! Get under water, or in among the tall ferns."); Pad.Rumble(.2f, .2f); rumble = .3f; }
        public void Diving() { Say("It is coming down! Under water, or jump at the last moment!", 3); P.Shake = .2f; Pad.Rumble(.5f, .3f); rumble = .3f; }
        public void EagleGone(bool passed) { if (!Dead) Say(P.Under ? "It cannot follow you down here. It is leaving." : passed ? "It missed you." : "It has lost sight of you."); }
        public void Hunted(bool dry) { if (!D.whaleSeen) { D.whaleSeen = true; Say(dry ? "Something in the water has heard you: a walking whale. Get away from the bank!" : "A walking whale has heard you! Lie still on the bottom, or get out and away from the bank.", 8); } else Say(dry ? "The whale is coming to the bank. Get away from the water!" : "The whale has heard you. Lie still on the bottom, or get out of the water."); Sfx.Play("protero_voice", .5f); P.Shake = .25f; Pad.Rumble(.4f, .1f); rumble = .3f; }
        public void Drawn(bool dry) { Say(dry ? "It is about to lunge! Away!" : "It opens its jaws! Kick off, to the side!", 2.5f); Pad.Rumble(.6f, .4f); rumble = .4f; }
        public void Escaped(int how) { if (Dead) return; Say(how == 0 ? "You are out of its reach. It slides back into the deep." : how == 1 ? "It cannot get into the trunk." : "You lay still, and it lost you."); }
        public void Hurt(float d, string how, Vector3 from) { if (Dead || hurtWait > 0 || Resting || Ending) return; D.health -= d * Mathf.Lerp(1, .75f, Strong); if (WithMother || Later) D.health = Mathf.Max(D.health, .3f); D.hits++; hurtWait = 1.5f; HurtT = 1; P.Shake = 1; Sfx.Play("hyneria_bite", .7f); Pad.Rumble(.9f, .7f); rumble = .35f; if (D.health <= 0) Die(how); }
        public void Breathe() => Air = 1;
        void Die(string how) { if (Dead) return; D.health = 0; Dead = true; P.Locked = true; Card = $"{how}\nAnother young one goes on from the last hollow trunk.\nIt is as strong as you were: {D.strength} of {Grown}."; cardT = 6; }
        void Again() { Dead = false; D.health = 1; D.food = Mathf.Max(.65f, D.food); D.lives++; P.Locked = false; if (Night) { if (Daylight.I.hour > 12) Daylight.I.day++; Daylight.I.hour = 6.6f; D.day = Mathf.Max(D.day, Daylight.I.day); } Home(); whale.Restart(P.Feet); eagle.Hold(60); if (!WithMother) mother.gameObject.SetActive(false); Save(); }
        public void Save() { if (Dead || Later) return; D.hour = Daylight.I.hour; try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } }
        void OnApplicationQuit() { Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p) Save(); }

        void Update()
        {
            if (Guide.Over(Paused)) return; if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) { Paused = false; Chapters.Open(null); } return; }
            float dt = Time.deltaTime; NoteT -= dt; HurtT -= dt * 1.2f; hurtWait -= dt; splash -= dt; bite -= dt; if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0); Sounds(dt);
            if (Ending) { End(dt); return; } if (Card != null && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) { Card = null; if (Dead) Again(); } Black = Mathf.MoveTowards(Black, Dead && cardT < 5 || Resting && restT > .3f || Later && laterT < 0 ? 1 : 0, dt * .8f); if (Dead) return; if (Resting) { Rest(dt); return; } if (Later) { Year(dt); return; }
            if (Daylight.I.day > D.day) { if (WithMother) { Daylight.I.day = D.day; Daylight.I.hour = 23.9f; } else { D.day = Daylight.I.day; Fresh(); } }
            D.food = Mathf.Max(0, D.food - dt * (P.Running ? 2.2f : P.Speed > 1 ? 1.25f : .8f) / 430f); if (D.food <= 0) Drain(dt / 70f, "You starved."); Breath(dt); if (D.food > .3f && Air > .1f) D.health = Mathf.Min(1, D.health + dt * (Hidden ? .03f : .010f));
            int pool = Pool; if (pool > D.at && V.Depth(P.Feet) > 1) { D.at = pool; Say(pool == 3 ? "The wide water. There are others of your kind on the far side." : "Another pool, with a hollow trunk to rest in."); Sfx.Play("grown", .6f); Save(); }
            foreach (var m in meals) if (m.gone > 0 && (m.gone -= dt) <= 0) { if ((m.at - P.Eye).magnitude < 45) m.gone = 10; else m.g.SetActive(true); }
            Sniffing = Mathf.Max(0, Sniffing - dt); if (Pad.Sniff && Sniffing < 5.2f) { Sniffing = 6; D.sniffed = true; Sfx.Play(P.Under ? "feel" : "sniff", .6f); } Mouth(); if (WithMother) Lesson(dt); else Hints(dt);
            if (AtKin && D.strength >= Grown) Meet();
        }
        void Breath(float dt) { if (P.Under) { below += dt; D.under = Mathf.Min(260, D.under + dt); Air = Mathf.Max(0, Air - dt / Lungs * (P.Running ? 1.6f : P.Frozen ? .7f : 1)); if (Air <= 0) Drain(dt / 12f, "You stayed under too long."); if (Air < .3f && (warnAir -= dt) < 0) { warnAir = 12; Say("You need air. Look up and swim, or push off the bottom."); } } else Air = Mathf.MoveTowards(Air, 1, dt * .6f); }
        void Drain(float d, string how) { if (WithMother || Later) { D.health = Mathf.Max(.2f, D.health - d); HurtT = Mathf.Max(HurtT, .25f); return; } D.health -= d; HurtT = Mathf.Max(HurtT, .25f); if (D.health <= 0) Die(how); }
        void Fresh() { foreach (var m in meals) if (m.gone > 0 && (m.at - P.Eye).magnitude > 12) { m.gone = 0; m.g.SetActive(true); } }
        /// <summary>The first day: out of the trunk, fruit, the eagle, plants on the bottom, home before dark.</summary>
        void Lesson(float dt)
        {
            stepT += dt; float to = (mother.transform.position - P.Feet).magnitude; void Next(int s) { D.step = s; stepT = 0; told = false; hint = 0; } bool Once() { if (told) return false; told = true; return true; } if (to > 24 && D.step < 4 && (callT -= dt) < 0) { callT = 7; Sfx.At("indo_call", mother.transform.position, .7f, 170); }
            switch (D.step)
            {
                case 0: { bool wait = to > 26; Vector3 m = mother.transform.position; float out_ = (new Vector3(m.x, 0, m.z) - new Vector3(bank.x, 0, bank.z)).magnitude; if (Once()) mother.Go(bank, 7); if (stepT < 5) mother.Stay(false); else if (wait) mother.Stay(false); else if (out_ < 5 || stepB) { stepB = true; mother.Go(tree + (bank - tree).normalized * 13, 9); } else mother.Go(bank, 7); if ((m - tree).magnitude < 19) { stepB = false; Next(1); Say($"Fruit has fallen under this tree. {Pad.N("Y", "Q")}: eat", 9); } break; }
                case 1: if (Once()) mother.Stay(true); if (NoteT <= 0 && stepT > 14) { stepT = 0; Say($"Look down at a fruit and press {Pad.N("Y", "Q")}", 5); } if (D.eaten >= 2 && Card == null) Next(2); break;
                case 2:
                    if (Once()) { eagle.Come(); mother.Go(deep, 30); wentUnder = false; Say("An eagle! Run after your mother, into the water, and go down!", 8); Sfx.At("indo_call", mother.transform.position, 1, 200); } if (P.Under) wentUnder = true; if (stepT > 4 && eagle.State == Eagle.S.Away) { if (wentUnder) { Next(3); Say("It is gone. Your heavy bones keep you down here: you walk along the bottom.", 7); } else if (stepT > 12) Next(2); } break;
                case 3: if (Once()) { mother.Go(weed.at + (deep - weed.at).normalized * 3.5f, 9, true); hint = 8; } if ((hint -= dt) < 0) { hint = 12; Say(Air < .5f ? "Come up for air first: look up and swim." : "Tender plants grow on the bottom here. Taste one.", 6); } if (ate2) Next(4); break;
                case 4: if (Once()) { mother.Go(tree + (deep - tree).normalized * 9, 9, true); Say("That is all you need to know. Eat what you like, then rest in the hollow trunk.", 9); } if (Daylight.I.hour > 17.3f || Night) { if (stepB) break; stepB = true; mother.Go(V.pools[0].hide - V.pools[0].hideDir * 7, 9); Say("It is getting dark. Follow your mother to the hollow trunk."); } else Hints(dt); break;
            }
        }
        bool stepB, ate2;
        void Hints(float dt)
        {
            if (Daylight.I.hour > 18 && !warnedDusk && !Night) { warnedDusk = true; Say("It is getting dark. Rest in a hollow trunk."); } if (Daylight.I.hour > 6 && Daylight.I.hour < 7) warnedDusk = false; if (D.strength >= Grown && Pool == 3 && !D.wide) { D.wide = true; Say("Halfway across there is a hollow trunk with air in it.", 7); }
            if (Card != null || NoteT > 0 || (hint -= dt) > 0) return; hint = 24; string a = Pad.N("A", "Space"); switch (hints++)
            {
                case 0: Say($"{a}: jump. Under water: push off the bottom"); break; case 1: Say($"{Pad.N("Left trigger or B", "Ctrl")}: hold still. Under water nothing hears you then"); break; case 2: if (!D.sniffed) Say($"{Pad.N("Right bumper", "R")}: smell for food, hiding places and the way on"); break; case 3: Say("Every dive makes your breath a little longer"); break;
            }
        }
        /// <summary>What is within reach of the mouth, and the place to rest.</summary>
        void Mouth()
        {
            Prompt = null; Vector3 e = P.Eye, f = P.cam.transform.forward; Meal best = null; float bd = 1e9f; foreach (var m in meals) { if (m.gone > 0) continue; Vector3 q = m.at + Vector3.up * (m.kind == 2 ? 1 : .2f) - e; float d = q.magnitude; if (d > 5.4f || q.y > 2) continue; float an = Vector3.Angle(f, q); if (an > 48) continue; float s = d + an * .06f; if (s < bd) { bd = s; best = m; } } Near = best; string y = Pad.N("Y", "Q"), x = Pad.N("X", "E");
            if (best != null) Prompt = $"{y}  Eat the {Names[best.kind]}"; if (Pad.Eat && bite <= 0 && best != null) { bite = .45f; best.gone = 200; best.g.SetActive(false); if (best.kind == 2) ate2 = true; Eat(best.kind == 0 ? .13f : .10f, best.kind == 2 ? "crunch" : "eat"); }
            if (Hidden && Prompt == null) { bool late = Daylight.I.hour > 17.3f || Night || WithMother; if (WithMother && D.step < 4) return; Prompt = $"{x}  Rest here " + (late ? "till morning" : "for a while"); if (Pad.Use) { Resting = true; restT = 0; P.Locked = true; Sfx.Play("curl", .4f); } }
            if (AtKin && D.strength < Grown && Prompt == null) Prompt = $"They let you graze with them. You are not full grown yet ({D.strength} of {Grown})";
        }
        public Meal Near { get; private set; }
        void Eat(float v, string snd) { bool full = D.food > .97f; D.food = Mathf.Min(1, D.food + v); D.eaten++; Sfx.Play(snd, .7f, .1f); if (full && D.strength < Grown) Say("You are full. You grow again once you have worked up an appetite."); else if (D.strength < Grown) { D.strength++; if (D.strength == Grown) { Say(Aim(), 8); Sfx.Play("grown", .8f); } else if (D.strength == Grown / 2) { Say("You are half grown. Bites hurt you less now."); Sfx.Play("grown", .6f); } } }
        void Rest(float dt)
        {
            restT += dt; if (restT < 2.4f) return; Resting = false; P.Locked = false; bool late = Daylight.I.hour > 17.3f || Night || D.day == 1; if (late) { if (Daylight.I.hour > 6.5f) Daylight.I.day = D.day + 1; Daylight.I.hour = 6.6f; } else Daylight.I.hour += 2.5f; bool first = D.day == 1; D.day = Daylight.I.day; D.food = Mathf.Max(.15f, D.food - (late ? .42f : .2f)); D.health = Mathf.Min(1, D.health + (late ? .8f : .35f)); Air = 1; if (late) Fresh(); whale.Restart(P.Feet); eagle.Hold(Random.Range(35, 60)); warnedDusk = false;
            if (first) { mother.gameObject.SetActive(false); whale.hold = Time.time + 12; hint = 20; Card = "DAY 2\nYour mother has gone upstream. From now on you are alone.\nIn the night something big has swum up from the sea. Listen before you go into the water."; cardT = 9; } else if (late) { Card = $"DAY {D.day}\n{Aim()}"; cardT = 5; } else Say(Aim()); Save();
        }
        // ---------------------------------------------------------------- the year after, and the end of the chapter
        void Meet() { Later = true; laterT = -4.5f; P.Locked = true; whale.hold = 1e9f; eagle.Hold(1e9f); Card = "They smell of the same water as you.\nYou stay."; cardT = 4; Sfx.Play("grown", .8f); below = 0; Prompt = null; D.health = 1; }
        void Year(float dt)
        {
            float was = laterT; laterT += dt; Prompt = null; if (laterT < 0) { if (Black > .97f && !calf.gameObject.activeSelf) { Daylight.I.hour = 9; P.Place(L.kinAt, Vector3.back); calf.gameObject.SetActive(true); calf.leads = true; calf.Put(L.kinAt + new Vector3(3.5f, 0, -3), 180); Air = 1; } return; }
            if (was < 0) { P.Locked = false; Card = "ONE YEAR LATER\nThis calf is yours. It follows you wherever you go."; cardT = 5; } Vector3 c = calf.transform.position; float far = (c - P.Feet).magnitude; if (far > 5) calf.Go(P.Feet - P.Fwd * 2.5f + Vector3.Cross(Vector3.up, P.Fwd) * 2, Mathf.Clamp(far * 2.2f, 8, 30)); else calf.Stay(true); Breath(dt); if (P.Under) below += dt; else below = 0;
            if (was < 9 && laterT >= 9) { eagle.Come(); Say("The eagle! Show your calf where to go.", 8); } if (laterT > 20 && NoteT <= 0 && !P.Under) Say("Lead your calf into the water, and go under."); if (laterT > 24 && eagle.State == Eagle.S.Away && !P.Under && (callT -= dt) < 0) { callT = 25; eagle.Come(); } if (laterT > 9 && below > 5 && far < 16) Finish();
        }
        void Finish()
        {
            Ending = true; P.Locked = true; D.done = true; Later = false; Save(); void R(string s, float t) => reel.Enqueue((s, t)); cardT = 0; Card = null;
            R("Your calf has learned it, as you did.", 5); R($"You ate {D.eaten} meals and dived {D.dives} times. {(D.lives == 1 ? "You were never caught." : $"{D.lives - 1} young ones were lost on the way.")}", 5.5f); R("Your kind went into the water to hide.\nSome found food there, and stayed a little longer each time.", 6.5f); R("Legs became paddles. Nostrils moved to the top of the head.\nAnd one day none of them came back to land.", 7);
        }
        void End(float dt)
        {
            Black = Mathf.MoveTowards(Black, 1, dt * .35f); Prompt = null; if (Black < .9f) return; if ((cardT = Words.Reel(Card, cardT, dt)) > 0) return; if (reel.Count > 0) { var (s, t) = reel.Dequeue(); Card = s; cardT = t; return; }
            if (!Summary) { Card = null; if (!Choosing) { Choosing = true; OfferAt = 0; } int d = Pad.Pick + Pad.Flick; if (d != 0) { OfferAt = (OfferAt + (d > 0 ? 1 : -1) + Gifts.Length) % Gifts.Length; Sfx.Play("pickup", .4f); } if (Pad.Use || Pad.Jump) { Chapters.KeepSea(OfferAt); Choosing = false; Summary = true; Sfx.Play("grown", .8f); Card = $"END OF THE INDOHYUS CHAPTER\n \nPassed on to the animals of the sea: {Gifts[OfferAt].name.ToLower()}.\n \nIndohyus was found in Kashmir. Its ear bones are like a whale's, and its heavy bones are those of a wader.\nThat it fled into the water is what its discoverers think; a small deer of Africa does so today.\nThe walking whale Ambulocetus lived at about the same time, a few hundred kilometres away.\nThat they met, the eagle, and the mother's lessons are liberties.\n \n{Pad.N("A", "Space")}   Back to the chapters"; } return; }
            if (Pad.Jump) Chapters.Open(null);
        }
        void Sounds(float dt)
        {
            float fear = Mathf.Max(eagle.Fear, whale.Here ? whale.Hot ? 1 : whale.Alert > .3f ? whale.Alert * .8f : 0 : 0); Fear = Mathf.MoveTowards(Fear, Dead || Ending ? 0 : fear, dt * 1.2f); bool u = P.Under; float n = Night ? 1 : 0, off = Ending ? .3f : 1; void V2(AudioSource a, float v, float k = 1.6f) => a.volume = Mathf.MoveTowards(a.volume, v * off, dt * k); V2(aUnder, u ? .55f : 0, 4); V2(aDay, (u ? .04f : .5f) * (1 - n), 4); V2(aNight, (u ? .03f : .45f) * n, 3); V2(aHeart, Mathf.Max(Fear * .7f, D.health < .35f ? .6f : 0, Air < .25f && u ? .7f : 0)); V2(aDrip, Hidden ? .2f : 0);
        }
    }
}
