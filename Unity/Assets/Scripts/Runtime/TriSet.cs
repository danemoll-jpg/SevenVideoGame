using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>QF48: the drawn triangles of a fixed place (both sides), for exact tests without physics - the same code at build time
    /// and in play: does a line cross anything, how near is the nearest surface.</summary>
    public class TriSet
    {
        class Part { public string Name; public Bounds B; public Vector3[] V; public int[] T; }
        readonly List<Part> _parts = new List<Part>();
        public int Triangles { get; private set; }
        public int Parts => _parts.Count;

        public static TriSet Of(Transform root, System.Func<MeshRenderer, bool> take = null)
        {
            var s = new TriSet();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>(); if (r == null || !r.enabled || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                if (take != null && !take(r)) continue;
                s.Add(mf);
            }
            return s;
        }
        public void Add(MeshFilter mf)
        {
            var v = mf.sharedMesh.vertices; if (v.Length == 0) return; var m = mf.transform.localToWorldMatrix;
            var b = new Bounds(m.MultiplyPoint3x4(v[0]), Vector3.zero);
            for (int i = 0; i < v.Length; i++) { v[i] = m.MultiplyPoint3x4(v[i]); b.Encapsulate(v[i]); }
            var t = mf.sharedMesh.triangles; Triangles += t.Length / 3;
            _parts.Add(new Part { Name = mf.name, B = b, V = v, T = t });
        }
        /// <summary>The first surface the line from a to b crosses.</summary>
        public bool Hit(Vector3 a, Vector3 b, out string name)
        {
            name = null; var d = b - a; float len = d.magnitude; if (len < 1e-4f) return false; d /= len; var ray = new Ray(a, d); float best = len;
            foreach (var p in _parts)
            {
                if (!p.B.Contains(a) && (!p.B.IntersectRay(ray, out float bd) || bd > best)) continue;
                var v = p.V; var t = p.T;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    var a0 = v[t[i]]; var e1 = v[t[i + 1]] - a0; var e2 = v[t[i + 2]] - a0;
                    var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h); if (det > -1e-9f && det < 1e-9f) continue;
                    float f = 1f / det; var s = a - a0; float u = f * Vector3.Dot(s, h); if (u < 0f || u > 1f) continue;
                    var q = Vector3.Cross(s, e1); float w = f * Vector3.Dot(d, q); if (w < 0f || u + w > 1f) continue;
                    float k = f * Vector3.Dot(e2, q); if (k > 1e-4f && k < best) { best = k; name = p.Name; }
                }
            }
            return name != null;
        }
        /// <summary>The distance to the nearest surface (max if nothing is nearer).</summary>
        public float Near(Vector3 p, float max, out string name)
        {
            name = null; float best = max * max;
            foreach (var part in _parts)
            {
                if (part.B.SqrDistance(p) > best) continue;
                var v = part.V; var t = part.T;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    float d = (Closest(p, v[t[i]], v[t[i + 1]], v[t[i + 2]]) - p).sqrMagnitude;
                    if (d < best) { best = d; name = part.Name; }
                }
            }
            return Mathf.Sqrt(best);
        }
        public static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var ab = b - a; var ac = c - a; var ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return a;
            var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / Mathf.Max(1e-12f, d1 - d3));
            var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / Mathf.Max(1e-12f, d2 - d6));
            float va = d3 * d6 - d5 * d4; if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / Mathf.Max(1e-12f, (d4 - d3) + (d5 - d6)));
            float den = 1f / Mathf.Max(1e-12f, va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
        }
    }
}
