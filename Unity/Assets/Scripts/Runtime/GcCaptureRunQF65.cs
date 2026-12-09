using System.Collections;
using System.Linq;
using UnityEngine;

namespace Seven
{
    /// <summary>QF65 check run (-gcqf65): the young Cetacean's cockpit view from inside its tank, then Viper's boss beat ("Do you have any idea...
    /// who you're passing?") when the player overtakes him - every racer in the field so he is in it; the player's bot drives the race, and if
    /// it has not passed him in 70 s the beat is started by the test hook (logged as forced).</summary>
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
            // Viper's beat: the player passing him (natural), else forced after 70 s
            var viper = Game.Racers.FirstOrDefault(r => r.Stats != null && r.Stats.Racer == "Viper");
            float t0 = Time.time; bool forced = false;
            while (!GcBossBeat.Active && GcBossBeat.Played == 0 && Time.time - t0 < 70f && !Game.Over) yield return null;
            if (!GcBossBeat.Active && GcBossBeat.Played == 0 && viper != null) { forced = true; GcVoice.TestBossBeat(viper, h); }
            if (GcBossBeat.Active)
            {
                float u0 = Time.unscaledTime; while (Time.unscaledTime - u0 < 0.9f) yield return null;
                var all = cams.Concat(new[] { GcBossBeat.Cam }).ToArray();
                yield return Shot("gc_qf65_viper_boss_beat", null, "Viper's close-up over the race", all);   // (his close-up is in its own window: the gate's subject test looks through the player's lens) shots++;
                Log($"GC BOSS BEAT TEST (QF65): {(forced ? "forced by the test hook (the bot had not passed him)" : "the player passed him")}, time scale under the line {Time.timeScale:0.00}");
                while (GcBossBeat.Active) yield return null;
                yield return null;
                Log($"GC BOSS BEAT TEST (QF65): after the beat the time scale is {Time.timeScale:0.00} (must be 1)");
            }
            else Log("GC BOSS BEAT TEST (QF65): NO BEAT - Viper not in the field?");
            StopCoroutine(drive); _want[0] = default; while (Game.Results == null && !Game.Over) { Game.Over = true; yield return null; }
            yield return null; Game.Results = null; Game.Quit(); yield return null;
            GcGame.LapsOverride = 0; GcGame.FieldOverride = 0; GcSave.SetCam(0, 0);
            Log($"GC QF65 TEST: {shots} captures");
        }
    }
}
