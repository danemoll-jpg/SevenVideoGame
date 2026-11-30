using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// SEAT CONTACT (QF46 9 / 12): a seated / kneeling pose has a surface under it, a prop rests ON its surface (never inside it).
    /// Poses are found by themselves, read off the bones whatever made them (a clip, SevenRestPose, a seat pin): the hips low and not
    /// over the feet = sits; a knee down beside its own ankle = kneels. Then the DRAWN body (her baked mesh: the seat, the knees, the
    /// soles - her clothes' thickness is in it) against the DRAWN level right under it (DrawnMesh: triangles, collider or not).
    /// Why Dan's "sitting on nothing" passed everything before: FEET vs GROUND samples only while the player controls her (Mode.Free;
    /// she was Locked); BODY vs PROPS only looks for limbs INSIDE something, at captures - never for something missing under her;
    /// POSE DRIFT only watches her root; the saucer's SEAT CHECK measures the hips against the seat POINT, not a surface; the staging
    /// marks check is the finale's. SevenRestPose's floor seat was a fixed drop from the idle pose (0.80 m), never measured, and the
    /// "low step" of Cattalus's QuietStep existed only in the layout's comment - no builder ever made it.
    /// </summary>
    public static class SeatContact
    {
        /// <summary>At most this far over the surface (m); at most this deep in it (a cushion gives; a knee / a sole less).</summary>
        public const float Gap = 0.03f, Sink = 0.06f, HardSink = 0.04f, PropTol = 0.02f;
        class P { public string Id, Kind, Logged; public Transform Surface; public Vector3 Hips; public float Since, Next; public int Evals, Bad; public bool Counted, CountedBad; }
        static readonly Dictionary<Transform, P> _poses = new Dictionary<Transform, P>();
        static readonly Dictionary<Transform, (string id, Transform s)> _declared = new Dictionary<Transform, (string, Transform)>();
        static readonly List<(string id, Transform prop, Transform surface, float at)> _props = new List<(string, Transform, Transform, float)>();
        static readonly List<Vector3> _pts = new List<Vector3>();
        public static int Poses, PosesBad, Props, PropsBad; static readonly List<string> _bad = new List<string>();
        static string Scene => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        /// <summary>The object she sits on (or null for the ground), declared when the pose starts. Undeclared poses are found by the probe.</summary>
        public static void Seat(string id, Transform body, Transform surface)
        {
            if (DemoBoot.CaptureDir == null || body == null) return;
            var a = body.GetComponentInChildren<Animator>(); var root = a != null ? DrawnBody.Root(a) : body;
            _declared[root] = (id, surface); _poses.Remove(root);
        }
        /// <summary>A prop that must rest on what is under it (bottom within 2 cm of the surface, not inside it).</summary>
        public static void Prop(string id, Transform prop, Transform surface)
        {
            if (DemoBoot.CaptureDir == null || prop == null) return;
            _props.Add((id, prop, surface, Time.time + 0.3f));
        }
        internal static void Forget() { _poses.Clear(); _declared.Clear(); _props.Clear(); }

        internal static void Tick(List<(Transform root, Animator anim)> people, Camera cam)
        {
            for (int i = _props.Count - 1; i >= 0; i--) if (Time.time >= _props[i].at) { var x = _props[i]; _props.RemoveAt(i); CheckProp(x.id, x.prop, x.surface); }
            bool dark = ChapterUI.Live != null && (ChapterUI.Live.FadeAlpha > 0.9f || ChapterUI.Live.VideoAlpha > 0.9f);
            foreach (var (root, a) in people)
            {
                if (root == null || a == null || !a.isHuman || !a.isActiveAndEnabled) continue;
                string kind = null; Vector3 hips = default;
                if ((cam == null || (root.position - cam.transform.position).sqrMagnitude < 80f * 80f) && !Moving(root)) kind = Kind(a, out hips);
                _poses.TryGetValue(root, out var p);
                if (kind == null) { if (p != null && p.Counted) _declared.Remove(root); _poses.Remove(root); continue; }
                if (p != null && p.Kind == kind && (hips - p.Hips).magnitude > 0.04f && (hips - p.Hips).magnitude < 0.25f) { p.Hips = hips; p.Since = Time.time; continue; }      // still going down / shifting in the same seat
                if (p == null || p.Kind != kind || (hips - p.Hips).magnitude >= 0.25f)
                {
                    p = new P { Kind = kind, Hips = hips, Since = Time.time }; if (_declared.TryGetValue(root, out var d)) { p.Id = d.id; p.Surface = d.s; }
                    _poses[root] = p; continue;
                }
                if (dark || Time.time - p.Since < 0.9f || Time.time < p.Next || p.Evals >= 8) continue;
                p.Next = Time.time + 2f; p.Evals++; Evaluate(root, a, p);
            }
        }
        /// <summary>Riding, hanging, climbing, floating, fighting or being knocked down: no seat.</summary>
        static bool Moving(Transform root)
        {
            if (DrawnBody.Rides(root)) return true;
            var s = root.GetComponentInChildren<ChapterSeven>();
            if (s != null) return s.Riding || s.Current == ChapterSeven.Mode.Hang || s.Current == ChapterSeven.Mode.Climb || s.Current == ChapterSeven.Mode.Air || s.Current == ChapterSeven.Mode.Land || s.Current == ChapterSeven.Mode.Float || s.Current == ChapterSeven.Mode.Fight;
            if (root.GetComponentInChildren<SaucerSeven>() != null) return false;
            return root.GetComponentInChildren<FighterBase>() != null || BossFight.Active != null && !BossFight.Active.Over && (root.IsChildOf(BossFight.Active.transform) || BossFight.Active.transform.IsChildOf(root));
        }
        static string Kind(Animator a, out Vector3 hips)
        {
            Transform B(HumanBodyBones b) => a.GetBoneTransform(b);
            hips = default; var h = B(HumanBodyBones.Hips); var hd = B(HumanBodyBones.Head); var tl = B(HumanBodyBones.LeftUpperLeg);
            var kl = B(HumanBodyBones.LeftLowerLeg); var kr = B(HumanBodyBones.RightLowerLeg); var fl = B(HumanBodyBones.LeftFoot); var fr = B(HumanBodyBones.RightFoot);
            if (h == null || hd == null || tl == null || kl == null || kr == null || fl == null || fr == null) return null;
            hips = h.position; var hips0 = hips; float leg = (tl.position - kl.position).magnitude + (kl.position - fl.position).magnitude; if (leg < 0.2f) return null;
            if (hd.position.y - hips.y < 0.35f * leg) return null;                                        // lying down
            float up = hips.y - Mathf.Min(fl.position.y, fr.position.y);
            // (legs out in front on the floor are low at the knees too: the ankle is then further out than the knee - that is a seat)
            bool Out(Vector3 kn, Vector3 ft) { var a1 = kn - hips0; var b1 = ft - kn; a1.y = b1.y = 0f; return a1.magnitude > 0.2f * leg && Vector3.Dot(a1.normalized, b1) > 0.15f * leg; }
            bool kneeL = !Out(kl.position, fl.position) && kl.position.y - fl.position.y < 0.15f * leg, kneeR = !Out(kr.position, fr.position) && kr.position.y - fr.position.y < 0.15f * leg;
            if ((kneeL || kneeR) && up < 0.85f * leg) return "kneels";
            var mid = (fl.position + fr.position) * 0.5f - hips; mid.y = 0f;
            if (up < 0.78f * leg && mid.magnitude > 0.28f * leg) return "sits";                          // the hips low AND not over the feet (a crouch keeps them over the feet)
            return null;
        }
        /// <summary>The lowest drawn points of her body round c (the mean of the lowest 3 %).</summary>
        static float Low(Vector3 c, float r, float above, out Vector3 at)
        {
            var l = new List<Vector3>();
            foreach (var q in _pts) { var d = q - c; if (d.y < above && d.y > -0.45f && d.x * d.x + d.z * d.z < r * r) l.Add(q); }
            at = c; if (l.Count < 4) return float.NaN;
            l.Sort((x, y) => x.y.CompareTo(y.y)); int n = Mathf.Max(1, l.Count / 30); float s = 0f; at = Vector3.zero;
            for (int i = 0; i < n; i++) { s += l[i].y; at += l[i]; }
            at /= n; return s / n;
        }
        /// <summary>The highest drawn surface under the spot (five rays).</summary>
        static bool Under(List<MeshRenderer> set, Vector3 at, float fromY, float spread, out float y, out MeshRenderer r)
        {
            y = float.NegativeInfinity; r = null;
            foreach (var o in new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                var q = at + o * spread; q.y = fromY;
                if (DrawnMesh.Ray(set, q, Vector3.down, 2.5f, out float d, out var rr) && fromY - d > y) { y = fromY - d; r = rr; }
            }
            return r != null;
        }
        static string Cm(float g) => float.IsInfinity(g) || float.IsNaN(g) ? "with nothing under it" : g >= 0f ? $"{g * 100f:0.0} cm over it" : $"{-g * 100f:0.0} cm into it";

        static void Evaluate(Transform root, Animator a, P p)
        {
            Transform B(HumanBodyBones b) => a.GetBoneTransform(b);
            DrawnBody.Sample(root, _pts, 9000); if (_pts.Count < 200) return;
            float leg = (B(HumanBodyBones.LeftUpperLeg).position - B(HumanBodyBones.LeftLowerLeg).position).magnitude * 2f, k = leg / 0.85f;
            var hips = B(HumanBodyBones.Hips).position; var set = DrawnMesh.Near(new Bounds(hips + Vector3.down * 0.9f, new Vector3(2.4f, 3.6f, 2.4f)), root);
            bool ok = true; var say = new List<string>();
            if (p.Kind == "sits")
            {
                // the seat itself, by the nearest bone (SeatSurface) - a circle round the hips also took in a shin beside the seat
                float g = float.PositiveInfinity; MeshRenderer r = null;
                if (SeatSurface.Lowest(a, _pts, out float low, out var at) && Under(set, at, hips.y, 0.05f, out float y, out r)) g = low - y;
                bool good = g <= Gap && g >= -Sink;
                if (good && p.Surface != null && r != null && !r.transform.IsChildOf(p.Surface)) { good = false; say.Add($"NOT on the declared '{p.Surface.name}'"); }
                ok &= good; say.Add($"the seat {Cm(g)}{(r != null ? $" ('{r.name}')" : "")}");
            }
            foreach (var left in new[] { true, false })
            {
                var kn = B(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg); var ft = B(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); string side = left ? "left" : "right";
                if (p.Kind == "kneels" && kn.position.y - ft.position.y < 0.15f * leg)
                {
                    float low = Low(kn.position, 0.1f * k, 0.02f, out var at), g = float.PositiveInfinity; MeshRenderer r = null;
                    if (!float.IsNaN(low) && Under(set, at, kn.position.y + 0.1f, 0.03f, out float y, out r)) g = low - y;
                    ok &= g <= Gap && g >= -HardSink; say.Add($"{side} knee {Cm(g)}{(r != null ? $" ('{r.name}')" : "")}");
                }
                // the soles on what is under them; feet over 12 cm up hang free (a high seat)
                var toe = B(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes); var fc = toe != null ? (toe.position + ft.position) * 0.5f : ft.position;
                float sole = Low(fc, 0.14f * k, 0.06f, out var fat);
                if (float.IsNaN(sole) || !Under(set, fat, ft.position.y + 0.12f, 0.02f, out float fy, out _)) continue;
                float sg = sole - fy; bool hang = sg > 0.12f && p.Kind == "sits", fine = hang || sg <= Gap && sg >= -HardSink; ok &= fine;
                say.Add($"{side} sole {(hang ? "hangs free" : Cm(sg))}{(fine ? "" : " (!)")}");
            }
            var clip = a.GetCurrentAnimatorClipInfo(0); var rest = root.GetComponentInChildren<SevenRestPose>();
            string how = rest != null && rest.Posed ? "SevenRestPose " + rest.Pose : clip.Length > 0 && clip[0].clip != null ? "clip " + clip[0].clip.name : "?";
            if (!p.Counted) { p.Counted = true; Poses++; }
            if (!ok && ++p.Bad >= 1 && !p.CountedBad) { p.CountedBad = true; PosesBad++; if (_bad.Count < 24) _bad.Add($"{Scene} {p.Id ?? root.name} {p.Kind} ({how})"); }
            string key = ok ? "ok" : "bad"; if (p.Logged == key) return;
            p.Logged = key; QF45Watch.Log($"SEAT CONTACT (QF46 9) {Scene} {(p.Id != null ? p.Id + ": " : "")}{root.name} {p.Kind} ({how}) at {hips:0.00}: {string.Join(", ", say)} - {(ok ? "PASS" : "FAIL")}");
        }

        static void CheckProp(string id, Transform prop, Transform surface)
        {
            if (prop == null || !prop.gameObject.activeInHierarchy) return;
            Props++; var v = new List<Vector3>();
            foreach (var f in prop.GetComponentsInChildren<MeshFilter>())
            {
                var r = f.GetComponent<MeshRenderer>(); if (r == null || !DrawnMesh.Drawn(r) || !DrawnMesh.Surface(r) || f.sharedMesh == null) continue;
                if (surface != null && surface != prop && surface.IsChildOf(prop) && f.transform.IsChildOf(surface)) continue;
                foreach (var q in DrawnMesh.Of(f.sharedMesh).V) v.Add(f.transform.TransformPoint(q));
            }
            if (v.Count == 0) DrawnBody.Sample(prop, v, 2000);
            if (v.Count == 0) { PropsBad++; _bad.Add($"{Scene} prop {id}"); QF45Watch.Log($"SEAT CONTACT (QF46 12) {Scene} prop {id}: '{prop.name}' has nothing drawn - FAIL"); return; }
            var b = new Bounds(v[0], Vector3.zero); foreach (var q in v) b.Encapsulate(q);
            float bottom = b.min.y; var feet = v.Where(q => q.y < bottom + 0.01f).ToList(); int step = Mathf.Max(1, feet.Count / 12);
            var near = DrawnMesh.Near(new Bounds(b.center, b.size + Vector3.one * 1.2f), prop); var on = surface != null ? near.Where(r => r.transform.IsChildOf(surface)).ToList() : near;
            float sy = float.NegativeInfinity, from = bottom + Mathf.Min(0.45f, b.size.y * 0.6f); MeshRenderer sr = null;
            var spots = new List<Vector3> { b.center }; for (int i = 0; i < feet.Count; i += step) spots.Add(Vector3.Lerp(feet[i], new Vector3(b.center.x, feet[i].y, b.center.z), 0.04f));
            foreach (var q in spots) if (DrawnMesh.Ray(on, new Vector3(q.x, from, q.z), Vector3.down, 3f, out float d, out var rr) && from - d > sy) { sy = from - d; sr = rr; }
            float gap = sr != null ? bottom - sy : float.PositiveInfinity;
            // inside something: another drawn triangle in its middle (its box, 3 cm in from every side)
            string into = null; var half = b.extents - Vector3.one * 0.03f; var c = b.center;
            if (Mathf.Min(half.x, Mathf.Min(half.y, half.z)) > 0.005f) foreach (var r in near)
            {
                var t = DrawnMesh.Of(r.GetComponent<MeshFilter>().sharedMesh); var m = r.transform.localToWorldMatrix;
                for (int i = 0; i + 2 < t.T.Length; i += 3)
                    if (DrawnMesh.TriBox(half, m.MultiplyPoint3x4(t.V[t.T[i]]) - c, m.MultiplyPoint3x4(t.V[t.T[i + 1]]) - c, m.MultiplyPoint3x4(t.V[t.T[i + 2]]) - c)) { into = r.name; break; }
                if (into != null) break;
            }
            bool ok = Mathf.Abs(gap) <= PropTol && into == null; if (!ok) { PropsBad++; if (_bad.Count < 24) _bad.Add($"{Scene} prop {id}"); }
            QF45Watch.Log($"SEAT CONTACT (QF46 12) {Scene} prop {id}: '{prop.name}' bottom at {bottom:0.000} m, {Cm(gap)}{(sr != null ? $" ('{sr.name}')" : surface != null ? $" (not over '{surface.name}')" : "")}{(into != null ? $", '{into}' passes through it" : "")} - {(ok ? "PASS" : "FAIL")}");
        }
        public static string Summary() => $"SEAT CONTACT (QF46 9/12) SUMMARY: {Poses} seated / kneeling poses, with nothing under them or sunk in {PosesBad} (must be 0); {Props} props checked, not resting on their surface {PropsBad} (must be 0){(_bad.Count > 0 ? ": " + string.Join("; ", _bad) : "")}";
    }
}
