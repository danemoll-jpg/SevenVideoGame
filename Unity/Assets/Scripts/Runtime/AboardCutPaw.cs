using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (3) - Panther's paw on the sensor map's glass. Why his paw (and his head) went through the screen:
    ///  1. the display he sat at was 15 cm from his root, but he is 12 cm long in front of it sitting and 21 cm standing - and he
    ///     WAS standing: the interior is switched off between cuts, which resets his animator to "idle" (standing), while AboardCut
    ///     still remembered "sit" and never played it again. Only his paws against the desk were ever measured, never the screen;
    ///  2. the paw's target was the display's centre or 1 cm BEHIND it ("-Display.forward": the display's forward points at him);
    ///  3. the target was given to the ankle: the paw (5-6 cm past it) and the bob went on through the glass.
    /// Now he is placed by his measured length and really sits, and this runs after everything else that moves him (the clips, the
    /// pose overlay): the paw turns its pads to the glass and is brought up until its drawn surface rests <see cref="Gap"/> in front of
    /// it - the spot nearest the marker that his leg reaches. Whatever the pose, the raised paw is held in front of the glass; a tap
    /// sends a ripple out on the map. Check runs measure both paws' bones and drawn surface (and all of him) against the glass every
    /// frame: PAW ON SCREEN (QF46 3).
    /// </summary>
    [DefaultExecutionOrder(210)]
    public class AboardCutPaw : MonoBehaviour
    {
        public const float Gap = 0.002f;
        /// <summary>The rest of him stays this far off the glass; the screen's edges count as glass this far beyond the picture.</summary>
        const float Clear = 0.006f, Edge = 0.05f;
        public AboardCut Cut; public Transform Display; public Vector2 Size;
        /// <summary>How much the paw is up (0 = on the desk, 1 = on the glass) and where on the glass (a world point).</summary>
        [System.NonSerialized] public float Reach; [System.NonSerialized] public Vector3 Aim;
        public bool Touching { get; private set; }
        public float TouchGap { get; private set; } = 9f;

        class Leg { public Transform U, L, F; public readonly List<Vector3> Pad = new List<Vector3>(); }
        readonly Leg _l = new Leg(), _r = new Leg(); SkinnedMeshRenderer _body; Mesh _bake; readonly List<Vector3> _v = new List<Vector3>(); bool _ok; float _w; bool _wasOn; float _push; static float _pushMax;

        // ---- the check
        static int _frames, _behind, _bodyBehind, _touches, _cuts; static float _worst = 9f, _worstBody = 9f, _touchWorst, _touchBest = 9f; static string _worstAt = "-", _worstBodyAt = "-";
        public static bool Any => _frames > 0;
        public static string Summary() => $"PAW ON SCREEN (QF46 3) SUMMARY: {_frames} frames at the display in {_cuts} cuts - a paw behind the glass in {_behind} (must be 0), any of him behind it in {_bodyBehind} (must be 0); the nearest paw came {_worst * 1000f:0.0} mm from it ({_worstAt}), the nearest of his body {_worstBody * 1000f:0.0} mm ({_worstBodyAt}); every frame, all of his drawn mesh; moved back to clear the glass by at most {_pushMax * 1000f:0.0} mm; {_touches} touches on the glass" + (_touches > 0 ? $", the pads {_touchBest * 1000f:0.0} - {_touchWorst * 1000f:0.0} mm in front of it" : "");
        public static void NewCut() { _cuts++; }

        Vector3 N => Display.forward;
        float D(Vector3 p) => Vector3.Dot(p - Display.position, N);
        /// <summary>In front of / behind the screen (its edges included), not far beside it.</summary>
        bool Over(Vector3 p) { var q = p - Display.position; return Mathf.Abs(Vector3.Dot(q, Display.right)) < Size.x * 0.5f + Edge && Mathf.Abs(Vector3.Dot(q, Display.up)) < Size.y * 0.5f + Edge; }

        void Find()
        {
            _ok = true;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                switch (t.name)
                {
                    case "FL_upper": _l.U = t; break; case "FL_lower": _l.L = t; break; case "FL_foot": _l.F = t; break;
                    case "FR_upper": _r.U = t; break; case "FR_lower": _r.L = t; break; case "FR_foot": _r.F = t; break;
                }
            foreach (var s in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (_body == null || s.sharedMesh != null && s.sharedMesh.vertexCount > _body.sharedMesh.vertexCount) _body = s;
        }
        bool Bake()
        {
            if (_body == null) return false;
            if (_bake == null) _bake = new Mesh { name = "QF46_CatBake" };
            _body.BakeMesh(_bake, false); _bake.GetVertices(_v);
            if (_v.Count == 0) return false;
            // placed by the matrix whose size matches the renderer's own bounds (as FurContact: the bake may or may not hold the scale)
            var lb = new Bounds(_v[0], Vector3.zero); for (int i = 1; i < _v.Count; i += 5) lb.Encapsulate(_v[i]);
            var m = _body.transform.localToWorldMatrix; float want = Mathf.Max(1e-4f, _body.bounds.size.magnitude), raw = Mathf.Max(1e-4f, lb.size.magnitude), s = Mathf.Max(1e-4f, Mathf.Abs(_body.transform.lossyScale.x));
            if (Mathf.Abs(Mathf.Log(raw / want)) < Mathf.Abs(Mathf.Log(raw * s / want))) m = Matrix4x4.TRS(_body.transform.position, _body.transform.rotation, Vector3.one);
            for (int i = 0; i < _v.Count; i++) _v[i] = m.MultiplyPoint3x4(_v[i]);
            return true;
        }
        /// <summary>The paw's own drawn points (round its foot bone), kept in the bone's frame - it moves as one piece.</summary>
        void Pads(Leg g, float k)
        {
            if (g.F == null || g.L == null) return;
            var a = g.F.position; var fwd = transform.forward; var tip = a + (fwd * 0.055f - transform.up * 0.055f) * k; var ab = tip - a;
            foreach (var p in _v)
            {
                float u = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                if ((p - a - ab * u).magnitude < 0.034f * k && Vector3.Dot(p - a, ab) > -0.006f * k) g.Pad.Add(g.F.InverseTransformPoint(p));
            }
            if (g.Pad.Count < 8) { g.Pad.Clear(); for (int i = 0; i < 5; i++) g.Pad.Add(g.F.InverseTransformPoint(a + ab * (0.6f + 0.12f * i))); }
        }
        float Nearest(Leg g) { float m = D(g.F.position); foreach (var p in g.Pad) m = Mathf.Min(m, D(g.F.TransformPoint(p))); return m; }

        static void Solve(Leg g, Vector3 target, Vector3 axis)
        {
            Vector3 a = g.U.position, b = g.L.position, c = g.F.position; var fr = g.F.rotation;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude; var at = target - a; float d = Mathf.Clamp(at.magnitude, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f); var dir = at.normalized;
            var n = Vector3.Cross(c - a, b - a); if (n.sqrMagnitude < 1e-10f) n = axis; n.Normalize();
            float ang = Mathf.Acos(Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f)) * Mathf.Rad2Deg;
            var k1 = a + Quaternion.AngleAxis(ang, n) * dir * l1; var k2 = a + Quaternion.AngleAxis(-ang, n) * dir * l1;
            var knee = (k1 - b).sqrMagnitude < (k2 - b).sqrMagnitude ? k1 : k2;
            g.U.rotation = Quaternion.FromToRotation(b - a, knee - a) * g.U.rotation;
            g.L.rotation = Quaternion.FromToRotation(g.F.position - g.L.position, a + dir * d - g.L.position) * g.L.rotation;
            g.F.rotation = fr;
        }

        /// <summary>Level, out of the glass: the way he is moved to clear it.</summary>
        Vector3 Out => Vector3.ProjectOnPlane(N, Vector3.up).normalized;
        /// <summary>The drawn point of him nearest to the glass (or furthest behind it), the screen's edges included.</summary>
        float NearestDrawn(out Vector3 at)
        {
            float m = 9f; at = transform.position; Vector3 o = Display.position, n = N, r = Display.right, u = Display.up; float hx = Size.x * 0.5f + Edge, hy = Size.y * 0.5f + Edge;
            foreach (var p in _v)
            {
                var q = p - o; float g = Vector3.Dot(q, n);
                if (g >= m || g < -0.5f || Mathf.Abs(Vector3.Dot(q, r)) > hx || Mathf.Abs(Vector3.Dot(q, u)) > hy) continue;
                m = g; at = p;
            }
            return m;
        }
        void Back(float gap) { transform.position += Out * (gap / Mathf.Max(0.2f, Vector3.Dot(Out, N))); }

        void LateUpdate()
        {
            Touching = false;
            if (Cut == null || !Cut.Showing || Display == null) { _w = 0f; _push = 0f; _wasOn = false; return; }
            if (!_ok) Find();
            if (_r.F == null || _r.U == null || _r.L == null || _l.F == null) return;
            bool check = DemoBoot.CaptureDir != null;
            if (!Cut.AtGlass) { _w = 0f; _push = 0f; _wasOn = false; if (check && Bake()) Measure(NearestDrawn(out var c0), c0); return; }
            float k = transform.lossyScale.x;
            if (!Bake()) return;
            if (_r.Pad.Count == 0) { Pads(_r, k); Pads(_l, k); }
            // 1. his body, before the paw goes up: whatever the clip, the crouch, the wiggle or his place along the desk did, all of him
            // is in front of the glass. He is moved back at once when he must be, and eases forward again (no jitter with the wiggle)
            float free = NearestDrawn(out _);
            _push = Mathf.Max(Clear - free, Mathf.Max(0f, _push - 0.02f * Time.deltaTime));
            if (_push > 0f) { Back(_push); free += _push; }
            _pushMax = Mathf.Max(_pushMax, _push);
            // 2. the paw
            _w = Mathf.MoveTowards(_w, Mathf.Clamp01(Reach), Time.deltaTime * 5f);
            float e = Mathf.SmoothStep(0f, 1f, _w);
            if (_w > 0.001f)
            {
                var foot = _r.F.position; var rot = _r.F.rotation;
                // the pads to the glass, the toes up it
                var cur = _r.Pad.Count > 0 ? Centre(_r) - foot : transform.forward;
                var want = (Display.up * 0.80f - N * 0.60f).normalized;
                var full = Quaternion.FromToRotation(cur, want) * rot;
                _r.F.rotation = full; float ext = 0f; Vector3 pc = Vector3.zero; foreach (var p in _r.Pad) { var q = _r.F.TransformPoint(p) - foot; ext = Mathf.Max(ext, Vector3.Dot(q, -N)); pc += q; }
                pc /= Mathf.Max(1, _r.Pad.Count);
                _r.F.rotation = rot;
                // a little lean into it when the glass is just out of reach (never closer than the rest of him allows)
                float legLen = ((_r.L.position - _r.U.position).magnitude + (_r.F.position - _r.L.position).magnitude) * 0.985f;
                float plane = ext + Gap, sd = D(_r.U.position) - plane;
                float lean = Mathf.Min(Mathf.Clamp(sd - legLen * 0.90f, 0f, 0.040f * k), Mathf.Max(0f, free - Clear)) * e;
                if (lean > 1e-4f) { Back(-lean); foot = _r.F.position; sd -= lean; }
                // the place on the glass nearest the marker that his leg reaches (his pads there, his ankle behind them)
                var aim = Aim - N * D(Aim); var ankle = aim - (pc - N * Vector3.Dot(pc, N)) + N * plane;
                bool reach = sd < legLen; var under = _r.U.position - N * sd;
                float rad = reach ? Mathf.Sqrt(Mathf.Max(0f, legLen * legLen - sd * sd)) * 0.97f : 0f;
                var off = ankle - under; off -= N * Vector3.Dot(off, N); if (off.magnitude > rad) off = off.normalized * rad;
                ankle = under + off;
                var at = Vector3.Lerp(foot, ankle, e) + N * (Mathf.Sin(e * Mathf.PI) * 0.03f * k);
                _r.F.rotation = Quaternion.Slerp(rot, full, e);
                Solve(_r, at, transform.right);
                for (int i = 0; i < 3; i++) { float g = Nearest(_r); if (g >= Gap - 1e-4f) break; Solve(_r, _r.F.position + N * (Gap - g + 0.0005f), transform.right); }
            }
            // 3. the glass is solid: the last word, on the mesh that is drawn this frame. A paw still too near is drawn back by itself;
            // anything else (or what is left after that) moves all of him back, the paw staying where it is on the glass
            float near = 9f; Vector3 where = transform.position;
            for (int i = 0; i < 5; i++)
            {
                if (!Bake()) break;
                near = NearestDrawn(out where); if (near >= Gap - 2e-4f) break;
                float need = Gap - near + 1e-4f;
                bool paw = _w > 0.001f && (where - _r.F.position).magnitude < 0.075f * k;
                if (i == 4) { Back(need); near += need; where += Out * need; }
                else if (paw) Solve(_r, _r.F.position + N * need, transform.right);
                else { var keep = _r.F.position; Back(need); if (_w > 0.001f) Solve(_r, keep, transform.right); }
            }
            if (_w > 0.001f)
            {
                float gap = Nearest(_r);
                Touching = e > 0.96f && gap < 0.008f; if (e > 0.96f) TouchGap = gap;
                if (Touching && !_wasOn)
                {
                    _touches++; _touchWorst = Mathf.Max(_touchWorst, gap); _touchBest = Mathf.Min(_touchBest, gap);
                    var c = Centre(_r); Cut.PawTouched(c - N * D(c));
                }
            }
            _wasOn = Touching;
            if (check) { if (Bake()) near = NearestDrawn(out where); Measure(near, where); }
        }
        Vector3 Centre(Leg g) { var c = Vector3.zero; foreach (var p in g.Pad) c += g.F.TransformPoint(p); return c / Mathf.Max(1, g.Pad.Count); }

        /// <summary>The frame as it is drawn: both paws and all of him against the glass (nothing moves him after this).</summary>
        void Measure(float b, Vector3 at)
        {
            _frames++;
            string Where() => $"cut {_cuts}, mood {Cut.Now} at {Cut.MoodTime:0.00} s, reach {_w:0.00}, turned {Vector3.SignedAngle(-Out, Vector3.ProjectOnPlane(transform.forward, Vector3.up), Vector3.up):0.0} deg from square, {Cut.DeskShift * 100f:0} cm along the desk, moved back {_push * 1000f:0.0} mm";
            float paw = 9f; string which = "-";
            foreach (var (g, n) in new[] { (_l, "left paw"), (_r, "right paw") })
            {
                if (g.F == null) continue;
                if (Over(g.F.position) && D(g.F.position) < paw) { paw = D(g.F.position); which = n; }
                foreach (var p in g.Pad) { var q = g.F.TransformPoint(p); if (Over(q) && D(q) < paw) { paw = D(q); which = n; } }
            }
            if (paw < _worst) { _worst = paw; _worstAt = $"{which}, {Where()}"; }
            if (paw < 0f) { _behind++; if (_behind <= 12) QF45Watch.Log($"PAW ON SCREEN (QF46 3): {which} {-paw * 1000f:0.0} mm BEHIND the glass ({Where()})"); }
            if (b < _worstBody) { _worstBody = b; _worstBodyAt = $"{transform.InverseTransformPoint(at)} from his root, {Where()}"; }
            if (b < 0f) { _bodyBehind++; if (_bodyBehind <= 12) QF45Watch.Log($"PAW ON SCREEN (QF46 3): part of him {-b * 1000f:0.0} mm BEHIND the glass at {transform.InverseTransformPoint(at)} from his root ({Where()})"); }
        }
        /// <summary>One line per cut at the desk (what the capture shows).</summary>
        public string Report() => $"PAW ON SCREEN (QF46 3): {(Touching ? "the paw is on the glass" : "the paw is not on the glass")} - its drawn surface {TouchGap * 1000f:0.0} mm in front of it ({_r.Pad.Count} measured points), the aim {(D(Aim) * 1000f):0.0} mm off the plane";
    }
}
