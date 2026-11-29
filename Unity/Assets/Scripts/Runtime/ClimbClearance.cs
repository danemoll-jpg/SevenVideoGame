using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>QF45 (12): the measure of every climb frame in every chapter - the deepest body bone vs the wall, after the body
    /// has been held off it (ChapterSevenClimb). `CLIMB CLEARANCE (QF45 12)`: bones inside the wall must be 0.</summary>
    public static class ClimbClearance
    {
        public static int FarFrames, Frames, InsideFrames, Pushed, HandTouch, FootTouch; public static float Worst = 9f, MaxPush; public static string WorstAt = "-";
        static readonly SortedDictionary<string, (int frames, float worst)> _by = new SortedDictionary<string, (int, float)>();
        public static void Note(string where, string state, float clearance, string bone, float push)
        {
            Frames++; if (push > 0.005f) Pushed++; MaxPush = Mathf.Max(MaxPush, push);
            if (clearance < 0f) InsideFrames++;
            if (push > 0.7f) FarFrames++;                 // clear of the wall, but hanging in the air off it: just as wrong
            if (clearance < Worst) { Worst = clearance; WorstAt = $"{where}, {state} ({bone})"; }
            _by.TryGetValue(where, out var v); if (v.frames == 0) v.worst = 9f; _by[where] = (v.frames + 1, Mathf.Min(v.worst, clearance));
        }
        public static string Summary()
        {
            var l = new List<string>(); foreach (var kv in _by) l.Add($"{kv.Key} {kv.Value.frames} frames (nearest bone {kv.Value.worst * 100f:+0.0;-0.0} cm)");
            return $"CLIMB CLEARANCE (QF45 12): {Frames} climbing frames, a body bone inside the wall in {InsideFrames} (must be 0), held more than 70 cm off it in {FarFrames} (must be 0), nearest bone centre {Worst * 100f:+0.0;-0.0} cm from the wall ({WorstAt}); held off in {Pushed} frames (up to {MaxPush * 100f:0} cm), hands kept on the holds {HandTouch}x, boots on the wall {FootTouch}x; {string.Join("; ", l)} - {(InsideFrames == 0 ? "PASS" : "FAIL")}";
        }
    }
}
