using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF48 (21) - Dan: the Cat-a-tron's ads and the city's meows were heard during the vision and the meadow. One switch: it is on from
    /// the touch that starts any chapter's vision until she is back, while any full-screen film or still is up, and for anything that
    /// asks (<see cref="Begin"/> / <see cref="End"/>). While it is on, everything that belongs to the WORLD is silent - every sound that
    /// has a place in it, and every loop that was already playing - whoever made it; only the voices, the music, the film's own track
    /// and the vision's own (placeless, newly started) sounds play. The ads and the cats' voices also pause themselves, so the ads go on
    /// where they were. Check runs log "QUIET (QF48 21)": any world sound still heard while it is on (must be none).
    /// It also keeps the ambience under dialogue (QF48 9: <see cref="AmbienceDuck"/>).
    /// </summary>
    [DefaultExecutionOrder(5000)]
    public class QuietTime : MonoBehaviour
    {
        static readonly HashSet<string> _asked = new HashSet<string>();
        static bool _vision; static QuietTime _i;
        public static void Begin(string why) { _asked.Add(why); if (_i != null) _i.Scan(); }
        public static void End(string why) { _asked.Remove(why); }
        /// <summary>VisionTouch: the touch has begun / she is back.</summary>
        public static void Vision(bool on) { _vision = on; if (on && _i != null) _i.Scan(); }
        public static bool On => _vision || _asked.Count > 0 || ChapterUI.Live != null && ChapterUI.Live.VideoAlpha > 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_i != null) return;
            var g = new GameObject("QuietTime"); DontDestroyOnLoad(g); _i = g.AddComponent<QuietTime>();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { _vision = false; _asked.Clear(); };     // never left on by a scene that was left half-way
            if (DemoBoot.CaptureDir != null) QF48Watch.Extra.Add(Summary);
        }

        readonly List<AudioSource> _muted = new List<AudioSource>(); readonly HashSet<AudioSource> _before = new HashSet<AudioSource>();
        bool _was; float _next, _since;
        public static int Times, Silenced, Leaks; static readonly HashSet<string> _names = new HashSet<string>(); static readonly List<string> _leaks = new List<string>();

        static bool Keeps(AudioSource s)
        {
            string n = s.name;
            if (n.StartsWith("Voice_") || n.StartsWith("Reaction") || n.StartsWith("MeadowReaction") || n.StartsWith("Music") || n.Contains("vision") || n.Contains("heaven") || n.Contains("meadow") || n.Contains("menu")) return true;
            return s.GetComponentInParent<MusicSystem>() != null || s.GetComponentInParent<UnityEngine.Video.VideoPlayer>() != null && s.GetComponentInParent<CatatronScreen>() == null;
        }
        static bool World(AudioSource s, HashSet<AudioSource> before) => !Keeps(s) && (s.spatialBlend > 0.5f || s.loop && before.Contains(s));

        void Scan()
        {
            foreach (var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (s == null || s.mute || !s.isPlaying || !World(s, _before)) continue;
                // a sound that had already been audible for a while with the quiet on (something got round the switch)
                if (Time.unscaledTime - _since > 0.5f && s.time > 0.45f && s.volume > 0.01f && s.loop) { Leaks++; if (_leaks.Count < 10) _leaks.Add(s.name); }
                s.mute = true; _muted.Add(s); Silenced++; if (_names.Count < 24) _names.Add(s.name.Replace("Sfx_", ""));
            }
        }
        void Update()
        {
            bool on = On;
            if (on && !_was)
            {
                _since = Time.unscaledTime; Times++; _before.Clear();
                foreach (var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (s.isPlaying && s.loop) _before.Add(s);
                Scan(); _next = 0f;
            }
            else if (on && Time.unscaledTime > _next) { _next = Time.unscaledTime + 0.1f; Scan(); }
            else if (!on && _was) { foreach (var s in _muted) if (s != null) s.mute = false; _muted.Clear(); _before.Clear(); }
            _was = on;
            AmbienceDuck.Level = Mathf.MoveTowards(AmbienceDuck.Level, DialoguePlayer.AnyBusy ? 0.4f : 1f, Time.unscaledDeltaTime * 1.6f);
        }
        static string Summary() => Times == 0 ? null : $"QUIET (QF48 21): on {Times}x (visions, films, the meadow); world sounds silenced {Silenced} ({string.Join(", ", _names)}); still heard while it was on: {Leaks}{(_leaks.Count > 0 ? " (" + string.Join(", ", _leaks) + ")" : "")} - {(Leaks == 0 ? "PASS" : "FAIL")}";
    }
}
