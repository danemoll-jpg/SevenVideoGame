using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace Seven
{
    /// <summary>
    /// QF55 (3, Dan: no vision played on the Steam Deck). Every in-game clip now ships as VP8 WebM + Vorbis (decoded by Unity itself on
    /// every platform; the H.264 MP4s needed Windows Media Foundation, which Proton lacks). This watcher logs, for every clip that starts
    /// playing anywhere: `VIDEO FORMAT (QF55 3) <clip>: <container>, <w>x<h>, frames advancing yes/NO` - the line to look for in a
    /// Deck's Player.log (~/.local/share/Steam/steamapps/compatdata/.../Player.log). A clip that prepares but shows no new frame within
    /// 1.5 s is logged as STALLED (the scenes' own fallbacks show that vision's own still when a clip doesn't prepare).
    /// </summary>
    public class VideoWatch : MonoBehaviour
    {
        class Seen { public VideoPlayer Vp; public float Since; public long Frame0; public bool Done; }
        readonly Dictionary<VideoPlayer, Seen> _seen = new Dictionary<VideoPlayer, Seen>();
        public static int Played, Stalled;
        float _scan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { var g = new GameObject("VideoWatch"); DontDestroyOnLoad(g); g.AddComponent<VideoWatch>(); }

        void Update()
        {
            if ((_scan -= Time.unscaledDeltaTime) <= 0f)
            {
                _scan = 0.25f;
                foreach (var vp in FindObjectsByType<VideoPlayer>(FindObjectsSortMode.None))
                    if (vp != null && vp.isPlaying && vp.clip != null && !_seen.ContainsKey(vp)) _seen[vp] = new Seen { Vp = vp, Since = Time.unscaledTime, Frame0 = vp.frame };
            }
            List<VideoPlayer> drop = null;
            foreach (var kv in _seen)
            {
                var s = kv.Value; if (s.Done) continue;
                if (s.Vp == null) { (drop ??= new List<VideoPlayer>()).Add(kv.Key); continue; }
                bool moving = s.Vp.frame > s.Frame0 + 1;
                if (moving || Time.unscaledTime - s.Since > 1.5f)
                {
                    s.Done = true; Played++; if (!moving) Stalled++;
                    var c = s.Vp.clip; string path = c.originalPath ?? c.name; string ext = System.IO.Path.GetExtension(path);
                    var line = $"VIDEO FORMAT (QF55 3) {c.name}: {(string.IsNullOrEmpty(ext) ? "?" : ext.TrimStart('.').ToUpperInvariant())}, {c.width}x{c.height}, {c.length:0.0} s - frames advancing {(moving ? "yes" : "NO (STALLED)")}";
                    Debug.Log("[Seven] " + line); ChapterCapture.I?.Log(line);
                }
            }
            if (drop != null) foreach (var d in drop) _seen.Remove(d);
        }
        public static string Summary() => $"VIDEO FORMAT (QF55 3): {Played} clips played, stalled {Stalled} (must be 0)";
    }
}
