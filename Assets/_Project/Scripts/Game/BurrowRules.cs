using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Prehistoric
{
    // The rules of the burrower chapter: hunger, thirst and heat on dry land, food under the ground, a burrow you dig yourself, the long sleep through the drought and the flood that ends it.
    public sealed class BurrowRules : MonoBehaviour
    {
        public static BurrowRules I { get; private set; } public const int Fat = 18; public const float Deep = 12, SafeIn = 3f;
        [System.Serializable] public sealed class Data { public int day = 1, fat, eaten, lives = 1, hits, bitten, stage; public float hour = 6.3f, food = .65f, water = .8f, heat, health = 1, deep; public bool seen, done, sniffed, dug, drank, stormed; public Vector3 home; public int[] bites; }
        public Data D = new Data(); public Protero[] hunters; public GameObject[] models; public GameObject kin; Digger P; DryLand W; Earth E; BurrowAir air; string file;
        public sealed class Morsel { public int kind; public Vector3 pos; public bool buried, loose; public float gone, yaw, speed, turn; public Transform t; public Material[] m; } public readonly List<Morsel> food = new List<Morsel>(); static readonly string[] Names = { "grubs", "worm", "beetle", "millipede" }; static readonly float[] Fill = { .17f, .13f, .13f, .15f };
        public bool Dead { get; private set; } public bool Resting { get; private set; } public bool Ending { get; private set; } public bool Flooded { get; private set; } public bool Stormy { get; private set; } public string Prompt { get; private set; } public string Note { get; private set; } public float NoteT { get; private set; } public string Card { get; private set; } public bool Summary { get; private set; } public float HurtT { get; private set; } public float Black { get; private set; } = 1; public bool Paused { get; private set; } public float Air { get; private set; } = 1; public float Sniffing { get; private set; } public bool Choosing { get; private set; } public int OfferAt { get; private set; } public float Fear { get; private set; } public bool Out { get; private set; } public float Drinking { get; private set; } public bool Calm { get; private set; }
        public bool Night => Daylight.I.Night; public bool Hot => Daylight.I.hour > 9.6f && Daylight.I.hour < 16.6f; public bool Ready => D.fat >= Fat && D.deep >= Deep; public float Depth => P ? Mathf.Max(0, E.Below(P.Feet)) : 0; public static string Name(int k) => Names[k];
        public static readonly (Trait t, string name, string what)[] Gifts = { (Trait.Fur, "A coat of fur", "Every animal after you is harder to hurt"), (Trait.Nose, "A keen nose", "Every animal after you smells food from further away"), (Trait.Belly, "Warm blood that saves", "Every animal after you gets more out of each meal") };
        float cardT, hurtWait, rumble, restT, hint = 12, drinkT, warnHeat, warnWater, warnFood, stormT = -1, floodT, floodFrom, floodTo, calmT, saveT, moanT = 30, stoneT; int hints; bool warnedDay, warnedDusk, said9, saidFat, saidDry; Morsel near; readonly Queue<(string s, float t)> reel = new Queue<(string, float)>(); AudioSource aDay, aNight, aHeart, aDen, aStorm, aFar, aRain, aFlood; System.Random rnd = new System.Random(251);

        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "burrow.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.done) D = new Data { seen = true, sniffed = true, dug = true, drank = true }; }
        void Start()
        {
            P = Digger.I; W = DryLand.I; E = Earth.I; air = GetComponent<BurrowAir>(); Daylight.I.hour = D.hour; Daylight.I.day = D.day; W.level = DryLand.LevelAt(Days); W.Apply(); Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; int k = Chapters.FromRiver; bool Has(Trait t) => (k & 1 << (int)t) != 0; P.leg = Has(Trait.Legs) ? 1.15f : 1; P.breath = Has(Trait.Breath) ? .6f : 1; P.claw = Has(Trait.Grip) ? 1.18f : 1;
            if (D.bites != null && D.bites.Length > 0) E.Unpack(D.bites); else FirstDen(); Sow(); if (D.stage == 1) { StartFlood(); } else Home(); D.deep = Mathf.Max(D.deep, E.Deepest(out _));
            P.Bit = (at, dir, got) => { air.Spray(at, dir, got == Earth.Got.Rock); if (got == Earth.Got.Earth) { Sfx.Play("dig", P.Cover > 1 ? .8f : .6f, .14f); D.dug = true; Pad.Rumble(.12f, .22f); rumble = .09f; } else if (got == Earth.Got.Rock) { Sfx.Play("dig_stone", .7f, .1f); if (stoneT <= 0) { stoneT = 9; Say("Stone. Dig round it."); } } else if (got == Earth.Got.Wet) { Sfx.Play("dig_wet", .7f, .1f); if (stoneT <= 0) { stoneT = 9; Say("Water seeps in here. You can drink it."); } } };
            P.Stepped = () => Sfx.Play("step_sand", P.Running ? .55f : .32f, .15f); P.Landed = () => Sfx.Play("land", .4f, .1f); P.Jumped = () => Sfx.Play("jump", .4f, .1f); P.Wet = b => { Sfx.Play("splash", .4f, .1f); W.Ring(P.Feet, 1); };
            var c = P.cam.transform; aDay = Sfx.Loop("desert_day", c); aNight = Sfx.Loop("desert_night", c); aHeart = Sfx.Loop("heart", c); aDen = Sfx.Loop("den", c); aStorm = Sfx.Loop("dust_storm", c); aFar = Sfx.Loop("storm_far", c); aRain = Sfx.Loop("rain", c); aFlood = Sfx.Loop("flood", c);
            if (D.stage == 0) { if (!D.seen) { Card = "DRY LAND, 251 MILLION YEARS AGO\nAlmost every kind of animal has died out. You are Thrinaxodon: small, furred, and a digger.\nThe worst of the drought is still to come. Grow fat, dig deep, and sleep through it."; cardT = 11; D.seen = true; } else Say($"Day {D.day}. " + Aim()); }
        }
        public float Days => D.day - 1 + Mathf.Clamp01((Daylight.I.hour - 6) / 24f);
        public string Aim() => D.fat < Fat ? D.deep < Deep ? "Eat, drink, and dig your burrow deeper." : "Your burrow is deep enough. Now grow fat." : D.deep < Deep ? "You are fat enough. Now dig deeper: the heat reaches far down." : "Go down to the deepest end of your burrow and sleep through the drought.";
        void FirstDen()
        {
            Vector3 a = W.den, d = new Vector3(.12f, -.52f, 1).normalized; a.y += .75f; for (int i = 0; i < 9; i++) E.Dig(a + d * (i * .95f), 1.25f + (i > 6 ? .25f : 0), true); var e = a + d * 8.6f; E.Dig(e + new Vector3(1.0f, .1f, .4f), 1.45f, true); E.Dig(e + new Vector3(-.9f, .1f, .8f), 1.45f, true); D.home = e - Vector3.up * 1.1f;
        }
        void Home() { var h = D.home; if (E.Field(h + Vector3.up * .6f) > 0) h = W.den + Vector3.up * .3f; P.Place(h, W.den - h); }
        void Say(string s) { Note = s; NoteT = 6; Words.Say(s, 6); } public void Tell(string s) => Say(s);

        // ---------------------------------------------------------------- the hunter's side
        public void Hunted(Protero h) { Say("It has seen you. Get under the ground, or run."); P.Shake = .3f; Pad.Rumble(.5f, .1f); rumble = .3f; }
        int drawn; public void Drawn(Protero h) { P.Shake = .2f; if (drawn++ < 4) Say($"It draws back to strike. {Pad.N("Y", "Q")}: bite its snout first!"); }
        int probed; public void Probed(Protero h) { P.Shake = .5f; Pad.Rumble(.5f, .3f); rumble = .3f; if (probed++ < 5) Say($"Its snout is in your tunnel. Go deeper, or {Pad.N("Y", "Q")}: bite it!"); }
        public void Escaped(int how) { if (Dead || Ending) return; Say(how == 0 ? "It has lost you." : "It cannot reach you down here."); }
        public void Hurt(float d, string how, Vector3 from) { if (Dead || hurtWait > 0 || Resting || Ending) return; D.health -= d; D.hits++; hurtWait = 1.4f; HurtT = 1; P.Shake = 1; Sfx.Play("squeal", .8f, .1f); Pad.Rumble(.9f, .7f); rumble = .35f; if (D.health <= 0) Die(how); }
        void Drain(float d, string how) { D.health -= d; HurtT = Mathf.Max(HurtT, .22f); if (D.health <= 0) Die(how); }
        void Die(string how) { if (Dead) return; D.health = 0; Dead = true; P.Locked = true; Card = Flooded ? $"{how}\nTry again. The water rises slowly at first." : $"{how}\nAnother of the same litter goes on from the burrow.\nIt is as fat as you were: {D.fat} of {Fat}."; cardT = 5.5f; }
        void Again()
        {
            Dead = false; D.health = 1; D.lives++; P.Locked = false; Air = 1; D.heat = .1f; D.food = Mathf.Max(.6f, D.food); D.water = Mathf.Max(.7f, D.water); if (Flooded) { StartFlood(); return; } if (Night) Daylight.I.hour = 5.9f; else if (Hot) Daylight.I.hour = 16.8f; Home(); foreach (var h in hunters) h.Restart(); Save();
        }
        public void Save() { if (Dead || Ending) return; D.hour = Daylight.I.hour; if (!Flooded) D.bites = E.Pack(); try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } }
        void OnApplicationQuit() { Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p && E) Save(); }

        // ---------------------------------------------------------------- food
        void Sow()
        {
            for (int i = 0; i < 86; i++) { var m = new Morsel { buried = i < 58 }; m.kind = m.buried ? i % 5 < 3 ? 0 : 1 : i % 2 == 0 ? 2 : 3; var g = Instantiate(models[m.kind], transform); g.SetActive(true); m.t = g.transform; m.m = System.Array.ConvertAll(g.GetComponentsInChildren<Renderer>(), r => r.material); if (m.kind == 0) for (int k = 0; k < 2; k++) { var x = Instantiate(models[0].transform.GetChild(0).gameObject, m.t); x.transform.localPosition += new Vector3(.12f - k * .26f, 0, .14f + k * .05f); x.transform.localRotation = Quaternion.Euler(0, 70 + k * 110, 0) * x.transform.localRotation; } food.Add(m); Lay(m, i < 14 ? 46 : 0); foreach (var r in m.t.GetComponentsInChildren<Renderer>()) r.gameObject.AddComponent<SkyLit>(); }
        }
        float Rn(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        /// <summary>Puts a morsel somewhere new: in soft ground, or on it.</summary>
        void Lay(Morsel m, float nearDen)
        {
            for (int i = 0; i < 200; i++)
            {
                float x = nearDen > 0 ? W.den.x + Rn(-nearDen, nearDen) : Rn(-200, 200), z = nearDen > 0 ? W.den.z + Rn(-nearDen, nearDen) : Rn(-150, 200), y = E.H(x, z); if (E.Rock(x, z) || y < W.level + 2.2f && !m.buried) continue; var q = new Vector3(x, y, z); if (P && (q - P.Feet).magnitude < 16) continue; if (m.kind == 1 && y > 6 && i < 120) continue; bool ok = true; foreach (var o in food) if (o != m && o.gone <= 0 && (o.pos - q).sqrMagnitude < 110) { ok = false; break; } if (ok) foreach (var h in W.hard) { float a = h.x - x, b = h.y - z; if (a * a + b * b < (h.z + 1) * (h.z + 1)) { ok = false; break; } } if (!ok) continue;
                if (m.buried) q.y -= Rn(.9f, i < 60 ? 3.4f : 2); if (q.y < W.level + 1) continue; if (m.buried && E.Field(q) < .4f) continue; m.pos = q; break;
            }
            m.loose = !m.buried; m.yaw = Rn(0, 360); m.speed = m.kind == 2 ? .8f : m.kind == 3 ? .5f : 0; m.gone = 0; m.t.gameObject.SetActive(m.loose); m.t.SetPositionAndRotation(m.pos, Quaternion.Euler(0, m.yaw, 0)); foreach (var q in m.m) q.SetVector("_Swim", m.kind == 1 ? new Vector4(.05f, 5, 2, m.yaw) : m.kind == 3 ? new Vector4(.03f, 5, 6, m.yaw) : Vector4.zero);
        }
        /// <summary>Those on the ground come out when it is not too hot.</summary>
        public bool There(Morsel m) => m.gone <= 0 && (m.buried || !(Daylight.I.hour > 10.2f && Daylight.I.hour < 16)) && !Flooded;
        void Food(float dt)
        {
            Vector3 e = P.Eye, f = P.cam.transform.forward; Morsel best = null; float bd = 1e9f; foreach (var m in food)
            {
                if (m.gone > 0) { if ((m.gone -= dt) <= 0) Lay(m, Random.value < .3f ? 75 : 0); continue; } bool there = There(m); if (m.loose && m.t.gameObject.activeSelf != there) m.t.gameObject.SetActive(there); if (!there) continue; float d = (m.pos - e).magnitude; if (d > 40) continue;
                if (!m.loose && d < 6 && E.Field(m.pos) < (d < 3.2f ? .8f : .35f)) { m.loose = true; m.t.gameObject.SetActive(true); Fall(m); } if (!m.loose) continue; if (m.speed > 0) { if ((m.turn -= dt) < 0) { m.turn = Random.Range(1f, 4); m.yaw += Random.Range(-70f, 70); } var n = m.pos + Quaternion.Euler(0, m.yaw, 0) * Vector3.forward * (m.speed * dt); if (E.H(n) > W.level + 1.5f && !E.Rock(n.x, n.z)) { m.pos = n; if (!Fall(m)) m.pos.y = E.H(n); } else m.yaw += 180 * dt; }
                // what lies right under the nose can always be eaten, also half in the earth or between the paws
                if (d < 3.4f && d < bd && (d < 2.3f || Vector3.Angle(f, m.pos - e) < 75 && !(Physics.Linecast(e, m.pos + Vector3.up * .25f, out var wall, ~(1 << 2), QueryTriggerInteraction.Ignore) && (wall.point - m.pos).magnitude > .9f))) { bd = d; best = m; }
            }
            if (best != near) { if (near != null) foreach (var q in near.m) q.SetFloat("_Glow", 0); near = best; if (near != null) foreach (var q in near.m) q.SetFloat("_Glow", 1); }
        }
        bool Fall(Morsel m) { if (!Physics.Raycast(m.pos + Vector3.up * (m.buried ? .15f : 1.5f), Vector3.down, out var h, 5, ~(1 << 2), QueryTriggerInteraction.Ignore)) return false; m.pos = h.point + h.normal * .03f; m.t.SetPositionAndRotation(m.pos, Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, m.yaw, 0) * Vector3.forward, h.normal), h.normal)); return true; }
        void Eat(Morsel m)
        {
            foreach (var q in m.m) q.SetFloat("_Glow", 0); m.t.gameObject.SetActive(false); m.gone = 60 + Random.Range(0, 60); near = null; bool full = D.food > .97f; D.food = Mathf.Min(1, D.food + Fill[m.kind]); D.water = Mathf.Min(1, D.water + (m.kind < 2 ? .07f : .03f)); D.eaten++; Sfx.Play(m.kind < 2 ? "eat" : "crunch", .7f, .1f); foreach (var p in P.GetComponentsInChildren<Paws>()) p.EatNow(); Pad.Rumble(.15f, .25f); rumble = .1f;
            if (full && D.fat < Fat) Say("You are full. You put on fat again once you have worked up an appetite."); else if (D.fat < Fat) { D.fat++; if (D.fat == Fat) { Sfx.Play("grown", .8f); Say(D.deep >= Deep ? "You are fat enough to sleep for months. " + Aim() : "You are fat enough to sleep for months. The burrow is not deep enough yet."); } else if (D.fat == Fat / 2) { Sfx.Play("grown", .6f); Say("Half the fat you need for the long sleep."); } }
        }

        void Update()
        {
            if (Guide.Over(Paused)) return; if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) { Paused = false; Chapters.Open(null); } return; }
            float dt = Time.deltaTime; NoteT -= dt; HurtT -= dt * 1.2f; hurtWait -= dt; stoneT -= dt; if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0); Daylight.I.cover = Mathf.MoveTowards(Daylight.I.cover, Mathf.Clamp01(P.Cover / 3), dt * 3); Sounds(dt); if (Flooded) Water(dt); else { D.day = Mathf.Max(D.day, Daylight.I.day); float lv = DryLand.LevelAt(Days); W.level = Mathf.Abs(lv - W.level) > .6f ? lv : Mathf.MoveTowards(W.level, lv, dt * .1f); }
            if (Ending) { End(dt); return; } if (Card != null && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) { Card = null; if (Dead) Again(); } Black = Mathf.MoveTowards(Black, Dead && cardT < 4.6f || Resting && restT > .3f ? 1 : 0, dt * .8f); if (Dead) return; if (Resting) { Rest(dt); return; }
            if (!Flooded) { Needs(dt); Storm(dt); if ((saveT += dt) > 60) { saveT = 0; Save(); } }
            if (P.Bites > 0 && Time.frameCount % 20 == 0) { float was = D.deep; D.deep = E.Deepest(out _); if (was < Deep && D.deep >= Deep && !Flooded) { Sfx.Play("grown", .7f); Say(D.fat >= Fat ? Aim() : "Deep enough: the heat will not reach you here. Now grow fat."); } }
            Sniffing = Mathf.Max(0, Sniffing - dt); if (Pad.Sniff && Sniffing < 5.2f) { Sniffing = 6; D.sniffed = true; Sfx.Play("sniff", .7f); } if (!Flooded) Food(dt); Mouth(dt); Hints(dt);
        }
        void Needs(float dt)
        {
            float work = P.Digging ? 1.9f : P.Running ? 2.3f : P.Speed > 1 ? 1.25f : .8f; D.food = Mathf.Max(0, D.food - dt * work / 640f); D.water = Mathf.Max(0, D.water - dt * (work * .7f + D.heat * 1.6f) / 420f); if (D.food <= 0) Drain(dt / 120, "You starved."); if (D.water <= 0) Drain(dt / 55, "You died of thirst.");
            // heat: the sun, the hot ground; shade helps, and the earth is cool a little way down
            float hr = Daylight.I.hour, air_ = Mathf.InverseLerp(8.6f, 13, hr) * Mathf.InverseLerp(18.2f, 14.5f, hr) * Mathf.Lerp(.75f, 1.2f, (D.day - 1) / 4f); bool shade = P.Cover > .8f || P.Swims || Stormy || Physics.Raycast(P.Eye, -Daylight.I.sun.transform.forward, 90, ~(1 << 2), QueryTriggerInteraction.Ignore); float cool = Mathf.Clamp01(P.Cover / 4); if (P.Swims) cool = 1.4f;
            D.heat = Mathf.Clamp01(D.heat + dt * ((shade ? .35f : 1) * (1 - Mathf.Min(1, cool)) * air_ * (P.Running ? 1.5f : 1) / 60f - (.012f * (1 - Mathf.Clamp01(air_)) + .05f * cool))); if (D.heat >= 1) Drain(dt / 22, "You died of the heat."); if (D.heat > .6f && (warnHeat -= dt) < 0) { warnHeat = 14; Say(D.heat > .85f ? "You are far too hot. Dig in, now!" : "You are getting too hot. Dig in, or go back to your burrow."); } if (D.food < .22f && D.water >= .28f && (warnFood -= dt) < 0) { warnFood = 25; Say(D.food < .05f ? "You are starving. Smell for food and dig it up!" : $"You are hungry. {Pad.N("Right bumper", "R")}: smell for food."); } if (D.water < .28f && (warnWater -= dt) < 0) { warnWater = 25; Say("You are thirsty. Find the waterhole."); }
            if (D.food > .25f && D.water > .2f && D.heat < .7f) D.health = Mathf.Min(1, D.health + dt * (P.Cover > 2 ? .02f : .008f)); Air = Mathf.MoveTowards(Air, P.Under ? 0 : 1, dt * (P.Under ? 1 / 26f : .8f)); if (Air <= 0) Drain(dt / 8, "You drowned.");
        }
        void Storm(float dt)
        {
            float h = Daylight.I.hour; if (D.day == 3 && !D.stormed && stormT < 0 && h > 7 && h < 16) stormT = 0; if (stormT < 0) { Daylight.I.dust = Mathf.MoveTowards(Daylight.I.dust, 0, dt * .08f); Stormy = Daylight.I.dust > .5f; return; }
            if (stormT == 0) { Say("The sky is turning brown. A dust storm is coming. Get under the ground."); Sfx.Play("thunder", .35f); } stormT += dt; Daylight.I.dust = Mathf.Clamp01((stormT - 14) / 26) * Mathf.Clamp01((128 - stormT) / 22); Stormy = Daylight.I.dust > .5f; if (Stormy && P.Cover < 1.4f) { Drain(dt / 34, "The dust storm buried you."); if (NoteT < 1) Say("You cannot breathe in this. Dig in!"); } if (stormT > 130) { stormT = -1; D.stormed = true; Say("The storm has passed."); }
        }
        public void TestStorm() { D.stormed = false; D.day = 3; Daylight.I.day = 3; stormT = 1; }
        void Hints(float dt)
        {
            float h = Daylight.I.hour; if (h > 9.2f && h < 9.6f && !warnedDay) { warnedDay = true; Say("The sun is climbing. Soon it will be too hot out here: rest in your burrow."); } if (h > 18.6f && h < 19 && !warnedDusk) { warnedDusk = true; Say("It is getting dark. Food comes out of the ground at night."); } if (h < 7) warnedDay = warnedDusk = false; if (!saidDry && W.level < W.holes[1].y + .3f) { saidDry = true; Say("One waterhole is dry. You can dig for water in the riverbed."); }
            if (Card != null || NoteT > 0 || Flooded || (hint -= dt) > 0) return; hint = 21; string x = Pad.N("X", "E"); switch (hints++)
            {
                case 0: Say($"Hold {x}: dig where you look. Up, down, anywhere the ground is soft"); break; case 1: Say($"{Pad.N("Right bumper", "R")}: smell for food. Most of it is under the ground"); break; case 2: Say("Follow the smell, look down and dig it out"); break; case 3: Say($"{Pad.N("Left trigger or B", "Ctrl")}: crouch and keep still, and you are hard to see"); break; case 4: if (!D.drank) Say("Water is left in the deepest parts of the riverbed. So are those who hunt there"); break; case 5: Say($"Your burrow should end {Deep / 10:0.0} metres under the ground. Dig on from its end"); break; case 6: Say("In danger, dig in where you stand"); break;
            }
        }
        /// <summary>What the mouth can do here: bite the snout, eat, drink, rest, sleep.</summary>
        void Mouth(float dt)
        {
            Prompt = null; string y = Pad.N("Y", "Q"); bool snap = Pad.Eat; Protero h = null; foreach (var q in hunters) if (q.gameObject.activeSelf && q.Hot && ((q.HeadAt - P.Eye).magnitude < 8.5f * q.size || q.Winding && P.Cover < q.Reach && (q.HeadAt - P.Eye).magnitude < 14)) { h = q; break; }
            if (Drinking > 0) { Drinking -= dt; D.water = Mathf.Min(1, D.water + dt * .30f); if (Drinking <= 0) P.Locked = false; return; }
            if (h && h.Winding) { Prompt = $"{y}  Bite its snout!"; if (snap) { Sfx.Play("snap", .8f, .1f); h.Bitten(); D.bitten++; P.Shake = .5f; Pad.Rumble(.6f, .6f); rumble = .2f; Say("You bit it hard. It draws back."); } return; }
            if (near != null) { Prompt = $"{y}  Eat the {Names[near.kind]}"; if (snap) Eat(near); return; }
            if (!Flooded && D.water < .97f && Drinkable()) { Prompt = $"{y}  Drink"; if (snap) { Drinking = 2.2f; P.Locked = true; D.drank = true; Sfx.Play("drink", .8f, .08f); W.Ring(P.Feet + P.Fwd * 1.2f, .7f); } return; }
            if (!Flooded && P.Cover > SafeIn && P.Grounded && !Threat)
            {
                if (Ready && Depth > Deep - 1.6f) { Prompt = $"{y}  Sleep through the drought"; if (snap) LongSleep(); return; }
                float hr = Daylight.I.hour; Prompt = $"{y}  Rest " + (Night ? "till dawn" : hr > 8 && hr < 16.8f ? "till the heat is over" : "for a while"); if (snap) { Resting = true; restT = 0; P.Locked = true; Sfx.Play("curl", .4f); } return;
            }
            if (snap) Sfx.Play("snap", .4f, .1f);
        }
        public bool Threat { get { foreach (var q in hunters) if (q.gameObject.activeSelf && q.Hot) return true; return false; } }
        bool Drinkable() { if (P.Swims) return true; if (Mathf.Abs(P.Feet.y - W.level) > 1.7f) return false; for (float a = 0; a < 1.8f; a += .6f) { Vector3 q = P.Feet + P.Fwd * a; q.y = W.level - .06f; if (E.Field(q) < 0) return true; } return P.Met == Earth.Got.Wet && P.Feet.y - W.level < .9f && P.Cover > 1; }
        void Rest(float dt)
        {
            restT += dt; if (restT < 2.4f) return; Resting = false; P.Locked = false; float h = Daylight.I.hour, to; bool night = Night || h > 18.8f; if (night) { if (h > 12) Daylight.I.day++; to = 5.8f; } else to = h > 8 && h < 16.8f ? 16.9f : h + 2; float hours = Mathf.Repeat(to - h, 24); Daylight.I.hour = to; if (stormT >= 0 || D.day == 3 && !D.stormed && h < 15 && to > 16) { stormT = -1; D.stormed = true; Daylight.I.dust = 0; Say("A dust storm went over while you slept."); }
            bool newDay = Daylight.I.day > D.day; D.day = Daylight.I.day; D.food = Mathf.Max(.10f, D.food - hours * .022f); D.water = Mathf.Max(.10f, D.water - hours * .020f); D.heat = 0; D.health = Mathf.Min(1, D.health + hours * .09f); D.home = P.Feet; foreach (var q in hunters) q.Restart(); W.level = DryLand.LevelAt(Days); W.Apply(); Save();
            if (newDay) { string s = D.day == 2 ? "Hotter than yesterday. Two of them hunt here now." : D.day == 3 ? "The air is still, and the sky in the west looks wrong." : D.day == 4 ? "The small waterhole is almost gone." : D.day == 5 ? "Nothing moves by day any more." : ""; Card = $"DAY {D.day}\n{(s == "" ? "" : s + "\n")}{Aim()}"; cardT = 6; } else if (NoteT <= 0) Say(Aim());
        }

        // ---------------------------------------------------------------- the long sleep, the flood and the end
        void LongSleep() { D.home = P.Feet; D.bites = E.Pack(); D.stage = 1; Ending = true; P.Locked = true; Prompt = null; foreach (var h in hunters) h.hold = Time.time + 1e6f; Sfx.Play("curl", .5f); Save2(); cardT = 1.5f; Card = null; reel.Clear(); reel.Enqueue(("You curl up at the end of the tunnel. Your heart slows.", 4.5f)); reel.Enqueue(("Above you the last waterhole dries out.\nWeeks go by. Then months.", 5.5f)); reel.Enqueue(("Then, one night, thunder.", 3.5f)); }
        void Save2() { Ending = false; Save(); Ending = true; }
        void StartFlood()
        {   // the rain has washed the entrance shut; water comes in from below
            Ending = false; Flooded = true; Out = false; Calm = false; Daylight.I.dust = 0; Daylight.I.hour = 6.5f; Daylight.I.running = false; Daylight.I.rain = 1; W.damp = 1; W.green = 0; foreach (var h in hunters) h.gameObject.SetActive(false); foreach (var m in food) m.t.gameObject.SetActive(false); E.Fill(b => b.open < 5.5f); var at = D.home; if (E.Field(at + Vector3.up * .6f) > 0) E.Dig(at + Vector3.up * 1.2f, 1.5f, true); P.Flood = true; P.Locked = false; P.Place(at, P.Fwd); Air = 1; D.health = 1; D.heat = 0; D.food = .3f; D.water = 1; floodT = 0; floodFrom = at.y - .1f; floodTo = Mathf.Max(Mathf.Min(E.H(at) - 1.2f, 12.5f), at.y + 4); W.level = floodFrom; W.Apply(); if (kin) { kin.SetActive(true); var k = W.high; k.y = E.H(k); kin.transform.SetPositionAndRotation(k, Quaternion.LookRotation(new Vector3(at.x - k.x, 0, at.z - k.z))); }
            Card = "WATER\nThe rains have come, and mud has closed your way out.\nDig up, before the burrow fills."; cardT = 5; Black = 1; Sfx.Play("earth_fall", .8f); Sfx.Play("thunder", .4f);
        }
        void Water(float dt)
        {
            if (Ending) return; if (!Dead && Card == null) floodT += dt; float top = floodTo; if (!Out) { W.level = Mathf.Lerp(floodFrom, top, Mathf.Clamp01(floodT / 34)); if (P.Under) { Air = Mathf.Max(0, Air - dt / 17f); if (Air <= 0) Drain(dt / 7, "The water caught you under the ground."); } else Air = Mathf.MoveTowards(Air, 1, dt * .8f); if (Card == null && P.Cover < .5f && E.Below(P.Feet) < 1.9f && floodT > 1) { Out = true; Sfx.Play("grown", .8f); Say("Air, and rain. Find higher ground."); } }
            else { W.level = Mathf.MoveTowards(W.level, 5.4f, dt * .25f); Daylight.I.hour = Mathf.MoveTowards(Daylight.I.hour, 6.4f, dt * .022f); Air = P.Under ? Mathf.Max(0, Air - dt / 20) : 1; if (Air <= 0) Drain(dt / 8, "You drowned."); if ((moanT -= dt) < 0) { moanT = Random.Range(6, 11); Sfx.At("kin_call", kin.transform.position, 1, 160); } if ((kin.transform.position - P.Feet).magnitude < 7) Finish(); }
            Daylight.I.flash = Mathf.MoveTowards(Daylight.I.flash, 0, dt * 2.5f); if (Random.value < dt / 13 && !Calm) { if (Out || P.Cover < 1) Daylight.I.flash = .22f; Sfx.Play("thunder", P.Cover > 1 ? .3f : .7f, .1f); }
        }
        void Finish()
        {
            Ending = true; Calm = true; D.done = true; Save2(); Daylight.I.flash = 0; reel.Clear(); cardT = 1; Card = null; calmT = 0; void R(string s, float t) => reel.Enqueue((s, t));
            R(D.lives == 1 ? $"You ate {D.eaten} meals, and slept through the worst of it." : $"You ate {D.eaten} meals. {D.lives - 1} of your litter did not live to see the rain.", 5.5f); R("Those who could dig came through the end of a world.", 5); R("Your kind stayed small, and warm, and close to the ground\nfor a hundred and eighty-five million years.", 6.5f);
        }
        void End(float dt)
        {
            if (D.stage == 1 && !D.done) { Black = Mathf.MoveTowards(Black, 1, dt * .4f); if (Black < 1 || (cardT = Words.Reel(Card, cardT, dt)) > 0) return; if (reel.Count > 0) { var (s, t) = reel.Dequeue(); Card = s; cardT = t; if (s.Contains("thunder")) Sfx.Play("thunder", .8f); return; } StartFlood(); return; }
            // first a look at the land when the green has come back
            if (calmT >= 0) { calmT += dt; if (calmT < 2.6f) { Black = Mathf.MoveTowards(Black, 1, dt * .6f); P.Locked = true; return; } if (Daylight.I.rain > 0) { Daylight.I.rain = 0; Daylight.I.hour = 7.6f; W.green = 1; W.damp = .35f; W.level = -1.8f; W.clear = 2; W.Apply(); foreach (var k in kin.GetComponentsInChildren<Kin>()) k.doze = 0; var a = kin.transform.position; Vector3 dn = new Vector3(-.35f, 0, -1).normalized, me = a - dn * 5 + Vector3.Cross(Vector3.up, dn) * 3; me.y = E.H(me) + .1f; P.Place(me, dn); kin.transform.rotation = Quaternion.LookRotation(new Vector3(-.7f, 0, -1)); Card = "A few weeks later"; } Black = Mathf.MoveTowards(Black, calmT > 14 ? 1 : 0, dt * .5f); P.Locked = calmT > 14; if (calmT > 7) Card = null; if (calmT < 16.5f) return; calmT = -1; cardT = 0; }
            Prompt = null; if ((cardT = Words.Reel(Card, cardT, dt)) > 0) return; if (reel.Count > 0) { var (s, t) = reel.Dequeue(); Card = s; cardT = t; return; }
            if (!Summary) { Card = null; if (!Choosing) { Choosing = true; OfferAt = 0; } int d = Pad.Pick + Pad.Flick; if (d != 0) { OfferAt = (OfferAt + (d > 0 ? 1 : -1) + Gifts.Length) % Gifts.Length; Sfx.Play("pickup", .4f); } if (Pad.Use || Pad.Jump) { Chapters.Keep("Burrow", Gifts[OfferAt].t); Choosing = false; Summary = true; Sfx.Play("grown", .8f); Card = $"END OF THE BURROW CHAPTER\n \nPassed on to your children: {Gifts[OfferAt].name.ToLower()}. {Gifts[OfferAt].what}.\n \nThrinaxodon is known from South Africa and Antarctica. One was found curled up in its burrow,\nprobably asleep through the dry season, when a flood filled the tunnel and buried it.\nProterosuchus lived in the same place, by the same drying rivers.\nWhether Thrinaxodon had fur is a good guess, not a known fact.\n \n{Pad.N("A", "Space")}   On to the next chapter, 185 million years later"; } return; }
            if (Pad.Jump) Chapters.Open("Forest");
        }
        void Sounds(float dt)
        {
            float fear = 0; foreach (var h in hunters) if (h.gameObject.activeSelf) fear = Mathf.Max(fear, h.Hot ? 1 : h.Alert > .3f ? h.Alert * .8f : 0); Fear = Mathf.MoveTowards(Fear, Dead || Ending || Flooded ? 0 : fear, dt * 1.2f); float n = Night || Daylight.I.hour < 6 ? 1 : 0, open = Mathf.Clamp01(1 - P.Cover / 3), off = Ending && Black > .5f ? .2f : 1, st = Daylight.I.dust; void V(AudioSource a, float v, float k = 1.6f) => a.volume = Mathf.MoveTowards(a.volume, v * off, dt * k); bool u = P.Under;
            V(aDay, (1 - n) * (.10f + .5f * open) * (1 - st) * (Flooded && !Calm ? 0 : 1)); V(aNight, n * (.10f + .5f * open) * (Flooded ? 0 : 1)); V(aDen, P.Cover > 2 && !Flooded ? .22f : 0); V(aStorm, st * open * .9f); V(aFar, st * (1 - open) * .8f); V(aRain, Daylight.I.rain * (.12f + .6f * open) * (u ? .3f : 1)); V(aFlood, Flooded && !Out && Card == null ? .3f + .4f * Mathf.Clamp01(floodT / 40) : 0); V(aHeart, Mathf.Max(Fear * .8f, D.health < .35f ? .6f : 0, u && Air < .4f ? .7f : 0, D.heat > .8f ? .5f : 0));
        }
    }
    /// <summary>Lights a small thing like the place it lies in.</summary>
    public sealed class SkyLit : MonoBehaviour { MaterialPropertyBlock b; Renderer r; float t; static readonly int Vis = Shader.PropertyToID("_Vis"); void OnEnable() => t = 0; void Update() { if ((t -= Time.deltaTime) > 0 || !Earth.I) return; t = .6f; r ??= GetComponent<Renderer>(); float o = Earth.I.Open(transform.position + Vector3.up * .3f); r.material.SetFloat(Vis, o <= 0 ? 1 : Mathf.Max(.05f, Mathf.Exp(-o / 6.5f))); } }
}
