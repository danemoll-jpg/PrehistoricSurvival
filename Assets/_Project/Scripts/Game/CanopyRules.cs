using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Prehistoric
{
    // The rules of the primate chapter: four nights through the treetops after your own kind. Each night: eat, dodge the owl and the climbing hunter, and reach the next sleeping hole before the hot day. The third night burns.
    public sealed class CanopyRules : MonoBehaviour
    {
        public static CanopyRules I { get; private set; } public const float Dusk = 19.3f; public const int Nights = 4;
        [System.Serializable] public sealed class Data { public int night = 1, skills, eaten, inAir, leaps, lives = 1, hits; public float hour = Dusk, food = .45f, health = 1; public bool seen, done, offer, listened, young; public float best; public Vector3 at; }
        public Data D = new Data(); public Owl owl; public Stalker[] stalkers; public Kin[] kin; public Kin lost; public GameObject[] models; /* fruit, beetle, moth */ Leaper P; Canopy W; CanopyAir air; string file;
        public sealed class Bit { public int kind; public Vector3 pos, up, home; public Transform t, wl, wr; public Material[] m; public float gone, ph, r; public bool shown; } public readonly List<Bit> food = new List<Bit>(); static readonly string[] Names = { "fruit", "beetle", "moth" }; static readonly float[] Fill = { .13f, .11f, .15f };
        public bool Dead { get; private set; } public bool Ending { get; private set; } public string Prompt { get; private set; } public string Note { get; private set; } public float NoteT { get; private set; } public string Card { get; private set; } public bool Summary { get; private set; } public float HurtT { get; private set; } public float Black { get; private set; } = 1; public bool Paused { get; private set; } public float Listening { get; private set; } public bool Choosing { get; private set; } public int OfferAt { get; private set; } public float Fear { get; private set; } public bool Sleeping { get; private set; }
        public static readonly (string name, string what)[] Skills = { ("Long legs", "Leap a fifth further"), ("Big ears", "Hear hunters sooner and insects from further off"), ("Quick hands", "Catch insects from further away"), ("Sure feet", "Run faster and tire later"), ("Soft steps", "Hunters notice you later") }; int[] offered = new int[0]; public (string, string)[] Offer => System.Array.ConvertAll(offered, i => Skills[i]);
        public bool Has(int skill) => (D.skills & 1 << skill) != 0; public float Quiet => Has(4) ? .7f : 1; public int Goal => Mathf.Min(D.night, W.dens.Length - 1); public Vector3 GoalAt => W.dens[Goal]; public bool Safe => P && W.Den(P.Eye) >= 0; public bool Fire => air && air.Burning; public float FireGap => P.Eye.z - air.Front; public bool Hidden => W.Cover(P.Eye) >= .35f; public float Grab => Has(2) ? 5.6f : 4.2f; public static string Name(int k) => Names[k]; public bool Day => Daylight.I.hour > 5.9f && Daylight.I.hour < 18.6f; public float ToSunrise => Mathf.Repeat(5.9f - Daylight.I.hour, 24);
        float cardT, hurtWait, rumble, hint = 9, sleepT, dawnT, callT = 6, foodT, saveT, endT, heatT, coughT, fall; int hints, oc; bool s1, s2; Bit near; readonly Queue<(string s, float t)> reel = new Queue<(string, float)>(); AudioSource aNight, aDawn, aHeart, aDen, aWind; float dmg = 1, fill = 1, ear = 1;

        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "canopy.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.done) D = new Data { seen = true, listened = true }; D.night = Mathf.Clamp(D.night, 1, Nights); }
        void Start()
        {
            P = Leaper.I; W = Canopy.I; air = GetComponent<CanopyAir>(); Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; int k = Chapters.Kept; bool G(Trait t) => (k & 1 << (int)t) != 0; if (G(Trait.Fur)) dmg = .8f; if (G(Trait.Belly)) fill = 1.2f; if (G(Trait.Nose)) ear = 1.25f; gift = (G(Trait.Legs) ? 1.08f : 1, G(Trait.Breath) ? .7f : 1); Traits();
            Sow(); P.Jumped = () => { Sfx.Play(P.Aimed ? "leap" : "jump", .5f, .1f); D.leaps++; }; P.Landed = v => { Sfx.Play(P.Ground == "litter" ? "land" : "grab", Mathf.Clamp(v / 60, .25f, .7f), .1f); if (P.Far > D.best) D.best = P.Far; Pad.Rumble(.12f, .12f); rumble = .07f; if (P.Ground == "litter" && !Ending && fall <= 0) { fall = 40; Say("The ground is no place for you. Climb the nearest trunk."); } }; P.Stepped = v => Sfx.Play(Safe ? "step_nest" : P.Ground == "litter" ? "step_litter" : "step_bark", P.Running ? .45f : .28f, .15f); P.Wet = b => { Sfx.Play("splash", .45f, .1f); air.Splash(P.Feet); if (b && fall <= 0) { fall = 40; Say($"Swim to a trunk and climb, or look up at one and press {Pad.N("A", "Space")}."); } }; P.Grabbed = () => Sfx.Play("grab", .6f, .1f);
            var c = P.cam.transform; aNight = Sfx.Loop("canopy_night", c); aDawn = Sfx.Loop("canopy_dawn", c); aHeart = Sfx.Loop("heart", c); aDen = Sfx.Loop("den", c); aWind = Sfx.Loop("wind", c); for (int i = 0; i < kin.Length; i++) kin[i].transform.SetPositionAndRotation(W.kinAt[i], Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, 40 + i * 67, 0) * Vector3.back, W.kinUp[i]), W.kinUp[i]));
            { var was = D.at; float h = D.hour; Night(!D.seen); int q = D.night == 3 || was == Vector3.zero || h is < 18 and > 5.8f ? -1 : W.perches.Nearest(was, 14, 1); if (q >= 0 && !D.offer) { P.Place(W.perches.p[q] + W.perches.n[q] * .05f, Vector3.forward); Daylight.I.hour = h; Card = null; Say($"Night {D.night}. On through the trees."); } } if (D.offer) MakeOffer();
        }
        (float leg, float breath) gift; void Traits() { P.leg = (Has(0) ? 1.2f : 1) * gift.leg; P.breath = (Has(3) ? .55f : 1) * gift.breath; P.run = Has(3) ? 32 : 28; P.walk = Has(3) ? 11.5f : 10; P.quiet = Quiet; }
        /// <summary>The evening of a night: in the sleeping hole, looking out.</summary>
        void Night(bool first)
        {
            Daylight.I.hour = Dusk; int n = D.night - 1; P.Place(W.dens[n] + Vector3.up * .3f, Vector3.forward); P.Locked = false; s1 = s2 = false; air.Burning = false; foreach (var s in stalkers) s.Hold(1e6f); owl.Hold(1e6f); if (n == 0) { stalkers[0].Hold(60); owl.Hold(115); } else if (n == 1) { owl.Hold(30); stalkers[0].Hold(70); } else if (n == 2) { air.Front = W.dens[n].z - 95; air.Burning = true; } else { owl.Hold(40); stalkers[0].Hold(18); }
            Card = D.night switch { 1 => "THE TREETOPS, 56 MILLION YEARS AGO\nThe world has grown hot, and the forest here is drying out.\nYou are Teilhardina: light as a mouse, with hands that hold and eyes made for the night.\nThe others have gone on, to where it is still green. Follow their calls.", 2 => "THE SECOND NIGHT\nHere the ground is under water, and palms stand in it.\nThe calls come from the far side." + (D.young ? "" : "\nAnd a small, thin one comes from the palms: a young one, left behind."), 3 => "THE THIRD NIGHT\nYou wake to the smell of smoke.\nThe dry forest behind you is burning. Do not stop for long.", _ => "THE FOURTH NIGHT\nBefore you lies the river, and beyond it everything is green.\nThe calls are close now." }; cardT = first ? 11 : 7; D.seen = true; Black = 1; callT = 5;
        }
        public void Say(string s) { Note = s; NoteT = 6; Words.Say(s, 6); }

        // ---------------------------------------------------------------- the hunters' side
        public void OwlCalled(int n) { Say(D.young ? "The young one shivers: an owl! Get under leaves, or hold still." : n < 4 ? "An owl is calling. Get under thick leaves, or hold still!" : "An owl!"); } public void OwlNear() { P.Shake = .25f; Pad.Rumble(.5f, .3f); rumble = .3f; if (oc++ < 3 && NoteT < 2) Say("Here it comes. Leap!"); }
        int hu, cr; public void Hunted() { P.Shake = .3f; Pad.Rumble(.5f, .1f); rumble = .3f; Say(hu++ < 3 ? "A Vulpavus has seen you. It climbs as well as you, but it cannot leap far." : "It has seen you!"); } public void Crouched() { P.Shake = .2f; if (cr++ < 4) Say($"It is about to spring. {Pad.N("A", "Space")}: leap away!"); } public void Escaped(int how) { if (Dead || Ending) return; Say(how == 0 ? "The gap is too wide for it. It gives up." : how == 1 ? "It has lost you." : "It is too big to follow you in here."); }
        public void Hurt(float d, string how, Vector3 from) { if (Dead || hurtWait > 0 || Sleeping || Ending) return; D.health -= d * dmg; D.hits++; hurtWait = 1.6f; HurtT = 1; P.Shake = 1; Sfx.Play("squeal", .8f, .1f); Pad.Rumble(.9f, .7f); rumble = .35f; if (D.health <= 0) Die(how); }
        void Drain(float d, string how) { if (Dead) return; D.health -= d; HurtT = Mathf.Max(HurtT, .22f); if (D.health <= 0) Die(how); }
        void Die(string how) { if (Dead) return; D.health = 0; Dead = true; P.Locked = true; Card = $"{how}\nAnother of your kind sets out from the last sleeping hole.\nIt knows everything you had learned."; cardT = 5; }
        void Again() { Dead = false; D.health = 1; D.lives++; D.food = Mathf.Max(.6f, D.food); D.hour = Dusk; foreach (var b in food) if (b.gone > 0) b.gone = .1f; Night(false); Card = null; cardT = 0; Say("Try the same night again."); Save(); }
        public void Save() { if (Dead || Ending && !D.done) return; if (!Sleeping) { D.hour = D.night == 3 ? Dusk : Daylight.I.hour; D.at = P.Swims || Safe ? Vector3.zero : P.Feet; if (D.at == Vector3.zero && !Choosing && W.Den(P.Eye) != D.night - 1) D.at = P.Feet; } try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } }
        void OnApplicationQuit() { Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p && W) Save(); }

        // ---------------------------------------------------------------- food
        void Sow()
        {
            void Add(int kind, Vector3 p, Vector3 up) { var g = Instantiate(models[kind], transform); var b = new Bit { kind = kind, pos = p, home = p, up = up, t = g.transform, ph = Random.Range(0, 9f), r = Random.Range(1.1f, 2.2f) }; b.m = System.Array.ConvertAll(g.GetComponentsInChildren<Renderer>(true), r => r.material); if (kind == 2) { b.wl = g.transform.Find("L"); b.wr = g.transform.Find("R"); } g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(Random.onUnitSphere, up), up)); g.SetActive(false); food.Add(b); }
            for (int i = 0; i < W.fruit.Length; i++) Add(0, W.fruit[i], W.fruitUp[i]); for (int i = 0; i < W.beetle.Length; i++) Add(1, W.beetle[i], W.beetleUp[i]); foreach (var m in W.moth) for (int i = 0; i < 2; i++) Add(2, m, Vector3.up);
        }
        void Food(float dt)
        {
            Vector3 e = P.Eye, f = P.cam.transform.forward; float t = Time.time, g2 = Grab * (P.Grounded ? 1 : 1.35f), bd = 1e9f; Bit best = null; foreach (var b in food)
            {
                if (b.gone > 0) { if ((b.gone -= dt) > 0) continue; } float dx = b.home.x - e.x, dz = b.home.z - e.z; bool on = dx * dx + dz * dz < 95 * 95; if (on != b.shown) { b.shown = on; b.t.gameObject.SetActive(on); } if (!on) continue;
                if (b.kind == 2)
                {   // moths circle a little above the branch; they shy away from a quick hand that is still too far
                    float a = t * (1.5f + b.r * .3f) + b.ph; Vector3 p = b.home + new Vector3(Mathf.Cos(a) * b.r, Mathf.Sin(a * 1.7f) * .7f, Mathf.Sin(a) * b.r), v = p - b.pos; b.pos = p; b.t.position = p; if (v.sqrMagnitude > 1e-7f) b.t.rotation = Quaternion.LookRotation(v) * Quaternion.Euler(-24, 0, 0); float w = Mathf.Sin(t * 46 + b.ph) * 58 + 12; b.wl.localRotation = Quaternion.Euler(0, 0, -w); b.wr.localRotation = Quaternion.Euler(0, 0, w);
                }
                float d = (b.pos - e).magnitude; if (d < g2 && (d < 2 || Vector3.Angle(f, b.pos - e) < 62) && d < bd) { bd = d; best = b; }
            }
            if (best != near) { if (near != null) foreach (var q in near.m) q.SetFloat("_Glow", 0); near = best; if (near != null) foreach (var q in near.m) q.SetFloat("_Glow", 1); }
        }
        void Eat(Bit b)
        {
            foreach (var q in b.m) q.SetFloat("_Glow", 0); b.t.gameObject.SetActive(false); b.shown = false; b.gone = 110 + Random.Range(0, 60); near = null; bool flying = !P.Grounded && !P.Swims; foreach (var p in P.GetComponentsInChildren<Paws>()) p.Snatch(b.pos); D.food = Mathf.Min(1, D.food + Fill[b.kind] * fill * (flying ? 1.6f : 1)); D.health = Mathf.Min(1, D.health + .04f); D.eaten++; Sfx.Play(b.kind == 0 ? "eat" : b.kind == 1 ? "crunch" : "snatch", .7f, .1f); Pad.Rumble(.15f, .25f); rumble = .1f; if (flying) { D.inAir++; Sfx.Play("grown", .35f); Say("Caught in mid-air!"); }
        }

        void Update()
        {
            if (Guide.Over(Paused)) return; if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) { Paused = false; Chapters.Open(null); } return; }
            float dt = Time.deltaTime; NoteT -= dt; HurtT -= dt * 1.2f; hurtWait -= dt; fall -= dt; if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0); Sounds(dt); if (Ending) { End(dt); return; } if (Choosing) { Choose(); return; }
            if (Card != null && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) { Card = null; if (Dead) Again(); } Black = Mathf.MoveTowards(Black, Dead && cardT < 4.2f || Sleeping ? 1 : 0, dt * .8f); if (Dead) return; if (Sleeping) { if ((sleepT -= dt) < 0) Wake(); return; }
            bool kinNear = (W.dens[Nights] - P.Eye).sqrMagnitude < 105 * 105; foreach (var k in kin) if (k.gameObject.activeSelf != kinNear) k.gameObject.SetActive(kinNear);
            Young(dt); Needs(dt); Hunters(dt); Food(dt); Listening = Mathf.Max(0, Listening - dt); if (Pad.Sniff && Listening < 5.2f) { Listening = 6; D.listened = true; callT = Mathf.Min(callT, .8f); Sfx.Play("sniff", .3f); } if ((callT -= dt) < 0) { callT = Listening > 0 ? 3 : Random.Range(13, 22); Vector3 to = W.dens[Nights] - P.Eye; float far = to.magnitude; Sfx.At("prim_call", P.Eye + to.normalized * Mathf.Min(far, 55), Mathf.Lerp(.9f, .4f, far / 1200), 130); }
            if ((saveT += dt) > 45) { saveT = 0; Save(); } Mouth(); Hints(dt); if (D.night == Nights) foreach (var k in kin) if (k.gameObject.activeSelf && (k.transform.position - P.Eye).magnitude < 7 && P.Grounded) { Finish(); break; }
        }
        void Needs(float dt)
        {
            float work = P.Running ? 1.8f : P.Speed > 1 ? 1.15f : .8f; D.food = Mathf.Max(0, D.food - dt * work * (Fire ? .5f : 1) / 430f); if (D.food <= 0) Drain(dt / 95, "You starved."); else if (D.food > .3f) D.health = Mathf.Min(1, D.health + dt * .006f); if (D.food < .22f && (foodT -= dt) < 0) { foodT = 26; Say(D.food < .04f ? "You are starving. Catch something!" : $"You are hungry. {Pad.N("Right bumper", "R")}: listen for insects."); }
            float h = Daylight.I.hour; if (!Fire && h > 4.3f && h < 5 && !s1) { s1 = true; Say("The sky is getting pale. Reach the sleeping hole before the heat."); } bool hot = h > 6.2f && h < 18.6f; heatT = Mathf.MoveTowards(heatT, hot && !Safe ? 1 : 0, dt / 14); if (heatT >= 1) { Drain(dt / 80, "The heat of the day was too much for you."); if (NoteT < 0) Say("It is far too hot. Find the sleeping hole!"); } else if (hot && !s2) { s2 = true; Say("The sun is up. You cannot bear the day out here for long."); }
            if (Fire)
            {   // it creeps while you are near it and catches up when you are far ahead; it stops at the wet ground before the river
                float gap = FireGap, to = W.dens[3].z - 34; if (Card == null) air.Front = Mathf.Min(to, air.Front + dt * (gap < 45 ? 3.4f : Mathf.Lerp(5.5f, 15, (gap - 45) / 130))); if (gap < 9 && !Safe) { Drain(dt / 5.5f, "The fire caught you."); if (NoteT < 1) Say("It burns! Get away from the fire!"); } else if (gap < 32 && (coughT -= dt) < 0) { coughT = 9; Say("The fire is right behind you. Go!"); }
            }
        }
        /// <summary>A young one lost in the palms on the second night. It rides on your back once found, and hears the owl before you do.</summary>
        public bool Lost => D.night == 2 && !D.young && !Ending; float cryT = 3; void Young(float dt)
        {
            bool on = Lost && (W.lost[0] - P.Eye).sqrMagnitude < 150 * 150; if (lost.gameObject.activeSelf != on) lost.gameObject.SetActive(on); if ((cryT -= dt) > 0) return; Vector3 to = W.lost[0] - P.Eye; float d = to.magnitude; if (Lost) { cryT = Listening > 0 ? 2.2f : Random.Range(6, 10); Sfx.At("pup", P.Eye + to.normalized * Mathf.Min(d, 45), Mathf.Lerp(1, .5f, d / 200), 120); } else { cryT = Random.Range(25, 50); if (D.young && !Safe) Sfx.Play("pup", .16f); }
        }
        public bool AtLost => Lost && lost.gameObject.activeSelf && (W.lost[0] + W.lost[1] - P.Eye).magnitude < 5.5f; void TakeYoung() { D.young = true; lost.gameObject.SetActive(false); Sfx.Play("pup", .8f); Sfx.Play("grown", .7f); D.food = Mathf.Min(1, D.food + .1f); Say("It climbs on your back and holds on. It hears the owl sooner than you do."); Save(); }
        /// <summary>A small animal cannot sleep through a day on an empty belly; at dawn, or with the fire outside, it has to.</summary>
        public bool Full => D.food >= Enough; public const float Enough = .7f; public bool CanSleep => Full || Fire || Day || ToSunrise < 1.8f;
        public float Heat => heatT; public float Hear => 85 * ear * (Has(1) ? 1.4f : 1);
        void Hunters(float dt)
        {
            int n = D.night; if (Fire) return; owl.Tick(dt, n == 1 ? 110 : 48, n == 1 ? 170 : 85); stalkers[0].Tick(dt, n == 1 ? 80 : 45, n == 1 ? 120 : 80); }
        public bool Threat { get { if (owl.State is Owl.S.Calling or Owl.S.Coming) return true; foreach (var s in stalkers) if (s.Hot) return true; return false; } }
        void Mouth()
        {
            Prompt = null; string y = Pad.N("Y", "Q"); bool snap = Pad.Eat; if (AtLost) { Prompt = $"{y}  Let the young one climb on your back"; if (snap) TakeYoung(); return; } if (near != null) { Prompt = $"{y}  {(near.kind == 0 ? "Eat the" : "Catch the")} {Names[near.kind]}"; if (snap) Eat(near); return; }
            if (W.InDen(P.Eye, Goal) && Goal < W.dens.Length - 1) { if (!CanSleep) { Prompt = "Too hungry to sleep all day. Catch something first"; return; } Prompt = $"{y}  Sleep through the day" + (Full ? "" : "  (you will wake up hungry)"); if (snap) Sleep(); return; } if (snap) foreach (var p in P.GetComponentsInChildren<Paws>()) p.Snatch(P.Eye + P.cam.transform.forward * 3);
        }
        void Hints(float dt)
        {
            if (Card != null || NoteT > 0 || Threat || (hint -= dt) > 0) return; hint = 19; string a = Pad.N("A", "Space"); switch (hints++)
            {
                case 0: Say($"Look at a branch: the ring shows where you would land. {a}: leap"); break; case 1: Say($"{Pad.N("Y", "Q")}: catch moths and beetles, and pick fruit"); break; case 2: Say($"{Pad.N("Right bumper", "R")}: listen for insects, hunters, and your own kind"); break; case 3: Say($"If you fall, {a} in the air grabs a branch within reach"); break; case 4: Say("Fireflies and moths gather over the same branches"); break; case 5: Say("Thick clumps of leaves and palm crowns hide you from the owl"); break; case 6: Say($"{Pad.N("Left trigger or B", "Ctrl")}: hold still, and you are hard to see"); break; case 7: Say("Catch a moth in the middle of a leap, and it counts for more"); break;
            }
        }

        // ---------------------------------------------------------------- the day, and what the night taught
        void Sleep() { Sleeping = true; sleepT = 3.2f; P.Locked = true; Sfx.Play("curl", .5f); foreach (var s in stalkers) s.Hold(1e6f); owl.Hold(1e6f); }
        void Wake()
        {
            Sleeping = false; D.food = Mathf.Max(.18f, D.food - (D.night == 2 ? .25f : .42f)); D.health = Mathf.Max(D.health, D.food > .2f ? 1 : .7f); D.night = Mathf.Min(Nights, D.night + 1); D.hour = Dusk; D.offer = true; foreach (var b in food) b.gone = 0; Daylight.I.hour = Dusk; air.Burning = false; air.Front = -1e6f; MakeOffer(); int o = D.night; Sleeping = true; Save(); Sleeping = false;
        }
        void MakeOffer() { var l = new List<int>(); for (int i = 0; i < Skills.Length; i++) if (!Has(i)) l.Add(i); var r = new System.Random(D.night * 31 + D.skills); while (l.Count > 3) l.RemoveAt(r.Next(l.Count)); offered = l.ToArray(); OfferAt = 0; Choosing = offered.Length > 0; P.Locked = true; Card = null; Black = 1; if (!Choosing) { D.offer = false; Night(false); } }
        void Choose() { int d = Pad.Pick + Pad.Flick; if (d != 0) { OfferAt = (OfferAt + (d > 0 ? 1 : -1) + offered.Length) % offered.Length; Sfx.Play("pickup", .4f); } if (Pad.Use || Pad.Jump) { D.skills |= 1 << offered[OfferAt]; D.offer = false; Choosing = false; Sfx.Play("grown", .8f); Traits(); Night(false); Save(); } }

        // ---------------------------------------------------------------- the end
        void Finish()
        {
            Ending = true; endT = 0; P.Locked = true; Prompt = null; D.done = true; Save(); foreach (var s in stalkers) s.Hold(1e6f); owl.Hold(1e6f); Sfx.Play("prim_call", .8f); Card = null; reel.Clear(); void R(string s, float t) => reel.Enqueue((s, t)); R((D.young ? "You brought the lost young one home.\n" : "") + $"You ate {D.eaten} meals{(D.inAir > 0 ? $", {D.inAir} of them caught in mid-air," : "")} and made {D.leaps} leaps." + (D.lives > 1 ? $"\n{D.lives - 1} of your kind did not finish the way."   : D.young ? "" : "\nYou came all the way alone."), 6); R("The great heat lasted two hundred thousand years.\nAnimals like you followed the forests over whole continents.", 7); R("Fifty-six million years later, some of their kin have come down from the trees.", 5.5f); R("They still have hands that hold, nails instead of claws,\nand eyes that both look forward.", 6.5f); R("Two of those hands are holding this game.", 6);
        }
        Vector3 together; void End(float dt)
        {
            endT += dt; if (endT < 2.2f) { Black = Mathf.MoveTowards(Black, 1, dt * .6f); return; }
            if (endT < 1000)
            {   // sunrise, together
                if (together == Vector3.zero) { Daylight.I.running = false; Daylight.I.hour = 6.5f; Daylight.I.nightEyes = 1; var k = kin[0].transform; Vector3 me = W.dens[Nights]; P.Place(me + Vector3.up * .2f, (k.position - me).normalized); for (int i = 0; i < kin.Length; i++) { var q = kin[i]; q.gameObject.SetActive(true); q.doze = .5f; q.body.lookAt = P.Eye; var n = W.kinUp[i]; q.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, new[] { 38, -30, 55, -48 }[i % 4], 0) * (me - q.transform.position), n), n); } if (D.young) { Vector3 g = me + (k.position - me) * .55f + Vector3.Cross(Vector3.up, k.position - me).normalized * .7f; if (Physics.Raycast(g + Vector3.up * 2.5f, Vector3.down, out var gh, 5, ~(1 << 2), QueryTriggerInteraction.Ignore)) { lost.transform.SetPositionAndRotation(gh.point, Quaternion.LookRotation(Vector3.ProjectOnPlane(me - gh.point, gh.normal), gh.normal)); lost.gameObject.SetActive(true); lost.body.lookAt = P.Eye; } } Vector3 c = Vector3.zero; foreach (var q in kin) c += q.transform.position / kin.Length; together = c + Vector3.up * .3f; Card = "You have found them."; foreach (var b in food) b.t.gameObject.SetActive(false); }
                if (endT < 7) P.Aim(together); Daylight.I.hour = Mathf.MoveTowards(Daylight.I.hour, 7.6f, dt * .06f); if (endT > 5 && endT < 5.1f) Sfx.Play("prim_call", .7f); if (endT > 7) { Card = null; P.Locked = false; } Black = Mathf.MoveTowards(Black, endT > 19 ? 1 : 0, dt * .5f); if (endT > 19) P.Locked = true; if (endT < 21.5f) return; endT = 1000; cardT = 0;
            }
            if ((cardT = Words.Reel(Card, cardT, dt)) > 0) return; if (reel.Count > 0) { var (s, t) = reel.Dequeue(); Card = s; cardT = t; return; }
            if (!Summary) { Summary = true; Chapters.Done("Canopy"); Sfx.Play("grown", .8f); Card = $"END OF THE TREETOPS CHAPTER\n \nLongest leap: {D.best / 10:0.0} metres. Meals: {D.eaten}. Nights: four.\n \nTeilhardina is one of the oldest known primates. It lived in Wyoming during a sudden hot spell\n56 million years ago, and its relatives turn up in Asia and Europe as well.\nThe owl Primoptynx hunted there with feet like a hawk's, a little later than this story.\nHow far Teilhardina could leap, and what it sounded like, nobody knows.\nIt may have been awake by day. We show it at night.\n \n{Pad.N("A", "Space")}   Back to the chapters"; } else if (Pad.Jump) Chapters.Open(null);
        }
        void Sounds(float dt)
        {
            float fear = owl.State == Owl.S.Coming ? 1 : owl.State == Owl.S.Calling ? .55f : 0; foreach (var s in stalkers) fear = Mathf.Max(fear, s.Hot ? 1 : s.Alert > .3f ? s.Alert * .8f : 0); if (Fire) fear = Mathf.Max(fear, Mathf.InverseLerp(60, 15, FireGap)); Fear = Mathf.MoveTowards(Fear, Dead || Ending || Sleeping ? 0 : fear, dt * 1.2f); float dark = Black > .8f ? .25f : 1, day = Mathf.Clamp01(Mathf.InverseLerp(4.6f, 6, Daylight.I.hour) * Mathf.InverseLerp(20, 18.5f, Daylight.I.hour)), inn = Safe ? .3f : 1; if (Fire) inn *= 1 - air.Near * .7f; void V(AudioSource a, float v) => a.volume = Mathf.MoveTowards(a.volume, v, dt * .7f);
            V(aNight, (1 - day) * .65f * inn * dark); V(aDawn, day * .6f * inn * dark); V(aDen, Safe ? .5f * dark : 0); V(aHeart, Fear * .5f); V(aWind, P.Grounded || Ending ? .05f : .3f);
        }

        // for the check
        public void Test(int night, float hour = Dusk) { D.night = night; D.food = .8f; D.health = 1; D.lives = Mathf.Max(1, D.lives); Night(false); Daylight.I.hour = hour; Card = null; Black = 0; heatT = 0; } public void Shift(float to) { air.Front = to; }
    }
}
