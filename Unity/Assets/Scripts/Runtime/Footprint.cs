using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF70 (4): a crystal holder's whole visible footprint - the 2-D convex hull (x, z) of every vertex of every mesh drawn under it
    /// (HandClearCheck.HolderMeshes: the holder's renderers + the small static meshes right round the crystal), all heights above the
    /// floor. Its vertical volume is what her hands must stay out of during a take (HAND CLEAR), and its edge toward her sets where
    /// she stands for the telekinetic lift (RuneTake).
    /// </summary>
    public class Footprint
    {
        readonly List<Vector2> _hull = new List<Vector2>();
        public float Floor, Top = -1e9f;
        public int Count => _hull.Count;

        public static Footprint Of(Transform rune, Transform holder, float floorY)
        {
            var f = new Footprint { Floor = floorY };
            if (rune == null) return f;
            float bottom = RuneTake.RuneBottom(rune);
            var pts = new List<Vector2>();
            foreach (var mf in HandClearCheck.HolderMeshes(rune, holder))
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) { var mr = mf.GetComponent<Renderer>(); if (mr != null) { var b = mr.bounds; if (b.max.y > floorY + 0.03f) { pts.Add(new Vector2(b.min.x, b.min.z)); pts.Add(new Vector2(b.max.x, b.min.z)); pts.Add(new Vector2(b.min.x, b.max.z)); pts.Add(new Vector2(b.max.x, b.max.z)); if (b.max.y <= bottom + 0.01f) f.Top = Mathf.Max(f.Top, b.max.y); } } continue; }
                var m = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = m.MultiplyPoint3x4(v);
                    if (w.y <= floorY + 0.03f) continue;                         // the floor itself is no holder
                    pts.Add(new Vector2(w.x, w.z));
                    if (w.y <= bottom + 0.01f) f.Top = Mathf.Max(f.Top, w.y);
                }
            }
            f.Build(pts);
            if (f.Top < -1e8f) f.Top = bottom;
            return f;
        }

        void Build(List<Vector2> p)
        {
            _hull.Clear();
            if (p.Count < 3) { _hull.AddRange(p); return; }
            p.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            var h = new List<Vector2>();
            foreach (var q in p) { while (h.Count >= 2 && Cross(h[h.Count - 2], h[h.Count - 1], q) <= 0f) h.RemoveAt(h.Count - 1); h.Add(q); }
            int lo = h.Count + 1;
            for (int i = p.Count - 2; i >= 0; i--) { var q = p[i]; while (h.Count >= lo && Cross(h[h.Count - 2], h[h.Count - 1], q) <= 0f) h.RemoveAt(h.Count - 1); h.Add(q); }
            h.RemoveAt(h.Count - 1);
            _hull.AddRange(h);
        }

        /// <summary>How far the footprint reaches from <paramref name="axis"/> in direction <paramref name="dir"/> (flat; 0 if empty).</summary>
        public float Support(Vector3 axis, Vector3 dir)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 1e-6f || _hull.Count == 0) return 0f; dir.Normalize();
            float best = 0f; foreach (var q in _hull) best = Mathf.Max(best, (q.x - axis.x) * dir.x + (q.y - axis.z) * dir.z);
            return best;
        }

        /// <summary>Signed distance (m) from <paramref name="p"/>'s (x, z) to the footprint's outline: negative inside.</summary>
        public float Signed(Vector3 p)
        {
            if (_hull.Count < 3) return 1e9f;
            var q = new Vector2(p.x, p.z); bool inside = true; float d = float.MaxValue;
            for (int i = 0; i < _hull.Count; i++)
            {
                var a = _hull[i]; var b = _hull[(i + 1) % _hull.Count]; var e = b - a;
                float cr = e.x * (q.y - a.y) - e.y * (q.x - a.x); if (cr < 0f) inside = false;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, e) / Mathf.Max(1e-8f, e.sqrMagnitude));
                d = Mathf.Min(d, (a + e * t - q).magnitude);
            }
            return inside ? -d : d;
        }
    }
}
