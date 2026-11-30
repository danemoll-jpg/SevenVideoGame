using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Seven
{
    /// <summary>QF46 (3): the sensor map's drawing layer - thick lines and filled shapes in shades of gray in one mesh, clipped by the
    /// map's RectMask2D. Canvas units are millimetres on the display.</summary>
    public class SensorLines : MaskableGraphic
    {
        struct Seg { public Vector2 A, B; public float W, V; }
        readonly List<Seg> _segs = new List<Seg>(); readonly List<(float v, Vector2[] p)> _polys = new List<(float, Vector2[])>();
        public int Count => _segs.Count;
        public void Clear() { _segs.Clear(); _polys.Clear(); }
        /// <summary>A line of width w (mm) and brightness v (0..1).</summary>
        public void Add(Vector2 a, Vector2 b, float w, float v) { if (_segs.Count < 14000) _segs.Add(new Seg { A = a, B = b, W = w, V = Mathf.Clamp01(v) }); }
        /// <summary>A filled convex shape (drawn in the order it was added).</summary>
        public void Poly(float v, Vector2[] p) { _polys.Add((Mathf.Clamp01(v), p)); _segs.Add(new Seg { W = -1f, V = _polys.Count - 1 }); }
        public void Done() { SetVerticesDirty(); }
        /// <summary>The mask clips this layer's pixels but never switches it off by its rectangle: the ground layer's rectangle scrolls
        /// far outside the map while its lines are on it.</summary>
        public override void Cull(Rect clipRect, bool validRect) { canvasRenderer.cull = false; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var s in _segs)
            {
                if (vh.currentVertCount > 64000) break;
                if (s.W < 0f)
                {
                    var (v, p) = _polys[Mathf.RoundToInt(s.V)]; var pc = new Color(v, v, v, 1f) * color; int b0 = vh.currentVertCount;
                    foreach (var q in p) vh.AddVert(q, pc, Vector2.zero);
                    for (int i = 1; i + 1 < p.Length; i++) vh.AddTriangle(b0, b0 + i, b0 + i + 1);
                    continue;
                }
                var d = s.B - s.A; float len = d.magnitude; if (len < 1e-4f) continue;
                var n = new Vector2(-d.y, d.x) / len * s.W * 0.5f; var e = d / len * s.W * 0.25f;
                var c = new Color(s.V, s.V, s.V, 1f) * color; int b = vh.currentVertCount;
                vh.AddVert(s.A - e - n, c, Vector2.zero); vh.AddVert(s.A - e + n, c, Vector2.zero); vh.AddVert(s.B + e + n, c, Vector2.zero); vh.AddVert(s.B + e - n, c, Vector2.zero);
                vh.AddTriangle(b, b + 1, b + 2); vh.AddTriangle(b, b + 2, b + 3);
            }
        }
    }
}
