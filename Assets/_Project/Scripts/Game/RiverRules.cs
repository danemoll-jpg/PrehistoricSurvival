using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Prehistoric
{
    // The rules of the river chapter: hunger, breath, skin, growing strong, a river that falls day by day, and the way over land to the water that lasts.
    public sealed class RiverRules : MonoBehaviour
    {
        public static RiverRules I { get; private set; } public const int Grown = 24; public const float Eggs = 7;
        [System.Serializable] public sealed class Data { public int day = 1, strength, eaten, crossed, lives = 1, at = 0, land, hits; public float hour = 7, food = .7f, health = 1; public bool seen, done, sniffed, walked; }
        public Data D = new Data(); public BigFish[] hunters; public Shoal[] shoals; public Crawler[] crawlers; public Light[] hideLights;
        public bool Dead { get; private set; } public bool Resting { get; private set; } public bool Ending { get; private set; } public bool Hidden => P && V && V.InHide(P.transform.position) >= 0; public string Prompt { get; private set; } public string Note { get; private set; } public float NoteT { get; private set; } public string Card { get; private set; } public bool Summary { get; private set; } public float HurtT { get; private set; } public float Black { get; private set; } = 1; public bool Paused { get; private set; } public float Air { get; private set; } = 1; public float Skin { get; private set; } = 1; public float Sniffing { get; private set; } public bool Choosing { get; private set; } public int OfferAt { get; private set; } public float Laying { get; private set; }
        /// <summary>Days since the first morning, with fractions.</summary>
        public float Time01 => D.day - 1 + Mathf.Clamp01((Daylight.I.hour - 6.5f + (Daylight.I.hour < 5.6f ? 24 : 0)) / 24f); public bool Night => Daylight.I.Night; public int Pool => V.PoolAt(P.transform.position); public float Strong => Mathf.Clamp01(D.strength / (float)Grown); public bool AtNest => (P.transform.position - V.nest).magnitude < 9;
        public static readonly (Trait t, string name, string what)[] Gifts = { (Trait.Legs, "Strong shoulders", "Every animal after you jumps further"), (Trait.Breath, "Lungs", "Every animal after you runs for longer"), (Trait.Grip, "A wrist that bends", "Every animal after you climbs better") };
        Swimmer P; River V; string file; float cardT, hurtWait, rumble, restT, hint = 14, gulp, splash, warnAir, warnSkin; int hints; bool warnedDusk, saidClosed, saidThin; Crawler near; readonly Queue<(string s, float t)> reel = new Queue<(string, float)>(); AudioSource aUnder, aRiver, aNight, aHeart, aDrip; float moanT = 40;

        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "river.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.done) D = new Data { seen = true, sniffed = true, walked = true }; }
        void Start()
        {
            P = Swimmer.I; V = River.I; Daylight.I.hour = D.hour; Daylight.I.day = D.day; V.level = River.LevelAt(Time01); V.Apply(); Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; Home(); P.strength = Strong; var c = P.cam.transform;
            P.Stepped = () => { Sfx.Play("haul", .5f, .15f); D.walked = true; }; P.Splashed = () => { if (splash <= 0) { splash = .6f; Sfx.Play("splash", .6f, .12f); V.Ring(P.transform.position, 1.4f); } }; P.Darted = () => Sfx.Play("dart", .6f, .1f); P.Surfaced = up => { V.Ring(P.Eye, .9f); if (up) { if (Air < .9f) Sfx.Play("gulp", .75f, .1f); else Sfx.Play("surface", .35f, .15f); } else Sfx.Play("dip", .35f, .15f); };
            aUnder = Sfx.Loop("under", c); aRiver = Sfx.Loop("river", c); aNight = Sfx.Loop("river_night", c); aHeart = Sfx.Loop("heart", c); aDrip = Sfx.Loop("den", c); if (!D.seen) { Card = "A RIVER, 375 MILLION YEARS AGO\nYou are Tiktaalik, a young fish with a neck, and fins strong enough to stand on.\nEat and grow strong. The dry season has begun, and the water is falling."; cardT = 10; D.seen = true; } else Say($"Day {D.day}. " + Aim());
        }
        public string Aim() => D.strength >= Grown ? "You are full grown. Find the lake, and lay your eggs in its shallows." : Pool == 2 ? "This lake will last. Eat until you are full grown." : "Eat, and grow strong enough for the walk to deeper water.";
        void Home() { var h = V.pools[D.at]; bool dry = V.level < h.hide.y + 1.5f; P.Place(dry ? new Vector3(h.at.x, V.level - 1.5f, h.at.y) : h.hide, h.hideDir); Air = Skin = 1; }
        void Say(string s) { Note = s; NoteT = 6; Words.Say(s, 6); } public void Tell(string s) => Say(s);
        public void Hunted(BigFish b) { Say("It has felt you. Get to the shallows, or lie still on the bottom."); Sfx.Play("hyneria_near", .8f); P.Shake = .25f; Pad.Rumble(.4f, .1f); rumble = .3f; }
        public void Escaped(int how) { if (Dead) return; Say(how == 0 ? "Too shallow for it. It turns away." : how == 1 ? "It cannot reach you here." : "You lay still, and it lost you."); }
        public void Hurt(float d, string how, Vector3 from)
        {
            if (Dead || hurtWait > 0 || Resting || Ending) return; D.health -= d * Mathf.Lerp(1, .72f, Strong); D.hits++; hurtWait = 1.5f; HurtT = 1; P.Shake = 1; Sfx.Play("hyneria_bite", .9f); Pad.Rumble(.9f, .7f); rumble = .35f; if (D.health <= 0) Die(how);
        }
        /// <summary>For checks: full lungs.</summary>
        public void Breathe() => Air = 1;
        void Die(string how) { if (Dead) return; D.health = 0; Dead = true; P.Locked = true; Card = $"{how}\nAnother young one of the same brood goes on from the last hiding place.\nIt is as strong as you were: {D.strength} of {Grown}."; cardT = 6; }
        void Again() { Dead = false; D.health = 1; D.food = Mathf.Max(.65f, D.food); D.lives++; P.Locked = false; if (Night) { Daylight.I.hour = 6.6f; if (Daylight.I.day == D.day) { } } Home(); foreach (var h in hunters) h.Restart(P.transform.position); Save(); }
        public void Save() { if (Dead) return; D.hour = Daylight.I.hour; try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } }
        void OnApplicationQuit() { Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p) Save(); }

        void Update()
        {
            if (Guide.Over(Paused)) return; if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) { Paused = false; Chapters.Open(null); } return; }
            float dt = Time.deltaTime; NoteT -= dt; HurtT -= dt * 1.2f; hurtWait -= dt; splash -= dt; gulp -= dt; if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0); Sounds(dt); D.day = Mathf.Max(D.day, Daylight.I.day);
            if (Ending) { End(dt); return; } if (Card != null && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) { Card = null; if (Dead) Again(); } Black = Mathf.MoveTowards(Black, Dead && cardT < 5 || Resting && restT > .3f ? 1 : 0, dt * .8f); if (Dead) return; if (Resting) { Rest(dt); return; }
            D.food = Mathf.Max(0, D.food - dt * (P.Running ? 2.3f : P.Speed > 1 ? 1.3f : .8f) / 430f); if (D.food <= 0) Drain(dt / 70f, "You starved."); 
            // breath: this warm, still water holds little air, so it must come up and gulp
            bool under = P.Under; if (under && !Hidden) { Air = Mathf.Max(0, Air - dt / (P.Running || P.Dart > 0 ? 34f : P.Still ? 105f : 62f)); if (Air <= 0) Drain(dt / 14f, "You ran out of air."); if (Air < .3f && (warnAir -= dt) < 0) { warnAir = 12; Say("You need air. Come up and gulp."); } } else if (!under) Air = Mathf.MoveTowards(Air, 1, dt * .8f);
            bool wet = !P.OnLand || V.InWallow(P.transform.position) || V.Depth(P.transform.position) > .35f; float sun = Night ? .45f : Mathf.Lerp(.75f, 1.1f, Mathf.InverseLerp(7, 12, Daylight.I.hour)); Skin = Mathf.Clamp01(Skin + dt * (wet ? .55f : -sun / Mathf.Lerp(30, 72, Strong))); if (Skin <= 0) Drain(dt / 16f, "You dried out in the sun."); if (Skin < .35f && !wet && (warnSkin -= dt) < 0) { warnSkin = 10; Say("Your skin is drying out. Find water, or a wet hollow."); }
            if (D.food > .3f && Air > .1f && Skin > .1f) D.health = Mathf.Min(1, D.health + dt * (Hidden ? .03f : .009f)); if (P.OnLand) D.land = Mathf.Max(D.land, 1); int pool = Pool; if (pool > D.at && !P.OnLand && V.Depth(P.transform.position) > 1.5f) { D.at = pool; D.crossed = pool; Say(pool == 1 ? "New water. Smaller, but full of fish." : "The lake. This water will last."); Sfx.Play("grown", .7f); Save(); }
            Sniffing = Mathf.Max(0, Sniffing - dt); if (Pad.Sniff && Sniffing < 5.2f) { Sniffing = 6; D.sniffed = true; Sfx.Play("feel", .6f); } P.strength = Strong; Mouth(dt); Hints(dt);
        }
        void Drain(float d, string how) { D.health -= d; HurtT = Mathf.Max(HurtT, .25f); if (D.health <= 0) Die(how); }
        void Hints(float dt)
        {
            if (Daylight.I.hour > 18 && !warnedDusk && !Night) { warnedDusk = true; Say("It is getting dark. Rest in a hollow log."); } if (Daylight.I.hour > 6 && Daylight.I.hour < 7) warnedDusk = false;
            if (!saidClosed && V.level < -2.9f && D.at == 0) { saidClosed = true; Say("The way to the next pool has fallen dry. You can still walk it."); } if (!saidThin && V.level < -7.6f && D.at < 2) { saidThin = true; Say("This pool is shrinking. The lake is over land, towards the sunrise."); }
            if (Card != null || NoteT > 0 || (hint -= dt) > 0) return; hint = 22; string a = Pad.N("A", "Space"), y = Pad.N("Y", "Q"); switch (hints++)
            {
                case 0: Say($"{y}: snap at a fish. They flee from fast movement, so drift in close first"); break; case 1: Say($"{a}: dart, in the water and on land"); break; case 2: Say($"{Pad.N("Left trigger or B", "Ctrl")}: sink and lie still. A big fish feels only what moves"); break; case 3: if (!D.sniffed) Say($"{Pad.N("Right bumper", "R")}: feel the water for fish, food and the way on"); break; case 4: if (!D.walked) Say("Swim up on to the mud and keep pushing: your fins will carry you"); break;
            }
        }
        /// <summary>What is within reach of the jaws; the prompt; hiding places; the eggs.</summary>
        void Mouth(float dt)
        {
            Prompt = null; string y = Pad.N("Y", "Q"), x = Pad.N("X", "E"); Vector3 e = P.Eye, f = P.cam.transform.forward; bool snap = Pad.Eat; Shoal sh = null; int k = -1; float bd = 1e9f; if (!P.OnLand) foreach (var s in shoals) if (s.Near(e, f, 4.4f, 42, out int i, out float d) && d < bd) { sh = s; k = i; bd = d; }
            Crawler best = null; float cd = 3.6f; foreach (var c in crawlers) { if (c.gone > 0) continue; Vector3 q = c.transform.position - e; float m = q.magnitude; if (m < cd && Vector3.Angle(f, q) < 60) { cd = m; best = c; } } if (best != near) { if (near) near.Lit(0); near = best; if (near) near.Lit(1); }
            if (near) Prompt = $"{y}  Eat the {(near.worm ? "worm" : "millipede")}"; else if (sh) Prompt = $"{y}  Snap!";
            if (snap && P.Bite <= .2f) { P.Snap(); if (near) { bool w = near.worm; near.Eaten(); near = null; Eat(w ? .10f : .15f, "crunch"); } else if (sh && bd < 4.4f) { sh.Take(k); Eat(.12f, "snap_fish"); V.Ring(e, .5f); } else Sfx.Play("snap", .5f, .1f); }
            if (AtNest && !P.OnLand)
            {
                if (D.strength < Grown) { Prompt ??= $"Quiet, warm shallows: a good place for eggs. You are not full grown yet ({D.strength} of {Grown})"; }
                else { Prompt = Laying > 0 ? "Laying your eggs" : $"Hold {x}  Lay your eggs"; bool held = Pad.UseHeld; Laying = Mathf.Clamp(Laying + (held ? dt : -dt * 2), 0, Eggs); if (held && Laying < dt * 1.5f) Sfx.Play("eggs", .7f); if (Laying >= Eggs) Finish(); return; }
            }
            Laying = 0; if (Hidden) { if (Prompt == null) { bool late = Daylight.I.hour > 17.5f || Night; Prompt = $"{x}  Rest here " + (late ? "till morning" : "for a while"); if (Pad.Use) { Resting = true; restT = 0; P.Locked = true; Sfx.Play("curl", .4f); } } }
        }
        void Eat(float v, string snd) { bool full = D.food > .97f; D.food = Mathf.Min(1, D.food + v); D.eaten++; Sfx.Play(snd, .8f, .1f); if (full && D.strength < Grown) Say("You are full. You grow again once you have worked up an appetite."); else if (D.strength < Grown) { D.strength++; if (D.strength == Grown) { Say(D.at == 2 ? "You are full grown. Lay your eggs in the quiet shallows." : "You are full grown. Your fins could carry you to the lake now."); Sfx.Play("grown", .8f); } else if (D.strength == Grown / 2) { Say("You feel your fins grow stronger. You can walk further now."); Sfx.Play("grown", .6f); } } Pad.Rumble(.2f, .3f); rumble = .1f; }
        void Rest(float dt)
        {
            restT += dt; if (restT < 2.4f) return; Resting = false; P.Locked = false; bool late = Daylight.I.hour > 17.5f || Night; if (late) { if (Daylight.I.hour > 12) Daylight.I.day++; Daylight.I.hour = 6.5f; } else Daylight.I.hour += 2.5f; D.day = Daylight.I.day; D.food = Mathf.Max(.12f, D.food - (late ? .45f : .22f)); D.health = Mathf.Min(1, D.health + (late ? .8f : .35f)); Air = Skin = 1; foreach (var h in hunters) h.Restart(P.transform.position); warnedDusk = false; Save(); V.level = River.LevelAt(Time01); V.Apply(); if (V.Depth(P.transform.position) < 1.2f || V.level < P.transform.position.y + .3f) Home();
            string s = D.day == 2 ? "The water has fallen in the night. The way to the next pool is thin now." : D.day == 3 ? "The river has broken into pools. Whatever stays behind is trapped." : D.day >= 4 ? "Only the deepest water is left." : ""; Card = late ? $"DAY {D.day}\n{(s == "" ? Aim() : s + "\n" + Aim())}" : null; cardT = 6; if (!late) Say(Aim());
        }

        // ---------------------------------------------------------------- the end of the chapter
        void Finish()
        {
            Ending = true; P.Locked = true; D.done = true; Save(); foreach (var h in hunters) h.hold = Time.time + 1e6f; void R(string s, float t) => reel.Enqueue((s, t)); cardT = 0; Card = null;
            R("Hundreds of eggs, in water that would last.", 5); R(D.crossed > 0 ? $"You ate {D.eaten} meals, and {(D.lives == 1 ? "never once were you caught" : $"{D.lives - 1} of your brood were lost on the way")}." : "Most of your young would be eaten. A few would not.", 5.5f); R("Your kind kept to the edges of the water.\nThe ones with the strongest fins reached the next pool.", 6.5f); R("Fins became feet. The bones in them, one, then two, then many,\nare the bones of your own arm.", 7);
        }
        void End(float dt)
        {
            Black = Mathf.MoveTowards(Black, 1, dt * .35f); Prompt = null; if (Black < .9f) return; if ((cardT = Words.Reel(Card, cardT, dt)) > 0) return; if (reel.Count > 0) { var (s, t) = reel.Dequeue(); Card = s; cardT = t; return; }
            if (!Summary) { Card = null; if (!Choosing) { Choosing = true; OfferAt = 0; } int d = Pad.Pick + Pad.Flick; if (d != 0) { OfferAt = (OfferAt + (d > 0 ? 1 : -1) + Gifts.Length) % Gifts.Length; Sfx.Play("pickup", .4f); } if (Pad.Use || Pad.Jump) { Chapters.Keep("River", Gifts[OfferAt].t); Choosing = false; Summary = true; Sfx.Play("grown", .8f); Card = $"END OF THE RIVER CHAPTER\n \nPassed on to your children: {Gifts[OfferAt].name.ToLower()}. {Gifts[OfferAt].what}.\n \nTiktaalik was found in 2004 in the Canadian Arctic, which lay near the equator then.\nIt had gills and scales like a fish, and a neck, ribs and shoulders like yours.\nHyneria is a liberty: it lived a little later, and somewhere else.\n \n{Pad.N("A", "Space")}   On to the next chapter, 124 million years later"; } return; }
            if (Pad.Jump) Chapters.Open("Burrow");
        }
        void Sounds(float dt)
        {
            float fear = 0; foreach (var h in hunters) fear = Mathf.Max(fear, h.State == BigFish.S.Hunt || h.State == BigFish.S.Wind || h.State == BigFish.S.Strike ? 1 : h.Alert > .3f && h.InPool ? h.Alert * .8f : 0); Fear = Mathf.MoveTowards(Fear, Dead || Ending ? 0 : fear, dt * 1.2f); bool u = P.Under; float n = Night ? 1 : 0, off = Ending ? .3f : 1; void V2(AudioSource a, float v, float k = 1.6f) => a.volume = Mathf.MoveTowards(a.volume, v * off, dt * k); V2(aUnder, u ? .55f : 0, 4); V2(aRiver, (u ? .04f : .42f) * (1 - n * .5f), 4); V2(aNight, u ? .03f : n * .4f, 3); V2(aHeart, Mathf.Max(Fear * .8f, D.health < .35f ? .6f : 0, Air < .25f && u ? .7f : 0)); V2(aDrip, Hidden ? .2f : 0);
            if (u && (moanT -= dt) < 0) { moanT = Random.Range(25, 60); Sfx.At("hyneria_far", P.Eye + Random.onUnitSphere * 40, .5f, 160); }
        }
        public float Fear { get; private set; }
    }
}
