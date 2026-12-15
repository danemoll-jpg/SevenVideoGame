using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// Round 8: the game's side of the auto-update launcher (Launcher/, SevenLauncher.exe; Docs/LAUNCHER.md).
    /// The launcher starts the game as
    ///   SevenDemo.exe -sevenLauncherReady &lt;file&gt; -sevenLauncherNonce &lt;text&gt;
    /// and waits (up to 90 s) for this script to write the nonce into the ready file once the first scene is up and has rendered.
    /// That tells the launcher the start worked; if it never arrives (or the game exits early with an error) the launcher shows
    /// "Startup did not complete" and offers Retry / Restore previous version. The launcher's own self-check adds -mute -batchmode -logFile.
    /// Started directly (no -sevenLauncherReady) nothing happens. Self-contained: installs itself, needs nothing in any scene.
    /// <see cref="Version"/> is this build's release version; the builder writes it to version.txt beside the exe and
    /// Tools/Prepare-LauncherRelease.py refuses to package a build whose version.txt differs from its --version.
    /// </summary>
    public sealed class LauncherBridge : MonoBehaviour
    {
        /// <summary>Release version of this build: 0.&lt;round&gt;.&lt;fix&gt;. Raise it every round before the final build.</summary>
        public const string Version = "1.1.0-rc37";
        /// <summary>Release build number: round * 100 + fix (0.8.0 = 800). Must rise with every published release.</summary>
        public const int Build = 2044;   // QF77: VEN_C11_07 re-voiced (QF76 = 2043) QF73b: her pocketing hand rides with a wall push (QF73 = 2039): a plain pocket, the inside that grows, the finale's crystal flow (QF72 = 2038): QF72: the pouch (a clasp, bigger on the inside), a natural tear, every memory blurred (QF71 = 2037): QF71: the tear crystal, the great tree, the satchel (QF70 = 2036): Dan's next fixes (QF69 = 2035): Dan's 28 small fixes (QF68b = 2034): no pop-up notes in a race either (QF68 = 2033): no captions in a race, the finish bar (QF67 = 2032): Viper's line a normal race line (the boss beat gone) (QF65 = 2031): the racers fixed (the Bridge Crew under their canopy, the Tunneler facing his drill, the Wormmaster in his throne), Viper's boss beat, the Cetacean's view in its tank, engine sounds, the Europa bore + the finale's work lamp (QF64 = 2030): every racer's own Meshy vehicle, the Venus flyers + VEN_C01_05-08, the Tunneler's drill rig in Europa and the finale (QF63 = 2029): the story sweep applied (lines re-voiced), crystal wording, the credits (Kyle G Anderson, the grey band, the peak-sun closing art) (QF61 = 2028): the Wormmaster's own track + the Asteroid Foundry race track + the credits' music list (QF60 = 2027): 7's top speed + honest stat bars, the announcer in every race (QF59 (3) = 2026): the Grand Circuit difficulty (QF59 = 2025): the launcher (build 2) + the in-game launcher swap (QF58 = 2024): VEN_B01_13 "Surprise." (QF57 = 2023): Panther's warmer lines (QF55 = 2022): Dan's Steam Deck playthrough (QF53 = 2021): the Grand Circuit tuning (QF51 = 2020): Dan's items after rc12 (QF50 = 2019): Dan's rc11 review, first half (QF48 = 2018): playthrough list part 7 (rc10) (QF46 = 2017): playthrough list part 6 (Europa, the mothership, Cattalus, the finale) (QF45 = 2016): playthrough list part 5 (Europa + the asteroid) (QF44 = 2015: Dan's playthrough list part 4 (QF43 = 2014: Dan's playthrough list part 3; QF42 = 2013: the race ad without a glitch + the six designed ad voices (QF41 = 2012: the Cat-a-tron commercials; QF40 = 2011: Dan's playthrough list part 1; QF39 = 2010): boss switches always take the press, Viper's three pylons (QF38 = 2009): Dan's full playthrough fixes (P3 = 2008) (QF37 = 2007, Round 22 = 2006)

        const string ReadyArg = "-sevenLauncherReady", NonceArg = "-sevenLauncherNonce";

        public static string Argument(string key)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 1; i + 1 < args.Length; i++) if (args[i] == key) return args[i + 1];
            return null;
        }

        /// <summary>True when the game was started by SevenLauncher.exe.</summary>
        public static bool FromLauncher => Argument(ReadyArg) != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartBridge()
        {
            Debug.Log($"[Launcher] 7: The Observer {Version} (build {Build}){(FromLauncher ? ", started by the launcher" : "")}");
            if (!FromLauncher) return;
            var go = new GameObject("Launcher startup handshake");
            DontDestroyOnLoad(go);
            go.AddComponent<LauncherBridge>();
        }

        IEnumerator Start()
        {
            var path = Argument(ReadyArg); var nonce = Argument(NonceArg);
            if (string.IsNullOrEmpty(nonce) || nonce.Length > 128 || string.IsNullOrEmpty(path) || !Path.IsPathRooted(path)) { Destroy(gameObject); yield break; }
            // The first scene is loaded (AfterSceneLoad); let it run a few frames and render once, so a start that crashes on its first frames is not reported as working.
            for (int i = 0; i < 5; i++) yield return null;
            if (!Application.isBatchMode) yield return new WaitForEndOfFrame();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, nonce);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                Debug.Log("[Launcher] ready signal written");
            }
            catch (Exception e) { Debug.LogWarning("[Launcher] ready signal unavailable: " + e.Message); }
            Destroy(gameObject);
        }
    }
}
