using System.Collections;
using System.Linq;
using UnityEngine;

namespace Seven
{
    /// <summary>QF65 check run (-gcqf65): the young Cetacean's cockpit view from inside its tank, then (QF67) Viper's "Do you have any idea...
    /// who you're passing?" as a normal race line when the player overtakes him - every racer in the field so he is in it.</summary>
    public partial class GcCaptureRun
    {
        IEnumerator QF65Run()
        {
            MakePads(); int shots = 0;
            GcGame.FieldOverride = 13; GcSave.SetCam(0, 2);
            GcPads.Device[0] = _pads[0]; GcPads.Device[1] = null; _bots[0] = GcAI.Human(650);
            var drive = StartCoroutine(DriveHumans());
            GcGame.LapsOverride = 3; GcGame.NextMode = GcGame.Mode.Race; GcGame.NextTrack = "mars"; GcGame.NextRacers = new[] { 11 }; GcGame.NextPads = new[] { 0 }; Game.Results = null;
            StartCoroutine(Game.RaceRun());
            while (!Game.Running) yield return null;
            var cams = Game.Cams.Select(c => c.GetComponent<Camera>()).ToArray();
            yield return GameWait(4f);
            var h = Game.Humans[0];
            yield return Shot("gc_qf65_cetacean_cockpit_in_its_tank", null, "the race through the aquarium's glass", cams); shots++;
            var sw = h.Visual != null ? h.Visual.GetComponentInChildren<GcTankSwimmer>() : null;
            Log($"GC CETACEAN VIEW (QF65): the cockpit lens {(sw != null ? $"inside its tank, {Vector3.Distance(cams[0].transform.position, sw.transform.position):0.00} m from its body centre" : "NO SWIMMER FOUND")}");
            // QF67: Viper's line - a normal race line the first time the player overtakes him (no slow-down, no close-up)
            float t0 = Time.time; int lines0 = GcVoice.FirstPlayed;
            while (GcVoice.FirstPlayed == lines0 && Game.Results == null && !Game.Over) yield return null;   // the whole race (3 laps)
            bool natural = GcVoice.FirstPlayed > lines0, forced = false;
            var viper = Game.Racers.FirstOrDefault(r => r.Stats != null && r.Stats.Racer == "Viper");
            if (!natural && viper != null)
            {
                // the player never passed him: the same call the overtake makes (GcVoice.Tick), once the voice is free
                float w0 = Time.unscaledTime; while (!(forced = GcVoice.Say(viper, "passed", false, true)) && Time.unscaledTime - w0 < 15f) yield return null;
            }
            Log($"GC VIPER LINE (QF67): {(natural ? "played the first time the player passed him" : forced ? "the player never passed him - played by the test hook (the overtake's own call)" : "NOT PLAYED")}, time scale {Time.timeScale:0.00} (must be 1), boss beat gone");
            StopCoroutine(drive); _want[0] = default; while (Game.Results == null && !Game.Over) { Game.Over = true; yield return null; }
            yield return null; Game.Results = null; Game.Quit(); yield return null;
            GcGame.LapsOverride = 0; GcGame.FieldOverride = 0; GcSave.SetCam(0, 0);
            Log($"GC QF65 TEST: {shots} captures");
        }
    }
}
