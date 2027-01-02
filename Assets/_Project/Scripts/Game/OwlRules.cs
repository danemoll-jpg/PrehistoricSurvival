using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // Three nights as Primoptynx, an early owl: learn to listen and to glide, feed the young; the second night in the rain something climbs to the nest; the third night another owl has to go, and a young one learns to fly and to hunt.
    // Always one thing to do, always on the screen. Nothing you have brought is lost when you get hurt.
    public sealed class OwlRules : MonoBehaviour
    {
        public static OwlRules I { get; private set; } [System.Serializable] public sealed class Data { public int step, fed, lives = 1, caught, missed, bolted, hits, hop; public float health = 1; public bool done, seen, raided, saved; public int day = 1; }
        public Data D = new Data(); public OwlPrey[] prey; public OwlRaider raider; public OwlRival rival; public OwlYoung[] young; public OwlBody you; public string Note, Prompt, Card; public float NoteT, HurtT, Black; public bool Dead, Paused, Ending, Summary; public float StepT { get; private set; } public bool Home => false; public OwlPrey Held { get; private set; }
        public const int Meals = 3; /* the second night something else happens instead of a third meal */ public int Want => D.step == 3 ? 2 : Meals; public bool Known { get; private set; } /* you have heard where the fallen one sits */ public bool Lost => D.step == 3 && young[0].Mode != OwlYoung.M.Sits; bool Climbs => D.step == 3 && young[0].Mode == OwlYoung.M.Climbs; float fallT; int slips; bool chased; Flier P; OwlLand N; string file; float cardT, rumble, hint = 14, sinceHit = 99, endT, fade, wait = -1, beatT; int scene; bool flag; AudioSource aNight, aRain, aHeart, aAir, aDawn; readonly HashSet<string> once = new HashSet<string>();
        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "owl.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.done) D = new Data(); }
        void Start()
        {
            P = Flier.I; N = OwlLand.I; Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; Daylight.I.running = false; P.targets = prey.Cast<OwlTarget>().Append(raider).Append(rival).ToArray(); you.Down = () => { Sfx.Play("owl_flap", P.Beating ? .5f : .22f, .1f); };
            P.TookOff = () => Sfx.Play("owl_flap", .35f); P.Landed = () => { Sfx.Play("land", .22f); Arrived(); }; P.Missed = () => { D.missed++; Say("Missed. Go back up, listen, and try again.", 4); }; P.Brushed = () => Sfx.Play("leap", .3f); P.Bumped = s => { Shock(Mathf.Lerp(.08f, .22f, Mathf.InverseLerp(52, 120, s))); Sfx.Play("land", .8f); if (D.health <= 0) Die("You flew into a tree too fast."); else Once("bump", "You hit a tree. In the thick of the forest, glide. Fast is for open air.", 5); }; P.Caught = Got;
            var c = P.cam.transform; aNight = Sfx.Loop("canopy_night", c); aDawn = Sfx.Loop("canopy_dawn", c); aRain = Sfx.Loop("rain", c); aHeart = Sfx.Loop("heart", c); aAir = Sfx.Loop("owl_air", c); Music.Heart(aHeart); foreach (var y in young) y.Fed = YoungFed; young[0].Back = Home0; raider.Need = 2; Enter(D.step, true); if (!D.seen) { D.seen = true; Card = "WYOMING, 55 MILLION YEARS AGO\nYou are Primoptynx, an early owl as tall as a snowy owl, with the feet of a hawk.\nYour young are hungry, and the night has begun."; cardT = 9; } else Say(Aim(), 8);
        }
        void Say(string s, float t = 6) { Note = s; NoteT = t; Words.Say(s, t); } void Once(string k, string s, float t) { if (once.Add(k)) Say(s, t); } static string A => Pad.N("A", "Space"); static string X => Pad.N("X", "E"); static string LT => Pad.N("Left trigger", "Ctrl"); static string RT => Pad.N("Right trigger", "Shift"); static string RB => Pad.N("Right bumper", "R"); static float Far(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        // ---------------------------------------------------------------- what the others ask
        public bool Hunts => D.step is 1 or 2 or 3 or 6 && !Ending; public float Hush => 1 - Daylight.I.rain * .45f; public float Ears => 1 - Daylight.I.rain * .35f; public bool Begs => !Ending && (P.Eye - N.nest).magnitude < 150 && D.step < 4; public int Night => D.step < 3 ? 1 : D.step == 3 ? 2 : 3;
        public Vector3 Porch => N.perches.p[N.porch]; int Lookout => N.way[6]; public Vector3 Spot(int i) => N.perches.p[i];
        public string Aim() => D.step switch { 0 => "Fly to the branch at the glade.", 1 => $"Hold still and listen ({LT}).", 2 or 3 => raider.State is OwlRaider.S.Climb or OwlRaider.S.Rear or OwlRaider.S.Slip ? $"Drive the Vulpavus off your tree: {raider.Hits} of {raider.Need}." : Lost ? young[0].Mode == OwlYoung.M.Fallen ? Known ? "Fly down to your young one." : $"Find your young one. Listen ({LT})." : "Guard your young one while it climbs." : Held ? "Carry it to the nest." : $"Feed your young: {D.fed} of {Want}.", 4 => $"Drive the other owl away: {rival.Hits} of {OwlRival.Need}.", 5 => D.hop < 3 ? P.PerchIx == N.way[D.hop * 2 + 2] && !young[0].Busy ? $"Call your young one ({RB})." : "Fly ahead to the next branch." : "", _ => young[0].Hunting ? "Watch." : Held || flag ? "Fly back to the branch and watch." : "Show it how: catch something in the glade." };
        /// <summary>Where to go now.</summary>
        public Vector3? Mark => D.step switch { 0 => Spot(Lookout) + Vector3.up * 5, 2 or 3 => raider.State is not (OwlRaider.S.Away or OwlRaider.S.Leave) ? (Vector3?)null : Lost ? Known ? young[0].At + Vector3.up * 5 : (Vector3?)null : Held ? Porch + Vector3.up * 5 : null, 5 => D.hop < 3 ? Spot(N.way[D.hop * 2 + 2]) + Vector3.up * 5 : null, 6 => Held && P.State == Flier.S.Flying ? Spot(Lookout) + Vector3.up * 5 : null, _ => null };
        int? Only => D.step switch { 0 or 1 => Lookout, 2 or 3 => Lost ? (int?)null : Held || raider.State != OwlRaider.S.Away ? N.porch : Lookout, 5 => D.hop < 3 ? N.way[D.hop * 2 + 2] : (int?)null, 6 => Lookout, _ => null };
        // ---------------------------------------------------------------- steps
        public void Enter(int s, bool fresh = false)
        {
            D.step = s; StepT = 0; flag = false; Known = chased = false; fallT = 3; slips = 0; wait = -1; Prompt = null; if (Held) { Held.Eaten(); Held = null; P.Full = false; } if (s != 3) raider.Go(); if (s != 4) rival.Go(); foreach (var p in prey) p.Away(); Daylight.I.rain = s == 3 ? 1 : 0; Daylight.I.hour = s switch { 0 or 1 => 20.6f, 2 => 21.2f, 3 => 22.5f, 4 => 2.2f, 5 => 2.6f, _ => 3.4f };
            Vector3 nl = Vector3.forward, n0 = N.nest + new Vector3(-2.2f, 0, .4f), n1 = N.nest + new Vector3(2.4f, 0, -.6f); bool gone = s == 6 || s == 5 && D.hop > 0; young[0].Put(s == 6 ? Spot(N.way[7]) : gone ? Spot(N.way[D.hop * 2 + 1]) : n0, nl); young[1].Put(n1, nl);
            if (fresh) { int at = s is 0 or 2 or 3 ? N.porch : s == 5 ? D.hop == 0 ? N.porch : N.way[D.hop * 2] : Lookout; Vector3 f = Spot(at), to = s == 0 || s == 2 || s == 3 ? Spot(Lookout) : N.glades[0]; to.y = f.y - (s is 1 or 6 or 4 ? 46 : 6); P.Place(f, Vector3.up, to - f - Vector3.up * Flier.Tall * .5f); }
            if (Hunts) foreach (var p in prey) p.Out(); if (s == 1) First().Know(0); if (s == 4) rival.Come(N.glades[0], Seat()); Save();
        }
        /// <summary>The other owl sits high at the far side of the glade.</summary>
        Vector3 Seat() { Vector3 g = N.glades[0]; for (int a = 0; a < 12; a++) { Vector3 q = new Vector3(g.x, 70, g.z) + Quaternion.Euler(0, 60 + a * 30, 0) * Vector3.forward * (g.y * .95f); int i = N.perches.Nearest(q, 45); if (i >= 0) return Spot(i); } return Spot(Lookout); }
        OwlPrey First() => prey.Where(p => !p.tree).OrderBy(p => Far(p.At, Spot(Lookout))).First();
        void Next(int s, string say, bool fresh = false) { Sfx.Play("grown", .5f); Enter(s, fresh); Say(say, 9); }
        /// <summary>A night is over: dark, and the next one begins on the branch before the nest.</summary>
        void Dawn(int s, string card) { Card = card; cardT = 7; fade = Black = 1; Enter(s, true); Sfx.Play("grown", .5f); hint = 20; }
        public void Save() { if (Dead || Ending) return; try { Directory.CreateDirectory(Path.GetDirectoryName(file)); D.day = Night; File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } } void OnApplicationQuit() { Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p) Save(); }
        // ---------------------------------------------------------------- what happens
        void Shock(float d) { D.health -= d; D.hits++; HurtT = 1; sinceHit = 0; P.Shake = .8f; Pad.Rumble(.8f, .6f); rumble = .3f; }
        void Die(string how) { Dead = true; P.Locked = true; Card = $"{how}\nYou wake on the branch before your nest. What you have brought is still there."; cardT = 5; } void Again() { Dead = false; D.lives++; D.health = 1; P.Locked = false; int r = raider.Hits; Enter(D.step, true); if (D.step == 3 && D.raided && D.fed < Want && !flag) flag = true; Say(Aim(), 7); }
        public void Bitten() { if (Dead) return; Shock(.24f); Sfx.Play("stalker_growl", .8f); OwlAir.I?.Puff(P.Eye + P.Look * 4); if (D.health <= 0) Die("The Vulpavus bit you badly."); else Say("It was waiting for you. Strike while it climbs, not while it shows its teeth.", 5); }
        public void Reared() { if ((P.Eye - raider.At).magnitude < 120) Once("rear" + raider.Hits, "It shows its teeth. Wait until it climbs on.", 3); }
        public void Raided(bool won) { if (won) { fallT = 8; if (D.fed > 0) D.fed--; Say("It took one meal out of the nest. The young had crept into the back, and they are safe.", 7); D.raided = true; Save(); return; } OwlAir.I?.Puff(raider.At); Pad.Rumble(.6f, .6f); rumble = .2f; if (raider.Hits >= raider.Need && raider.after) { chased = true; Sfx.Play("grown", .5f); Say("The Vulpavus climbs down. Your young one is safe now.", 5); } else if (raider.Hits >= raider.Need) { D.raided = true; fallT = 3.5f; Sfx.Play("grown", .5f); Say("It has had enough, and climbs down.", 5); Save(); } else Say(raider.Hits == 1 ? "A good strike! It slipped. Turn round and come again." : "Once more!", 4); }
        public void Drove() { OwlAir.I?.Puff(rival.At, 24); Pad.Rumble(.6f, .6f); rumble = .2f; if (rival.Hits >= OwlRival.Need) { wait = 3.5f; if (!D.done) Music.Swell(8); Say("It gives up. The glade is yours again.", 5); } else Say(rival.Hits == 1 ? $"It flies up. Follow it: beat your wings with {RT}." : "Once more!", 5); }
        public void Bolted(OwlPrey p) { D.bolted++; if ((p.At - P.Eye).magnitude < 150) Once("bolt" + Mathf.Min(1, D.bolted / 4), P.Beating ? $"It heard your wings. Near your prey let go of {RT} and only glide." : P.Speed > 100 ? $"You came too fast, and it heard the air rush. {LT}: slow down." : "It heard you. Near your prey, only glide.", 5); }
        public void Rustled(OwlPrey p, float d)
        {
            float a = Vector3.Angle(P.Look, p.At - P.Eye); if (p.Sure > 0) { p.Know(Mathf.Max(p.Sure, 14)); return; } if (!(P.Listening ? a < 22 : P.State == Flier.S.Flying && a < 34)) return; p.Heard += P.Listening ? .36f : .3f;
            if (p.Heard >= 1) { p.Know(24); Sfx.Play("pickup", .5f); if (D.step == 1) Next2(); else Once("know", $"You know where it is. Glide down without beating your wings.", 5); } else if (D.step == 1) Once("hear", "There! Look straight at the rings, and keep listening.", 5);
        }
        void Next2() { D.step = 2; StepT = 0; Save(); Say($"Something small, feeding in the leaves. {A}: take off, glide down at it, and press {A} again to strike.", 10); }
        void Got(OwlTarget t)
        {
            if (t is not OwlPrey p) return; D.caught++; Held = p; Sfx.Play("owl_catch", .8f); Pad.Rumble(.7f, .7f); rumble = .2f; if (D.step == 6) { wait = .6f; Say("The young one has seen it all. Fly back to the branch, and watch what it does.", 7); return; } Say(D.caught == 1 ? $"You have it! {RT}: beat your wings and climb. The mark shows the way to the nest." : "You have it. Back to the nest.", 6);
        }
        void Give()
        {
            Held.Eaten(); Held = null; P.Full = false; D.fed = Mathf.Min(Want, D.fed + 1); Sfx.Play("owlet_eat", .7f); Sfx.Play("crunch", .3f); D.health = Mathf.Min(1, D.health + .3f); Save(); if (D.fed >= Want && (D.step != 3 || D.saved)) { wait = 2.5f; Say("Both are full. They sleep now.", 4); return; }
            if (D.step == 3 && !flag && !D.raided) { flag = true; beatT = 7; } if (D.fed >= Want) { Say("Good. But one of them is not in the nest.", 4); return; } Say(D.fed == 1 ? "One meal for two. They want more." : "One more, and they are full.", 5);
        }
        void Arrived() { if (D.step == 0 && Far(P.Perch, Spot(Lookout)) < 26) { Next(1, $"The glade lies under you, and you see almost nothing. But you can hear. Hold {LT}: listen."); return; } if (D.step == 5 && D.hop < 3 && P.PerchIx == N.way[D.hop * 2 + 2]) Say($"{RB}: call your young one.", 6); }
        // ---------------------------------------------------------------- the second night: one of the young has fallen out of the nest
        void Fall(float dt)
        {
            if (!D.raided || D.saved) return; var y = young[0]; if (y.Mode == OwlYoung.M.Sits) { if (raider.State == OwlRaider.S.Away && (fallT -= dt) < 0) { y.Drop(Ground()); Known = chased = false; Say($"One of your young has fallen out of the nest in the fright! Listen where it calls: {LT} on a branch.", 8); hint = 16; } return; }
            float d = (y.At - P.Eye).magnitude; if (!Known && Time.time - y.Rang < .1f && (d < 60 || P.Listening && Vector3.Angle(P.Look, y.At - P.Eye) < 30)) { Known = true; Sfx.Play("pickup", .5f); Say("There it sits, on the ground. Fly down to it.", 5); }
            if (y.Mode == OwlYoung.M.Fallen && !y.Busy && d < 46) { Known = true; y.Climb(); Say(slips == 0 ? "It has seen you. It cannot fly yet, but it can climb: it hops back to your tree." : "It tries again.", 6); }
            if (y.Mode == OwlYoung.M.Climbs && !chased && slips < 2 && y.Y > 16 && raider.State == OwlRaider.S.Away) { raider.Come(y); if (!D.done) Music.Swell(8); Say("The Vulpavus is back, and it climbs after your young one! Strike it.", 6); }
        }
        /// <summary>It was right behind the young one, which let go and fluttered down.</summary>
        public void Grabbed() { slips++; young[0].Drop(Ground()); Say("Your young one let go and fluttered down. It is not hurt. Fly to it again.", 6); }
        void Home0() { if (D.step != 3) return; D.saved = true; Known = false; Sfx.Play("grown", .7f); Save(); if (D.fed >= Want) { wait = 2.5f; Say("It is back in the nest. Both are full, and they sleep.", 5); } else Say("It is back in the nest. One more meal, and the night is done.", 6); }
        /// <summary>An open place on the ground, not far from the tree.</summary>
        Vector3 Ground() { Vector3 o = Quaternion.Euler(0, OwlYoung.Side, 0) * Vector3.forward; for (int i = 0; i < 24; i++) { Vector3 q = OwlLand.On(N.trunk + Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * (12 + i * 3), 0) * o * (62 - i)); if (!Physics.CheckSphere(q + Vector3.up * 5, 4) && !Physics.Linecast(q + Vector3.up * 3, N.trunk + o * 18 + Vector3.up * 3, ~(1 << 2), QueryTriggerInteraction.Ignore)) return q; } return OwlLand.On(N.trunk + o * 34); }
        void YoungFed() { Sfx.Play("grown", .7f); Say("Its first catch!", 4); wait = 3; }
        void Update()
        {
            if (Guide.Over(Paused)) return; if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) { Paused = false; Chapters.Open(null); } return; }
            float dt = Time.deltaTime; NoteT -= dt; HurtT -= dt * 1.2f; sinceHit += dt; if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0); Sounds(dt); if (Ending) { End(dt); return; }
            if (Card != null && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) { Card = null; if (Dead) Again(); else if (StepT < 1) Say(Aim(), 7); } if (Card != null && !Dead && cardT < 6.5f && (Pad.Jump || Pad.Use)) cardT = 0; P.Locked = Dead || Card != null || young[0].Hunting; fade = Mathf.MoveTowards(fade, 0, dt * .45f); Black = Mathf.Max(fade, Mathf.MoveTowards(Black, Dead && cardT < 3 ? 1 : 0, dt * .9f)); if (Dead || Card != null) return; StepT += dt; if (sinceHit > 5) D.health = Mathf.Min(1, D.health + dt * (P.State == Flier.S.Perched ? .05f : .01f));
            P.only = Only; Prompt = P.Target && P.State == Flier.S.Flying && !P.Striking ? $"{A}  Strike" : P.HasPerch && P.State == Flier.S.Flying ? $"{A}  Land" : P.State == Flier.S.Perched && P.Target ? $"{A}  Take off, then {A} again to strike" : null; Story(dt); if (P.Edge) Once("edge", "Your hunting ground ends here. You turn back.", 4); if (P.Stamina < .12f) Once("tired", "Your wings are tired. Glide, or rest on a branch.", 5);
            if (Held && ((P.Eye - Porch).magnitude < 15 || (P.Eye - N.nest).magnitude < 24 || P.State == Flier.S.Perched && (P.Eye - N.nest).magnitude < 40) && D.step is 2 or 3 && Held) Give();
            if (NoteT < 0 && (hint -= dt) < 0) { hint = 26; Say(D.step switch { 0 => P.State == Flier.S.Perched ? $"{A}: take off. You fly where you look." : $"{RT}: beat your wings to go faster and higher. {A}: land on the branch you look at.", 1 => $"Hold {LT}, and turn to where the rings come from.", 2 or 3 => Held || Lost ? Aim() : P.State == Flier.S.Perched ? $"Hold {LT} on a branch: you hear much further." : "Find a branch over the glade and listen from there.", 5 => Aim(), _ => Aim() }, 6); }
        }
        void Story(float dt)
        {
            switch (D.step)
            {
                case 0: if (StepT > .5f) Once("start", $"{A}: take off. You fly where you look. The mark shows the branch at the glade.", 9); if (P.State == Flier.S.Flying) { Once("fly", $"Without beating your wings you make no sound, but you sink. {RT}: beat your wings.", 7); if (Far(P.Eye, Spot(Lookout)) < 90) Once("land", $"Look at the branch and press {A}: land.", 6); } break;
                case 1: if (P.State != Flier.S.Perched) Once("sit", "You hear best when you sit still. Land on a branch.", 5); break;
                case 2: if (wait > 0 && (wait -= dt) < 0) { D.fed = 0; D.raided = D.saved = false; Dawn(3, "THE SECOND NIGHT\nIt rains. You hear less, but they hear you less too."); } break;
                case 3:
                    if (flag && !D.raided && raider.State == OwlRaider.S.Away && (beatT -= dt) < 0) { raider.Come(); if (!D.done) Music.Swell(10); Sfx.At("owlet_beg", N.nest, 1, 600); Say("Your young are crying! A Vulpavus climbs to the nest. Strike it with your feet.", 7); }
                    Fall(dt); if (wait > 0 && raider.State is OwlRaider.S.Away or OwlRaider.S.Leave && (wait -= dt) < 0) Dawn(4, "WEEKS LATER\nThe young have feathers now. And somebody else has found your glade."); break;
                case 4: if (StepT > .6f) Once("rival", "Another owl sits at your glade. Fly at it, and strike.", 7); if (wait > 0 && (wait -= dt) < 0) { D.hop = 0; Dawn(5, "THE SAME NIGHT\nOne of your young stands at the edge of the nest. It is time."); } break;
                case 5:
                    { var y = young[0]; if (!flag) { flag = true; Say("Fly ahead to the next branch, and call it from there.", 7); } if (D.hop < 3 && Pad.Sniff && !y.Busy) { Sfx.Play("owl_hoot", .6f); int w = N.way[D.hop * 2 + 2]; if (P.State == Flier.S.Perched && P.PerchIx == w) { y.FlyTo(Spot(N.way[D.hop * 2 + 3])); D.hop++; Say(D.hop == 1 ? "It jumps! It can fly!" : D.hop == 2 ? "It comes after you." : "It has come all the way.", 4); } else Say("It waits until you sit on the next branch.", 3); } if (D.hop == 3 && !y.Busy && StepT > 2) { if (wait < 0) wait = 1.5f; else if ((wait -= dt) < 0) Next(6, "Now show it how it is done. Listen, glide, and strike."); } } break;
                case 6:
                    if (young[0].Hunting) P.Soft(young[0].transform.position, 1 - Mathf.Exp(-dt * 5)); if (!flag && wait > 0 && P.State == Flier.S.Perched && (P.Eye - young[0].transform.position).magnitude < 90 && (wait -= dt) < 0) { flag = true; wait = -1; Held.Eaten(); Held = null; P.Full = false; var q = prey.Where(p => !p.tree && p.State is OwlPrey.S.Feed or OwlPrey.S.Walk).OrderBy(p => (p.At - young[0].transform.position).sqrMagnitude).FirstOrDefault(); if (!q) { q = prey[0]; q.Out(); } q.Know(20); young[0].Hunt(q); Say("And now it tries by itself.", 5); } else if (flag && wait > 0 && (wait -= dt) < 0) Finish(); break;
            }
        }
        void Finish() { Ending = true; D.done = true; endT = 0; scene = 0; P.Locked = true; try { File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException) { } Chapters.Done("Owl"); Prompt = Card = Note = null; NoteT = 0; Words.Clear(); Music.Swell(80); }
        void End(float dt)
        {
            endT += dt; if (scene == 0) { Black = Mathf.MoveTowards(Black, 1, dt * .5f); if (endT < 3) return; scene = 1; endT = 0; foreach (var p in prey) p.Away(); Vector3 f = Porch; P.Place(f, Vector3.up, new Vector3(0, -.05f, 1)); young[0].Put(Near(f + new Vector3(3, 0, 11)), Vector3.back); young[1].Put(Near(f + new Vector3(-3, 0, 17)), Vector3.back); Daylight.I.hour = 5.3f; return; }
            Daylight.I.hour = Mathf.MoveTowards(Daylight.I.hour, 7.3f, dt * .11f); Black = Summary ? .8f : Mathf.MoveTowards(Black, 0, dt * .4f); P.Soft(P.Eye + new Vector3(Mathf.Sin(endT * .2f) * 5, 1.5f, 20), dt * .8f); Card = Summary ? Card : endT is > 2 and < 9 ? "The sun comes up. Tonight they hunt for themselves." : endT is > 10.5f and < 18 ? "In 1990 somebody found the bones of an owl in the Bighorn Basin in Wyoming.\nThirty years later it got its name: Primoptynx." : null;
            if (endT > 11 && !flag) { flag = true; young[0].FlyTo(Spot(N.way[2])); } if (endT < 19) return; if (!Summary) { Summary = true; Card = $"END OF THE OWL CHAPTER\n \nMost of the skeleton of Primoptynx was found, but almost nothing of the head. Its face here is our own.\nTwo claws on each foot were much larger than the others, as in hawks. Owls of today do not have that.\nSo it probably killed with its feet, and not with its beak as owls mostly do now.\nHunting at night, flying without a sound and hunting by ear are taken from owls of today.\nEarly owls may have been less active at night. That is not settled.\nThe nest, the other owl and the Vulpavus that climbs to it are our own story.\nYoung owls of today that fall from the nest often do climb back up the tree, with claws, beak and wings.\n \n{A}   Back to the chapters"; return; } if (Pad.Jump || Pad.Use) Chapters.Open(null);
        }
        Vector3 Near(Vector3 q) { int i = N.perches.Nearest(q, 30); return i < 0 ? q : Spot(i); }
        void Sounds(float dt) { float r = Daylight.I.rain, hush = P.Listening ? .35f : 1, day = Mathf.InverseLerp(5.2f, 6.4f, Daylight.I.hour) * (Daylight.I.hour < 12 ? 1 : 0); aNight.volume = Mathf.Lerp(aNight.volume, .42f * hush * (1 - r * .6f) * (1 - day), dt * 3); aDawn.volume = Mathf.Lerp(aDawn.volume, .5f * day * (Ending ? 1 : 0), dt * 2); aRain.volume = Mathf.Lerp(aRain.volume, r * .6f * hush, dt * 3); aAir.volume = Mathf.Lerp(aAir.volume, P.State == Flier.S.Perched ? 0 : Mathf.Clamp01((P.Speed - 35) / 90) * .5f, dt * 4); aHeart.volume = Mathf.Lerp(aHeart.volume, !Dead && !Ending && raider.State is OwlRaider.S.Climb or OwlRaider.S.Rear ? .4f : 0, dt * 2); }
    }
}
