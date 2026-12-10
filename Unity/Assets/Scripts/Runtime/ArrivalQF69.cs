using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (18): one arrival order on every world - 7 comes down the beam first and lands, THEN the bike hold opens and the bike
    /// glides out to its spot beside her. Every chapter's landing runs <see cref="Run"/> (Mars, Europa, the asteroid, the mothership,
    /// Cattalus); Venus lands her in VEN_C01 and opens the hold later in B01, which the same watch checks. The real events are
    /// noted where they happen (<see cref="SaucerBeam.Lower"/> = 7 landed, <see cref="SaucerHold.Open"/> = the hold opening), and the
    /// first hold opening after an arrival began logs <c>ARRIVAL ORDER (QF69 18) &lt;chapter&gt;: PASS / FAIL</c>.
    /// </summary>
    public static class ArrivalOrder
    {
        static string _chapter; static float _begun = -1f, _landed = -1f; static bool _pending;
        public static int Passed, Failed;

        /// <summary>An arrival on <paramref name="chapter"/> starts (the saucer is over the landing spot).</summary>
        public static void Begin(string chapter)
        {
            _chapter = chapter; _begun = Time.time; _landed = -1f; _pending = true;
            Log($"ARRIVAL ORDER (QF69 18) {chapter}: the arrival begins - 7 down the beam first, then the bike out of the hold");
        }
        /// <summary>From <see cref="SaucerBeam.Lower"/>: someone reached the ground in the beam (counted only for 7).</summary>
        public static void Landed(Transform who)
        {
            if (!_pending || who == null || _landed >= 0f) return;
            if (who.GetComponent<ChapterSeven>() == null) return;
            _landed = Time.time;
            Log($"ARRIVAL ORDER (QF69 18) {_chapter}: 7 landed at the beam's foot ({_landed - _begun:0.0} s into the arrival)");
        }
        /// <summary>From <see cref="SaucerHold.Open"/>: the bike hold starts to open.</summary>
        public static void HoldOpening()
        {
            if (!_pending) return;
            _pending = false;
            float t = Time.time;
            bool ok = _landed >= 0f && _landed <= t;
            if (ok) Passed++; else Failed++;
            Log($"ARRIVAL ORDER (QF69 18) {_chapter}: {(ok ? $"7 landed {t - _landed:0.0} s before the bike hold opened - PASS" : "the bike hold opened BEFORE 7 came down the beam - FAIL")}");
        }
        /// <summary>The one arrival sequence: 7 down the beam (and whatever she does on landing), then the bike out of the hold.</summary>
        public static IEnumerator Run(string chapter, IEnumerator sevenDown, IEnumerator bikeOut)
        {
            Begin(chapter);
            if (sevenDown != null) yield return sevenDown;
            if (_pending && _landed < 0f) Log($"ARRIVAL ORDER (QF69 18) {chapter}: no beam in this scene - 7 placed on the ground");
            if (_landed < 0f) _landed = Time.time;
            if (bikeOut != null) yield return bikeOut;
            if (_pending) { _pending = false; Passed++; Log($"ARRIVAL ORDER (QF69 18) {chapter}: no bike hold in this scene - the bike placed after 7 landed - PASS"); }
        }
        public static string Summary() => $"ARRIVAL ORDER (QF69 18) SUMMARY: {Passed} arrivals 7-first, {Failed} with the bike first (must be 0)";
        internal static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log(s); }
    }

    /// <summary>
    /// QF69 (11): the vanish view hides the WHOLE saucer except the one anchor - her chair - and the characters (7, Panther) and her
    /// records beside her. The hide list is built from the saucer's own hierarchy ("Ship": the same hierarchy SaucerInterior.prefab is
    /// saved from, so new parts are covered automatically) plus anything else standing inside the cabin's volume (props made at
    /// runtime: the galley meal, the hologram's monitor). Each part goes as the reveal's wave passes it and comes back as the wave
    /// returns. Logs what the dissolve alone would have left visible (and why), and <c>VANISH CLEAN (QF69 11)</c>: saucer renderers
    /// still drawn besides the anchors (must be 0).
    /// </summary>
    public class VanishSet
    {
        public readonly string Tag;
        readonly ShipReveal _rev;
        readonly HashSet<Renderer> _anchors = new HashSet<Renderer>();
        readonly List<Transform> _people = new List<Transform>();
        readonly List<(Renderer r, bool wasOff, float d)> _rs = new List<(Renderer, bool, float)>();
        readonly List<(Light l, float d)> _ls = new List<(Light, float)>();
        readonly HashSet<Renderer> _hidden = new HashSet<Renderer>();
        readonly HashSet<Light> _off = new HashSet<Light>();
        readonly List<string> _leaks = new List<string>();
        int _leakCount; Vector3 _c; Transform _ship;
        public int AnchorCount => _anchors.Count;
        public int Count => _rs.Count;
        public static int Checks, Failed;

        public VanishSet(string tag, ShipReveal rev, IEnumerable<Renderer> anchors, params Transform[] people)
        {
            Tag = tag; _rev = rev;
            foreach (var r in anchors) if (r != null) _anchors.Add(r);
            foreach (var p in people) if (p != null) _people.Add(p);
            var shipGo = GameObject.Find("Ship"); _ship = shipGo != null ? shipGo.transform : null;
            _c = rev != null ? rev.CenterNow : Vector3.zero;
            Collect();
        }

        bool Excluded(Renderer r)
        {
            if (r == null || _anchors.Contains(r)) return true;
            var t = r.transform;
            foreach (var p in _people) if (t.IsChildOf(p)) return true;
            if (_rev != null && t.IsChildOf(_rev.transform)) return true;          // the reveal's own motes
            if (_rev != null && _rev.Glass.Contains(r)) return true;               // the window glass: the reveal fades it itself
            if (r.name.EndsWith("RecordCopy") || r.GetComponentInParent<RecordDisplay>() != null) return true;   // her records (QF24 2)
            if (r.name.StartsWith("Outside_") || r.GetComponentInParent<SaucerOutside>() != null) return true;   // the view outside (+ its QF69 marks)
            return false;
        }
        /// <summary>Is this renderer part of the saucer (under "Ship", or standing inside the cabin)?</summary>
        bool InSaucer(Renderer r)
        {
            if (_ship != null && r.transform.IsChildOf(_ship)) return true;
            var o = _ship != null ? _ship.position : Vector3.zero;
            var b = r.bounds; var p = b.center - o;
            float rad = _rev != null ? _rev.ShipRadius + 0.8f : 10.6f, h = _rev != null ? _rev.ShipHeight : 3.9f;
            return new Vector2(p.x, p.z).magnitude < rad && b.center.y > o.y - 1.0f && b.center.y < o.y + h + 0.6f && b.size.magnitude < 30f;
        }
        void Collect()
        {
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (Excluded(r) || !InSaucer(r)) continue;
                bool known = false; foreach (var e in _rs) if (e.r == r) { known = true; break; }
                if (known) continue;
                // when it goes: a part the shader dissolves once the wave has covered all of it (no pop), a part the reveal itself switches
                // off is left to it (-1), anything else as the wave front reaches it (the reveal's own rule for its solid parts)
                float near = Vector3.Distance(r.bounds.ClosestPoint(_c), _c), far = Far(r), maxR = _rev != null ? _rev.MaxRadiusNow : 0f;
                float dh = _rev != null && _rev.Handles(r) ? -1f : Dissolves(r) && far <= maxR ? far : near + 0.3f;
                _rs.Add((r, r.forceRenderingOff, dh));
            }
            if (_ship != null)
                foreach (var l in _ship.GetComponentsInChildren<Light>(false))
                {
                    if (l == null || !l.enabled || (_rev != null && _rev.InteriorLights.Contains(l))) continue;
                    bool anchor = false; foreach (var a in _anchors) if (a != null && l.transform.IsChildOf(a.transform)) anchor = true;
                    if (_rev != null && _rev.ChairPivot != null && l.transform.IsChildOf(_rev.ChairPivot)) anchor = true;
                    if (anchor) continue;
                    _ls.Add((l, Vector3.Distance(l.transform.position, _c)));
                }
        }
        float Far(Renderer r)
        {
            var b = r.bounds; float far = 0f;
            for (int i = 0; i < 8; i++) { var cnr = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z); far = Mathf.Max(far, Vector3.Distance(cnr, _c)); }
            return far;
        }
        static bool Dissolves(Renderer r)
        {
            if (r is ParticleSystemRenderer) return false;
            var mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb);
            if (mpb.HasFloat("_Dissolvable") && mpb.GetFloat("_Dissolvable") < 0.5f) return false;
            foreach (var m in r.sharedMaterials) if (m == null || !m.HasProperty("_Dissolvable") || m.GetFloat("_Dissolvable") < 0.5f) return false;
            return true;
        }
        /// <summary>Why the dissolve on its own would leave this part drawn (null = the reveal hides it).</summary>
        string Leak(Renderer r, float radius)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) return null;
            if (r is ParticleSystemRenderer) return "a particle system (the reveal skips them)";
            if (_rev != null && _rev.Handles(r)) return null;                            // the reveal switches it off as the wave passes
            var mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb);
            if (mpb.HasFloat("_Dissolvable") && mpb.GetFloat("_Dissolvable") < 0.5f) return "kept solid by a property block (an old keep list)";
            foreach (var m in r.sharedMaterials)
                if (m == null || !m.HasProperty("_Dissolvable") || m.GetFloat("_Dissolvable") < 0.5f)
                    return (_ship != null && r.transform.IsChildOf(_ship) ? "added under 'Ship' after the reveal started, " : "not part of the saucer's hierarchy (made at runtime), ")
                         + $"material '{(m != null ? m.name : "none")}' ({(m != null && m.shader != null ? m.shader.name : "?")}) does not dissolve";
            float far = Far(r);
            if (far > radius) return $"beyond the wave ({far:0.0} m from her seat, the wave stops at {radius:0.0} m)";
            return null;
        }
        /// <summary>Each frame of the hull going (or coming back): a part is hidden once the wave has passed it, shown again once it has
        /// come back past it.</summary>
        public void Step()
        {
            if (_rev == null) return;
            float radius = _rev.Radius;
            for (int i = 0; i < _rs.Count; i++)
            {
                var (r, wasOff, d) = _rs[i]; if (r == null || d < 0f) continue;
                bool gone = radius >= d - 0.001f;
                if (gone && !_hidden.Contains(r))
                {
                    var why = Leak(r, _rev.MaxRadiusNow);
                    if (why != null) { _leakCount++; if (_leaks.Count < 24) _leaks.Add($"{Path(r)}: {why}"); }
                    r.forceRenderingOff = true; _hidden.Add(r);
                }
                else if (!gone && _hidden.Contains(r)) { r.forceRenderingOff = wasOff; _hidden.Remove(r); }
            }
            foreach (var (l, d) in _ls)
            {
                if (l == null) continue;
                bool gone = radius > d + 0.3f;
                if (gone && !_off.Contains(l)) { l.enabled = false; _off.Add(l); }
                else if (!gone && _off.Contains(l)) { l.enabled = true; _off.Remove(l); }
            }
        }
        /// <summary>Everything back as it was (the hull is whole again).</summary>
        public void RestoreAll()
        {
            foreach (var (r, wasOff, _) in _rs) if (r != null && _hidden.Contains(r)) r.forceRenderingOff = wasOff;
            foreach (var l in _off) if (l != null) l.enabled = true;
            _hidden.Clear(); _off.Clear();
        }
        /// <summary>The vanish is complete: what the dissolve alone left drawn (and why) - all hidden now.</summary>
        public void ReportLeaks(string kept)
        {
            var sb = new StringBuilder();
            sb.Append($"VANISH CLEAN (QF69 11) {Tag}: the hide list from the saucer itself - {_rs.Count} renderers (under 'Ship' + anything inside the cabin), {_ls.Count} fixture lights; kept: {kept}. ");
            sb.Append(_leakCount == 0 ? "The dissolve alone left nothing drawn." : $"The dissolve alone left {_leakCount} drawn, now hidden: {string.Join("; ", _leaks)}{(_leakCount > _leaks.Count ? "; ..." : "")}");
            ArrivalOrder.Log(sb.ToString());
        }
        /// <summary>The check: no saucer renderer drawn besides the anchors (re-scans the cabin, so a part made during the talk counts too).</summary>
        public bool Check(string when)
        {
            Collect();
            var drawn = new List<string>();
            bool full = _rev != null && _rev.Progress >= 0.999f;
            foreach (var (r, _, _) in _rs)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) continue;
                if (Leak(r, _rev != null ? _rev.MaxRadiusNow : 0f) == null) continue;      // dissolved by the shader / switched off by the reveal
                drawn.Add(Path(r) + (r.GetComponent<ParticleSystemRenderer>() != null ? " (particles)" : ""));
                if (full) { r.forceRenderingOff = true; _hidden.Add(r); }                    // (and hidden now: the picture stays clean)
            }
            bool ok = drawn.Count == 0; Checks++; if (!ok) Failed++;
            ArrivalOrder.Log($"VANISH CLEAN (QF69 11) {Tag} ({when}): {(ok ? "no saucer renderer drawn but the chair, 7, Panther and her records - PASS" : $"{drawn.Count} saucer renderers were still drawn (hidden now): {string.Join(", ", drawn.GetRange(0, Mathf.Min(16, drawn.Count)))} - FAIL")}");
            return ok;
        }
        static string Path(Renderer r) { var t = r.transform; var p = t.name; if (t.parent != null) p = t.parent.name + "/" + p; return p; }
    }

    /// <summary>QF69 (7 / 11): a place outside the vanished hull picked out the way the guide lights mark things - a soft white ring that
    /// pulses on the real level seen below the saucer. Named "Outside_" (the window view's own: ORBIT CLEAN leaves the story's pointed-at
    /// subject alone while that line plays); removed as the hull comes back.</summary>
    public static class ArrivalGlow
    {
        public static GameObject Mark(Vector3 worldAt, float radius, string what)
        {
            var g = new GameObject("Outside_ArrivalGlow_" + what);
            g.transform.position = worldAt + Vector3.up * 1.5f;
            var ring = new GameObject("Outside_ArrivalGlowRing"); ring.transform.SetParent(g.transform, false);
            ring.AddComponent<MeshFilter>().sharedMesh = Markers.RingMesh(radius * 0.72f, radius, 0f);
            var mr = ring.AddComponent<MeshRenderer>(); mr.sharedMaterial = Markers.Additive(1.5f); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.AddComponent<HoloPulse>();
            var core = new GameObject("Outside_ArrivalGlowCore"); core.transform.SetParent(g.transform, false);
            core.AddComponent<MeshFilter>().sharedMesh = Markers.RingMesh(0f, radius * 0.6f, 0f);
            var cr = core.AddComponent<MeshRenderer>(); cr.sharedMaterial = Markers.Additive(0.35f); cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            core.AddComponent<HoloPulse>();
            ArrivalOrder.Log($"ARRIVAL LOOK-OUT (QF69 7/11): '{what}' picked out in the world below - a soft pulsing ring {radius * 2f:0} m across at {worldAt}");
            return g;
        }
    }
}
