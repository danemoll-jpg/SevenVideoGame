using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF48 (15) - Dan: choosing the next world after the mothership (and again after the asteroid) showed Panther in 7's lap; the
    /// star map was never on screen, and the choice only worked blind. QF38 (5) had put the choice straight after the departure
    /// talk (PickNext) without giving it a shot, so whatever the talk ended on stayed - and both talks end on the lap. Nothing
    /// looked at the picture: the chapter bots read the map's state and pressed A.
    /// Now the choice brings its OWN shot, inside <see cref="ShipConsole.ChooseOnStarMap"/>, so no scene can forget it: over her
    /// shoulder onto the display, the first framing with the whole map in frame and nothing over it (her body and hair, Panther, the
    /// chair and the console's fittings are all tested). While the choice is open the view is tested again and again; if the map is
    /// ever covered the shot is found again. Check runs log "CHOICE VISIBLE (QF48 15)"; a whole-game run fails on any choice made
    /// without a visible map.
    /// </summary>
    public static class ChoiceView
    {
        public static int Choices, Good, Checks, Bad, Reframes; public static readonly List<string> Problems = new List<string>();
        public const float Fov = 42f;

        static List<Vector3> MapPoints(ShipConsole con, int nx, int ny)
        {
            var l = new List<Vector3>(); var d = con.Display; var s = con.DisplaySize * 0.94f;
            for (int x = 0; x < nx; x++) for (int y = 0; y < ny; y++)
                l.Add(d.position + d.right * s.x * (x / (nx - 1f) - 0.5f) + d.up * s.y * (y / (ny - 1f) - 0.5f) + d.forward * 0.015f);
            return l;
        }
        /// <summary>The fixed things round the display: the desk, the pods, the levers, the other screen, the chair.</summary>
        static List<MeshFilter> Fittings(ShipConsole con)
        {
            var l = new List<MeshFilter>();
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var r = mf.GetComponent<MeshRenderer>(); if (r == null || !r.enabled || mf.name.StartsWith("NavDisplay_Glass") || mf.name.EndsWith("RecordCopy")) continue;
                if (mf.GetComponentInParent<Animator>() != null || r.bounds.SqrDistance(con.Display.position) > 9f || r.bounds.size.x > 9f || r.bounds.size.z > 9f) continue;
                l.Add(mf);
            }
            return l;
        }
        static List<Transform> Bodies(ShipConsole con)
        {
            var l = new List<Transform>(); if (con.Director != null && con.Director.Seven != null) l.Add(con.Director.Seven.transform);
            foreach (var c in Object.FindObjectsByType<CatCompanion>(FindObjectsSortMode.None)) l.Add(c.transform);
            return l;
        }
        /// <summary>How much of the map this camera shows (0..1), and how tall it is in the picture (0..1).</summary>
        static (float seen, float tall) Measure(ShipConsole con, Vector3 pos, Quaternion rot, float fov, float aspect)
        {
            float seen = ShotCheck.Visible(pos, rot, fov, aspect);
            var inv = Quaternion.Inverse(rot); var up = con.Display.up * con.DisplaySize.y * 0.5f;
            var a = inv * (con.Display.position + up - pos); var b = inv * (con.Display.position - up - pos);
            float tall = a.z > 0.05f && b.z > 0.05f ? Mathf.Abs(a.y / a.z - b.y / b.z) / (2f * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad)) : 0f;
            return (seen, tall);
        }

        /// <summary>The choice's own shot: over her shoulder (either one), else square on to the display.</summary>
        public static bool Find(ShipConsole con, Vector3 head, Vector3 fwd, float aspect, out Vector3 pos, out Vector3 look, out string how)
        {
            var d = con.Display; look = d.position; var right = Vector3.Cross(Vector3.up, fwd);
            ShotCheck.PreparePoints(Bodies(con), () => Fittings(con), MapPoints(con, 7, 5));
            float best = -1f; pos = d.position + d.forward * 1.25f; how = "none";
            var cands = new List<(Vector3 p, float bonus, string what)>();
            foreach (var lat in new[] { 0.26f, 0.34f, 0.44f, 0.56f, -0.26f, -0.34f, -0.44f, -0.56f })
                foreach (var back in new[] { 0.5f, 0.3f, 0.1f, -0.1f })
                    foreach (var up in new[] { 0.16f, 0.28f, 0.42f })
                        cands.Add((head - fwd * back + right * lat + Vector3.up * up, 1f + back * 0.3f - Mathf.Abs(lat) * 0.2f, "over her shoulder"));
            foreach (var dist in new[] { 1.35f, 1.15f, 1.0f })
                foreach (var up in new[] { 0.1f, 0.25f, 0.4f, 0f })
                    foreach (var lat in new[] { 0f, 0.2f, -0.2f, 0.4f, -0.4f })
                        cands.Add((d.position + d.forward * dist + d.right * lat + Vector3.up * up, 0.3f, "from in front of the display"));
            foreach (var c in cands)
            {
                if (best >= 1f && c.bonus < 0.5f) break;                  // an over-the-shoulder framing was found
                if (ShotCheck.Touches(c.p, 0.1f)) continue;
                var (seen, tall) = Measure(con, c.p, Quaternion.LookRotation(d.position - c.p), Fov, aspect);
                if (seen < 0.999f || tall < 0.4f || tall > 0.94f) continue;
                float sc = c.bonus + 1f - Mathf.Abs(tall - 0.72f);
                if (sc <= best) continue;
                best = sc; pos = c.p; how = $"{c.what}, the map {tall * 100f:0} % of the picture's height, all of it clear";
            }
            return best >= 0f;
        }

        static float _next; static bool _thisBad; static int _thisChecks, _thisFails; static string _ids, _why;
        public static void Begin(string[] ids) { Choices++; _next = Time.time + 0.15f; _thisBad = false; _thisChecks = _thisFails = 0; _why = null; _ids = string.Join(" / ", ids); }
        /// <summary>Every frame of an open choice: is the map in the picture, whole, clear and lit? Not = the shot is found again.</summary>
        public static void Tick(ShipConsole con, Camera cam, CanvasGroup map, System.Action reframe)
        {
            if (Time.time < _next || cam == null || con.Display == null) return;
            _next = Time.time + 0.4f; Checks++; _thisChecks++;
            ShotCheck.PreparePoints(Bodies(con), () => Fittings(con), MapPoints(con, 7, 5));
            var (seen, tall) = Measure(con, cam.transform.position, cam.transform.rotation, cam.fieldOfView, cam.aspect);
            bool dark = ChapterUI.Live != null && ChapterUI.Live.FadeAlpha > 0.3f, lit = map == null || map.alpha > 0.95f;
            if (seen >= 0.97f && tall >= 0.35f && !dark && lit) return;
            Bad++; _thisFails++; _thisBad = true;
            if (_why == null) _why = $"{seen * 100f:0} % of the map clear and in frame, {tall * 100f:0} % of the height{(dark ? ", faded to black" : "")}{(lit ? "" : ", the map dimmed")}";
            if (seen < 0.97f || tall < 0.35f) { Reframes++; reframe?.Invoke(); }
        }
        public static void End(string picked)
        {
            bool ok = !_thisBad && _thisChecks > 0; if (ok) Good++; else Problems.Add(_ids + ": " + (_why ?? "never looked at"));
            ChapterCapture.I?.Log($"CHOICE VISIBLE (QF48 15): {(ok ? "PASS" : "FAIL")} - {_ids}: picked {picked}; the map whole, clear and lit at {_thisChecks - _thisFails} of {_thisChecks} looks{(_why != null ? " (" + _why + ")" : "")}");
        }
        public static int ConsoleSets, ConsoleBad;
        /// <summary>The console's own star map (free exploration): is it in the picture as a course is set?</summary>
        public static void Console(ShipConsole con, Camera cam, CanvasGroup map, string id)
        {
            if (DemoBoot.CaptureDir == null || cam == null || con.Display == null) return;
            ShotCheck.PreparePoints(Bodies(con), () => Fittings(con), MapPoints(con, 7, 5));
            var (seen, tall) = Measure(con, cam.transform.position, cam.transform.rotation, cam.fieldOfView, cam.aspect);
            bool ok = seen >= 0.9f && tall >= 0.3f && (map == null || map.alpha > 0.95f); ConsoleSets++; if (!ok) { ConsoleBad++; Problems.Add($"the console, {id}: {seen * 100f:0} % of the map seen"); }
            ChapterCapture.I?.Log($"CHOICE VISIBLE (QF48 15): {(ok ? "PASS" : "FAIL")} - the console's star map as {id} is chosen: {seen * 100f:0} % of it clear and in frame, {tall * 100f:0} % of the picture's height");
        }
        public static bool AllSeen => Choices == Good && ConsoleBad == 0;
        public static string Summary() => $"CHOICE VISIBLE (QF48 15): {Choices} destination choices in the story, {Good} with the star map whole, clear and lit the whole time ({Checks} looks, {Bad} failed, the shot found again {Reframes} times){(Problems.Count > 0 ? ": " + string.Join(" | ", Problems) : "")} - the console's own map {ConsoleSets - ConsoleBad} of {ConsoleSets} times - {(AllSeen ? "PASS" : "FAIL")}";
    }

    public partial class Chapter1Aboard
    {
        /// <summary>QF48 (15): called by the star map itself whenever a destination choice opens, whatever shot the talk ended on.</summary>
        public void ChoiceShot()
        {
            var con = ShipConsole.I; if (con == null || con.Display == null || Director == null || Director.Cam == null) return;
            var cam = Director.Cam.GetComponent<Camera>();
            bool ok = ChoiceView.Find(con, SevenHead, PilotFwd, cam != null ? cam.aspect : 16f / 9f, out var pos, out var look, out var how);
            Cut(pos, look, ChoiceView.Fov);
            if (DemoBoot.CaptureDir != null) Cap?.Log($"CHOICE SHOT (QF48 15): {how}{(ok ? "" : " - NO CLEAR FRAMING, square on")}");
        }
    }
}
