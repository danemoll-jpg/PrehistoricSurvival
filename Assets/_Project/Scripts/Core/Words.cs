using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Prehistoric
{
    // Everything the game tells you, in every chapter. A message stays until there was time to read it, and then smaller for a while longer, unless you close it (right stick pressed, Tab).
    // A new one never wipes out one that was not read yet: that one moves down. Cards wait for a button. Everything can be read again from the pause page (Messages.cs).
    public static class Words
    {
        public sealed class Line { public string s; public float born, read, stay; public bool shut; public float Age => Time.time - born; }
        public static readonly List<Line> Log = new List<Line>(); static string held; static float since; static bool go; static int waits = -9;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Init() { SceneManager.sceneLoaded += (s, m) => { Log.Clear(); held = null; go = false; }; }
        static int Count(string s) { int n = 1; foreach (char c in s) if (c is ' ' or '\n') n++; return n; }
        /// <summary>How long it takes to read, for somebody who is also playing.</summary>
        public static float Read(string s) => 4 + Count(s) * .45f;
        static Line Keep(string s) { int i = Log.FindIndex(l => l.s == s); Line o; if (i >= 0) { o = Log[i]; Log.RemoveAt(i); } else o = new Line { s = s }; Log.Add(o); if (Log.Count > 80) Log.RemoveAt(0); return o; }
        /// <summary>t is how long the chapter itself counts it as news; short ones are warnings, they go once they are read.</summary>
        public static void Say(string s, float t) { if (string.IsNullOrEmpty(s)) return; var l = Keep(s); l.born = Time.time; l.read = Read(s); l.stay = t <= 3.6f ? l.read : Mathf.Max(30, l.read * 2); l.shut = false; }
        /// <summary>A card or a caption was on the screen: only to be read again.</summary>
        public static void Seen(string s) { if (string.IsNullOrEmpty(s) || Log.Count > 0 && Log[^1].s == s) return; var l = Keep(s); l.shut = true; }
        /// <summary>A new scene: nothing old stays on the screen.</summary>
        public static void Clear() { foreach (var l in Log) l.shut = true; }
        public static bool Showing { get { foreach (var l in Log) if (!l.shut && l.Age < l.stay) return true; return false; } }

        // ---- the buttons; asked for here directly, because while a card waits the chapter does not get them
        static bool Raw(bool south, bool west) { var g = Gamepad.current; var k = Keyboard.current; return south && (g != null && g.buttonSouth.wasPressedThisFrame || k != null && k.spaceKey.wasPressedThisFrame) || west && (g != null && g.buttonWest.wasPressedThisFrame || k != null && k.eKey.wasPressedThisFrame); }
        public static bool SShut; public static bool Shut { get { if (Pad.Scripted) { bool r = SShut; SShut = false; return r; } return Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame || Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame; } }
        /// <summary>A card is up that waits for a button: A and X belong to it.</summary>
        public static bool Waiting => Time.frameCount - waits <= 1; public static bool Waits(string s) => Waiting && held == s;
        public static bool SPress; static bool Tap() { bool r = SPress; SPress = false; return r; } static bool Pressed => Pad.Scripted ? Tap() : Raw(true, true) || Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame || Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
        static void New(string card) { if (held == card) return; held = card; since = 0; go = false; }
        /// <summary>The time left for a card: it goes when a button is pressed, not by itself. After a death the screen goes dark first. The tests do not wait.</summary>
        public static float Hold(string card, float t, float dt, bool dead) { New(card); since += dt; float n = t - dt; if (Pad.Scripted && !Patient) return n; waits = Time.frameCount; if (since > .6f && Pressed) go = true; if (go && (!dead || n < 1.5f)) { go = false; return -1; } return since > 180 ? n : Mathf.Max(n, .02f); }
        /// <summary>The cards at the end of a chapter: they go on by themselves, but never before they can be read; a button goes on at once.</summary>
        public static float Reel(string card, float t, float dt) { float n = t - dt; if (card == null || Pad.Scripted && !Patient) return n; New(card); since += dt; waits = Time.frameCount; if (since > .6f && Pressed) return -1; return since < Read(card) ? Mathf.Max(n, .02f) : n; }
        /// <summary>For the tests: cards wait there too.</summary>
        public static bool Patient;
        /// <summary>Called at the start of every frame by every chapter.</summary>
        public static void Tick(bool paused) { if (!paused && !Waiting && Showing && Shut) { Clear(); Sfx.Play("pickup", .2f); } }
    }
}
