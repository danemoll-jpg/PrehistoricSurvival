using System.Collections;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // When the sound output changes while playing (headphones in, a screen off), Unity starts its sound afresh: every loop has stopped and the volume may be back at full.
    // This starts the loops again, and keeps a muted run muted: the volume every frame, and a filter behind the listener that lets nothing through.
    public sealed class SoundGuard : MonoBehaviour
    {
        AudioListener ear; int changes;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Make() { var g = new GameObject("Sound guard"); DontDestroyOnLoad(g); g.AddComponent<SoundGuard>(); }
        void OnEnable() => AudioSettings.OnAudioConfigurationChanged += Changed; void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= Changed;
        void Start() { if (GameArgs.Has("-psCheck") && GameArgs.Has("-soundReset")) StartCoroutine(Test()); }
        void Changed(bool device)
        {
            float was = AudioListener.volume; if (GameArgs.Muted) AudioListener.volume = 0; int n = 0, all = 0; foreach (var a in FindObjectsByType<AudioSource>()) if (a.loop && a.clip) { all++; if (!a.isPlaying && a.isActiveAndEnabled) { a.Play(); n++; } }
            changes++; Debug.Log($"[Sound] output changed (device {device}), volume was {was}, {n} of {all} loops started again");
        }
        void LateUpdate()
        {
            if (!GameArgs.Muted) return; if (AudioListener.volume != 0) AudioListener.volume = 0; if (ear && ear.isActiveAndEnabled) return; ear = FindAnyObjectByType<AudioListener>(); if (ear && !ear.GetComponent<Silence>()) ear.gameObject.AddComponent<Silence>();
        }
        IEnumerator Test()
        {
            yield return new WaitForSecondsRealtime(9); string S() { var l = FindObjectsByType<AudioSource>().Where(a => a.loop && a.clip).ToArray(); return $"{l.Count(a => a.isPlaying)} of {l.Length} loops play, volume {AudioListener.volume}, silencer {(ear && ear.GetComponent<Silence>() ? "on" : "missing")}"; }
            Debug.Log("[Sound] before: " + S()); if (!ear || !ear.GetComponent<Silence>()) yield break; for (int i = 0; i < 2; i++) { AudioSettings.Reset(AudioSettings.GetConfiguration()); Debug.Log("[Sound] right after: " + S()); yield return new WaitForSecondsRealtime(2); Debug.Log($"[Sound] later: {S()}, changes {changes}"); }
        }
    }
}
