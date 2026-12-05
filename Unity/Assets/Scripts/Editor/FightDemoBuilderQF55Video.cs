using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Seven.EditorTools
{
    public static partial class FightDemoBuilder
    {
        /// <summary>QF55 3 (Dan, Steam Deck): every in-game video ships as VP8 WebM + Vorbis, which Unity decodes itself on every platform.
        /// The H.264 MP4s were decoded by Windows Media Foundation, which Proton lacks: on the Deck no vision, meadow, heaven, ad or memory
        /// clip played. Every builder still copies its .mp4 into Assets/Video; this turns it into a .webm next to it (ffmpeg, cached in
        /// Library/SevenWebmCache by the source's size + time, so a rebuild doesn't re-encode) and loads THAT clip. Picture untouched
        /// (same size / frame rate, near-lossless quality, the grey grade as made). The trailer files in Art/Promo stay MP4.</summary>
        static readonly List<string> _videoFormats = new List<string>();

        static UnityEngine.Video.VideoClip LoadVideoWebm(string mp4Asset)
        {
            if (!mp4Asset.EndsWith(".mp4")) return AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(mp4Asset);
            var src = Path.Combine(ProjectRoot, mp4Asset);
            if (!File.Exists(src)) { _videoFormats.Add($"{mp4Asset}: MISSING"); return null; }
            var webmAsset = mp4Asset.Substring(0, mp4Asset.Length - 4) + ".webm";
            var dst = Path.Combine(ProjectRoot, webmAsset);
            var fi = new FileInfo(src);
            var key = $"{Path.GetFileNameWithoutExtension(src)}_{fi.Length}_{fi.LastWriteTimeUtc.Ticks}.webm";
            var cacheDir = Path.Combine(ProjectRoot, "Library", "SevenWebmCache"); Directory.CreateDirectory(cacheDir);
            var cached = Path.Combine(cacheDir, key);
            if (!File.Exists(cached))
            {
                var ff = FindFfmpeg();
                if (ff == null) { _videoFormats.Add($"{mp4Asset}: WARNING no ffmpeg - shipped as MP4 (will not play under Proton)"); return AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(mp4Asset); }
                var tmp = cached + ".part.webm";
                var args = $"-hide_banner -loglevel error -y -i \"{src}\" -c:v libvpx -pix_fmt yuv420p -b:v 12M -crf 6 -qmin 0 -qmax 30 -deadline good -cpu-used 2 -auto-alt-ref 0 -g 60 -c:a libvorbis -q:a 5 -f webm \"{tmp}\"";
                var psi = new System.Diagnostics.ProcessStartInfo(ff, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
                using (var p = System.Diagnostics.Process.Start(psi))
                {
                    var err = p.StandardError.ReadToEnd(); p.WaitForExit();
                    if (p.ExitCode != 0 || !File.Exists(tmp)) { _videoFormats.Add($"{mp4Asset}: WARNING ffmpeg failed ({err.Trim()}) - shipped as MP4"); return AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(mp4Asset); }
                }
                File.Move(tmp, cached);
            }
            File.Copy(cached, dst, true);
            AssetDatabase.ImportAsset(webmAsset, ImportAssetOptions.ForceSynchronousImport);
            var clip = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(webmAsset);
            _videoFormats.Add(clip != null ? $"{webmAsset}: VP8 WebM {clip.width}x{clip.height} {clip.length:0.0} s, audio tracks {clip.audioTrackCount}" : $"{webmAsset}: WARNING did not import");
            Log($"VIDEO FORMAT (QF55 3): {_videoFormats[_videoFormats.Count - 1]}");
            return clip ?? AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(mp4Asset);
        }

        /// <summary>Build summary: every video a scene uses must be WebM (fails nothing by itself; the scene scan below does).</summary>
        static void QF55GlobalChecks() { CheckVideoFormats(); CheckScreeSound(); }
        /// <summary>QF55 (1, Dan): the Scree make no creature sound - no runtime code plays scree_chirp / scree_grunt or adds a ScreeVoice.</summary>
        static void CheckScreeSound()
        {
            var bad = new List<string>();
            foreach (var f in Directory.GetFiles(Path.Combine(ProjectRoot, "Assets", "Scripts", "Runtime"), "*.cs"))
            {
                if (Path.GetFileName(f) == "ScreeVoice.cs") continue;
                int n = 0; foreach (var line in File.ReadAllLines(f)) { n++; var code = line.Split(new[] { "//" }, System.StringSplitOptions.None)[0]; if (code.Contains("\"scree_chirp\"") || code.Contains("\"scree_grunt\"") || code.Contains("AddComponent<ScreeVoice>")) bad.Add(Path.GetFileName(f) + ":" + n); }
            }
            Log($"SCREE SOUND (QF55 1): runtime code playing the Scree's chirp / grunt or adding ScreeVoice: {bad.Count} (must be 0){(bad.Count > 0 ? " - " + string.Join(", ", bad) : "")}");
            if (bad.Count > 0) BuildFailures.Add("SCREE SOUND (QF55 1): " + string.Join(", ", bad));
        }
        static void CheckVideoFormats()
        {
            int mp4 = 0, webm = 0; var bad = new List<string>();
            var started = System.Diagnostics.Process.GetCurrentProcess().StartTime;
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
            {
                var scene = AssetDatabase.GUIDToAssetPath(guid);
                if (File.GetLastWriteTime(Path.Combine(ProjectRoot, scene)) < started) continue;   // only the scenes this build wrote
                foreach (var dep in AssetDatabase.GetDependencies(scene, true))
                {
                    if (dep.EndsWith(".mp4") || dep.EndsWith(".mov")) { mp4++; if (!bad.Contains(dep)) bad.Add(dep); }
                    else if (dep.EndsWith(".webm")) webm++;
                }
            }
            Log($"VIDEO FORMAT (QF55 3): scenes reference {webm} WebM clips, {mp4} MP4/MOV {(bad.Count > 0 ? "- FAIL: " + string.Join(", ", bad) : "(must be 0)")}");
            if (bad.Count > 0) BuildFailures.Add("VIDEO FORMAT (QF55 3): a scene still uses an MP4 video (Proton can't decode it): " + string.Join(", ", bad));
        }
    }
}
