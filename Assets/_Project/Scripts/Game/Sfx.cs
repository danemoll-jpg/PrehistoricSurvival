using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Sounds by name from Resources/Sfx (made by Tools/make_audio.py). name, name_2, name_3 are variations.
    public static class Sfx
    {
        static readonly Dictionary<string, AudioClip[]> C = new Dictionary<string, AudioClip[]>(); static AudioSource two; /// <summary>For the film camera: which sound, how loud, pitch, where, how far it carries.</summary>
        public static System.Action<string, float, float, Vector3?, float> Heard; public static readonly Dictionary<string, int> Played = new Dictionary<string, int>();
        static AudioClip Get(string n) { if (!C.TryGetValue(n, out var a)) { var l = new List<AudioClip>(); foreach (var s in new[] { "", "_2", "_3" }) { var c = Resources.Load<AudioClip>("Sfx/" + n + s); if (c) l.Add(c); } C[n] = a = l.ToArray(); if (a.Length == 0) Debug.LogWarning("[Sfx] no sound: " + n); } Played.TryGetValue(n, out int k); Played[n] = k + 1; return a.Length == 0 ? null : a[Random.Range(0, a.Length)]; }
        public static void Play(string n, float vol = 1, float vary = .08f) { if (n == "grown" && vol >= .5f) Music.Swell(vol >= .75f ? 40 : 12); var c = Get(n); if (!c) return; if (!two) { var g = new GameObject("Sounds"); Object.DontDestroyOnLoad(g); two = g.AddComponent<AudioSource>(); two.mute = GameArgs.Muted; /* in tests every source is silent by itself */ } two.pitch = 1 + Random.Range(-vary, vary); two.PlayOneShot(c, vol); Heard?.Invoke(c.name, vol, two.pitch, null, 0); }
        public static void At(string n, Vector3 p, float vol, float range, float vary = .06f) { var c = Get(n); if (!c) return; var g = new GameObject("Sound " + n); g.transform.position = p; var a = g.AddComponent<AudioSource>(); a.mute = GameArgs.Muted; a.clip = c; a.volume = vol; a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = range * .06f; a.maxDistance = range; a.pitch = 1 + Random.Range(-vary, vary); a.dopplerLevel = 0; a.Play(); Heard?.Invoke(c.name, vol, a.pitch, p, range); Object.Destroy(g, c.length + .3f); }
        public static AudioSource Loop(string n, Transform at, float range = 0) { var c = Get(n); var g = new GameObject("Loop " + n); g.transform.SetParent(at, false); var a = g.AddComponent<AudioSource>(); a.mute = GameArgs.Muted; a.clip = c; a.loop = true; a.volume = 0; a.spatialBlend = range > 0 ? 1 : 0; if (range > 0) { a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = range * .05f; a.maxDistance = range; } a.dopplerLevel = 0; if (c) a.Play(); if (n == "heart") Music.Heart(a); return a; }
    }
}
