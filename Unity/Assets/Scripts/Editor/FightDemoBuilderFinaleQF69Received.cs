using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Seven.EditorTools
{
    public static partial class FightDemoBuilder
    {
        static readonly string[] ReceivedNames = { "rec_1_venus", "rec_2_mars", "rec_3_europa", "rec_4_asteroid", "rec_5_mothership", "rec_6_cattalus", "rec_7_cattalus_meadow" };

        /// <summary>QF69 (28): FIN_12's moving "Received" shots (Art/Video/received/rec_*.mp4, recorded from the chapter scenes by
        /// Tools/Run-ReceivedCaptures.ps1 + Tools/Video/encode_received.py) -> Assets/Video/received/ -> VP8 WebM (LoadVideoWebm). Any that
        /// are missing fall back to the still at runtime.</summary>
        static UnityEngine.Video.VideoClip[] ReceivedClipsIn()
        {
            var src = Path.Combine(RepoRoot, "Art", "Video", "received"); var list = new List<UnityEngine.Video.VideoClip>(); var missing = new List<string>();
            var dir = Path.Combine(ProjectRoot, "Assets/Video/received");
            foreach (var n in ReceivedNames)
            {
                var f = Path.Combine(src, n + ".mp4");
                if (!File.Exists(f)) { missing.Add(n); continue; }
                Directory.CreateDirectory(dir);
                File.Copy(f, Path.Combine(dir, n + ".mp4"), true); AssetDatabase.ImportAsset("Assets/Video/received/" + n + ".mp4", ImportAssetOptions.ForceSynchronousImport);
                var c = LoadVideoWebm("Assets/Video/received/" + n + ".mp4"); if (c != null) list.Add(c); else missing.Add(n);
            }
            Log($"RECEIVED CLIPS (QF69 28): {list.Count} of 7 moving shots in ({string.Join(", ", list.Select(c => $"{c.name} {c.length:0.0} s"))})" +
                (missing.Count > 0 ? $" - missing {string.Join(", ", missing)}: the still plays for those" : ""));
            return list.ToArray();
        }
    }
}
