using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF59 (Dan, 2026-12-05): the game puts a newer launcher in place itself, while the old launcher is still running (it waits for the
    /// game). Every game release carries the newest launcher (versions/&lt;build&gt;/Launcher/SevenLauncher.exe + launcher.json {"build":N}).
    /// Before QF59 only the launcher replaced itself, on its next start, by starting the new exe and exiting - and on the Steam Deck Steam
    /// ends the session when the process it started exits. Here, started by the launcher (-sevenLauncherBuild = the running launcher's
    /// build; launcher build 1 doesn't pass it), when the shipped launcher's build is higher and its SHA-256 matches a signed manifest entry the
    /// launcher recorded in state.json, the main folder's SevenLauncher.exe is renamed to .old (a running exe may be renamed) and the new one
    /// copied in its place. The next start runs the new launcher directly (it removes the .old). Never downgrades (Restore previous version
    /// starts an older game with an older launcher inside). Never blocks: a background thread, errors logged; if it can't, the launcher's own
    /// self-update still does it on the next start.
    /// </summary>
    public static class LauncherSwap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Run()
        {
            if (!LauncherBridge.FromLauncher) return;
            string exeDir = Path.GetDirectoryName(Application.dataPath);
            int running = 1; int.TryParse(LauncherBridge.Argument("-sevenLauncherBuild") ?? "1", out running);
            var t = new System.Threading.Thread(() => Swap(exeDir, running)) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal };
            t.Start();
        }

        /// <summary>Returns 1 = swapped, 0 = nothing to do, -1 = not an install / refused / failed (logged).</summary>
        public static int Swap(string exeDir, int runningBuild)
        {
            try
            {
                var ver = Directory.GetParent(exeDir); var root = ver?.Parent;
                if (ver == null || root == null || ver.Name != "versions") return -1;
                string dst = Path.Combine(root.FullName, "SevenLauncher.exe"), src = Path.Combine(exeDir, "Launcher", "SevenLauncher.exe");
                string info = Path.Combine(exeDir, "Launcher", "launcher.json"), state = Path.Combine(root.FullName, "state.json");
                if (!File.Exists(dst) || !File.Exists(src) || !File.Exists(info) || !File.Exists(state)) return -1;
                var m = Regex.Match(File.ReadAllText(info), "\"build\"\\s*:\\s*(\\d+)");
                int shipped = m.Success ? int.Parse(m.Groups[1].Value) : 0;
                if (shipped <= runningBuild) return 0;
                string have = Sha(src);
                if (Sha(dst) == have) return 0;
                // The launcher wrote state.json from manifests whose signatures it checked: the new exe must be one of their entries.
                bool signed = false;
                foreach (Match e in Regex.Matches(File.ReadAllText(state), "\"path\"\\s*:\\s*\"Launcher/SevenLauncher\\.exe\"\\s*,\\s*\"sha256\"\\s*:\\s*\"([0-9a-fA-F]{64})\""))
                    if (e.Groups[1].Value.ToLowerInvariant() == have) signed = true;
                if (!signed) { Debug.LogWarning("[Seven] LAUNCHER SWAP (QF59): the shipped launcher is not in the signed manifest; left to the launcher"); return -1; }
                string old = dst + ".old", tmp = dst + ".new";
                if (File.Exists(tmp)) File.Delete(tmp);
                File.Copy(src, tmp);
                if (Sha(tmp) != have) { File.Delete(tmp); return -1; }
                if (File.Exists(old)) File.Delete(old);
                File.Move(dst, old);
                try { File.Move(tmp, dst); }
                catch { File.Move(old, dst); throw; }
                Debug.Log($"[Seven] LAUNCHER SWAP (QF59): launcher {runningBuild} -> {shipped} in {root.FullName} (takes over on the next start)");
                try { File.AppendAllText(Path.Combine(root.FullName, "recovery.log"), $"{System.Environment.TickCount} The game swapped in launcher build {shipped} (was {runningBuild}); it runs from the next start\n"); } catch { }
                return 1;
            }
            catch (System.Exception e) { Debug.LogWarning("[Seven] LAUNCHER SWAP (QF59): " + e.Message); return -1; }
        }

        static string Sha(string path)
        {
            using (var h = System.Security.Cryptography.SHA256.Create()) using (var s = File.OpenRead(path))
            {
                var b = h.ComputeHash(s); var sb = new System.Text.StringBuilder(64);
                foreach (var x in b) sb.Append(x.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
