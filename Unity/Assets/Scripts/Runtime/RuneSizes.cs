using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF24 (20) - the six runes in one table: their real size (span = twice the vertex radius) and the face distance the touch
    /// code frames with. The build check (FightDemoBuilderQF24Checks.RuneTouchCheck) builds each mesh and measures, along eight
    /// horizontal reach directions at the touch height, where the real surface is: the face constant must lie within those
    /// distances (never deeper - fingertips inside - and never short of every face), and a hand-held rune may not be bigger than
    /// <see cref="MaxSpan"/> (Dan: "about hand-span to forearm-size against her"). In play the touch itself is corrected onto the
    /// mesh surface (VisionTouch.SurfaceGap) and logged.
    /// </summary>
    public static class RuneSizes
    {
        /// <summary>QF50 (9) - ONE size for all seven runes (Dan: "sometimes very large, sometimes not"): every rune is drawn inside the
        /// same 15 cm sphere - vertex radius <see cref="R"/> = 7.5 cm, the Moon's hand-held dodecahedron (MoonLayout.ShapeRadius) -
        /// on its holder, in her hands, in her rune case, on the saucer's display ring and on the finale's pedestals. Nothing scales
        /// during a pickup, a vision, a carry or the move into the case (QF45 9 shrank each one into the case, and QF24 20 / QF45 9 had
        /// sized each world's rune to its own holder: 0.2 m to 1.8 m). Holders are sized to this rune, never the other way round.</summary>
        public const float R = MoonLayout.ShapeRadius, Span = R * 2f;
        /// <summary>Each shape's vertex radius = <see cref="R"/> (the sphere's radius too). The names stay for the callers.</summary>
        public const float OctaR = R, SphereR = R, IcoR = R, CuboR = R, TetraR = R;
        /// <summary>The cube's circumradius = R (its side = 2R / sqrt 3, 8.7 cm).</summary>
        public static float CubeSide => R * 2f / Mathf.Sqrt(3f);
        /// <summary>QF50 (9): a rune's world-space size = twice the furthest vertex from its centre (the circumscribed sphere).</summary>
        public static float Measure(Transform rune)
        {
            if (rune == null) return 0f;
            float best = 0f; var c = rune.position;
            foreach (var mf in rune.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.name.Contains("Light") || mf.name.Contains("Glow") || mf.name.Contains("Halo")) continue;
                foreach (var v in mf.sharedMesh.vertices) best = Mathf.Max(best, (mf.transform.TransformPoint(v) - c).magnitude);
            }
            return best * 2f;
        }
        static readonly List<string> _sizes = new List<string>(); static readonly List<float> _all = new List<float>(); static int _bad;
        /// <summary>QF50 (9): RUNE SIZE - the rune measured on its holder, in her hands and in the case (or wherever it is kept).</summary>
        public static void Report(string chapter, float onHolder, float inHands, float inCase)
        {
            float lo = Mathf.Min(onHolder, Mathf.Min(inHands, inCase)), hi = Mathf.Max(onHolder, Mathf.Max(inHands, inCase));
            bool same = hi - lo <= 0.05f * Span && Mathf.Abs(hi - Span) <= 0.05f * Span;
            if (!same) _bad++;
            _all.Add(onHolder); _all.Add(inHands); _all.Add(inCase);
            var l = $"RUNE SIZE (QF50 9) {chapter}: on its holder {onHolder * 100f:0.0} cm, in her hands {inHands * 100f:0.0} cm, in the case {inCase * 100f:0.0} cm (every rune {Span * 100f:0} cm, within 5 %) - {(same ? "PASS" : "FAIL")}";
            _sizes.Add(l); Debug.Log("[Seven] " + l); if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log(l);
        }
        public static bool AnySize => _sizes.Count > 0;
        public static string SizeSummary()
        {
            float lo = 9f, hi = 0f; foreach (var x in _all) { lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x); }
            return $"RUNE SIZE (QF50 9) SUMMARY: {_sizes.Count} rune(s) measured, failed {_bad} (must be 0); across chapters {lo * 100f:0.0}..{hi * 100f:0.0} cm";
        }
        public const float MaxSpan = 0.5f;
        public struct Rune { public string name, world; public float size, face; public bool handHeld, touched; public System.Func<Mesh> mesh; }
        public static List<Rune> Table() => new List<Rune>
        {
            new Rune { name = "dodecahedron", world = "the Moon", size = MoonLayout.ShapeRadius * 2f, face = MoonLayout.ShapeRadius * 0.7947f, handHeld = true, touched = true, mesh = () => ElarimShape.BodyMesh(MoonLayout.ShapeRadius) },
            new Rune { name = "cube", world = "Venus", size = Span, face = R * 0.5774f, handHeld = true, touched = true, mesh = () => RecordSet.Cube(R) },
            new Rune { name = "icosahedron", world = "Europa", size = IcoR * 2f, face = IcoR * 0.83f, handHeld = true, touched = true, mesh = () => Icosahedron.Mesh(IcoR) },
            new Rune { name = "tetrahedron", world = "Mars", size = Span, face = R * 0.356f, handHeld = true, touched = true, mesh = () => Tetrahedron.Mesh(R) },   // QF50 (2): taken like every other
            new Rune { name = "cuboctahedron", world = "the asteroid", size = CuboR * 2f, face = CuboR * 0.78f, handHeld = true, touched = true, mesh = () => Cuboctahedron.Mesh(CuboR) },
            new Rune { name = "octahedron", world = "the mothership", size = OctaR * 2f, face = OctaR * 0.7071f / 1.12f, handHeld = true, touched = true, mesh = () => Octahedron.Mesh(OctaR) },
            new Rune { name = "sphere", world = "Cattalus", size = SphereR * 2f, face = SphereR, handHeld = true, touched = true, mesh = () => CattalusSphere.Mesh(SphereR) },
        };
        /// <summary>The real surface along 8 horizontal directions at the touch height (a little above the centre): min / max.</summary>
        public static (float min, float max) FaceRange(Mesh m, float lift = 0.02f)
        {
            float lo = float.MaxValue, hi = 0f; var v = m.vertices; var t = m.triangles;
            for (int k = 0; k < 8; k++)
            {
                var dir = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                var o = -dir * 5f + Vector3.up * lift; float best = float.MaxValue;
                for (int i = 0; i + 2 < t.Length; i += 3) if (Ray(o, dir, v[t[i]], v[t[i + 1]], v[t[i + 2]], out float d) && d < best) best = d;
                if (best == float.MaxValue) continue;
                float face = 5f - best; lo = Mathf.Min(lo, face); hi = Mathf.Max(hi, face);
            }
            return (lo, hi);
        }
        /// <summary>For the build check: how far the touch's face constant is from the real surface range (0 = within it) and
        /// whether it would put the fingertips INSIDE the mesh (deeper than the nearest face).</summary>
        public static (float gap, bool inside) TouchGap(string name)
        {
            foreach (var r in Table())
            {
                if (r.name != name) continue;
                var m = r.mesh(); if (m == null) return (1f, false);
                var (lo, hi) = FaceRange(m);
                if (r.face < lo - 0.01f) return (lo - r.face, true);
                if (r.face > hi + 0.01f) return (r.face - hi, false);
                return (0f, false);
            }
            return (1f, false);
        }
        static bool Ray(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float dist)
        {
            dist = 0f; var e1 = b - a; var e2 = c - a; var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h);
            if (Mathf.Abs(det) < 1e-8f) return false;
            float f = 1f / det; var s = o - a; float u = f * Vector3.Dot(s, h); if (u < 0f || u > 1f) return false;
            var q = Vector3.Cross(s, e1); float w = f * Vector3.Dot(d, q); if (w < 0f || u + w > 1f) return false;
            dist = f * Vector3.Dot(e2, q); return dist > 0f;
        }
    }
}
