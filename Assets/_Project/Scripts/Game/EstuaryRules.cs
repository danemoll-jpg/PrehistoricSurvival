using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The rules of the Ambulocetus chapter. In the last one you were the prey; now you lie in the water with only your eyes out, and others come to drink.
    // Lie still, lunge, hold on until it stops kicking, eat. Blood carries in the water. Hunt until you are full grown, down to the river mouth; a year later you bring your calf up to its first breath and out to the open sea.
    public sealed class EstuaryRules : MonoBehaviour
    {
        public static EstuaryRules I { get; private set; } public const int Grown = 24;
        [System.Serializable] public sealed class Data { public int day = 1, strength, eaten, lives = 1, at, hits, step, kills, fish, lost, stood; public float hour = 7.4f, food = .55f, health = 1, under; public bool seen, done, bullSeen, crocSeen, felt; }
        public static readonly (string name, string what)[] Gifts = { ("A strong tail", "Your children swim faster, and tire later"), ("A deep breath", "Your children can hold their breath for longer"), ("Ears for the open sea", "Your children hear danger from further away under water") };
        public Data D = new Data(); public Cetus mother, mate, calf; public Hunter croc, bull; public Quarry Held { get; private set; } public float Grip { get; private set; } public float Tired { get; private set; } public int Tear { get; private set; } public float Blood { get; private set; } public readonly List<Quarry> loose = new List<Quarry>();
        public bool Dead { get; private set; } public bool Resting { get; private set; } public bool Ending { get; private set; } public bool Later { get; private set; } public string Prompt { get; private set; } public string Note { get; private set; } public float NoteT { get; private set; } public string Card { get; private set; } public bool Summary { get; private set; } public float HurtT { get; private set; } public float Black { get; private set; } = 1; public bool Paused { get; private set; } public float Air { get; private set; } = 1; public float Feeling { get; private set; } public bool Choosing { get; private set; } public int OfferAt { get; private set; } public float Fear { get; private set; } public int CalfStep { get; private set; }
        public bool Carry => Held && Held.Dead; public bool Night => Daylight.I.Night; public int Water => V.PoolAt(P.transform.position); public float Strong => Mathf.Clamp01(D.strength / (float)Grown); public bool WithMother => D.step < 5 && !Later; /// <summary>No hunter comes.</summary>
        public bool Peace => D.step < 4 && !Later || Later && CalfStep < 1 || Card != null && !Dead; /// <summary>The herd does not mind the mother's lunge being prepared.</summary>
        public bool Hushed { get; private set; } public float Lungs => Mathf.Lerp(70, 140, D.under / 300) * P.lungs; public int RestAt => !P.Wet ? L.RestNear(P.transform.position) : -1; public float FeelFor => Chapters.SeaGift == 2 ? 13 : 8;
        Lurker P; River V; MouthLand L; Drinkers H; string file; float cardT, hurtWait, rumble, restT, hint = 14, splash, warnAir, bite, stepT, laterT, tearT, dropT, below, gape, growlT; int hints, half; bool warnedDusk, told, stepB, wasStill; Band lesson; int spot0, spot1; Quarry prize; Hunter thief; float prizeT; Vector3 far; readonly Queue<(string s, float t)> reel = new Queue<(string, float)>(); AudioSource aUnder, aDay, aNight, aHeart, aSea; Shoal[] shoals;

        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "estuary.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.done) D = new Data { seen = true, felt = true }; }
        void Start()
        {
            P = Lurker.I; V = River.I; L = MouthLand.I; H = Drinkers.I; Daylight.I.hour = D.hour; Daylight.I.day = D.day; Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; int gift = Chapters.SeaGift; if (gift == 0) P.heavy = 1; if (gift == 1) P.lungs = 1.5f; shoals = FindObjectsByType<Shoal>();
            var by = Enumerable.Range(0, L.drinks.Length).Where(i => L.drinks[i].pool == 0).OrderBy(i => (L.drinks[i].at - L.rests[0]).magnitude).ToArray(); spot0 = by[0]; spot1 = by[Mathf.Min(1, by.Length - 1)];
            P.Stepped = () => Sfx.Play("haul", P.Running ? .5f : .3f, .14f); P.Lunged = () => { if (P.Wet) { Sfx.Play("lunge_splash", P.Under ? .3f : .8f, .1f); V.Ring(P.Mouth, 1.6f); } else Sfx.Play("dart", .5f); P.Shake = .25f; Pad.Rumble(.5f, .3f); rumble = .25f; if (D.step >= 5 && P.Notice > .5f) { } }; P.Snapped = () => { if (!Held) { Sfx.Play("protero_snap", .6f, .1f); if (P.Wet && !P.Under) V.Ring(P.Mouth, .8f); } };
            P.Dipped = inn => { if (splash <= 0) { splash = .8f; Sfx.Play("splash", .7f, .12f); V.Ring(P.transform.position, 1.6f); } }; P.Surfaced = up => { V.Ring(P.Eye, .8f); if (up) { if (Air < .7f) Sfx.Play("whale_breath", .8f, .06f); else Sfx.Play("surface", .3f, .15f); } else Sfx.Play("dip", .35f, .15f); };
            var c = P.cam.transform; aUnder = Sfx.Loop("under", c); aDay = Sfx.Loop("mouth_day", c); aNight = Sfx.Loop("mouth_night", c); aHeart = Sfx.Loop("heart", c); aSea = Sfx.Loop("sea_waves", c); Home(); croc.hold = bull.hold = 1e9f; if (WithMother) { D.step = 0; H.hold = true; lesson = H.herds[1]; Vector3 b = V.Deeper(L.rests[0], 14); mother.Put(L.rests[0] + b * 20 + Vector3.Cross(Vector3.up, b) * 21, Quaternion.LookRotation(b).eulerAngles.y); } else { mother.gameObject.SetActive(false); Loose(); }
            if (!D.seen) { Card = "A RIVER MOUTH ON A WARM SEA, 48 MILLION YEARS AGO\nYou are Ambulocetus, the walking whale: three metres long, half at home on land, half in the water.\nYour kind once ran from hunters. Now you are one."; cardT = 9; D.seen = true; } else Say($"Day {D.day}. " + Aim());
        }
        void Loose() { H.hold = false; croc.hold = Time.time + 10; bull.hold = Time.time + 25; croc.Restart(P.Eye); bull.Restart(P.Eye, new Vector3(0, 0, 820)); }
        public string Aim() => WithMother ? "Stay close to your mother." : D.strength >= Grown ? "You are full grown. Swim to the river mouth: another of your kind is there." : "Hunt until you are full grown. More animals come to drink further down.";
        void Home() { Vector3 r = L.rests[D.at]; P.Place(r, V.Deeper(r, 14)); Air = 1; } void Say(string s, float t = 6) { Note = s; NoteT = t; } public void Tell(string s) => Say(s);
        // ---------------------------------------------------------------- the dangers
        static string Who(Hunter h) => h.bull ? "The old bull" : "The crocodile"; string X => Pad.N("X", "E"); string A => Pad.N("A", "Space");
        public void Hunted(Hunter h) { bool first = h.bull ? !D.bullSeen : !D.crocSeen; if (h.bull) D.bullSeen = true; else D.crocSeen = true; Say(h.Fears ? $"{Who(h)} is coming. You are big enough now: {X}: show it your teeth." : Carry && !h.bull ? $"{Who(h)} smells your kill. Take it up the bank, bite first ({A}), or let go of it ({X})." : first && h.bull ? $"An old male is coming. This is his water. Lie still, climb the bank, or bite first ({A})." : $"{Who(h)} is coming. Lie still, climb the bank, or bite first ({A}).", 8); Sfx.Play(h.bull ? "bull_roar" : "protero_voice", .5f); P.Shake = .25f; Pad.Rumble(.4f, .1f); rumble = .3f; }
        public void Drawn(Hunter h) { Say(h.Fears ? $"It is about to lunge! {X}!" : $"It opens its jaws! Bite first ({A}), or get to the side!", 2.5f); Pad.Rumble(.6f, .4f); rumble = .4f; }
        public void Escaped(Hunter h, int how) { if (!Dead && how >= 0) Say(how == 0 ? "It does not follow you up here." : "You lay still, and it lost you."); }
        public void Robbed(Hunter h) { if (!Held) return; prize = Held; thief = h; prizeT = 9; Held = null; P.Load = 0; Blood = 0; D.lost++; h.Leave(80); Sfx.Play("hyneria_bite", .7f); P.Shake = .8f; Say("The crocodile has torn it away from you. Next time: eat on the bank, or show your teeth."); }
        public void Fled(Band h) { if (!Dead) Say(P.Under ? "They have noticed you, and are gone." : "They have seen you. Keep only your eyes above the water, and hold still when their heads are up.", 5); }
        public void Hurt(float d, string how, Vector3 from) { if (Dead || hurtWait > 0 || Resting || Ending) return; D.health -= d * Mathf.Lerp(1, .7f, Strong); if (WithMother || Later) D.health = Mathf.Max(D.health, .3f); D.hits++; hurtWait = 1.5f; HurtT = 1; P.Shake = 1; if (Held && !Held.Dead) Slip(); Sfx.Play("hyneria_bite", .7f); Pad.Rumble(.9f, .7f); rumble = .35f; if (D.health <= 0) Die(how); }
        void Die(string how) { if (Dead) return; D.health = 0; Dead = true; P.Locked = true; if (Held) Lose(); Card = $"{how}\nAnother young one goes on from the last resting place.\nIt is as strong as you were: {D.strength} of {Grown}."; cardT = 6; }
        void Again() { Dead = false; D.health = 1; D.food = Mathf.Max(.6f, D.food); D.lives++; P.Locked = false; if (Night) { if (Daylight.I.hour > 12) Daylight.I.day++; Daylight.I.hour = 6.6f; D.day = Mathf.Max(D.day, Daylight.I.day); } Blood = 0; Home(); croc.Restart(P.Eye); bull.Restart(P.Eye); H.Clear(); Save(); }
        public void Save() { if (Dead || Later) return; D.hour = Daylight.I.hour; try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } }
        void OnApplicationQuit() { Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p) Save(); } public void Breathe() => Air = 1;

        void Update()
        {
            if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) { Paused = false; Chapters.Open(null); } return; }
            float dt = Time.deltaTime; NoteT -= dt; HurtT -= dt * 1.2f; hurtWait -= dt; splash -= dt; bite -= dt; Blood = Mathf.Max(0, Blood - dt); if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0); Sounds(dt); { float k = Mathf.InverseLerp(960, 1130, P.transform.position.z); V.murk = Mathf.Lerp(.030f, .013f, k); V.tint = Vector3.Lerp(new Vector3(.34f, .37f, .22f), new Vector3(.12f, .33f, .38f), k); }
            if (prize) { if ((prizeT -= dt) > 0 && thief) prize.Hang(thief.Mouth, thief.transform.rotation, dt); else { Eaten(prize); prize = null; } }
            if (Ending) { End(dt); return; } if (Card != null && (cardT -= dt) < 0) { Card = null; if (Dead) Again(); } Black = Mathf.MoveTowards(Black, Dead && cardT < 5 || Resting && restT > .3f || Later && laterT < 0 ? 1 : 0, dt * .8f); if (Dead) return; if (Resting) { Rest(dt); return; }
            Breath(dt); Jaws(dt); Teeth(dt); Feeling = Mathf.Max(0, Feeling - dt); if (Pad.Sniff && Feeling < FeelFor - 1) { Feeling = FeelFor; D.felt = true; Sfx.Play(P.Wet ? "feel" : "sniff", .6f); } if (Later) { Year(dt); return; }
            if (Daylight.I.day > D.day) { if (WithMother) { Daylight.I.day = D.day; Daylight.I.hour = 23.9f; } else D.day = Daylight.I.day; }
            D.food = Mathf.Max(0, D.food - dt * (P.Running ? 2 : P.Speed > 3 ? 1.2f : .75f) / 470f); if (WithMother) D.food = Mathf.Max(D.food, .2f); if (D.food <= 0) Drain(dt / 80f, "You starved."); if (D.food > .3f && Air > .1f) D.health = Mathf.Min(1, D.health + dt * .011f);
            int k0 = Water; if (k0 > D.at && !WithMother && P.Wet) { D.at = k0; Say(k0 == 1 ? "A lagoon full of reeds. In the reeds nobody sees you." : "The river mouth. You can taste the salt."); Sfx.Play("grown", .6f); Save(); }
            if (WithMother) Lesson(dt); else Hints(dt); if (D.strength >= Grown && !WithMother) { if (!mate.gameObject.activeSelf) { mate.gameObject.SetActive(true); mate.Put(L.mateAt, 200); } mate.lookAt = P.Eye; if ((mate.transform.position - P.Eye).magnitude < 26) Meet(); }
        }
        void Breath(float dt) { if (P.Under) { below += dt; D.under = Mathf.Min(300, D.under + dt); Air = Mathf.Max(0, Air - dt / Lungs * (P.Running ? 1.6f : P.Frozen ? .7f : 1)); if (Air <= 0) Drain(dt / 12f, "You stayed under too long."); if (Air < .25f && (warnAir -= dt) < 0) { warnAir = 14; Say("You need air. Swim up to the surface."); } } else { below = 0; Air = Mathf.MoveTowards(Air, 1, dt * .5f); } }
        void Drain(float d, string how) { if (WithMother || Later) { D.health = Mathf.Max(.2f, D.health - d); HurtT = Mathf.Max(HurtT, .25f); return; } D.health -= d; HurtT = Mathf.Max(HurtT, .25f); if (D.health <= 0) Die(how); }
        // ---------------------------------------------------------------- the mouth: catching, holding, eating
        void Jaws(float dt)
        {
            string y = Pad.N("Y", "Q"); Prompt = null; if (P.Strike > 0 && !Held)
            {
                Quarry b = null; float bd = 4.6f; foreach (var q in H.All) { float d = Seg(P.Eye, P.Mouth + P.Look * 1.5f, q.Middle) - q.size * .8f; if (d < bd) { bd = d; b = q; } } if (b) { Grab(b); return; }
                foreach (var s in shoals) if (s.Near(P.Mouth, P.Look, 4.2f, 180, out int k, out _)) { s.Take(k); D.fish++; D.eaten++; Sfx.Play("snap_fish", .8f, .1f); P.EndStrike(); D.food = Mathf.Min(1, D.food + .07f); if (++half >= 2) { half = 0; Grow(1); } return; }
            }
            if (Held && !Held.Dead) { Struggle(dt); return; }
            if (Held) Held.Hang(P.Mouth, P.cam.transform.rotation, dt); Quarry m = Held; if (!m) { float d0 = 11; foreach (var q in loose) { float d = (q.transform.position - P.Mouth).magnitude; if (d < d0) { d0 = d; m = q; } } }
            foreach (var q in loose) q.Drift(dt); if (loose.Count > 0 && (dropT -= dt) < 0 && !WithMother) { foreach (var q in loose) if (q != m) Eaten(q); loose.RemoveAll(q => q != m); dropT = 20; }
            if (m) { Prompt = $"{y}  Eat"; if (Pad.Eat && bite <= 0) { bite = 1.25f; m.bites--; D.eaten++; bool full = D.food > .97f; D.food = Mathf.Min(1, D.food + .15f); Sfx.Play("whale_eat", .8f, .1f); P.Shake = .15f; if (full && D.strength < Grown) Say("You are full. You grow again once you are hungry."); else Grow(1); if (m.bites <= 0) { loose.Remove(m); if (m == Held) { Held = null; P.Load = 0; Blood = Mathf.Min(Blood, 18); } Eaten(m); } } return; }
            int r = RestAt; if (r >= 0 && !WithMother) { bool late = Daylight.I.hour > 17.3f || Night; Prompt = $"{X}  Rest here " + (late ? "till morning" : "for a while"); if (Pad.Use) { Resting = true; restT = 0; P.Locked = true; D.at = r; Sfx.Play("curl", .4f); } }
        }
        static float Seg(Vector3 a, Vector3 b, Vector3 p) { Vector3 d = b - a; return (p - a - d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }
        static void Eaten(Quarry q) { q.Free = true; q.Taken = q.Dead = true; q.Show(false); }
        void Grab(Quarry q) { Held = q; q.Taken = true; q.Dead = false; q.bites = Quarry.Bites[q.kind]; Grip = 1; Tired = 0; Tear = Random.value < .5f ? -1 : 1; tearT = 1.1f; P.EndStrike(); P.Holding = true; P.Load = q.kind == 1 ? .6f : .35f; if (q.herd.State != Band.S.Bolt) q.herd.Scare(P.Eye, true); Sfx.Play("hyneria_bite", .8f); Sfx.Play(q.kind == 1 ? "horse_squeal" : "indo_squeal", .8f, .1f); P.Shake = .6f; Pad.Rumble(.9f, .6f); rumble = .4f; Say(D.kills < 2 ? "You have it! Pull back into the water. When it pulls to one side, push the stick to the other side." : "Hold on!", 5); }
        void Struggle(float dt)
        {   // it tears to one side and then the other; hold against it
            var q = Held; q.Hang(P.Mouth, P.cam.transform.rotation, dt); var mv = Pad.Move; if ((tearT -= dt) < 0) { tearT = Random.Range(.8f, 1.5f); Tear = -Tear; P.Shake = .35f; if (Random.value < .6f) Sfx.Play("splash", .5f, .2f); } P.Tug = Mathf.Lerp(P.Tug, Tear, 1 - Mathf.Exp(-dt * 5)); bool against = mv.x * Tear < -.25f, wrong = mv.x * Tear > .25f, back = mv.y < -.3f; float deep = P.Wet ? P.Under ? 1.9f : 1.35f : .7f;
            Grip = Mathf.Clamp01(Grip + dt * (against ? .34f : wrong ? -.42f : back ? -.09f : -.20f)); Tired += dt * deep * (against && back ? 1.25f : against || back ? 1 : .45f); Pad.Rumble(.25f, .1f); rumble = .1f; Prompt = null; if (Grip <= 0) { Slip(); Say("It broke free. When it pulls to one side, push the stick to the other side."); return; }
            if (Tired >= Quarry.Fight[q.kind]) { q.Dead = true; P.Holding = false; P.Tug = 0; D.kills++; Blood = 55; Sfx.Play("grown", .4f); string y = Pad.N("Y", "Q"); Say(D.kills == 1 ? $"It is yours. {y}: eat" : D.kills < 5 ? $"{y}: eat. The blood carries far in the water; on the bank you eat in peace." : "It is yours."); }
        }
        void Slip() { var q = Held; if (!q) return; Held = null; P.Holding = false; P.Tug = P.Load = 0; Vector3 p = q.transform.position; var d = L.drinks.OrderBy(s => (s.at - p).sqrMagnitude).First(); if (V.Depth(p) > 1.5f) p = d.at + d.inland * 2; q.Put(new Vector3(p.x, V.Bed(p.x, p.z), p.z), d.inland); q.Bolt(p + d.inland * 100, 0); }
        void Lose() { var q = Held; Held = null; P.Holding = false; P.Tug = P.Load = 0; if (q) Eaten(q); }
        /// <summary>X: you open your mouth. What hangs in it falls out, and whoever comes at you sees your teeth.</summary>
        void Teeth(float dt)
        {
            gape = Mathf.Max(0, gape - dt); growlT -= dt; P.Gape = gape > 0; bool rest = RestAt >= 0 && !croc.Hot && !bull.Hot && !Held; if (P.Locked || rest || Held && !Held.Dead) return;
            foreach (var h in new[] { croc, bull }) if (P.Strike > .05f && h.Here && Mathf.Min(Seg(P.Eye, P.Mouth + P.Look * 2, h.HeadAt), Seg(P.Eye, P.Mouth + P.Look * 2, h.Mouth)) < 4.4f * h.size) { P.EndStrike(); h.Bite(); D.stood++; Sfx.Play("hyneria_bite", .9f); Sfx.At("protero_hurt", h.HeadAt, 1, 120); P.Shake = .7f; Pad.Rumble(.9f, .6f); rumble = .4f; Say($"You bit first. {Who(h)} gives up."); }
            if (!Pad.Use || gape > .4f) return; gape = 1.3f; Sfx.Play("bull_roar", .55f, .1f); bool gone = false, saw = false; if (Carry) { var q = Held; Held = null; P.Load = 0; loose.Add(q); dropT = 25; }
            foreach (var h in new[] { croc, bull }) { if (!h.Here || (h.HeadAt - P.Eye).magnitude > 60 || Vector3.Angle(P.Look, h.HeadAt - P.Eye) > 70) continue; if (!h.Hot && h.State != Hunter.S.Creep) continue; saw = true; if (h.Dare()) { gone = true; D.stood++; Say($"{Who(h)} sees your teeth, and gives way."); } } if (saw && !gone) Say($"It hesitates. You are not big enough yet to send it away. Bite first ({A}), or go.");
        }
        void Grow(int n) { if (D.strength >= Grown) return; int was = D.strength; D.strength = Mathf.Min(Grown, was + n); if (D.strength == Grown) { Say(Aim(), 9); Sfx.Play("grown", .8f); } else if (was < 10 && D.strength >= 10) { Say("You are bigger now. A crocodile gives way when you show your teeth."); Sfx.Play("grown", .6f); } else if (was < 18 && D.strength >= 18) { Say("Now even the old bull gives way to your teeth."); Sfx.Play("grown", .6f); } }
        // ---------------------------------------------------------------- the first morning
        /// <summary>Where to lie in wait before a drinking place.</summary>
        public Vector3 Lie(int k, float side = 0) { var d = L.drinks[k]; Vector3 s = Vector3.Cross(Vector3.up, d.inland), p = d.at; for (float r = 2; r < 60; r += 1) { p = d.at - d.inland * r + s * side; if (V.Depth(p) > 6.4f) break; } p -= d.inland * 5; p.y = V.level; return p; }
        void Lesson(float dt)
        {
            stepT += dt; void Next(int s) { D.step = s; stepT = 0; told = stepB = false; } bool Once() { if (told) return false; told = true; return true; } Vector3 m = mother.transform.position; float to = (m - P.Eye).magnitude; if (Card != null) stepT = Mathf.Min(stepT, .1f); mother.open = mother.Leaping ? 1 : prey && !prey.Dead ? .4f : 0;
            switch (D.step)
            {
                case 0: if (Once()) { far = Lie(spot0, 8); } if (stepT > 1.5f) { bool wait = to > 62; if (wait) mother.Stay(); else mother.Go(far, 9); if (!stepB) { stepB = true; Say("Follow your mother into the water.", 8); } } if ((m - far).magnitude < 12 && to < 34) Next(1); break;
                case 1:
                    if (Once()) { mother.Stay(); Say($"Lie beside her. {Pad.N("Left trigger or B", "Ctrl")}: hold still, only the eyes out", 9); lesson.Send(0); lesson.stayMin = 90; } if (lesson.State == Band.S.Away && !stepB && lesson.wait < 0) lesson.Come(spot0, 58);
                    mother.lookAt = lesson.State == Band.S.Away ? null : lesson.Centre; if (lesson.State == Band.S.Away) lesson.wait = Mathf.Min(lesson.wait, 1); if (lesson.State == Band.S.Bolt && !stepB) { if (stepT > 6) { stepT = 0; Say("They saw you. Lie still beside her; they will come back.", 7); } } else if (lesson.State == Band.S.Look && NoteT < 0) Say("They look round before they drink. Do not move.", 5);
                    if (!stepB && lesson.State == Band.S.Drink) { if (teach == 0) teach = Time.time + 6; if (Time.time > teach && lesson.all.Count(q => !q.Up) >= 2) { stepB = true; Hushed = true; prey = lesson.all.OrderBy(q => (q.transform.position - m).sqrMagnitude).First(); mother.Leap(prey.Middle); teach = Time.time + .30f; } } else if (!stepB) teach = 0;
                    if (stepB && prey && !prey.Taken && Time.time > teach) { lesson.Scare(m, true); prey.Taken = true; prey.bites = 3; Sfx.At("indo_squeal", m, 1, 160); Sfx.At("protero_snap", m, 1, 160); teach = Time.time; } if (stepB && prey && prey.Taken) { prey.Hang(mother.Mouth, mother.transform.rotation, dt); if (Time.time > teach + 1 && Time.time < teach + 4) mother.Go(far, 8); if (Time.time > teach + 4.5f) prey.Dead = true; if (Time.time > teach + 5) { Vector3 g = P.transform.position + Flat(m - P.Eye).normalized * 15; mother.Go(g, 9); if (to < 24 || Time.time > teach + 14) { loose.Add(prey); prey = null; Hushed = false; dropT = 999; mother.Stay(); Next(2); } } } break;
                case 2: if (Once()) Say($"She leaves it to you. Swim up to it, then {Pad.N("Y", "Q")}: eat", 10); /* she makes room, and it drifts to you: nothing can stand between you and your first meal */ if (!stepB && stepT > .6f) { stepB = true; Vector3 w = Flat(m - P.Eye).normalized; mother.Go(m + (w + Vector3.Cross(Vector3.up, w) * 1.5f) * 16, 9); } foreach (var q in loose) if (stepT > 1.5f && Flat(q.transform.position - P.Mouth).magnitude > 6) q.transform.position += Flat(P.Mouth - q.transform.position).normalized * (dt * (stepT > 12 ? 9 : 5)); if (loose.Count == 0) Next(3); break;
                case 3:
                    if (Once()) { lesson = H.herds[0]; lesson.Send(4); lesson.stayMin = 120; far = Lie(spot1, 13); mother.Go(far, 9); Say($"Now you. {Pad.N("Right bumper", "R")}: feel with your jaw who is walking on the bank", 10); hint = 14; } if (lesson.State == Band.S.Away && lesson.wait <= 0 && !Held && (P.transform.position - L.drinks[spot1].at).magnitude < 170) lesson.Come(spot1, 70); if (Carry || D.kills > 0) { Next(4); break; }
                    if (lesson.State == Band.S.Away) lesson.wait = Mathf.Min(lesson.wait, 3); if (NoteT < 0 && !Held && (hint -= dt) < 0) { hint = 13; float ld = (P.Eye - lesson.Centre).magnitude; Say(lesson.State == Band.S.Away ? "Lie in wait before the drinking place." : ld > 34 ? "Swim up slowly, with only your eyes above the water. Hold still when a head goes up." : lesson.State == Band.S.Drink ? $"Heads down: now! {A}: lunge" : "Wait until they drink.", 6); } break;
                case 4: if (Once()) { croc.hold = 0; croc.Restart(P.Eye, Deepish(P.Eye, 105)); croc.Wake(); } if (croc.State == Hunter.S.Away && stepT > 4 || !Carry && loose.Count == 0 && Blood <= 0 && !croc.Hot && stepT > 12 || stepT > 75 && !croc.Hot) { Next(5); D.day = Daylight.I.day; Card = "Your mother swims back up the river. She has taught you what she knows.\nFrom now on you hunt alone."; cardT = 7; mother.Go(new Vector3(0, 0, -168), 13); gone = Time.time + 40; Loose(); croc.Leave(60); Save(); } break;
            }
        }
        /// <summary>Where your mother has shown you to lie in wait.</summary>
        public Vector3 LieAt => Lie(spot1); public int SpotNow => spot1; Quarry prey; float teach, gone = 1e9f; static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); Vector3 Deepish(Vector3 from, float r) { for (int i = 0; i < 24; i++) { Vector3 p = from + Quaternion.Euler(0, i * 15 + 180, 0) * P.Fwd * r; if (V.Depth(p) > 8) return p; } return new Vector3(0, 0, 0); }
        void Hints(float dt)
        {
            if (Time.time > gone) { gone = 1e9f; mother.gameObject.SetActive(false); } if (Daylight.I.hour > 18 && !warnedDusk && !Night) { warnedDusk = true; Say("It is getting dark. You can rest on the bank; at night others come to drink."); } if (Daylight.I.hour > 6 && Daylight.I.hour < 7) warnedDusk = false; if (Card != null || NoteT > 0 || (hint -= dt) > 0 || Held) return; hint = 26;
            switch (hints++) { case 0: Say("Fish help you grow too: lunge into a shoal."); break; case 1: Say("Under water, deep and slow, nobody on the bank sees you coming."); break; case 2: if (!D.felt) Say($"{Pad.N("Right bumper", "R")}: feel who moves on the bank and in the water"); break; case 3: if (D.crocSeen) Say("A kill in the water brings the crocodile. More than a metre up the bank it leaves you alone."); break; case 4: if (D.strength >= 8 && Water == 0) Say("Further down the river there are more drinking places."); break; }
        }
        void Rest(float dt)
        {
            restT += dt; if (restT < 2.4f) return; Resting = false; P.Locked = false; bool late = Daylight.I.hour > 17.3f || Night; if (late) { if (Daylight.I.hour > 6.5f) Daylight.I.day = D.day + 1; Daylight.I.hour = 6.6f; } else Daylight.I.hour += 2.5f; D.day = Daylight.I.day; D.food = Mathf.Max(.15f, D.food - (late ? .4f : .18f)); D.health = Mathf.Min(1, D.health + (late ? .8f : .35f)); Air = 1; croc.Restart(P.Eye); bull.Restart(P.Eye); H.Clear(); warnedDusk = false; if (late) { Card = $"DAY {D.day}\n{Aim()}"; cardT = 5; } else Say(Aim()); Save();
        }
        // ---------------------------------------------------------------- the year after, and the end of the chapter
        void Meet() { if (Held) Lose(); Later = true; laterT = -4.5f; P.Locked = true; croc.hold = bull.hold = 1e9f; H.hold = true; Card = "You lie side by side in the warm shallows, and listen to the sea.\nYou stay."; cardT = 4; Sfx.Play("grown", .8f); Prompt = null; D.health = 1; }
        void Year(float dt)
        {
            float was = laterT; laterT += dt; Prompt = Held || loose.Count > 0 ? Prompt : null; if (laterT < 0) { if (Black > .97f && !calf.gameObject.activeSelf) { Daylight.I.hour = 8.4f; P.Place(L.mateAt + Vector3.up * 12, new Vector3(.5f, 0, .85f)); calf.gameObject.SetActive(true); Vector3 q = P.transform.position + P.Fwd * 17; q.y = V.Bed(q.x, q.z) + .5f; calf.Put(q, 200); calf.Stay(V.level - q.y - 2.6f); mate.Put(L.mateAt - P.Fwd * 14 + Vector3.left * 9, 30); mate.Stay(); Air = 1; } return; }
            if (was < 0) { P.Locked = false; Card = "ONE YEAR LATER\nYour calf is born: under water, tail first, like every whale after it.\nIt has never breathed."; cardT = 6; } Vector3 c = calf.HeadAt; float d = (c - P.Eye).magnitude; calf.lookAt = P.Eye;
            if (CalfStep == 0)
            {
                if (Card == null && !told2) { told2 = true; Say("Dive down to it, and bring it up to the air.", 9); } if (d < 13 && P.Under && Card == null) near2 = true; if (near2) { bool up = !P.Under || P.Eye.y > V.level - 2.2f; calf.Go(P.transform.position + P.Fwd * 7, 9, up ? 99 : Mathf.Max(0, V.level - P.transform.position.y - .5f)); if (d > 24) near2 = false; if (up && calf.transform.position.y > V.level - 7f * calf.size - .5f) { CalfStep = 1; Sfx.At("whale_breath", c, 1, 90, .3f); Say("Its first breath. Now lead it out through the gap in the sand, to the open sea.", 9); croc.hold = 0; croc.Restart(P.Eye, L.gap + new Vector3(0, 0, -22)); croc.Wake(); } } else if (Card == null && laterT > 22 && NoteT < 0) Say("Your calf lies on the bottom before you. Go under water and swim to it.", 6); return;
            }
            if (CalfStep == 1) { calf.Go(P.Body + P.Fwd * 4 + Vector3.Cross(Vector3.up, P.Fwd) * 7, Mathf.Clamp(d * 1.3f, 8, 30), P.Under ? Mathf.Max(0, V.level - P.transform.position.y) : 99); if (NoteT < 0 && laterT > 45 && (hint -= dt) < 0) { hint = 16; Say(croc.Here && croc.Hot ? $"{X}: show the crocodile your teeth" : "Out through the gap in the sand. The calf follows you."); } if (P.transform.position.z > 1150) { CalfStep = 2; laterT = 100; Say("It swims on.", 5); calf.Go(new Vector3(20, 0, 1620), 25, 9); mate.Stay(); } return; }
            calf.lookAt = null; calf.Go(new Vector3(20, 0, 1620), 25, 8); if (laterT > 107) Finish();
        }
        bool told2, near2;
        void Finish()
        {
            Ending = true; P.Locked = true; D.done = true; Later = false; Save(); void R(string s, float t) => reel.Enqueue((s, t)); cardT = 0; Card = null;
            R("It swims further out than you ever did.", 5); R($"You made {D.kills} kills and caught {D.fish} fish. {(D.stood > 0 ? $"You stood your ground {(D.stood == 1 ? "once" : D.stood + " times")}." : "")} {(D.lives == 1 ? "You were never caught." : $"{D.lives - 1} young ones were lost on the way.")}", 6); R("Your kind still came ashore, to rest and perhaps to bear its young.\nEach one that followed needed the land a little less.", 6.5f); R("Hind legs shrank. Tails grew flukes.\nAnd the warm sea was full of food, and had no master yet.", 7);
        }
        void End(float dt)
        {
            Black = Mathf.MoveTowards(Black, 1, dt * .3f); Prompt = null; if (Black < .9f) return; if ((cardT -= dt) > 0) return; if (reel.Count > 0) { var (s, t) = reel.Dequeue(); Card = s; cardT = t; return; }
            if (!Summary) { Card = null; if (!Choosing) { Choosing = true; OfferAt = 0; } int d = Pad.Pick + Pad.Flick; if (d != 0) { OfferAt = (OfferAt + (d > 0 ? 1 : -1) + Gifts.Length) % Gifts.Length; Sfx.Play("pickup", .4f); } if (Pad.Use || Pad.Jump) { Chapters.KeepMouth(OfferAt); Choosing = false; Summary = true; Sfx.Play("grown", .8f); Card = $"END OF THE AMBULOCETUS CHAPTER\n \nPassed on to the whales of the open sea: {Gifts[OfferAt].name.ToLower()}.\n \nAmbulocetus was found in Pakistan, in what was a shallow coast with rivers running into it.\nIts strong jaws, its eyes high on the head and its big feet fit a hunter that lies in wait at the water's edge.\nSome researchers think it hardly ever walked on land. That it heard through its jaw is read from the bones.\nThe lessons of the mother, the old bull and the birth under water are liberties;\nthe crocodile is drawn after an older reptile.\n \n{Pad.N("A", "Space")}   Back to the chapters"; } return; }
            if (Pad.Jump) Chapters.Open(null);
        }
        void Sounds(float dt)
        {
            float fear = Mathf.Max(croc.Here ? croc.Hot ? 1 : croc.Alert > .4f ? croc.Alert * .7f : 0 : 0, bull.Here ? bull.Hot ? 1 : bull.Alert > .4f ? bull.Alert * .7f : 0 : 0); Fear = Mathf.MoveTowards(Fear, Dead || Ending ? 0 : fear, dt * 1.2f); bool u = P.Under; float n = Night ? 1 : 0, off = Ending ? .3f : 1, sea = Mathf.InverseLerp(700, 1060, P.transform.position.z); void V2(AudioSource a, float v, float k = 1.6f) => a.volume = Mathf.MoveTowards(a.volume, v * off, dt * k); V2(aUnder, u ? .55f : 0, 4); V2(aDay, (u ? .04f : .5f) * (1 - n) * (1 - sea * .5f), 4); V2(aNight, (u ? .03f : .45f) * n, 3); V2(aSea, (u ? .05f : .55f) * sea, 3); V2(aHeart, Mathf.Max(Fear * .7f, D.health < .35f ? .6f : 0, Air < .25f && u ? .7f : 0));
        }
    }
}
