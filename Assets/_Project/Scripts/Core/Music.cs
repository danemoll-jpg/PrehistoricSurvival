using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Prehistoric
{
    // The songs: one for the first page and one for each era, from Resources/Music. Any of them may be missing; then that place simply has no music.
    // Soft while you play, almost gone when something hunts you, louder at big moments. The volume is set on the pause page and the first page (up and down) and kept on this PC.
    public sealed class Music : Paint
    {
        static Music me; readonly AudioSource[] src = new AudioSource[2]; int on; string now; static float swell; static AudioSource heart; float level, shown; static readonly Dictionary<string, string> Song = new Dictionary<string, string> { { "Title", "m_title" }, { "Glide", "m_treetops" }, { "Mega", "m_back_to_the_sea" }, { "Cell", "m_first_life" }, { "River", "m_out_of_the_water" }, { "Burrow", "m_burrow" }, { "Swamp", "m_out_of_the_water" }, { "Owl", "m_treetops" }, { "Forest", "m_dinosaurs" }, { "Rex", "m_dinosaurs" }, { "Canopy", "m_treetops" }, { "Stream", "m_back_to_the_sea" }, { "Estuary", "m_back_to_the_sea" }, { "Sea", "m_back_to_the_sea" }, { "Giant", "m_back_to_the_sea" }, { "Valley", "m_early_humans" }, { "Cat", "m_early_humans" }, { "Ape", "m_treetops" }, { "Lake", "m_early_humans" }, { "Ice", "m_early_humans" }, { "Mammoth", "m_early_humans" }, { "Lion", "m_early_humans" }, { "Gorgon", "m_burrow" }, { "Dawn", "m_first_life" } };
        public static string Now => me ? me.now : null; public static bool Playing => me && me.src[me.on].isPlaying; public static float Level => me ? me.src[me.on].volume : 0; const string Key = "MusicVolume"; static int vol = -1; /// <summary>0..10, as set by the player.</summary>
        public static int Volume { get => vol >= 0 ? vol : vol = Mathf.Clamp(PlayerPrefs.GetInt(Key, 7), 0, 10); set { vol = Mathf.Clamp(value, 0, 10); if (!GameArgs.Has("-psCheck")) { PlayerPrefs.SetInt(Key, vol); PlayerPrefs.Save(); } } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Open() { if (me) return; var g = new GameObject("Music"); DontDestroyOnLoad(g); me = g.AddComponent<Music>(); SceneManager.sceneLoaded += (s, m) => { heart = null; me.Change(s.name); }; me.Change(SceneManager.GetActiveScene().name); }
        /// <summary>A big moment: the song comes forward for a while.</summary>
        public static void Swell(float secs) => swell = Mathf.Max(swell, secs); /// <summary>The heartbeat of the chapter: while it is loud, the music makes room.</summary>
        public static void Heart(AudioSource a) => heart = a;
        protected override void Awake() { base.Awake(); for (int i = 0; i < 2; i++) { var a = src[i] = gameObject.AddComponent<AudioSource>(); a.loop = true; a.mute = GameArgs.Muted; a.volume = 0; a.spatialBlend = 0; a.priority = 0; a.ignoreListenerPause = true; } }
        void Change(string scene)
        { swell = 0; string s = Song.TryGetValue(scene, out var x) ? x : null; if (s == now) return; Report(); now = s; was = Time.realtimeSinceStartup; low = 9; high = 0; var c = s == null || GameArgs.Has("-noSongs") ? null : Resources.Load<AudioClip>("Music/" + s); on = 1 - on; src[on].Stop(); src[on].clip = c; src[on].volume = 0; level = 0; if (c) src[on].Play(); }
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); swell -= dt; bool page = now == "m_title", still = Time.timeScale == 0; float want = page ? 1 : still ? .5f : swell > 0 ? .8f : .42f; if (heart && !page && !still) want *= 1 - .85f * Mathf.Clamp01(heart.volume * 1.6f); level = Mathf.MoveTowards(level, want, dt * (want < level ? .5f : .16f)); float v = Volume / 10f; src[on].volume = level * Mathf.Pow(v, 1.5f); var o = src[1 - on]; if (o.isPlaying && (o.volume = Mathf.MoveTowards(o.volume, 0, dt * .5f)) <= 0) o.Stop();
            if (Time.realtimeSinceStartup - was > 8 && src[on].clip) { low = Mathf.Min(low, level); high = Mathf.Max(high, level); }
            shown -= dt; if (!still && !page || Guide.Up) return; int d = page ? Pad.Bump : Pad.Level; if (d == 0) return; Volume += d; shown = 3; Sfx.Play("pickup", .3f);
        }
        /// <summary>For the tests, which are silent: which song played, for how long, how soft and how loud (0..1, before the player's own volume).</summary>
        void Report() { if (now != null && GameArgs.Has("-psCheck")) Debug.Log($"[Music] {now}: {(src[on].clip ? $"{src[on].clip.length:0} s long, {(src[on].isPlaying ? "playing" : "STOPPED")} at {src[on].time:0} s, level {low:0.00} to {high:0.00}" : "missing")}, on for {Time.realtimeSinceStartup - was:0} s"); } float was, low = 9, high; void OnApplicationQuit() => Report();
        void OnGUI()
        {
            GUI.depth = -5; /* always, or the first page is drawn over it */ if (Off || Guide.Up || Event.current.type != EventType.Repaint || !(Time.timeScale == 0 || now == "m_title")) return; float W = Begin(); bool page = now == "m_title"; float x = page ? W - 330 : W / 2 - 150, y = page ? 26 : 1008; var c = shown > 0 ? new Color(1, .86f, .5f) : new Color(.8f, .77f, .68f); small.alignment = TextAnchor.MiddleLeft; Text(new Rect(x - 5, y, 90, 34), "Music", small, c); for (int i = 0; i < 10; i++) Box(new Rect(x + 78 + i * 14, y + 8, 9, 18), i < Volume ? c : new Color(0, 0, 0, .5f)); Text(new Rect(x + 226, y, 200, 34), page ? Pad.N("LB  RB", "-  +") : Pad.N("D-pad", "Up, down"), small, new Color(.8f, .77f, .68f, .8f));
        }
            }
}
