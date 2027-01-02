using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The early ape's chapter: one day in the trees with the group, a night in a nest of branches, and the morning the ash falls.
    // Every danger is announced, and there is always an answer: a second hand, the trunk, a tree, the voices of the others.
    public sealed class ApeRules : MonoBehaviour
    {
        public static ApeRules I { get; private set; } [System.Serializable] public sealed class Data { public int day = 1, step, eaten, lives = 1, falls, saves, hits, scared, broke; public float hour = 7, food = .5f, health = 1; public bool done, seen, sensed; }
        public static readonly (string name, string what)[] Gifts = { ("Stronger hands", "Australopithecus digs faster and carries a fourth stone"), ("Longer arms", "Australopithecus reaches further for food and stones"), ("Good balance", "Australopithecus climbs trees faster") };
        public Data D = new Data(); public Cousins kin; public Cousin child; public Hyain hunter; public BigEagle eagle; public GameObject fruit; public ParticleSystem ashFall; public string Note, Prompt, Card; public float NoteT, HurtT, Black, Fear; public bool Dead, Paused, Ending, Choosing, Summary, Resting; public int OfferAt; public float Listening { get; private set; } public const int Last = 7;
        public sealed class Fruit { public Vector3 at; public int tree; public bool low, gone; public GameObject o; } public readonly List<Fruit> fruits = new List<Fruit>(); public List<int> Route; public int T1, T2, T3, T4, Edge, Far, Gap, GapA, GapB; public Limber Bridge { get; private set; } public float Held { get; private set; } public bool ChildGoes { get; private set; }
        Ape P; Woods W; string file; float cardT, stepT, rumble, hurtWait, hint = 18, callWait, restT, quake = 20, treeWait, markWait, mended; bool told, told2; int cur, ground, picks; Vector3? mark; readonly Queue<(string s, float t)> reel = new Queue<(string, float)>(); AudioSource aDay, aNight, aHeart, aAsh; readonly Dictionary<Limber, float> broken = new Dictionary<Limber, float>();
        public bool Peace => Dead || Ending || Resting || Card != null; public bool On => D.step is 4 or 7; public bool EagleMay => D.step is 2 or 3 or 5 && Card == null; public float StepT => stepT; public bool OnGround => P.Grounded && P.Ground == "litter"; public float Height => P.Feet.y - Woods.Floor(P.Feet).y; public Vector3? Mark => mark;
        static string X => Pad.N("X", "E"); static string A => Pad.N("A", "Space"); static string Y => Pad.N("Y", "Q"); static string RB => Pad.N("Right bumper", "R"); static string LT => Pad.N("Left trigger", "Left mouse button"); static string RT => Pad.N("Right trigger", "Right mouse button");
        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "ape.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.done) D = new Data { seen = true, sensed = true }; }
        void Start()
        {
            P = Ape.I; W = Woods.I; Daylight.I.running = false; Daylight.I.hour = D.hour; Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; Plan();
            P.Stepped = s => Sfx.Play(P.Ground == "litter" ? "step_litter" : "step_bark", s > 20 ? .6f : .35f, .12f); P.Gripped = i => { Sfx.Play("ape_grip", .6f, .12f); if (P.Vel.y < -26) { D.saves++; Say("Caught it!", 2); P.Shake = .3f; } }; P.Slipped = i => Sfx.Play("ape_alarm", .6f); P.Pulled = () => Sfx.Play("climb_tree", .35f, .12f); P.Jumped = () => Sfx.Play("jump", .5f); P.Landed = Fell;
            foreach (var l in W.limbers) { l.Creak = b => { Sfx.At("branch_creak", b.Tip, 1, 160, .15f); if (P.Under == b || P.hand[0].limb == b || P.hand[1].limb == b) { Pad.Rumble(.25f, .1f); rumble = .2f; if (NoteT < 1) Say("This branch is giving way! Get off it.", 3); } }; l.Snap = b => { D.broke++; Sfx.At("branch_crack", b.Tip, 1, 260); P.Shake = .4f; broken[b] = 25; if (P.Under == b || !P.Grounded) Say($"It breaks! {LT} or {RT}: grab something!", 4); }; }
            var c = P.cam.transform; aDay = Sfx.Loop("forest_day", c); aNight = Sfx.Loop("forest_night", c); aAsh = Sfx.Loop("ash_wind", c); aHeart = Sfx.Loop("heart", c); eagle.Hold(1e6f); Enter(D.step, true);
            if (!D.seen) { Card = "EAST AFRICA, 18 MILLION YEARS AGO\nYou are Ekembo, one of the first apes. You have no tail to balance with, but you have strong hands.\nThis forest grows at the foot of a volcano."; cardT = 9; D.seen = true; } else Say($"Day {D.day}. " + Aim(), 8);
        }
        /// <summary>The way through the forest, and which tree is used for what.</summary>
        void Plan()
        {
            int home = W.Tree(W.home); Edge = home; float b = -1e9f; for (int i = 0; i < W.trunk.Length; i++) if (W.trunk[i].z < 860 && i != home) { var t = W.Trees(home, i); if (t.Count == 0) continue; if (W.trunk[i].z > b) { b = W.trunk[i].z; Edge = i; } }
            Route = new List<int> { home }; var ks = W.Trees(home, Edge); foreach (int k in ks) Route.Add((int)W.link[k].z == Route[^1] ? (int)W.link[k].w : (int)W.link[k].z); int n = Route.Count; int g = -1; for (int i = 1; i < n - 3 && g < 0; i++) { var e = W.link[ks[i]]; float m = (W.place[(int)e.x] - W.place[(int)e.y]).magnitude; if (W.Thin(ks[i]) && m > 17 && m < 46) g = i; } if (g < 0) g = Mathf.Min(1, n - 2);
            Gap = ks[g]; T1 = Route[g]; T2 = Route[g + 1]; T3 = Route[Mathf.Min(g + 2, n - 1)]; T4 = Route[Mathf.Min(g + 3, n - 1)]; { var e = W.link[Gap]; bool f = (int)e.z == T1; GapA = (int)(f ? e.x : e.y); GapB = (int)(f ? e.y : e.x); } Bridge = W.Thin(Gap); Far = Enumerable.Range(0, W.trunk.Length).Where(i => W.trunk[i].z > 960 && W.Seats(i, W.trunk[i], 8, 50, 260).Count > 3).OrderBy(i => (W.trunk[i] - W.trunk[Edge]).sqrMagnitude).DefaultIfEmpty(Edge).First();
            Grow(home, 6); Grow(T1, 9); Grow(T2, 3); Grow(T4, 6); Vector3 u = W.trunk[T3]; for (int i = 0; i < 7; i++) { float a = i * 2.4f; Vector3 q = Woods.Floor(u + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (34 + i * 7)); Plant(q + Vector3.up * .6f, T3, true); } if (Pad.Scripted) Debug.Log($"[Ape] route {string.Join(" ", Route)}; fruit {T1}, gap {Gap} to {T2}, ground {T3}, night {T4}, edge {Edge} at {W.trunk[Edge]:0}, far {Far} at {W.trunk[Far]:0}, bridge {(Bridge ? Bridge.Total : 0):0} long");
        }
        void Grow(int tree, int n) { var by = tree == W.Tree(W.home) ? W.place[W.home] : W.place[W.Seats(tree, W.trunk[tree] + Vector3.up * 130, 5)[0]]; foreach (int i in W.Seats(tree, by, 12).Where(q => q != W.home).Take(n)) Plant(W.place[i] + W.up[i] * .9f, tree, false); }
        void Plant(Vector3 p, int tree, bool low) { var o = Instantiate(fruit, p, Quaternion.Euler(Random.Range(-25, 25), Random.Range(0, 360), 0), transform); o.SetActive(true); o.transform.localScale *= 1.6f; foreach (var r in o.GetComponentsInChildren<Renderer>()) { r.material.SetFloat("_Glow", .5f); r.material.SetColor("_Tint", new Color(1.7f, .66f, .36f)); /* ripe: not as green as the leaves */ } fruits.Add(new Fruit { at = p, tree = tree, low = low, o = o }); }
        void Say(string s, float t = 6) { Note = s; NoteT = t; Words.Say(s, t); }
        public string Aim() => D.step switch { 0 => $"Eat three ripe fruits in this tree ({Mathf.Min(picks, 3)} of 3).", 1 => "Follow the group to the next fruit tree.", 2 => $"Eat four fruits here ({Mathf.Min(picks, 4)} of 4). Keep an eye on the sky.", 3 => ChildGoes ? "Hold on until the child is across." : P.Under ? $"Hold the other tree with {RT}, and stand still." : "The child does not dare to cross. Walk out on the thin branch.", 4 => picks >= 3 ? "Climb back up the tree: walk up to the trunk and keep pushing forward." : $"The ripest fruit has fallen. Climb down and eat three ({Mathf.Min(picks, 3)} of 3).", 5 => "Follow the group to the sleeping tree, and make a nest for the night.", 6 => "The forest is dying under the ash. Follow the group to the edge.", _ => "Climb down, run across the open ground, and climb the marked tree on the far side." };
        static readonly float[] Hours = { 8.2f, 9.6f, 11.2f, 13, 15.6f, 18.6f, 9, 10 };

        // ---------------------------------------------------------------- the day, step by step
        Vector3 Seat(int tree) { var s = W.Seats(tree, W.trunk[tree] + Vector3.up * 130, 6); return W.place[s[0]] + Vector3.up; }
        public void Enter(int s, bool fresh = false)
        {
            D.step = s; stepT = 0; told = told2 = false; hint = 16; picks = 0; ChildGoes = false; Held = 0; hunter.Away(1e9f); eagle.Hold(s == 2 ? 26 : s is 3 or 5 ? 70 : 1e6f); P.Stay = null; int home = Route[0]; if (fresh) { D.hour = s == 0 ? 7 : s == 6 ? 7.2f : Hours[s - 1]; Daylight.I.hour = D.hour; }
            if (fresh) foreach (var f in fruits) { f.gone = false; f.o.SetActive(true); }
            switch (s)
            {
                case 0: if (fresh) { P.Place(W.place[W.home] + Vector3.up, Vector3.forward); kin.PutAt(home, W.place[W.home]); } break;
                case 1: if (fresh) { P.Place(W.place[W.home] + Vector3.up, Vector3.forward); kin.PutAt(home, W.place[W.home]); } kin.GoTo(T1, W.place[GapA]); break;
                case 2: if (fresh) { P.Place(Seat(T1), Vector3.forward); kin.PutAt(T1, W.place[GapA]); } break;
                case 3: if (fresh) { P.Place(Seat(T1), W.place[GapA] - W.trunk[T1]); kin.PutAt(T1, W.place[GapA]); } kin.GoTo(T2, W.place[GapB]); P.Stay = Bridge; break;
                case 4: if (fresh) { P.Place(Seat(T2), Vector3.forward); kin.PutAt(T2, W.place[GapB]); } kin.GoTo(T3, W.trunk[T3] + Vector3.up * 100); break;
                case 5: if (fresh) { P.Place(Seat(T3), Vector3.forward); kin.PutAt(T3, W.trunk[T3] + Vector3.up * 100); } kin.GoTo(T4, W.trunk[T4] + Vector3.up * 130); break;
                case 6: if (fresh) { P.Place(Seat(T4), Vector3.forward); kin.PutAt(T4, W.trunk[T4] + Vector3.up * 130); } kin.GoTo(Edge, W.trunk[Edge] + new Vector3(0, 100, 40)); quake = 6; for (int i = Route.IndexOf(T4) + 1; i + 1 < Route.Count; i += 2) { var ks = W.Trees(Route[i], Route[i + 1]); if (ks.Count == 1) { var l = W.Thin(ks[0]); if (l) { l.weak = true; l.hold = .95f; } } } break;
                case 7: if (fresh) { P.Place(Seat(Edge), Vector3.forward); kin.PutAt(Edge, W.trunk[Edge] + new Vector3(0, 100, 40)); } break;
            }
            // the child sits by the way over until you help it; before and after, it stays with the others
            if (s < 3) child.Put(W.Seats(s == 2 ? T1 : home, W.place[s == 2 ? GapA : W.home], 7)[0]); else if (s == 3) child.Put(GapA); else if (fresh) child.Put(W.Seats(kin.Tree, W.place[GapB], 7)[0]); if (s == 1) child.GoTo(W.Seats(T1, W.place[GapA], 7)[0]); if (s is 4 or 5 or 6) child.GoTo(W.Seats(s == 4 ? T3 : s == 5 ? T4 : Edge, W.trunk[s == 4 ? T3 : s == 5 ? T4 : Edge] + Vector3.up * 120, 7)[0]); Save();
        }
        void Next(int s) { Sfx.Play("grown", .5f); Enter(s); Say(Aim(), 9); }
        public void Save() { if (Dead || Ending || Resting) return; D.hour = Daylight.I.hour; try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } } void OnApplicationQuit() { Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p) Save(); }

        // ---------------------------------------------------------------- dangers
        void Fell(float hit)
        {
            Sfx.Play("land", Mathf.Clamp01(hit / 50), .1f); if (hit < 52 || Peace) return; float k = (hit - 45) / 80 * (Chapters.ApeGift == 2 ? .7f : 1); D.falls++; P.Shake = 1; Pad.Rumble(1, .7f); rumble = .4f; Sfx.Play("ape_hurt", .8f); Hurt(k, "The fall was too deep."); if (!Dead) Say(OnGround ? "A hard fall. Get back up a tree before something hears you." : "A hard landing. Hold on with a hand next time.", 6); if (P.Ground == "litter" && hunter.State == Hyain.S.Away && D.step > 0) hunter.hold = 14;
        }
        void Hurt(float k, string how) { D.health -= k; HurtT = 1; if (D.health <= 0) Die(how); }
        public void Heard(Hyain h) { Pad.Rumble(.4f, .2f); rumble = .4f; Say(OnGround ? "Something big is walking about down here. Get to a trunk!" : "Something big is walking about below.", 6); }
        public void Hunted(Hyain h) { Pad.Rumble(.6f, .3f); rumble = .5f; Say($"HYAINAILOUROS has seen you! Climb the nearest tree!   {X}: call the group", 5); }
        public void Charged(Hyain h) { P.Shake = .3f; Pad.Rumble(.8f, .5f); rumble = .6f; if (NoteT < 2) Say($"It is coming! Up a trunk, or {X}: call the others!", 3); }
        public void Safe_() { Say("Its jaws snap shut below you. It cannot climb.", 5); }
        public void Bitten(Vector3 dir) { if (Dead || hurtWait > 0) return; hurtWait = 3; D.hits++; P.Shake = 1; Pad.Rumble(1, .8f); rumble = .5f; Sfx.Play("ape_hurt", .9f); P.Push(dir * 26 + Vector3.up * 14); Hurt(.42f, "Hyainailouros caught you."); if (!Dead) Say("It threw you to the ground. It shakes its head: now, climb!", 5); }
        public void Circling() { Say("A great shadow passes over the leaves. Go to the trunk, or under a limb.", 6); } public void Diving() { Say($"THE EAGLE! To the trunk! Or hold on with {RT} and drop below the branch with {A}!", 4); Pad.Rumble(.5f, .5f); rumble = .4f; } public void EagleGone(bool dived) { Say(dived ? "It missed you." : "The eagle has lost sight of you.", 4); }
        public void Clawed(Vector3 dir) { if (Dead || hurtWait > 0) return; hurtWait = 3; D.hits++; P.Shake = 1; Pad.Rumble(1, .8f); rumble = .5f; Sfx.Play("ape_hurt", .9f); Hurt(.34f, "The eagle caught you."); if (!Dead) Say("Its claws tore your back. Get close to the trunk.", 5); }
        void Die(string how) { if (Dead) return; Dead = true; P.Locked = true; Card = $"{how}\nAnother of the group goes on, and remembers."; cardT = 5.5f; }
        void Again() { Dead = false; D.lives++; D.health = 1; D.food = Mathf.Max(D.food, .5f); P.Locked = false; P.Stamina = 1; Enter(D.step, true); Say(Aim(), 7); }

        void Update()
        {
            if (Guide.Over(Paused)) return; if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) { Paused = false; Chapters.Open(null); } return; }
            float dt = Time.deltaTime; NoteT -= dt; HurtT -= dt * 1.2f; hurtWait -= dt; callWait -= dt; Listening = Mathf.Max(0, Listening - dt); if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0); Sounds(dt); Ash(dt); if (Ending) { End(dt); return; }
            if (Card != null && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) { Card = null; if (Dead) Again(); } Black = Mathf.MoveTowards(Black, Dead && cardT < 4 || Resting ? 1 : 0, dt * .8f); if (Dead) return; if (Resting) { Sleep(dt); return; } if (Card == null) stepT += dt; float to = Hours[D.step]; if (Daylight.I.hour < to) Daylight.I.hour = Mathf.MoveTowards(Daylight.I.hour, to, dt * .016f);
            D.food = Mathf.Max(0, D.food - dt * (P.Running || P.Hanging ? 1.8f : 1) / 620); if (D.food <= 0) { D.health -= dt / 90; if (D.health <= 0) Die("You starved."); } else if (D.food > .2f) D.health = Mathf.Min(1, D.health + dt * .014f);
            foreach (var l in broken.Keys.ToArray()) if ((broken[l] -= dt) < 0 && (l.transform.position - P.Feet).magnitude > 45) { l.Mend(); broken.Remove(l); } // so that no way is closed for good
            if (Pad.Sniff && Listening < 7) { Listening = 9; D.sensed = true; Sfx.Play("sniff", .4f); } if ((markWait -= dt) < 0) { markWait = .25f; mark = Where(); } Hands(); Story(dt); if (Card == null && NoteT < 0 && (hint -= dt) < 0) { hint = 30; if (D.food < .22f) Say("You are hungry. Look for ripe fruit."); else if (!D.sensed) Say($"{RB}: look round for fruit, danger and your group."); else Say(Aim(), 5); }
        }
        // ---------------------------------------------------------------- where to go
        public int Goal => D.step switch { 0 => Route[0], 1 or 2 => T1, 3 => ChildGoes ? T2 : T1, 4 => T3, 5 => T4, 6 => Edge, _ => Far };
        Vector3? Where()
        {
            if (P.Grounded && !P.OnThin && !OnGround) cur = W.Tree(W.Nearest(P.Feet)); if (D.step == 3) return !P.Under ? W.place[GapA] + Vector3.up * 3 : W.place[GapB] + Vector3.up * 2; if (D.step == 7) return W.trunk[Far] + Vector3.up * 40; if (OnGround) { if (D.step == 4 && picks < 3) return null; return W.trunk[D.step == 4 ? T3 : W.NearestTree(P.Feet)] + Vector3.up * 30; } if (cur == Goal) return null; var ks = W.Trees(cur, Goal); if (ks.Count == 0) return W.trunk[Goal] + Vector3.up * 130;
            var e = W.link[ks[0]]; bool f = (int)e.z == cur; int a = (int)(f ? e.x : e.y), b = (int)(f ? e.y : e.x); bool over = P.OnThin || (P.Feet - W.place[a]).magnitude < 12; if (over) { var l = W.Thin(ks[0]); if (l && !P.Under) { bool own = (l.transform.position - W.place[a]).sqrMagnitude < (l.transform.position - W.place[b]).sqrMagnitude; return own ? l.At(.4f) : l.At(.86f); } return W.place[b] + Vector3.up * 2; } return W.place[a] + Vector3.up * 2;
        }
        public int Current => cur; /// <summary>The fruit you need now, if there is one: the nearest, always marked, also behind you.</summary>
        public Fruit Wanted { get { int need = D.step switch { 0 => 3 - picks, 2 => 4 - picks, 4 => 3 - picks, _ => 0 }; if (need <= 0 || D.step != 4 && cur != Goal) return null; Fruit b = null; float d = 1e9f; foreach (var f in fruits) if (!f.gone && f.tree == Goal && f.low == (D.step == 4)) { float e = (f.at - P.Feet).sqrMagnitude; if (e < d) { d = e; b = f; } } return b; } }
        // ---------------------------------------------------------------- eating, calling, sleeping
        void Hands()
        {
            Prompt = null; if (Card != null) return; var p = new List<string>(); Fruit f = null; float b = 11; foreach (var x in fruits) if (!x.gone) { float m = (x.at - P.Heart).magnitude; if (m < b) { b = m; f = x; } } if (f != null) { p.Add($"{Y}  Eat the fruit"); if (Pad.Eat) { f.gone = true; f.o.SetActive(false); D.eaten++; if (!(D.step == 4 && !f.low)) picks++; D.food = Mathf.Min(1, D.food + .13f); D.health = Mathf.Min(1, D.health + .04f); P.Stamina = Mathf.Min(1, P.Stamina + .3f); Sfx.Play("eat", .7f, .15f); GetHands()?.EatNow(); return; } }
            if (D.step == 5 && (cur == T4 || W.Tree(W.Nearest(P.Feet)) == T4) && P.Grounded && Height > 60 && Daylight.I.hour > 16) { p.Add($"{X}  Bend branches into a nest, and sleep"); if (Pad.Use) { Resting = true; restT = 0; P.Locked = true; Sfx.Play("branch_creak", .5f); hunter.Away(1e9f); eagle.Hold(1e6f); return; } } else if (Pad.Use) Call(); if (P.CanStep) p.Add($"{A}  Step on to the thin branch"); else if (P.CanCross) p.Add($"{A}  Step across to the other tree"); if (P.Holding && P.Grounded) p.Add($"{A}  Let your feet go and hang"); if (p.Count > 0) Prompt = string.Join("        ", p.Take(3));
        }
        Paws paws; Paws GetHands() => paws ? paws : paws = FindAnyObjectByType<Paws>();
        void Call()
        {
            if (callWait > 0) return; callWait = 3; bool hot = hunter.Here && hunter.State is not Hyain.S.Leave && (hunter.At - P.Feet).magnitude < 230; Sfx.Play(hot ? "ape_alarm" : "ape_call", .9f, .06f); if (!hot) { if (NoteT < 0) Say("The others answer.", 3); Sfx.At("ape_call", kin.Centre, .9f, 500, .1f); Listening = Mathf.Max(Listening, 4); return; } if (hunter.Hot && Time.time - lastScare > 13) { lastScare = Time.time; D.scared++; kin.Scream(hunter.Head); hunter.Scare(5); Say("The group screams and throws branches. It stops and looks up. Climb!", 5); } else Say("They are out of breath. Climb!", 3);
        }
        float lastScare = -99;
        // ---------------------------------------------------------------- the story
        void Story(float dt)
        {
            if (Card != null) return; if (OnGround && D.step is not (4 or 7) && hunter.State == Hyain.S.Away && hunter.hold > 1e6f && D.step > 0) hunter.hold = 16; if (P.Stamina < .25f && P.Hanging && NoteT < 0) Say("Your grip is failing. Use both hands, or pull yourself up: look up and push forward.", 3);
            switch (D.step)
            {
                case 0: if (!told && stepT > .5f) { told = true; Say($"Morning in the forest. Walk on the bark, on any side of it. {Y}: eat the ripe fruit", 9); } if (!told2 && picks >= 1) { told2 = true; Say($"{LT} and {RT} are your two hands. Hold one down, and it grips the bark you look at.", 9); } if (picks >= 3) Next(1); break;
                case 1: if (!told && stepT > 9) { told = true; Say("The group crosses where thin branches almost touch. They bend under you, but the green ones hold.", 8); } if (!told2 && P.Under) { told2 = true; Say("Walk out to the thin end. There you step over by yourself.", 6); } if (cur == T1 && P.Grounded && !P.OnThin) Next(2); break;
                case 2: if (picks >= 4 && eagle.Dives + eagle.Hits > 0 && eagle.State == BigEagle.S.Away || picks >= 4 && stepT > 75 && eagle.State == BigEagle.S.Away) Next(3); else if (picks >= 4 && NoteT < 0) Say("Stay a moment. The others are listening to something above the leaves.", 4); break;
                case 3: Child(dt); break;
                case 4: if (stepT > 20 && hunter.State == Hyain.S.Away && hunter.hold > 1e6f && (OnGround || cur == T3 && Height < 60)) hunter.hold = 13; if (!told && cur == T3) { told = true; Say("Listen before you go down. Something on the ground eats apes.", 8); } if (picks >= 3 && Height > 30) Next(5); else if (picks >= 3 && NoteT < 0) Say("That is enough. Walk up to the trunk and keep pushing forward: you climb it.", 6); break;
                case 5: if (cur == T4 && Daylight.I.hour < 18.4f && stepT > 5) Daylight.I.hour = Mathf.MoveTowards(Daylight.I.hour, 18.6f, dt * .12f); if (cur == T4 && NoteT < 0 && Height > 60) Say($"{X}: bend the branches into a nest, and sleep", 5); break;
                case 6: Quake(dt); if (!told && stepT > 9) { told = true; Say("Dry branches break now. When one creaks, get off it quickly.", 8); } if (cur == Edge && P.Grounded && !P.OnThin) Next(7); break;
                case 7: Quake(dt); if (!told && stepT > 9) { told = true; Say("The trees stop here. There is no way round. The great hunter's den is somewhere on the left.", 8); } if (OnGround && hunter.State == Hyain.S.Away && P.Feet.z > W.trunk[Edge].z + 30) { Vector3 q = Woods.Floor(P.Feet + new Vector3(-170, 0, 60)); hunter.Come(P.Feet, 170, q); Heard(hunter); } if (!told2 && P.Feet.z > W.trunk[Edge].z + 40) { told2 = true; kin.Ahead = false; var s = W.Seats(Far, W.trunk[Far] + new Vector3(0, 90, -30), 8, 40, 260); for (int i = 0; i < kin.all.Length; i++) kin.all[i].Dash(Woods.Floor(W.trunk[Far] + new Vector3(i * 5 - 10, 0, -22)), s[i % s.Count]); child.Dash(Woods.Floor(W.trunk[Far] + new Vector3(12, 0, -20)), s[^1]); } if (P.Feet.z > 960 && Height > 42 && P.Grounded) Finish(); break;
            }
        }
        /// <summary>You stand at the thin end, one hand on the other tree. Then the child dares.</summary>
        void Child(float dt)
        {
            if (!told && stepT > 9) { told = true; Say($"Walk out on the thin branch, and hold the other tree with {RT}. Then stand still.", 9); } if (child.Look == null || !ChildGoes) child.Look = P.Eye; bool hold = Bridge ? P.Under == Bridge && P.Holding && P.hand.Any(h => h.on && h.limb != Bridge) : (P.Feet - W.place[GapB]).magnitude < 14;
            if (!ChildGoes) { Held = hold ? Held + dt : Mathf.Max(0, Held - dt); if (hold && Held > 1.2f) { ChildGoes = true; child.pace = 11; child.OnlyCross(Gap, GapA, GapB); Sfx.At("ape_child", child.At, .9f, 200); Say("Hold on! The child is climbing over your back.", 6); } else if (stepT > 16 && (talk -= dt) < 0) { talk = 7; Sfx.At("ape_child", child.At, .9f, 260, .1f); } return; }
            if (!hold) { child.Wait = child.Moving; if (NoteT < 1) Say("Hold the other tree again! The child is waiting.", 2); } else child.Wait = false; if (child.Moving) return; P.Stay = null; Say("It is across. The mother pulls it to her chest.", 5); D.food = Mathf.Min(1, D.food + .05f); Next(4);
        }
        float talk;
        void Quake(float dt)
        {
            if ((quake -= dt) > 0) return; quake = Random.Range(24f, 38); P.Shake = .8f; Pad.Rumble(.9f, .2f); rumble = 1.6f; Sfx.Play("quake", .8f); if (stepT > 4 && NoteT < 1) Say("The ground shakes. Hold on!", 3); foreach (var l in W.limbers) if ((l.transform.position - P.Feet).magnitude < 120 && Random.value < .3f) Sfx.At("branch_creak", l.Tip, .7f, 160, .2f);
        }
        void Ash(float dt)
        {
            float a = D.day > 1 ? 1 : 0; var L = Daylight.I; L.ash = Mathf.MoveTowards(L.ash, a * .55f, dt * .1f); if (ashFall) { var e = ashFall.emission; e.rateOverTime = a * 900; ashFall.transform.position = P.Eye + Vector3.up * 30; }
        }
        void Sleep(float dt)
        {
            restT += dt; if (restT < 3) { P.Locked = true; return; } if (D.day == 1) { D.day = 2; Daylight.I.hour = 7.2f; D.health = 1; D.food = Mathf.Max(.4f, D.food - .2f); Card = "THE NEXT MORNING\nThere is no sun. Something grey and warm is falling through the leaves."; cardT = 6; Sfx.Play("thunder", .7f); if (ashFall) ashFall.Play(); } if (restT < 5) return; Resting = false; P.Locked = false; Enter(6); Say(Aim(), 9);
        }
        void Finish()
        {
            Ending = true; P.Locked = true; Save(); D.done = true; hunter.Away(1e9f); try { File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException) { } Prompt = null; Card = null; NoteT = 0; Words.Clear(); cardT = 7; void R(string s, float t) => reel.Enqueue((s, t)); R("Behind you the ash covers the forest you were born in.\nIt lies soft and deep over the leaves, the fruit and the bones.", 7); R($"You ate {D.eaten} fruits{(D.saves == 0 ? "" : $", caught yourself {(D.saves == 1 ? "once" : D.saves + " times")} in a fall")}, and helped a child across a gap. {(D.lives == 1 ? "You came through it all." : $"{D.lives - 1} of the group did not see the new forest.")}", 7); R("Eighteen million years later, people will dig in that ash and find you.", 6);
        }
        void End(float dt)
        {
            if (cardT > 0 && Card == null && reel.Count == 3) { cardT -= dt; P.Aim(Vector3.Lerp(P.Eye + P.cam.transform.forward * 60, W.trunk[Edge] + Vector3.up * 110, dt * .8f)); return; } Black = Mathf.MoveTowards(Black, 1, dt * .3f); if (Black < .9f) return; if ((cardT = Words.Reel(Card, cardT, dt)) > 0) return; if (reel.Count > 0) { var (s, t) = reel.Dequeue(); Card = s; cardT = t; return; }
            if (!Summary) { Card = null; if (!Choosing) { Choosing = true; OfferAt = 0; } int d = Pad.Pick + Pad.Flick; if (d != 0) { OfferAt = (OfferAt + (d > 0 ? 1 : -1) + Gifts.Length) % Gifts.Length; Sfx.Play("pickup", .4f); } if (Pad.Use || Pad.Jump) { Chapters.KeepApe(OfferAt); Choosing = false; Summary = true; Sfx.Play("grown", .8f); Card = $"END OF THE EKEMBO CHAPTER\n \nPassed on to your descendants: {Gifts[OfferAt].name.ToLower()}.\n \nEkembo lived about 18 million years ago in what is now Kenya. Its bones were found on Rusinga Island,\nin layers of ash from an old volcano, together with the stumps and leaves of a thick forest.\nIt probably had no tail, and it could grip strongly, but it mostly walked on top of the branches on all fours.\nTooth and beak marks on the bones show that meat eaters and big birds of prey fed on these apes.\nThe long swings by the arms, the ape as a bridge and the nest are liberties, taken from the apes of today.\n \n{A}   Go on to Australopithecus        {X}   Back to the chapters"; } return; } if (Pad.Jump) Chapters.Open("Valley"); else if (Pad.Use) Chapters.Open(null);
        }
        void Sounds(float dt)
        {
            float fear = Peace ? 0 : Mathf.Max(hunter.State == Hyain.S.Charge ? 1 : hunter.Hot ? .8f : 0, eagle.Fear * (BigEagle.Sheltered(P) ? .4f : 1), P.Under && P.Under.Strain > .6f ? .7f : 0); Fear = Mathf.MoveTowards(Fear, fear, dt * 1.4f); float n = Mathf.InverseLerp(18.5f, 19.5f, Daylight.I.hour), off = Ending ? .4f : 1, ash = D.day > 1 ? 1 : 0; aDay.volume = Mathf.Lerp(aDay.volume, (1 - n) * (1 - ash * .8f) * .55f * off * (1 - Fear * .4f), dt * 2); aNight.volume = Mathf.Lerp(aNight.volume, n * .5f * off, dt * 2); aAsh.volume = Mathf.Lerp(aAsh.volume, ash * .5f * off, dt * 2); aHeart.volume = Mathf.Lerp(aHeart.volume, Fear * .8f, dt * 3); aHeart.pitch = 1 + Fear * .4f;
        }
    }
}
