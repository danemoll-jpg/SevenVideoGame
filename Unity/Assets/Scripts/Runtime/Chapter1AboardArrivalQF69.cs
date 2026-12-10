using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (7 / 11): while the ship is invisible (the vanish view) nothing is "shown on a monitor" - a talk that points at a place
    /// shows it IN THE WORLD: the camera looks out and down through the vanished hull at the real level below the saucer (the window
    /// view, <see cref="SaucerOutside.LevelPoint"/>), the place picked out with a soft pulsing ring (<see cref="ArrivalGlow"/>), and
    /// holds on it while the line plays over it. The hull-away's hide list lives in <see cref="VanishSet"/> (HullAway).
    /// </summary>
    public partial class Chapter1Aboard
    {
        VanishSet _vanishSet;
        readonly List<GameObject> _lookMarks = new List<GameObject>();

        /// <summary>Look out at <paramref name="levelPts"/> (level coordinates, the real level under the ship) while <paramref name="line"/>
        /// plays over the shot; the places are marked with a soft pulsing ring each (removed when the hull comes back).</summary>
        IEnumerator LookOutAt(string tag, string shot, Vector3[] levelPts, float radius, string what, IEnumerator line)
        {
            var so = SaucerOutside.I;
            var world = new List<Vector3>();
            if (so != null) foreach (var p in levelPts) { var w = so.LevelPoint(p); if (w.HasValue) world.Add(w.Value); }
            if (world.Count == 0)
            {
                if (DemoBoot.CaptureDir != null) Cap?.Log($"ARRIVAL LOOK-OUT (QF69 7/11) {tag}: no level outside the window ({(so != null ? so.Showing : "no SaucerOutside")}) - the line plays on her");
                if (line != null) yield return line;
                yield break;
            }
            // the place must be visible through the vanished hull: wait for the dissolve to finish (it started as the talk began)
            var rev = Director != null ? Director.Reveal : null;
            for (float t = 0f; rev != null && t < 8f && rev.Progress < 0.999f; t += Time.deltaTime) yield return null;
            var tgt = Vector3.zero; foreach (var w in world) tgt += w; tgt /= world.Count;
            for (int i = 0; i < world.Count; i++) _lookMarks.Add(ArrivalGlow.Mark(world[i], radius, world.Count > 1 ? $"{what} {i + 1}" : what));
            // the camera: ahead of her knees and to the side (clear of her, Panther and the chair), looking out and down at the place
            var flat = Flat(tgt - PilotHead); if (flat.sqrMagnitude < 1e-3f) flat = PilotFwd; flat.Normalize();
            var side = Vector3.Cross(Up, flat);
            var cam = PilotHead + flat * 1.3f + side * 0.5f + Up * 0.2f;
            float spread = 0f; foreach (var w in world) spread = Mathf.Max(spread, Vector3.Angle(tgt - cam, w - cam));
            float dist = Vector3.Distance(cam, tgt);
            float fov = Mathf.Clamp(2f * spread + 2f * Mathf.Atan(radius * 2.5f / Mathf.Max(1f, dist)) * Mathf.Rad2Deg, 18f, 55f);
            Cut(cam, tgt, fov);
            float below = Mathf.Asin(Mathf.Clamp((cam.y - tgt.y) / Mathf.Max(1f, dist), -1f, 1f)) * Mathf.Rad2Deg;
            if (DemoBoot.CaptureDir != null) Cap?.Log($"ARRIVAL LOOK-OUT (QF69 7/11) {tag}: the camera looks out through the vanished hull at {what} ({world.Count} marked) - {dist:0} m away, {below:0} deg below the horizon, fov {fov:0}; the hull {(rev != null ? rev.Progress : 0f) * 100f:0} % gone; the monitor {(HoloDisplay.OnScreen ? "STILL SHOWING - FAIL" : "off")}");
            ImageGate.ExpectPoint(tgt, $"{what}, picked out below (QF69 7/11)", 0f, shot);
            bool done = false;
            StartCoroutine(RunThen(DialogueFraming.Over($"{what} in the world below (QF69 7/11)", line), () => done = true));
            yield return Wait(1.0f);
            ImageGate.ExpectPoint(tgt, $"{what}, picked out below (QF69 7/11)", 0f, shot);
            yield return ShotV(shot);
            while (!done) yield return null;
            yield return Wait(0.6f);                                    // hold on it a moment after the line
        }
        IEnumerator RunThen(IEnumerator e, System.Action then) { if (e != null) yield return e; then?.Invoke(); }
        /// <summary>The look-out marks go as the hull comes back.</summary>
        void ClearLookOut()
        {
            foreach (var g in _lookMarks) if (g != null) Destroy(g);
            _lookMarks.Clear();
        }
    }
}
