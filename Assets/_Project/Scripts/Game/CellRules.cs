using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Prehistoric
{
    // The rules of the shortest chapter: swallow, keep the one that does not die, split in two and lose her; and a billion years later split without letting go, until nothing can swallow you.
    public sealed class CellRules : MonoBehaviour
    {
        public static CellRules I { get; private set; }
        [System.Serializable] public sealed class Data { public int stage, meals, cells = 1, eaten, lives = 1, torn; public float health = 1; public bool done; } /* stage 0 alone, 1 with the guest, 2 a billion years later */
        public Data D = new Data(); public Engulfer hunter; public Bugs bugs; public bool Dead { get; private set; } public bool Ending { get; private set; } public bool Scene { get; private set; } public string Prompt { get; private set; } public string Note { get; private set; } public float NoteT { get; private set; } public string Card { get; private set; } public bool Summary { get; private set; } public float HurtT { get; private set; } public float Black { get; private set; } = 1; public bool Paused { get; private set; } public float Splitting { get; private set; } public float Fear { get; private set; } public int Pulls { get; private set; } public const int Need3 = 4; public const float SplitTime = 2.6f;
        public bool TooBig => D.cells >= 8; public bool Ready => D.stage == 1 && D.meals >= Need || D.stage == 2 && D.meals >= Need; public int Need => D.stage == 0 ? 8 : D.stage == 1 ? 16 : D.cells < 2 ? 9 : D.cells < 4 ? 12 : D.cells < 8 ? 15 : 18; public bool Seeking => D.stage == 0 && D.meals >= Need;
        Floater P; string file; float cardT, hint = 9, rumble, hurtWait; int hints; bool black, met; AudioSource aSea, aHeart; readonly Queue<(string s, float t)> reel = new Queue<(string, float)>();
        static readonly Color[] Inside = { new Color(.62f, .80f, .30f, .85f), new Color(.70f, .50f, .72f, .85f), new Color(1, .42f, .16f, .95f) };

        void Awake() { I = this; file = Path.Combine(Chapters.Folder, "cell.json"); if (File.Exists(file) && !GameArgs.Has("-new")) try { D = JsonUtility.FromJson<Data>(File.ReadAllText(file)) ?? D; } catch { D = new Data(); } if (D.done) D = new Data(); }
        void Start()
        {
            P = Floater.I; Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; bugs.Swallowed = Ate; P.Darted = () => Sfx.Play("cell_dash", .6f, .1f); P.Armed = () => Sfx.Play("cell_arm", .45f, .12f); var c = P.cam.transform; aSea = Sfx.Loop("sea_small", c); aHeart = Sfx.Loop("heart", c); Setup(); P.Place(new Vector3(0, 13, 0), Vector3.forward);
            if (D.stage == 0 && D.eaten == 0) { Card = "ALMOST TWO BILLION YEARS AGO\nNo plants, no animals. The largest living things are slime.\nYou are one single cell, a few hundredths of a millimetre across, and you are hungry."; cardT = 9; } else Say(Aim());
        }
        /// <summary>Everything as the save says.</summary>
        public void Setup() { Drop.I.era = D.stage == 2 ? 1 : 0; Drop.I.Apply(); P.strong = D.stage > 0; P.collars = D.stage == 2; P.own.bits.Clear(); if (D.stage > 0) for (int i = 0; i < (D.stage == 2 ? 3 : 1); i++) P.own.Add(new Vector3(i == 1 ? .66f : -.62f + i * .1f, -.36f + i * .06f, .70f - i * .08f) * .6f, .05f, Inside[2]); P.SetCells(D.cells, false); hunter.Away(D.stage == 2 ? 16 : 10); }
        public string Aim() => D.stage == 0 ? Seeking ? "Something red is moving out there. Swallow it." : "Swim into the small ones and swallow them." : Ready ? D.stage == 1 ? "You are big enough to split in two." : "Split again, and hold on." : D.stage == 1 ? "Eat until you are big enough to split in two." : TooBig ? "One more time." : "Eat enough to feed all your cells.";
        void Say(string s) { Note = s; NoteT = 6; Words.Say(s, 6); }
        public void Hunted() { met = true; Say($"A hunter has felt you. Swim away{(P.strong ? $", dash with {Pad.N("A", "Space")}," : "")} or hold still while it is far"); Sfx.Play("engulfer_near", .8f); P.Shake = .3f; Buzz(.3f, .1f, .3f); }
        public void Bulged() { Sfx.At("engulfer_reach", hunter.At, .9f, 60); P.Shake = .2f; }
        public void Caught() { Pulls = 0; HurtT = .6f; P.Shake = .8f; Sfx.Play("engulf", .9f); Buzz(.7f, .4f, .4f); }
        public void Escaped(int how) { if (!Dead) Say(how == 0 ? "You held still, and it lost you." : "It is too slow for you. It drifts away."); }
        public void Fails() { P.Shake = .6f; Sfx.Play("cell_free", .9f); Buzz(.4f, .3f, .3f); if (!D.done) Say("Its arm slides off. All of you together are too big to swallow."); Failed++; } public int Failed { get; private set; }
        public void Swallowed() { if (Dead) return; D.health = 0; Dead = true; P.Locked = true; D.lives++; Card = "You were swallowed.\nBut you had split many times before, so you carry on as one of the others."; cardT = 5; }
        void Again() { Dead = false; P.Locked = false; D.health = 1; hunter.Away(26); P.Place(Drop.I.Somewhere(Vector3.up * 12, 4, 30), Random.onUnitSphere); Save(); }
        void Buzz(float a, float b, float t) { Pad.Rumble(a, b); rumble = t; }
        public void Save() { if (Dead) return; try { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("save: " + e.Message); } }
        void OnApplicationQuit() { if (!Scene) Save(); Pad.Rumble(0, 0); } void OnApplicationPause(bool p) { if (p && !Scene) Save(); }

        void Ate(int kind)
        {
            D.eaten++; D.health = Mathf.Min(1, D.health + .06f); if (kind == 2) { if (D.stage == 0) { P.Take(Inside[2], true); StartCoroutine(Guest()); } return; } P.Take(Inside[kind], false); Sfx.Play("engulf", .5f, .15f); Buzz(.1f, .2f, .08f); bool was = Seeking || Ready; if (D.meals < Need) D.meals++; if (!was && (Seeking || Ready)) { Say(Aim()); Sfx.Play("grown", .6f); Save(); }
        }
        IEnumerator Guest()
        {
            Scene = true; bugs.Red(false); Sfx.Play("guest", .9f); P.own.bits[^1].c = new Color(1, .42f, .16f, 1.9f); Card = "This one does not die.\nIt goes on living inside you, and what it makes of your food gives you strength."; for (float t = 0; t < 6.5f; t += Time.deltaTime) yield return null; Card = null; if (P.own.bits.Count > 0) foreach (var b in P.own.bits) if (b.c.a > 1.5f) b.c = Inside[2];
            D.stage = 1; D.meals = 0; P.strong = true; Scene = false; Save(); Say($"{Pad.N("A", "Space")}: dash. Every animal that comes after you will carry that guest in its cells"); hint = 9; hunter.Away(5);
        }
        IEnumerator Parted()
        {   // she goes her own way, and the hunter is there
            Scene = true; hunter.Away(1e6f); P.Locked = true; Prompt = null; Sfx.Play("divide", .9f); var s = P.Sister(1, 77); s.body.enabled = true; Vector3 r = P.cam.transform.right, f = Vector3.ProjectOnPlane(P.View, Vector3.up).normalized; Vector3 a = P.transform.position; Vector3 go = f; if (Mathf.Max(new Vector2((a + f * 34).x, (a + f * 34).z).magnitude, 0) > Drop.I.edge - 8) go = -new Vector3(a.x, 0, a.z).normalized; Vector3 side = Vector3.Cross(Vector3.up, go); go.y = a.y < 14 ? .16f : a.y > 28 ? -.12f : .02f; Say("Now there are two of you."); Buzz(.3f, .3f, .4f);
            for (float t = 0; t < 4.2f; t += Time.deltaTime) { float k = Mathf.SmoothStep(0, 1, t / 4.2f); s.radius = Mathf.Lerp(.45f, 1, k); s.split = (1 - k) * .9f; s.transform.position = Drop.I.Keep(a + side * (2.0f * Mathf.Sin(k * 1.6f)) + go * (2.2f + 3.4f * k), 1); s.transform.rotation = Quaternion.LookRotation(go) * Quaternion.Euler(0, 90 * (1 - k), 0); P.Aim(s.transform.position, 1 - Mathf.Exp(-Time.deltaTime * 2.4f)); yield return null; }
            Say("She goes her own way, as cells have always done."); hunter.Put(s.transform.position + go * 15 + side * 25); Vector3 v = Vector3.zero; bool taken = false; for (float t = 0; t < 17; t += Time.deltaTime)
            {
                float m = (hunter.At - s.transform.position).magnitude; if (m > hunter.R + 6.5f && !taken) { v = Vector3.Lerp(v, go * 2.8f, Time.deltaTime); s.transform.position = Drop.I.Keep(s.transform.position + v * Time.deltaTime, 1); } else if (!taken) { taken = true; hunter.Swallow(s.transform, 1); Sfx.Play("engulfer_reach", .8f); Sfx.Play("engulfer_near", .8f); P.Shake = .3f; Say("Alone, you are a mouthful."); }
                if (!taken) hunter.Swallow(s.transform, 1); P.Aim(Vector3.Lerp(s.transform.position, hunter.At, .35f), 1 - Mathf.Exp(-Time.deltaTime * 1.8f)); if (taken && m < 3.2f) { cardT -= Time.deltaTime; if (cardT < -2.2f) break; } else cardT = 0; yield return null;
            }
            black = true; for (float t = 0; t < 2.4f; t += Time.deltaTime) yield return null; Destroy(s.gameObject); hunter.Away(1e6f); D.stage = 2; D.meals = 0; D.cells = 1; D.health = 1; Setup(); P.Place(new Vector3(0, 13, 0), Vector3.forward); Save(); Card = "A BILLION YEARS LATER\nNothing alive has ever been much bigger than you, and the hunters are still there.\nThen some cells split, and do not let go."; for (float t = 0; t < 7.5f; t += Time.deltaTime) { if (t > 5.5f) black = false; yield return null; } Card = null; black = false; P.Locked = false; Scene = false; hunter.Away(20); Say(Aim());
        }
        void Hold2() { D.cells *= 2; D.meals = 0; P.SetCells(D.cells, true); Sfx.Play("divide", .9f); Sfx.Play("grown", .6f); Buzz(.3f, .4f, .5f); Save(); Say(D.cells == 2 ? "Two, and you hold on to each other. You eat with both bodies now." : D.cells == 4 ? "Four. The hunter can still take you." : D.cells == 8 ? "Eight. Let it come." : ""); if (D.cells == 8 && !hunter.Hot) { hunter.Away(9); } if (D.cells >= 16) StartCoroutine(TheEnd()); }

        void Update()
        {
            if (Guide.Over(Paused)) return; if (Pad.Pause && !Dead) { Paused = !Paused; Time.timeScale = Paused ? 0 : 1; AudioListener.pause = Paused; if (Paused && !Scene) Save(); } if (Paused) { if (Pad.Quit) { Paused = false; Chapters.Open(null); } return; }
            float dt = Time.deltaTime; NoteT -= dt; HurtT -= dt * 1.2f; hurtWait -= dt; if (rumble > 0 && (rumble -= dt) <= 0) Pad.Rumble(0, 0); Sounds(dt); if (Ending) { End(dt); return; }
            if (!Scene && Card != null && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) { Card = null; if (Dead) Again(); } Black = Mathf.MoveTowards(Black, black || Dead && cardT < 4.2f ? 1 : 0, dt * .9f); if (Dead) { hunter.Tick(dt, 30, 50); return; }
            Prompt = null; if (Scene) { if (hunter.State == Engulfer.S.Stage || hunter.State == Engulfer.S.Drift) hunter.Tick(dt, 1e5f, 1e6f); return; }
            bugs.Red(Seeking); if (hunter.Here || D.stage == 1 && D.meals >= 3 || D.stage == 2) hunter.Tick(dt, TooBig ? 14 : 24, TooBig ? 22 : 38); D.health = Mathf.Min(1, D.health + dt * .012f);
            string x = Pad.N("X", "E"), a = Pad.N("A", "Space"); if (P.Held) { Splitting = 0; Prompt = $"{a}  {a}  {a}   Tear yourself loose!"; if (Pad.Jump) { Pulls++; P.Shake = .5f; Sfx.Play("cell_arm", .7f, .2f); Buzz(.5f, .5f, .15f); if (Pulls >= Need3) { hunter.Torn(); D.torn++; D.health -= .3f; HurtT = 1; Sfx.Play("cell_free", .9f); if (D.health <= .02f) Swallowed(); else Say("You are loose, but you left a piece of yourself behind."); } } return; }
            if (Ready) { bool danger = hunter.Hot; Prompt = danger ? "Not now: the hunter is close" : Splitting > 0 ? D.stage == 1 ? "Splitting" : "Splitting, and holding on" : $"Hold {x}  {(D.stage == 1 ? "Split in two" : "Split, and hold on")}"; bool held = Pad.UseHeld && !danger; if (held && Splitting <= 0) Sfx.Play("cell_arm", .5f); Splitting = Mathf.Clamp(Splitting + (held ? dt : -dt * 2), 0, SplitTime); P.own.split = Splitting / SplitTime * .25f; if (Splitting >= SplitTime) { Splitting = 0; P.own.split = 0; if (D.stage == 1) StartCoroutine(Parted()); else Hold2(); } } else Splitting = 0;
            if (Card != null || NoteT > 0 || Scene || hunter.Hot || (hint -= dt) > 0) return; hint = 17; switch (hints++)
            {
                case 0: Say($"{Pad.N("Left stick", "W A S D")}: swim where you look. Touch the small ones to swallow them"); break; case 1: Say($"{Pad.N("Y", "Q")}: stretch out an arm for the quick ones"); break; case 2: Say($"{Pad.N("Left trigger or B", "Ctrl")}: hold still. Hunters feel what moves"); break; case 3: if (!met) hints--; break;
            }
        }
        // ---------------------------------------------------------------- the end of the chapter
        IEnumerator TheEnd()
        {
            Scene = true; P.Locked = true; hunter.Leave("end"); Prompt = null; for (float t = 0; t < 3; t += Time.deltaTime) yield return null; hunter.Away(1e6f); D.done = true; Save(); Chapters.Done("Cell"); Ending = true; Sfx.Play("grown", .9f); void R(string s, float t) => reel.Enqueue((s, t));
            R("Sixteen cells, and one body.", 5); R(D.lives > 1 ? $"You ate {D.eaten} times, and {(D.lives == 2 ? "one" : (D.lives - 1).ToString())} of you {(D.lives == 2 ? "was" : "were")} swallowed on the way." : $"You ate {D.eaten} times, and were never swallowed.", 5); R("Soon some of the cells would do nothing but eat, and some nothing but swim.\nThat is the beginning of a mouth, and of a muscle.", 7); R("Every animal is this: cells that split, and did not let go.", 6);
        }
        float blackEnd; void End(float dt)
        {
            Prompt = null; P.Out = Mathf.MoveTowards(P.Out, 1, dt / 5); if (P.Out >= 1 && P.Cells < 32) P.SetCells(32, true); Black = Mathf.MoveTowards(Black, reel.Count == 0 && cardT < 1.5f ? 1 : 0, dt * .5f); if (P.Out < .6f) return; if ((cardT = Words.Reel(Card, cardT, dt)) > 0) return; if (reel.Count > 0) { var (s, t) = reel.Dequeue(); Card = s; cardT = t; return; } if (Black < .98f) { Card = null; return; }
            if (!Summary) { Summary = true; Sfx.Play("grown", .8f); Card = $"END OF THE FIRST CHAPTER\n \nThat one cell swallowed another and kept it is well supported: the small engines in your own cells\nstill carry their own bacterial genes. When it happened is not sure, perhaps 1.5 to 2 billion years ago.\nAnimals may have begun some 800 million years ago; that is an estimate, there are no fossils of it.\nIn a laboratory, single-celled algae kept with a hunter have begun to live in clumps.\nThe hunter here, and your sister, are made up.\n \n{Pad.N("A", "Space")}   On to the next chapter, almost 300 million years later"; return; }
            if (Pad.Jump) Chapters.Open("Dawn");
        }
        void Sounds(float dt) { float fear = Dead || Ending ? 0 : hunter.Hot ? 1 : hunter.Here ? hunter.Alert * .7f : 0; Fear = Mathf.MoveTowards(Fear, fear, dt * 1.2f); aSea.volume = Mathf.MoveTowards(aSea.volume, Black > .9f ? .2f : .55f, dt); aHeart.volume = Mathf.MoveTowards(aHeart.volume, Mathf.Max(Fear * .7f, D.health < .35f ? .5f : 0), dt * 1.6f); }
    }
}
