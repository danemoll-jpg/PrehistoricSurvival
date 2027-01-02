using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    public enum Season { Summer, Autumn, Winter, Spring }
    public enum Trait { Legs, Cheeks, Nose, Fur, Feet, Breath, Belly, Eyes, Grip, Teeth }

    // The Cimolodon chapter: four seasons of two days, young ones that grow up and pass something on, and the last day of the dinosaurs.
    // Traits live in the save as bits, so that later chapters can take them over.
    public sealed partial class Survival
    {
        public const int SeasonDays = 2, LastDay = 8, BurrowDay = 7, WinterEnd = 6, GrownAt = 8, FeedADay = 4, Litter = 3;
        public static readonly (string name, string what)[] Traits =
        {
            ("Strong legs", "Jumps carry you further"), ("Big cheeks", "Carry two more things"), ("Keen nose", "Smell food from much further away"), ("Thick fur", "Bites hurt less, and the cold does not make you hungry"), ("Quiet feet", "Hunters notice you less"),
            ("Deep breath", "Run for longer"), ("Good stomach", "Every meal fills you more"), ("Night eyes", "See better in the dark"), ("Steady grip", "Climb faster, and fall without harm from higher"), ("Sharp teeth", "A bitten Didelphodon stays away for days"),
        };
        static readonly int[] Night = { 5, 6, 7, 7, 8, 8, 6, 0 };
        /// <summary>A share of each kind of food (by Food) that is out there, by season.</summary>
        static readonly float[][] Share = { new[] { .62f, .66f, .85f, .75f, .7f }, new[] { .98f, .95f, .55f, .5f, .5f }, new[] { .20f, .34f, .04f, .06f, .45f }, new[] { .30f, .40f, .35f, .95f, .9f } };
        public Light nestLight; public Impact impact; public Kin[] young;
        public Season Now => (Season)Mathf.Clamp((D.day - 1) / SeasonDays, 0, 3); public int DayIn => (D.day - 1) % SeasonDays + 1; public static int Tonight(int day) => day < 1 ? 5 : day > LastDay ? 0 : Night[day - 1]; public int WinterNeeds => Night[4] + Night[5]; /// <summary>What the family still eats until spring.</summary>
        public int UntilSpring { get { int n = 0; for (int d = Mathf.Max(D.day, WinterEnd - SeasonDays + 1); d <= WinterEnd; d++) n += Tonight(d); return n; } }
        /// <summary>Everything for today is done, so there is no need to wait for the evening.</summary>
        public bool EnoughToday => Now != Season.Spring && D.stored >= Need && (D.young == 0 || D.fed >= GrownAt || D.fedToday >= FeedADay); public bool SleepsToSpring => Now == Season.Winter && D.stored >= UntilSpring;
        /// <summary>What to do now, and how far it is to the next season, for the screen.</summary>
        public string Goal => Now switch { Season.Winter => SleepsToSpring ? "The store lasts until spring: go home and sleep" : $"The family needs {UntilSpring} until spring", Season.Spring => "Bury seeds in the burrow under the old log", _ => D.stored < Need ? $"Bring {Need} home for tonight" : EnoughToday ? "Enough for today: go home and sleep" : "Bring the young fruit and insects" };
        public string Ahead { get { int left = SeasonDays - DayIn + 1; string s = left == 1 ? "tomorrow" : $"in {left} days"; return Now switch { Season.Summer => "Autumn " + s, Season.Autumn => "Winter " + s, Season.Winter => "Spring " + s, _ => D.day == LastDay ? "" : "One more day after this one" }; } }
        public bool Has(Trait t) => ((D.traits | Chapters.Kept) & (1 << (int)t)) != 0; public static int Cheeks => 4 + (I && I.Has(Trait.Cheeks) ? 2 : 0); public int TraitCount { get { int n = 0; for (int i = 0; i < Traits.Length; i++) if (Has((Trait)i)) n++; return n; } }
        public Trait[] Offer { get; private set; } public int OfferAt { get; private set; } public bool Choosing => Offer != null && Card == null && !Dead; public bool Epilogue { get; private set; } public bool Summary { get; private set; } public bool Burrow => D.day >= BurrowDay && !Epilogue;
        public Vector3 Nest => young != null && young.Length > 0 ? young[0].transform.position : W.den; float tookAt = -9; readonly Queue<(string text, float secs)> reel = new Queue<(string, float)>(); float epi; Vector3 epiFrom;

        void Traited()
        {
            P.leg = Has(Trait.Legs) ? 1.17f : 1; P.breath = Has(Trait.Breath) ? .55f : 1; P.quiet = Has(Trait.Feet) ? .62f : 1; P.grip = Has(Trait.Grip); Daylight.I.nightEyes = Has(Trait.Eyes) ? 1 : 0; ShowYoung();
        }
        void ShowYoung() { if (young == null) return; for (int i = 0; i < young.Length; i++) { bool on = i < D.young && !Epilogue; if (young[i].gameObject.activeSelf != on) young[i].gameObject.SetActive(on); if (nestLight) nestLight.enabled = D.young > 0 && !Epilogue; young[i].Size(.52f + .28f * Mathf.Clamp01(D.fed / (float)GrownAt)); } }

        /// <summary>A new day: the family has eaten, the young have grown, the season moves on.</summary>
        void Morning(bool slept)
        {
            D.day = D.morning = Daylight.I.day; int want = Tonight(D.day - 1), eaten = Mathf.Min(D.stored, want); D.stored -= eaten; float k = want == 0 ? 1 : eaten / (float)want; if (slept) D.food = Mathf.Lerp(.08f, .75f, k); D.health = Mathf.Clamp(D.health + Mathf.Lerp(-.35f, .5f, k), .15f, 1); D.best = Mathf.Max(D.best, D.day); D.fedToday = 0; warnedDusk = false; giantT = 40; rainT = D.day % 2 == 0 ? 60 : 400; rainWant = 0;
            string left = D.stored == 0 ? "Nothing is" : D.stored + (D.stored == 1 ? " is" : " are"), s = k >= 1 ? $"The family ate {eaten} in the night. {left} left in the store." : eaten > 0 ? $"The family ate all {eaten}, and it was not enough. You wake hungry." : "The store was empty. The night was long and cold."; string head = $"DAY {D.day}\n";
            if (D.young > 0 && D.fed >= GrownAt) { D.young = 0; D.fed = 0; D.generation++; s += "\nThe young have grown up. You carry on as one of them."; MakeOffer(); }
            if (D.young == 0 && D.day <= LastDay - 1) { D.young = Litter; D.fed = 0; s += D.generation == 1 ? $"\nThree young were born in the night. Bring them food: fruit and insects are best." : "\nAnd there is a new litter in the nest."; }
            if (DayIn == 1) { head = $"{Now.ToString().ToUpper()}, DAY {D.day}\n"; s += "\n" + (Now == Season.Autumn ? $"Seeds and cones fall everywhere. Winter comes in two days, and it will take {WinterNeeds} from the store. If you have that much, you can sleep through to spring." : Now == Season.Winter ? "Almost nothing grows now, and the cold makes you hungry. " + (D.stored >= UntilSpring ? "The store is big enough: you can sleep until spring." : $"The family needs {UntilSpring} to reach spring, and the store has {D.stored}.") + "" : "Insects are back. The family is digging a burrow under the old log. Carry seeds from the store there and bury them. They are safe there from thieves, and from worse."); }
            else if (D.day == LastDay) s += "\nIt is a bright, warm morning.";
            NoteT = 0; Words.Clear(); Card = head + s; cardT = DayIn == 1 || Offer != null ? 9 : 6.5f; Grow(); Pile(); ShowYoung(); Save(); raptor.Restart(); if (thief.Here) thief.Gone();
        }
        void MakeOffer() { var l = new List<Trait>(); for (int i = 0; i < Traits.Length; i++) if (!Has((Trait)i)) l.Add((Trait)i); var r = new System.Random(D.generation * 131 + D.line * 17 + D.gathered); while (l.Count > 3) l.RemoveAt(r.Next(l.Count)); Offer = l.Count > 0 ? l.ToArray() : null; OfferAt = 0; D.offer = Offer != null; }
        void Choose3() { P.Locked = true; Prompt = null; int d = Pad.Pick + Pad.Flick; if (d != 0) { OfferAt = (OfferAt + (d > 0 ? 1 : -1) + Offer.Length) % Offer.Length; Sfx.Play("pickup", .4f); } if (Pad.Use || Pad.Jump) { D.traits |= 1 << (int)Offer[OfferAt]; Say($"{Traits[(int)Offer[OfferAt]].name}: from now on in every generation."); Offer = null; D.offer = false; P.Locked = false; Sfx.Play("grown", .8f); Traited(); Save(); } }

        /// <summary>Things to do with what is in the cheeks: feed the young, bury, fetch from the store. True when it has put up a prompt of its own.</summary>
        bool Family(ref bool use, bool eat, string x)
        {
            if (Safe && D.young > 0 && Mouth.Count > 0 && (P.transform.position - Nest).magnitude < 3.6f && !impact.Running)
            {
                if (D.fed >= GrownAt) { Prompt = "They have had enough to grow up. Sleep, and see"; return false; } if (D.fedToday >= FeedADay) { Prompt = "The young are full for today"; return false; }
                var k = Mouth[Next]; bool soft = !Keeps[(int)k]; Prompt = $"{x}  Feed the young the {Names[(int)k].ToLower()}" + (soft ? "" : " (hard to chew, counts half)"); if (use) { use = false; Mouth.RemoveAt(Next); int v = soft ? 2 : 1; D.fed += v; D.fedToday += v; Sfx.Play("pup", .8f); Sfx.Play("eat", .4f, .3f); ShowYoung(); Say(D.fed >= GrownAt ? "The young are strong. They will be grown by morning." : $"The young have had {D.fed} of the {GrownAt} they need to grow up."); Save(); } return true;
            }
            if (Burrow && W.InLog(P.transform.position))
            {
                int keep = Mouth.FindAll(q => Keeps[(int)q]).Count; if (keep > 0) { Prompt = $"{x}  Bury {Count(keep)} in the burrow"; if (use) { use = false; Mouth.RemoveAll(q => Keeps[(int)q]); D.buried += keep; Sfx.Play("store", .8f); Say($"{D.buried} buried in the burrow."); Save(); } return true; }
                if (impact.Running && impact.T > 25) { Prompt = $"{Pad.N("Y", "Q")}  Close the hole and stay below, with {D.buried} buried"; if (eat) impact.Below(); return true; }
            }
            if (Safe && Burrow && D.stored > 0 && Mouth.FindAll(q => Keeps[(int)q]).Count == 0 && Mouth.Count < Cheeks && (impact.Running || (P.transform.position - (W.den + new Vector3(3.3f, 0, 2.6f))).magnitude < 3.2f)) { Prompt = $"{x}  Fill your cheeks from the store, for the burrow"; if (use) { use = false; int n = Mathf.Min(Cheeks - Mouth.Count, D.stored); for (int i = 0; i < n; i++) Mouth.Add(i % 3 == 2 ? Food.Cone : Food.GinkgoSeed); D.stored -= n; tookAt = Time.time; Pile(); Sfx.Play("pickup", .8f); } return true; }
            return false;
        }

        // ---------------------------------------------------------------- the end of the chapter
        public void Finish(bool below)
        {
            P.Locked = true; Epilogue = true; Mouth.Clear(); int eaters = 2 + Litter, live = Mathf.Clamp(1 + D.buried / 4, 1, eaters + 2); D.survivors = live; D.ended = true; ShowYoung();
            void R(string s, float t) => reel.Enqueue((s, t)); reel.Clear();
            R("For hours the sky glowed like an oven.\nIn the wet earth under the log it stayed cool.", 6.5f); R("Then came the dark.\nSoot and dust hid the sun. For months nothing grew.", 6.5f);
            R(D.buried == 0 ? "There was nothing in the burrow to eat.\nOne of you lived, on roots and grubs." : live < 4 ? $"The {D.buried} seeds in the burrow were not enough for everyone.\n{live} of the family lived." : $"The {D.buried} seeds in the burrow lasted through it.\n{live} of the family lived.", 7); R("One day there was light at the end of the hole.", 5);
        }
        bool Reel(float dt)
        {
            if (Epilogue && epi == 0) { Black = Mathf.MoveTowards(Black, 1, dt * 1.5f); if ((cardT = Words.Reel(Card, cardT, dt)) < 0 || Card == null) { if (reel.Count > 0) { var (s, t) = reel.Dequeue(); Card = s; cardT = t; } else { Card = null; Wake(); } } Sounds(dt); return true; }
            if (!Epilogue) return false; epi += dt; Black = Mathf.MoveTowards(Black, 0, dt * .3f); D.food = Mathf.Max(D.food, .3f); if (Card != null && !Summary && (cardT = Words.Hold(Card, cardT, dt, Dead)) < 0) Card = null; Prompt = null;
            float gone = (P.transform.position - epiFrom).magnitude; if (!Summary && (epi > 75 || (epi > 22 && gone > 60))) { Summary = true; P.Locked = true; Sfx.Play("grown", .8f); Card = $"END OF THE CIMOLODON CHAPTER\n \nYour family: {D.generation} {(D.generation == 1 ? "generation" : "generations")}, {D.survivors} still alive, {D.gathered} things gathered.\n{(TraitCount == 0 ? "" : "What they pass on: " + TraitList() + ".\n")} \nThe great dinosaurs were gone, and three of every four kinds of living things with them.\nAnimals like you lived on for another thirty million years.\n \n{Pad.N("A", "Space")}   Start again with a new family that keeps these traits\n{Pad.N("X", "E")}   On to the next chapter, ten million years later"; Chapters.Done("Forest"); }
            if (Summary && Pad.Use) { Save(); Chapters.Open("Canopy"); return true; } if (Summary && Pad.Jump) Again(); Sounds(dt); return true;
        }
        public string TraitList() { var l = new List<string>(); for (int i = 0; i < Traits.Length; i++) if (Has((Trait)i)) l.Add(Traits[i].name.ToLower()); return string.Join(", ", l); }
        void Wake()
        {
            impact.After(); foreach (var b in bits) if (b.g) Destroy(b.g); bits.Clear(); near = null; Daylight.I.hour = 9.5f; Daylight.I.rain = 0; rainWant = 0; epi = .01f; D.health = 1; P.Locked = false; Vector3 at = W.logA + new Vector3(-5, 12, 3); if (Physics.Raycast(at, Vector3.down, out var h, 40, ~(1 << 2), QueryTriggerInteraction.Ignore)) at = h.point; P.Place(at, new Vector3(-.5f, 0, .85f)); epiFrom = at; Card = "SPRING, THE YEAR AFTER\nThe forest is gone. The first ferns are already coming up."; cardT = 9; Black = 1;
        }
        void Again()
        {
            var old = D; D = new Data { plan = 2, traits = old.traits, line = old.line + 1, seen = true, sniffed = true, morning = 1, lives = 1 }; Epilogue = Summary = false; epi = 0; Card = $"A NEW FAMILY\nSummer again, in another tree, some years before the end.\nThey are born with the traits of the family before them: {(TraitCount == 0 ? "nothing yet" : TraitList())}."; cardT = 8; impact.Clear(); Daylight.I.day = 1; Daylight.I.hour = 7.1f; raptor.gameObject.SetActive(true); snake.gameObject.SetActive(true); thief.Gone(); D.raidDay = 2; bird.Hold(90); giantT = 40; P.Locked = false; P.Place(W.den + new Vector3(-1.6f, .3f, -3.6f), new Vector3(.35f, 0, 1)); Grow(); Pile(); Traited(); Save();
        }
    }
}
