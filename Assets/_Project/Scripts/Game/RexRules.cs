using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // One day as a T. rex with a half-grown young one: ambush the duck-bills together, eat, keep the kill from another T. rex, face the old Triceratops at the water, and drink under a star that was not there yesterday.
    // Always one thing to do, always on the screen; whoever dies starts only that part again.
    public sealed class RexRules : MonoBehaviour
    {
        public static RexRules I { get; private set; } [System.Serializable] public sealed class Data { public int day = 1, step, lives = 1, bites, misses, drives, hits, bolts; public float health = 1; public bool done, seen, sensed; }
        public Data D = new Data(); public Duckbills herd; public Youngster young; public Rival rival; public Threehorn bull; public Transform star, mouse; public string Note, Prompt, Card; public float NoteT, HurtT, Black, Feeling; public bool Dead, Paused, Ending, Summary; public float StepT { get; private set; } public Duckbill Prey { get; private set; } public int Eaten { get; private set; } public const int Mouthfuls = 4;
        /// <summary>0..1: how well you are hidden from the herd just now.</summary>
        public float Hidden { get; private set; }
        Tyrant P; RexLand N; string file; float cardT, rumble, hint = 14, eatT, meet, sinceHit = 99, wait = -1, endT, fade; bool told; AudioSource aDay, aNight, aHeart, aRiver; readonly Queue<(string, float)> reel = new Queue<(string, float)>(); Renderer starR; MaterialPropertyBlock starB; Vector3 run0;
        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "rex.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.done) D = new Data { sensed = true }; }
        void Start()
        {
            P = Tyrant.I; N = RexLand.I; Daylight.I.running = false; Daylight.I.day = 1; Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; herd.you = P; herd.young = young; P.Snap = Snap; P.Stepped = () => { Sfx.Play("giant_step", P.Ducked ? .10f : P.Running ? .45f : .22f, .1f); if (P.Speed > 30) P.Shake = .10f; }; herd.Fled = () => { D.bolts++; }; herd.Swiped = h => Hurt(.08f, 26, h.At, "The tail hit you. Come from the side, not from behind."); rival.Hit = () => Hurt(.17f, 0, rival.At, "It got you. When it opens its jaws, step aside: hold the right trigger and push the stick to the side."); rival.Now = RivalDoes; bull.Hit = () => Hurt(.22f, 0, bull.At, "The horns! Do not stand in front of it. Step aside when it comes."); bull.Now = BullDoes; young.Behind = () => { D.drives++; Say(Mouse ? "Now it drives them to you! Hold Shift to charge, and press Space to bite." : "Now it drives them to you! Hold the right trigger to charge, and press A to bite.", 6); };
            var c = P.cam.transform; aDay = Sfx.Loop("forest_day", c); aNight = Sfx.Loop("forest_night", c); aHeart = Sfx.Loop("heart", c); var w = new GameObject("River sound").transform; w.position = N.drink + N.drinkLook * 20; aRiver = Sfx.Loop("river", w, 260); aRiver.volume = .5f; Duckbills.Wind = new Vector3(.8f, 0, .6f); starR = star.GetComponent<Renderer>(); starB = new MaterialPropertyBlock(); star.gameObject.SetActive(false); mouse.gameObject.SetActive(false); young.foe = rival;
            Enter(D.step, true); if (!D.seen) { D.seen = true; Card = "HELL CREEK, 66 MILLION YEARS AGO\nYou are Tyrannosaurus rex, forty feet long. Nothing here is stronger than you, but almost everything can run longer.\nYour young one is half grown, light and quick. Today you hunt together."; cardT = 10; } else Say(Aim(), 8);
        }
        static bool Mouse => !Pad.UsingPad; void Say(string s, float t = 6) { Note = s; NoteT = t; Words.Say(s, t); } static string X => Pad.N("X", "E"); static string A => Pad.N("A", "Space"); static string Y => Pad.N("Y", "Q"); static string RB => Pad.N("Right bumper", "R"); static string LT => Pad.N("Left trigger", "Ctrl"); static string RT => Pad.N("Right trigger", "Shift"); static float Far(Vector3 a, Vector3 b) => Heavy.Far(a, b);
        public string Aim() => D.step switch { 0 => herd.Hurt ? "It is wounded and slow. Follow it and bring it down." : "Bring down a duck-bill.", 1 => Eaten < Mouthfuls ? "Eat." : "Something is coming.", 2 => "Drive the other T. rex away from your kill.", 3 => bull.Gone ? "Drink at the river." : Far(P.Feet, bull.At) > 170 ? "Lead your young one to the river." : "Drive the old bull away from the water.", _ => "Drink beside your young one." };
        public Vector3? Mark => D.step switch { 0 => herd.Hurt ? herd.Hurt.At + Vector3.up * 16 : (Vector3?)null, 1 => Prey ? Prey.At + Vector3.up * 8 : (Vector3?)null, 2 => null, 3 => bull.Gone || Far(P.Feet, bull.At) > 170 ? N.drink + Vector3.up * 5 : (Vector3?)null, _ => N.drink + Vector3.up * 5 };
        static readonly float[] Hours = { 7.2f, 9.6f, 10.2f, 16.6f, 17.9f }, Until = { 9.5f, 10.1f, 11.5f, 17.8f, 18.3f };
        public void Enter(int s, bool fresh = false)
        {
            D.step = s; StepT = 0; told = false; Prompt = null; wait = -1; eatT = 0; sinceHit = 99; if (s < 2) Eaten = 0; rival.Away(); if (s != 3) bull.Away(); if (s >= 3) foreach (var h in herd.all) if (h != Prey) h.gameObject.SetActive(false);
            if (fresh)
            {
                Prey = null; foreach (var h in herd.all) h.gameObject.SetActive(s < 3); Daylight.I.hour = Hours[s]; P.Bow = 0; if (s < 3) herd.PutAt(0); if (s == 0) { P.Place(N.nest, N.nestLook); young.Put(N.nest + N.nestLook * 34 + Vector3.Cross(Vector3.up, N.nestLook) * 12, 200); }
                if (s is 1 or 2) { Prey = herd.all[^1]; Prey.Lie(N.graze[1], 70); herd.PutAt(4); Prey.Lie(N.graze[1], 70); P.Place(N.graze[1] - new Vector3(30, 0, 14), new Vector3(1, 0, .4f)); young.Put(N.graze[1] + new Vector3(8, 0, 26), 200); }
                if (s == 3) { P.Place(N.graze[5], new Vector3(-1, 0, .4f)); young.Put(N.graze[5] + new Vector3(16, 0, 14), 270); } if (s == 4) { P.Place(N.bull + new Vector3(40, 0, 0), Vector3.left); young.Put(N.bull + new Vector3(50, 0, 24), 270); }
            }
            young.Follow(); if (s == 0 && fresh) { meet = 9; young.Stay(N.nest + N.nestLook * 38 + Vector3.Cross(Vector3.up, N.nestLook) * 12); } if (s == 1) young.EatAt(Prey.At + Vector3.Cross(Vector3.up, (P.Feet - Prey.At).normalized) * 15); if (s == 2) { rival.Come(N.rivalFrom, Prey ? Prey.At : P.Feet); young.Fight(); } if (s == 3) bull.Put(N.bull, 60); Save();
        }
        void Next(int s, string say) { Sfx.Play("grown", .5f); Enter(s); Say(say, 9); }
        public void Save() { if (Dead || Ending) return; try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } } void OnApplicationQuit() { Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p) Save(); }
        // ---------------------------------------------------------------- hurt
        void Hurt(float d, float push, Vector3 from, string tip) { if (Dead || Ending) return; D.health -= d; D.hits++; HurtT = 1; sinceHit = 0; P.Shake = .7f; if (push > 0) P.Push((P.Feet - from).normalized * push); Pad.Rumble(.9f, .6f); rumble = .4f; Sfx.Play("titan_hurt", .7f); if (D.health <= 0) Die(D.step == 2 ? "The other one was stronger this time." : D.step == 3 ? "The horns went deep." : "You are too badly hurt to go on."); else if (tip != null) Say(tip, 5); }
        void Die(string how) { Dead = true; P.Locked = true; Card = $"{how}\nTry again. Only this part starts over."; cardT = 5; } void Again() { Dead = false; D.lives++; D.health = 1; P.Locked = false; Enter(D.step, true); Say(D.step == 2 ? "Step aside when it opens its jaws. Bite when it has lunged past you." : D.step == 3 ? "Stand still until it charges, step aside, and bite its side while it gets its breath back." : Aim(), 9); }
        // ---------------------------------------------------------------- the bite
        static float Along(Vector3 p, Vector3 mid, Vector3 f, float back, float front) { Vector3 d = p - mid; d.y = 0; f.y = 0; float k = Mathf.Clamp(Vector3.Dot(d, f.normalized), -back, front); return (d - f.normalized * k).magnitude; }
        void Snap()
        {
            Vector3 j = P.Jaws; bool hit = false; void Got(string s = "crunch") { hit = true; D.bites++; Sfx.Play(s, 1, .06f); Pad.Rumble(1, .8f); rumble = .22f; P.Shake = .35f; }
            if (D.step == 0) { var h = herd.all.Where(q => !q.Dead).OrderBy(q => Along(j, q.At, q.Fwd, 14, 14)).FirstOrDefault(); if (h && Along(j, h.At, h.Fwd, 14, 14) < 10.5f) { Got(); if (herd.State != Duckbills.S.Bolt) herd.Scare(P.Feet); h.Bitten(); if (h.Dead) { Prey = h; if (!D.done) Music.Swell(10); young.Follow(); Next(1, $"It is down. {Y}: eat."); } else Say(h.life == 1 ? "One more bite! Watch the tail: come at it from the side." : "A deep bite. It is slower now. Stay on it, and watch the tail.", 5); } }
            else if (D.step == 2 && !rival.Done && Along(j, rival.At, rival.Fwd, 12, 18) < 11) { Got("raptor_snap"); if (rival.Bitten()) { if (!rival.Done) Say(rival.nerve > 2.5f ? "That hurt it. Again: wait for it to lunge." : "It is losing its nerve.", 4); } else { Hurt(.06f, 14, rival.At, "It was ready for you. Wait until it has lunged past you, and bite then."); } }
            else if (D.step == 3 && !bull.Gone && Along(j, bull.At, bull.Fwd, 10, 12) < 10.5f) { if (bull.Bitten(P.Feet)) { Got(); if (!bull.Gone) Say("Your teeth went through its hide. Now away from the horns!", 4); } else { hit = true; Hurt(.10f, 34, bull.At, "Horns and shield in front! Bite its side."); } }
            if (!hit) { Sfx.Play("raptor_snap", .7f, .1f); D.misses++; }
        }
        void RivalDoes(Rival.S s) { if (D.step != 2) return; if (s == Rival.S.Warn && rival.Lunges < 3) Say($"It opens its jaws! {RT} and the stick to the side: step aside.", 2.5f); if (s == Rival.S.Reel && rival.Missed > 0 && rival.Missed < 4) Say($"It missed! Bite it now ({A}).", 2.5f); if (s == Rival.S.Flee) { wait = 5; if (!D.done) Music.Swell(10); Say("It has had enough. The kill is yours.", 6); } }
        void BullDoes(Threehorn.S s) { if (D.step != 3) return; if (s == Threehorn.S.Stamp && bull.Charges < 3) Say("It stamps. It is about to charge: get ready to step aside.", 3); if (s == Threehorn.S.Rest && bull.Missed > 0 && bull.Missed < 4) Say($"It is out of breath. Bite its side now ({A}).", 3); if (s == Threehorn.S.Leave) { D.step = 3; if (!D.done) Music.Swell(10); wait = 3; Say("The old bull gives way. It will carry the marks of your teeth for the rest of its life.", 7); } }
        void Update()
        {
            if (Guide.Over(Paused)) return; if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused) Save(); } if (Paused) { if (Pad.Quit) { Paused = false; Chapters.Open(null); } return; }
            float dt = Time.deltaTime; NoteT -= dt; HurtT -= dt * 1.2f; sinceHit += dt; if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0); Feeling = Mathf.Max(0, Feeling - dt); Sounds(dt); if (Ending) { End(dt); return; }
            if (Card != null && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) { Card = null; if (Dead) Again(); } if (Card != null && !Dead && cardT < 7 && (Pad.Jump || Pad.Use)) cardT = 0; fade = Mathf.MoveTowards(fade, 0, dt * .5f); Black = Mathf.Max(fade, Mathf.MoveTowards(Black, Dead && cardT < 3.5f ? 1 : 0, dt * .9f)); if (Dead || Card != null) return; StepT += dt; Daylight.I.hour = Mathf.MoveTowards(Daylight.I.hour, Until[D.step], dt * .012f); if (sinceHit > 6) D.health = Mathf.Min(1, D.health + dt * .012f);
            { var h = herd.Nearest(P.Feet); Hidden = h ? N.Hidden(P.Feet, h.Eye) : 1; } if (Pad.Sniff && Feeling < 7) { Feeling = 10; D.sensed = true; Sfx.Play("sniff", .6f); if (D.step == 0 && D.bolts == 0 && StepT > 5) Say("There they are. Walk with the wind in your face, or they smell you.", 5); } Act(); Story(dt);
            if (NoteT < 0 && (hint -= dt) < 0) { hint = 24; if (D.step == 0) Say(!D.sensed ? $"{RB}: smell where the duck-bills are, and which way the wind blows." : D.drives == 0 ? $"Stand among the trees near them, where they do not see you. Then {X}: send your young one round behind them." : herd.Hurt ? "The wounded one cannot run fast. Stay on it." : $"Go near them again, hide among the trees, and send your young one ({X}). Run at them when they come past you.", 8); else Say(Aim(), 5); }
        }
        void Act()
        {
            var p = new List<string>(); Prompt = null; bool young0 = D.step == 0 && young.State == Youngster.S.Follow, near = D.step == 0 && Far(P.Feet, herd.Centre) < 330; if (young0 && near && herd.State != Duckbills.S.Bolt) p.Add($"{X}  Send your young one round behind them");
            if (Pad.Jump) { if (Eaten < Mouthfuls && D.step == 1 && Prey && Along(P.Jaws, Prey.At, Prey.Fwd, 16, 16) < 16) Eat(); else P.Bite(); }
            if (Pad.Use) { if (young0 && near && herd.State != Duckbills.S.Bolt) { young.Drive(herd); Say(Hidden > .5f ? "It goes round them. Stay here among the trees until they come." : "It goes round them. They can see you here: get among the trees.", 6); } else if (young0 && !near) Say($"The herd is too far away. Go nearer first. {RB}: smell where they are.", 4); else if (P.Roar()) { P.Shake = .3f; if (D.step == 0 && Far(P.Feet, herd.Centre) < 260) herd.Scare(P.Feet); if (D.step == 2) rival.Roared(); } }
            if (D.step == 1 && Prey && Eaten < Mouthfuls) { bool at = Along(P.Jaws, Prey.At, Prey.Fwd, 16, 16) < 16; if (at) { p.Add($"{Y}  Eat"); if (Pad.Eat) Eat(); } }
            if (D.step == 4 || D.step == 3 && bull.Gone) { if (Far(P.Feet, N.drink) < 26) { p.Add($"{Y}  Drink"); if (Pad.Eat || Pad.Use) { Finish(); return; } } } else if (D.step == 3 && Far(P.Feet, N.drink) < 26 && Pad.Eat) Say("Not with the bull beside you.", 3); if (p.Count > 0) Prompt = string.Join("        ", p);
        }
        void Eat() { if (eatT > 0) return; eatT = 1.15f; Eaten++; P.Bow = .8f; D.health = Mathf.Min(1, D.health + .25f); Sfx.Play("crunch", .9f, .08f); if (Eaten == Mouthfuls) { wait = 6; Say("Enough for both of you, for a week.", 4); } }
        void Story(float dt)
        {
            if (meet > 0) { meet -= dt; if (young.State != Youngster.S.Stay) meet = 0; else if (meet <= 0 || Far(P.Feet, N.nest) > 14 || Pad.Use) { meet = 0; young.Follow(); young.Voice(); } }
            if (eatT > 0 && (eatT -= dt) < .55f) P.Bow = 0; if (wait > 0) { wait -= dt; if (D.step == 1 && wait < 2.6f && !told) { told = true; Sfx.Play("rex_voice", .45f); P.Shake = .25f; Say("That was not your young one.", 4); } if (wait <= 0) { if (D.step == 1) Next(2, "Another T. rex has smelled the blood, and it wants your kill. Stand your ground."); else if (D.step == 2) { fade = 1; Black = 1; foreach (var h in herd.all) h.gameObject.SetActive(false); Prey = null; D.health = 1; Enter(3, true); Card = "You sleep beside the bones through the heat of the day.\nToward evening your young one is thirsty."; cardT = 5; Say("The river is in the west. Lead your young one there.", 14); } else if (D.step == 3) { D.step = 4; StepT = 0; Save(); } } }
            if (D.step == 0 && !told && StepT > 1) { told = true; Say($"{RB}: smell for the duck-bills.", 8); hint = 9; } if (D.step == 0) { if (young.State == Youngster.S.Follow && P.Ducked && Hidden > .6f && NoteT < 0 && D.drives == 0 && Far(P.Feet, herd.Centre) < 200) Say($"They do not see you here. {X}: send your young one.", 5); herd.ease = Mathf.Max(.80f, 1 - .05f * Mathf.Max(0, D.drives - 1)); }
            if (D.step == 3) { if (!told && Far(P.Feet, bull.At) < 170) { told = true; Say("An old Triceratops holds the only shallow place. Its horns are as long as your young one's legs.", 7); } if (!bull.Gone && Far(P.Feet, bull.At) < 140) young.Stay(P.Feet + (P.Feet - bull.At).normalized * 45); else if (young.State == Youngster.S.Stay) young.Follow(); }
        }
        // ---------------------------------------------------------------- the end of the day
        void Finish()
        {
            Ending = true; P.Locked = true; D.done = true; endT = 0; try { File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException) { } Chapters.Done("Rex"); Prompt = null; Card = null; Note = null; NoteT = 0; Words.Clear(); Music.Swell(80); Vector3 s = Vector3.Cross(Vector3.up, N.drinkLook); young.DrinkAt(ValleyLand.On(N.drink - N.drinkLook * 5 + s * 17), N.drinkLook); run0 = ValleyLand.On(P.Feet); Sfx.Play("sniff", .3f);
            void R(string a, float t) => reel.Enqueue((a, t)); R("There is a new star tonight.\nIt was not there yesterday. Tomorrow it will be brighter.", 7); R("The small animal that ran past your foot has a burrow in the roots of a tree.\nYou never noticed it. Its children will see what comes after you.", 8);
        }
        void End(float dt)
        {
            endT += dt; Vector3 l = N.drinkLook, s = Vector3.Cross(Vector3.up, l), stand = ValleyLand.On(N.drink - l * (endT < 5 ? 33 : 21.5f)); if (endT < 16) P.transform.position = Vector3.MoveTowards(P.transform.position, stand, dt * 9 * Mathf.Clamp01(endT));
            float hr = endT < 5 ? Daylight.I.hour : endT < 11 ? 19.5f : 20.7f; Daylight.I.hour = Mathf.MoveTowards(Daylight.I.hour, hr, dt * (endT < 11 ? .28f : .24f)); Vector3 shore = ValleyLand.On(N.drink - l * 9);
            if (endT < 5) { P.Bow = endT > .4f ? .8f : 0; P.AimSoft(shore + s * Mathf.Lerp(-6, 7, (endT - 1.2f) / 3.4f), dt * 2.4f); }
            else if (endT < 12) { P.Bow = endT > 6.5f ? 1 : 0; P.AimSoft(endT < 9 ? young.Head - Vector3.up * 5 + l * 5 : P.Eye + l * 40 - Vector3.up * 10 + s * 8, dt * 1.4f); foreach (var q in new[] { 7.4f, 9.3f }) if (endT > q && endT - dt <= q) Sfx.Play("drink", .6f); }
            else { P.Bow = 0; P.AimSoft(star.position, dt * .55f); }
            {   // Cimolodon, the animal of the forest chapter, no bigger than one of your teeth
                float t = (endT - 1.2f) / 3.6f; bool on = t is > 0 and < 1; if (on != mouse.gameObject.activeSelf) { mouse.gameObject.SetActive(on); if (on) Sfx.Play("squeal", .25f); } if (on) { Vector3 p = shore + s * Mathf.Lerp(-15, 16, t) + l * (Mathf.Sin(t * 9) * .8f); p.y = Mathf.Max(ValleyLand.Y(p.x, p.z), River.I.level - .1f); mouse.SetPositionAndRotation(p, Quaternion.LookRotation(s + l * (Mathf.Cos(t * 9) * .25f))); var an = mouse.GetComponent<Animal>(); if (an) { an.speed = 9; an.stride += dt * 6; } }
            }
            float k = Mathf.Clamp01((endT - 13) / 5); if (k > 0) { star.gameObject.SetActive(true); star.rotation = Quaternion.LookRotation(star.position - P.Eye); star.localScale = Vector3.one * (Star * k * (1 + .05f * Mathf.Sin(Time.time * 7))); }
            if (endT < 19) return; if (Card == null && reel.Count == 2) { var (q, t) = reel.Dequeue(); Card = q; cardT = t; return; } if (reel.Count == 0 && !Summary) Black = Mathf.MoveTowards(Black, 1, dt * .5f); if ((cardT = Words.Reel(Card, cardT, dt)) > 0) return; if (reel.Count > 0) { var (q, t) = reel.Dequeue(); Card = q; cardT = t; return; }
            if (!Summary) { Summary = true; Black = 1; Card = $"END OF THE T. REX CHAPTER\n \nT. rex, Triceratops and Edmontosaurus lived together in North America when the asteroid fell.\nTheir bones tell of days like this one. The tail of a duck-bill that got away\nhad healed around a broken tooth of a T. rex. A Triceratops lived on with\nbite marks on its horn and shield. Many skulls of tyrannosaurs carry scars from another one's teeth.\nHow fast it ran is debated; most studies say it could not sprint like in the films.\nThat a parent hunted together with its young is a guess. So are its colours and its voice.\n \n{A}   Back to the chapters"; return; } if (Pad.Jump || Pad.Use) Chapters.Open(null);
        }
        public const float Star = 46;
        void Sounds(float dt) { float n = Mathf.Clamp01(Mathf.InverseLerp(18.8f, 19.9f, Daylight.I.hour)), beat = Dead || Ending ? 0 : D.step == 2 && !rival.Done && Far(rival.At, P.Feet) < 120 ? .5f : D.step == 3 && bull.State is Threehorn.S.Stamp or Threehorn.S.Charge ? .6f : 0; aDay.volume = Mathf.Lerp(aDay.volume, (1 - n) * .45f, dt * 2); aNight.volume = Mathf.Lerp(aNight.volume, n * .5f, dt * 2); aHeart.volume = Mathf.Lerp(aHeart.volume, beat, dt * 3); }
    }
}
