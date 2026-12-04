using System.IO;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF53 (11) / CLAUDE.md "Install artwork": the game build carries an Artwork folder (Seven-Cover, the Steam grid / hero / logo images,
    /// the icon, ARTWORK.txt). Started by the launcher (it runs versions/&lt;build&gt;/SevenDemo.exe), the game copies any of them that are
    /// missing or changed into the main Seven folder beside SevenLauncher.exe - so every installed copy has them after its next update,
    /// for Steam. Started any other way (a check run, the build folder) nothing happens. Never blocks: a background thread, errors logged.
    /// </summary>
    public static class InstallArtwork
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Run()
        {
            if (!LauncherBridge.FromLauncher) return;
            string exeDir = Path.GetDirectoryName(Application.dataPath);
            var t = new System.Threading.Thread(() => Copy(exeDir)) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal };
            t.Start();
        }
        /// <summary>exeDir = versions/&lt;build&gt;; the main folder = two up, when it holds SevenLauncher.exe. Returns files copied (-1 = not an install).</summary>
        public static int Copy(string exeDir)
        {
            try
            {
                var src = Path.Combine(exeDir, "Artwork"); var ver = Directory.GetParent(exeDir); var root = ver?.Parent;
                if (!Directory.Exists(src) || ver == null || root == null || ver.Name != "versions" || !File.Exists(Path.Combine(root.FullName, "SevenLauncher.exe"))) return -1;
                int n = 0;
                foreach (var f in Directory.GetFiles(src))
                {
                    var to = Path.Combine(root.FullName, Path.GetFileName(f));
                    if (File.Exists(to) && Same(f, to)) continue;
                    File.Copy(f, to, true); n++;
                }
                Debug.Log($"[Seven] INSTALL ARTWORK (QF53 11): {n} file(s) copied into {root.FullName}");
                return n;
            }
            catch (System.Exception e) { Debug.LogWarning("[Seven] INSTALL ARTWORK (QF53 11): " + e.Message); return -1; }
        }
        static bool Same(string a, string b)
        {
            var fa = new FileInfo(a); var fb = new FileInfo(b); if (fa.Length != fb.Length) return false;
            using (var h = System.Security.Cryptography.SHA256.Create())
            using (var sa = File.OpenRead(a)) using (var sb = File.OpenRead(b))
                return System.Convert.ToBase64String(h.ComputeHash(sa)) == System.Convert.ToBase64String(h.ComputeHash(sb));
        }
    }
}
