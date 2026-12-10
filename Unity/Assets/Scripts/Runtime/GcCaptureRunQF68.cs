using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Seven
{
    /// <summary>QF68 check run (-gcqf68): no captions in a race, the finish bar. One player on Cattalus (3 laps): captures at the start,
    /// while a racer's line plays (no caption on screen), on the final lap and at the finish; then a split-screen race on Mars (each half
    /// its own bar). Logs GC CAPTIONS (QF68) and GC FINISH BAR (QF68).</summary>
    public partial class GcCaptureRun
    {
        int CaptionsOnScreen()
        {
            int n = 0;
            foreach (var h in Object.FindObjectsByType<GcHud>(FindObjectsSortMode.None))
                foreach (var t in h.GetComponentsInChildren<Text>(false))
                    if (t.text.Contains(": ") && !t.text.Contains(" / ")) n++;   // a caption = "Name: line"
            return n;
        }
        // QF68b: any text on a HUD that is not one of its fixed readouts (place, lap, time, speed, held pickup, countdown / result,
        // distance to the finish, the Seeker's distance) = a pop-up note
        static readonly HashSet<string> Readouts = new HashSet<string> { "Position", "Lap", "Time", "Speed", "Item", "Center", "ToGo", "SeekerWarning" };
        int PopupsOnScreen()
        {
            int n = 0;
            foreach (var h in Object.FindObjectsByType<GcHud>(FindObjectsSortMode.None))
                foreach (var t in h.GetComponentsInChildren<Text>(false))
                    if (t.text.Length > 0 && t.transform.parent != null && !Readouts.Contains(t.transform.parent.name)) { n++; GcGame.Log($"GC POPUP (QF68b): '{t.text}' on {t.transform.parent.name}"); }
            return n;
        }
        IEnumerator QF68Run()
        {
            MakePads(); int shots = 0, linesSeen = 0, captionFrames = 0, popupFrames = 0, notedEvents = 0;
            System.Action<GcRacer, string> noted = (r, e) => { if (e == "lap" || e == "shortcut" || e == "slid" || e == "pushed" || e == "gateboost" || e.StartsWith("reset:") || e.StartsWith("fall:") || e == "bolt_hit" || e == "seeker_hit" || e == "shielded" || e.StartsWith("use:")) notedEvents++; };
            foreach (var tid in new[] { "cattalus", "mars#split" })
            {
                string id = tid.Split('#')[0]; bool split = tid.EndsWith("#split");
                GcSave.SetCam(0, 0); GcSave.SetCam(1, 0);
                GcPads.Device[0] = _pads[0]; GcPads.Device[1] = split ? _pads[1] : null; _bots[0] = GcAI.Human(680); _bots[1] = GcAI.Human(681);
                var drive = StartCoroutine(DriveHumans());
                GcGame.LapsOverride = 3; GcGame.NextMode = GcGame.Mode.Race; GcGame.NextTrack = id; GcGame.NextRacers = split ? new[] { 3, 4 } : new[] { 0 }; GcGame.NextPads = split ? new[] { 0, 1 } : new[] { 0 }; Game.Results = null;
                StartCoroutine(Game.RaceRun());
                while (!Game.Running) yield return null;
                var cams = Game.Cams.Select(c => c.GetComponent<Camera>()).ToArray();
                yield return GameWait(3f);
                var h = Game.Humans[0]; h.Event += noted;
                yield return Shot($"gc_qf68_{id}_{(split ? "split_" : "")}start", Subj(h), "the finish bar at the start", cams); shots++;
                if (split) { yield return GameWait(20f); yield return Shot($"gc_qf68_{id}_split_lap1", Subj(h), "each half its own finish bar", cams); shots++; }
                else
                {
                    bool lineShot = false, lapShot = false; int seen0 = GcVoice.Played;
                    while (Game.Results == null && !Game.Over && !h.Finished)
                    {
                        if (CaptionsOnScreen() > 0) captionFrames++;
                        if (PopupsOnScreen() > 0) popupFrames++;
                        if (!lineShot && GcVoice.Played > seen0 && Time.time < GcVoice.SubtitleUntil) { lineShot = true; yield return Shot($"gc_qf68_{id}_while_a_line_plays", Subj(h), "a racer speaking - nothing written", cams); shots++; }
                        if (!lapShot && h.Lap >= Game.Laps && h.Progress > Game.Track.Length * 0.5f) { lapShot = true; yield return Shot($"gc_qf68_{id}_final_lap", Subj(h), "the finish bar near the flag", cams); shots++; }
                        yield return null;
                    }
                    linesSeen += GcVoice.Played - seen0;
                    yield return GameWait(1f);
                    yield return Shot($"gc_qf68_{id}_finished", Subj(h), "the finish", cams); shots++;
                    var hud = Object.FindObjectsByType<GcHud>(FindObjectsSortMode.None).FirstOrDefault(x => x.R == h);
                    Log($"GC FINISH BAR (QF68) {id}: {(hud != null ? $"bar {hud.BarFraction * 100f:0}% , {hud.MetresToGo:0} m to go at the finish" : "NO HUD")}, the player finished {(h.Finished ? "yes" : "no")}");
                }
                StopCoroutine(drive); _want[0] = _want[1] = default; while (Game.Results == null && !Game.Over) { Game.Over = true; yield return null; }
                yield return null; Game.Results = null; Game.Quit(); yield return null;
            }
            GcGame.LapsOverride = 0; GcPads.Device[1] = null;
            Log($"GC CAPTIONS (QF68): {linesSeen} racer / announcer lines played in the race, frames with a caption on screen {captionFrames} (must be 0)");
            Log($"GC POPUPS (QF68b): {notedEvents} events that used to show a note (laps, shortcuts, slides, hits, resets, pickups), frames with a pop-up note on screen {popupFrames} (must be 0)");
            Log($"GC QF68 TEST: {shots} captures");
        }
    }
}
