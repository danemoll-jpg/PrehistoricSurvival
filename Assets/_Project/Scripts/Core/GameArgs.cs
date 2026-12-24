using System;
using UnityEngine;

namespace Prehistoric
{
    //  -mute          no sound at all, from the first frame (every test run)
    //  -psCheck <dir> the scripted check (Check.cs): plays through, takes pictures, writes report.txt, quits
    //  -low           the lighter picture (used by itself on the Steam Deck)
    public static class GameArgs
    {
        static string[] A => Environment.GetCommandLineArgs();
        public static bool Has(string f) => Array.IndexOf(A, f) >= 0;
        public static string Value(string f) { var a = A; int i = Array.IndexOf(a, f); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        public static bool Muted { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Init() { Muted = Has("-mute"); if (Muted) AudioListener.volume = 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Again() { if (Muted) AudioListener.volume = 0; }
        public static float Volume(float v) => Muted ? 0 : v;
    }
}
