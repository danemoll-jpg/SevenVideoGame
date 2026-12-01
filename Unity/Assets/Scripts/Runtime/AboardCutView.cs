using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF48 (7) - the aboard cut's own camera. Until rc10 a cut aboard asked for a shot once and then anything could move the camera
    /// while the saucer was still on screen: a scripted shot easing in, the framing of her next line, the rule that follows a walker.
    /// The set stands 1.5 km below the level, so any such move carries the camera out through the saucer's wall. The dialogue-camera
    /// check (QF45 8) skipped aboard cuts altogether, and the runs skip the lines, so their cuts were over before it happened.
    /// Now, for as long as the cut shows, its framing is held after every other camera script; it is inside the open cabin, clear of
    /// every drawn surface, with a clear line to what it shows (else the nearest framing that is). When the cut ends, whatever shot the
    /// story asked for meanwhile is the one that comes back. Check: "ABOARD CAMERA (QF48 7)", every frame, and at build time.
    /// </summary>
    [DefaultExecutionOrder(20000)]
    public class AboardCutView : MonoBehaviour
    {
        [System.NonSerialized] public AboardCut Cut;
        static TriSet _set; static Transform _of;
        Vector3 _pos, _look; float _fov; bool _on; Vector3 _askedPos; ChapterCamera _cam;
        public static int Views, Frames, Held, Outside, Near, Blocked, Moved; public static readonly List<string> Why = new List<string>();

        static TriSet Solid(AboardCut cut)
        {
            if (_set != null && _of == cut.Interior) return _set;
            _of = cut.Interior; _set = TriSet.Of(cut.Interior, r => r.sharedMaterial == null || r.sharedMaterial.renderQueue <= 2900);
            return _set;
        }
        /// <summary>Is this camera inside the open cabin, clear of every surface, with a clear line to the look point?
        /// (The last 15 % of the line is not tested: the look point can be on the display's glass, or inside Panther.)</summary>
        public static string Problem(Transform interior, TriSet set, Vector3 pos, Vector3 look)
        {
            var l = interior.InverseTransformPoint(pos); float r = new Vector2(l.x, l.z).magnitude;
            float k = Mathf.Clamp01(r / 7.2f), ceil = Mathf.Lerp(2.75f, 3.75f, 1f - k * k);
            if (r > 7.2f || l.y < 0.1f || l.y > ceil - 0.15f) return $"outside the open cabin (r {r:0.0} m, {l.y:0.0} m up)";
            float near = set.Near(pos, 0.1f, out var what); if (what != null) return $"{near * 100f:0} cm from {what}";
            if (set.Hit(pos, Vector3.Lerp(pos, look, 0.85f), out var wall)) return "behind " + wall;
            return null;
        }
        /// <summary>The framing asked for, or the nearest clear one to it.</summary>
        public static bool Clear(Transform interior, TriSet set, ref Vector3 pos, Vector3 look, out string first)
        {
            first = Problem(interior, set, pos, look); if (first == null) return true;
            var off = pos - look; float best = 99f; var bp = pos;
            foreach (var dist in new[] { 1f, 0.85f, 1.15f, 0.7f })
                foreach (var yaw in new[] { 0f, 12f, -12f, 24f, -24f, 40f, -40f, 60f, -60f })
                    foreach (var up in new[] { 0f, 0.15f, 0.3f, -0.15f })
                    {
                        var p = look + Quaternion.AngleAxis(yaw, Vector3.up) * off * dist + Vector3.up * up;
                        float cost = Mathf.Abs(yaw) * 0.02f + Mathf.Abs(dist - 1f) * 2f + Mathf.Abs(up) * 1.5f;
                        if (cost >= best || Problem(interior, set, p, look) != null) continue;
                        best = cost; bp = p;
                    }
            pos = bp; return best < 99f;
        }

        /// <summary>Hold this framing until the cut ends.</summary>
        public void Show(ChapterCamera cam, string kind, float fov = 40f)
        {
            var (p, l) = Cut.Frame(kind); Views++; _cam = cam;
            var want = p; if (!Clear(Cut.Interior, Solid(Cut), ref p, l, out var first)) Note($"'{kind}' ({Cut.Now}): no clear framing ({first})");
            else if (first != null && DemoBoot.CaptureDir != null) { Moved++; ChapterCapture.I?.Log($"ABOARD CAMERA (QF48 7): '{kind}' ({Cut.Now}) was {first} - moved {(p - want).magnitude:0.00} m to a clear framing"); }
            cam.Subjects.Clear(); cam.Shot(p, l, 0.01f, true, fov);
            _pos = p; _look = l; _fov = fov; _askedPos = cam.ShotPos; _on = true;
        }
        /// <summary>Did the story ask for another shot while the cut was on?</summary>
        public bool StoryMovedOn => _on && _cam != null && (!_cam.InShot || (_cam.ShotPos - _askedPos).sqrMagnitude > 1e-4f);
        public void Release() { _on = false; }

        void LateUpdate()
        {
            if (!_on || Cut == null || !Cut.Showing || _cam == null) return;
            var t = _cam.transform; var c = _cam.GetComponent<Camera>();
            if ((t.position - _pos).sqrMagnitude > 1e-4f || Vector3.Angle(t.forward, _look - _pos) > 0.5f)
            {
                Held++;
                if (Held < 400 && Held % 40 == 1 && DemoBoot.CaptureDir != null) ChapterCapture.I?.Log($"ABOARD CAMERA (QF48 7): something moved the camera {(t.position - _pos).magnitude:0.0} m during the cut ({Cut.Now}, the shot asked for now {(_cam.InShot ? $"{(_cam.ShotPos - _pos).magnitude:0} m away" : "the follow camera")}) - the cut's framing is held");
                t.SetPositionAndRotation(_pos, Quaternion.LookRotation(_look - _pos));
            }
            if (c != null) c.fieldOfView = _fov;
            if (DemoBoot.CaptureDir == null) return;
            Frames++; if (Frames % 5 != 0) return;
            var why = Problem(Cut.Interior, Solid(Cut), t.position, _look); if (why == null) return;
            if (why.StartsWith("outside")) Outside++; else if (why.StartsWith("behind")) Blocked++; else Near++;
            Note($"{Cut.Now}: {why}");
        }
        static void Note(string s) { if (Why.Count < 12 && !Why.Contains(s)) Why.Add(s); if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log("ABOARD CAMERA (QF48 7) PROBLEM: " + s); }
        public static string Summary() => $"ABOARD CAMERA (QF48 7): {Views} aboard cuts, {Frames} frames; the framing was moved to a clear one {Moved}x, something else tried to move the camera in {Held} frames (held); outside the open cabin {Outside}, against a surface {Near}, behind something {Blocked}{(Why.Count > 0 ? ": " + string.Join(" | ", Why) : "")} - {(Outside + Near + Blocked + Why.Count == 0 ? "PASS" : "FAIL")}";
    }
}
