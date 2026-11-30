using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// ORBIT CLEAN (QF46 16): no gameplay marker, guide light, pad ring, beacon or light column in a view of a world from space (the Moon,
    /// Venus, Europa, Mars, the asteroid, the mothership, Cattalus). One rule, <see cref="IsMarker"/>, by name and by what it looks
    /// like (a flat glowing ring / disc, or a tall glowing column, on an additive material): the build leaves such things out of the
    /// window views and checks every Outside_* asset and the Saucer scene's world groups; in every run the Saucer scene's real
    /// camera is checked as it flies (all views: the windows, the hull-away shots, the approaches, the journeys).
    /// The bright ring on the Moon was "EntranceRingGlow" in MoonApproach (QF30 1): a flat ring on an additive material (1.4, so
    /// it bloomed), drawn on the space view's Moon to show the lunar entrance, with no fade - about 10 degrees across FIN_01's long shot.
    /// </summary>
    public static class OrbitClean
    {
        static readonly Regex Names = new Regex(@"GuideRing|GuideLight|GuideHalo|GuideOrb|EntranceRing|LandingRing|PadRing|BerthRing|RaceRing|Beacon|Marker|LightColumn|Telegraph|Waypoint|^Loc_|^(Halo|Beam)\d+$", RegexOptions.Compiled);
        /// <summary>A world's own features: Veyra's rings, the mothership's hull lines and (close up, at the door / inside) its door's lights.</summary>
        static readonly string[] Own = { "Veyra", "HullSeam", "HullLight", "RingIce", "Orb", "Iris", "MsIn_", "Outside_", "Earth", "Jupiter", "Asteroid_" };

        /// <summary>Is this a gameplay marker (never to be seen from space)?</summary>
        public static bool IsMarker(Renderer r, out string why)
        {
            why = null; if (r == null) return false;
            for (var t = r.transform; t != null; t = t.parent) if (!IsOwn(t.name) && Names.IsMatch(t.name)) { why = "by its name" + (t != r.transform ? " '" + t.name + "'" : ""); return true; }
            if (IsOwn(r.name)) return false;
            var m = r.sharedMaterial; if (m == null || m.shader == null || !m.shader.name.Contains("Additive")) return false;
            float k = m.HasProperty("_Intensity") ? m.GetFloat("_Intensity") : 1f; if (k < 0.5f) return false;
            var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) return false;
            var s = f.sharedMesh.bounds.size; var ls = r.transform.lossyScale; var a = new[] { Mathf.Abs(s.x * ls.x), Mathf.Abs(s.y * ls.y), Mathf.Abs(s.z * ls.z) }; System.Array.Sort(a);
            if (a[2] < 2f) return false;                                              // a lamp, a bulb
            if (a[0] < 0.04f * a[2] && a[1] > 0.85f * a[2] && f.sharedMesh.vertexCount > 8) { why = $"a flat glowing ring / disc {a[2]:0} m across (intensity {k:0.0})"; return true; }
            if (a[2] > 8f * a[1] && a[2] > 8f && a[1] < 4f) { why = $"a glowing column {a[2]:0} m long (intensity {k:0.0})"; return true; }
            return false;
        }
        static bool IsOwn(string n) { foreach (var o in Own) if (n.StartsWith(o)) return true; return false; }

        // ---------------------------------------------------------------- in play: the Saucer scene's camera
        public static int Frames, Shots, BadFrames, BadShots; static readonly SortedDictionary<string, string> _bad = new SortedDictionary<string, string>();
        static readonly List<(Renderer r, string why)> _markers = new List<(Renderer, string)>(); static float _at; static int _scene = -1;
        const float Near = 60f;
        static string Seen(Camera cam)
        {
            int sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetHashCode();
            if (sc != _scene || Time.unscaledTime > _at)
            {
                _scene = sc; _at = Time.unscaledTime + 1f; _markers.Clear();
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (IsMarker(r, out var why)) _markers.Add((r, why));
            }
            Plane[] planes = null;
            foreach (var (r, why) in _markers)
            {
                if (!DrawnMesh.Drawn(r) || (r.bounds.center - cam.transform.position).magnitude < Near) continue;      // the cabin's own lights, the console's hologram
                var lr = r.GetComponentInParent<LandingRing>(); if (lr != null && lr.Craft != null) continue;             // landing: that is what it is for
                planes = planes ?? GeometryUtility.CalculateFrustumPlanes(cam);
                if (GeometryUtility.TestPlanesAABB(planes, r.bounds)) return $"'{r.name}' ({why}) {(r.bounds.center - cam.transform.position).magnitude:0} m away";
            }
            return null;
        }
        static bool Dark { get { var ui = ChapterUI.Live; return ui != null && (ui.FadeAlpha > 0.95f || ui.VideoAlpha > 0.95f); } }
        /// <summary>Every 10th frame in the Saucer scene (QF46Probe).</summary>
        internal static void Tick(Camera cam)
        {
            if (cam == null || Time.frameCount % 10 != 0 || SaucerOutside.I == null || Dark) return;
            Frames++; var what = Seen(cam); if (what == null) return;
            BadFrames++; string at = SaucerOutside.I.InView(); if (_bad.ContainsKey(at) || _bad.Count > 12) return;
            _bad[at] = what; QF45Watch.Log($"ORBIT CLEAN (QF46 16) the view of '{at}': {what} is in the picture - FAIL");
        }
        /// <summary>At every aboard capture (SaucerOutside.AuditShot).</summary>
        internal static void Shot(string shot, Camera cam)
        {
            if (cam == null || SaucerOutside.I == null) return;
            Shots++; var what = Seen(cam); if (what != null) BadShots++;
            string view = MoonApproach.Current != null ? "the Moon from space" : "'" + SaucerOutside.I.InView() + "'";
            QF45Watch.Log($"ORBIT CLEAN (QF46 16) {shot}: the view of {view} - {(what == null ? "no marker, ring, beacon or column in it - PASS" : what + " - FAIL")}");
        }
        public static string Summary() => $"ORBIT CLEAN (QF46 16) SUMMARY: {Shots} aboard shots and {Frames} sampled frames of the worlds outside; with a gameplay marker / ring / beacon / column in view: shots {BadShots}, frames {BadFrames} (both must be 0){(_bad.Count > 0 ? ": " + string.Join("; ", _bad.Values) : "")}";
    }
}
