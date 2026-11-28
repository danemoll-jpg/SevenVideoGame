using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Seven
{
    /// <summary>QF44 (2): every NPC ground vehicle follows the ground and never passes through the level.
    /// <see cref="Pose"/> = the vehicle's pose on the ground under it (pitch + roll from the heights under its front / back / sides,
    /// smoothed), <see cref="Sample"/> = each frame of its path measured against the level meshes (CameraOccluders' copies) and its
    /// pitch against the slope; check runs log <c>VEHICLE PATH (QF44 2)</c> per path and the summary.</summary>
    public static class VehicleProbe
    {
        class Track { public int Frames, Hit, PitchBad; public float MaxPitch, MaxPitchErr; public string FirstHit, LastHit; }
        static readonly Dictionary<string, Track> _tracks = new Dictionary<string, Track>();
        static readonly Collider[] _buf = new Collider[16];

        /// <summary>The pose on the ground: position on the mean height, forward from the back to the front, up from the sides.</summary>
        public static Quaternion Pose(Vector3 p, Vector3 heading, float halfLen, float halfWid, out float y)
        {
            heading.y = 0f; if (heading.sqrMagnitude < 1e-6f) heading = Vector3.forward; heading.Normalize();
            var right = Vector3.Cross(Vector3.up, heading);
            float hf = Ground.Height(p + heading * halfLen), hb = Ground.Height(p - heading * halfLen);
            float hr = Ground.Height(p + right * halfWid), hl = Ground.Height(p - right * halfWid);
            y = Mathf.Max((hf + hb) * 0.5f, Ground.Height(p));
            var fwd = (p + heading * halfLen + Vector3.up * hf) - (p - heading * halfLen + Vector3.up * hb);
            var side = (p + right * halfWid + Vector3.up * hr) - (p - right * halfWid + Vector3.up * hl);
            var up = Vector3.Cross(fwd, side).normalized; if (up.y < 0f) up = -up;
            return Quaternion.LookRotation(fwd.normalized, up);
        }

        /// <summary>One frame of a vehicle's path: its body box (local centre + half extents) against the level, its pitch vs the slope.</summary>
        public static void Sample(string path, Transform t, Vector3 centreLocal, Vector3 half)
        {
            if (DemoBoot.CaptureDir == null || t == null) return;
            if (!_tracks.TryGetValue(path, out var k)) _tracks[path] = k = new Track();
            k.Frames++;
            int n = CameraOccluders.OverlapBox(t.TransformPoint(centreLocal), half, t.rotation, _buf);
            if (n > 0) { k.Hit++; k.LastHit = $"({t.position.x:0.0}, {t.position.z:0.0})"; if (k.FirstHit == null) { var r = CameraOccluders.RendererOf(_buf[0]); k.FirstHit = $"{(r != null ? r.name : _buf[0].name)} at ({t.position.x:0.0}, {t.position.y:0.0}, {t.position.z:0.0})"; } }
            var f = t.forward; var fh = new Vector3(f.x, 0f, f.z).normalized;
            float slope = Mathf.Atan2(Ground.Height(t.position + fh * 2.5f) - Ground.Height(t.position - fh * 2.5f), 5f) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg;
            float err = Mathf.Abs(pitch - slope);
            k.MaxPitch = Mathf.Max(k.MaxPitch, Mathf.Abs(pitch)); k.MaxPitchErr = Mathf.Max(k.MaxPitchErr, err);
            if (err > 5f) k.PitchBad++;
        }

        public static void Report(string path)
        {
            if (DemoBoot.CaptureDir == null || !_tracks.TryGetValue(path, out var k)) return;
            ChapterCapture.I?.Log($"VEHICLE PATH (QF44 2) {path}: {k.Frames} frames, inside level geometry {k.Hit}{(k.FirstHit != null ? $" (first: {k.FirstHit}, last at {k.LastHit})" : "")}, pitch up to {k.MaxPitch:0.0} deg, off the slope by more than 5 deg {k.PitchBad} frames (largest {k.MaxPitchErr:0.0} deg) -> {(k.Hit == 0 && k.PitchBad == 0 ? "PASS" : "FAIL")}");
        }

        public static string Summary()
        {
            var sb = new StringBuilder(); int fails = 0;
            foreach (var kv in _tracks) { if (kv.Value.Hit > 0 || kv.Value.PitchBad > 0) fails++; sb.Append($"{kv.Key} {kv.Value.Frames}f/{kv.Value.Hit} hit/{kv.Value.PitchBad} off-slope; "); }
            return $"VEHICLE PATHS (QF44 2): {_tracks.Count} paths, failed {fails} - {sb}";
        }
    }
}
