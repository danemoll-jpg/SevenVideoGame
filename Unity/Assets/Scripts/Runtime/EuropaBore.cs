using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (9, Dan): the outer wall of Tunneler's dock - blue-grey ice over rock with frost, in the base's riveted frame (the frame is
    /// built by FightDemoBuilderEuropaQF69) - and the bore his drill rig cuts through it. Why it changed: rc27's wall was QF40's
    /// <c>Strata</c> courses (rectangular blocks in horizontal beds with dark joint lines: it read as a brick wall in an ice base) and its
    /// bore a fixed 2.9 m ring, far smaller than the rig. Now the wall face is one surface (the same function at build time and at
    /// runtime: <see cref="Faces"/>), and the hole in it is cut at runtime round the rig's measured cross-section: it grows with the
    /// cone as the rig drives in (<see cref="Grow"/>, told by <see cref="BoreFit"/> every frame), up to the rig's full size plus a
    /// margin; behind it a ribbed tunnel of that radius, a crushed-ice floor, a dark end and frost on the rim.
    /// Local space: x = world x, y = up, the wall plane at z = 0, the dock on the -z side.
    /// </summary>
    public class EuropaBore : MonoBehaviour
    {
        public MeshFilter Ice, Rock, Frost;          // the wall's three faces (one surface, split by material)
        public float X0 = -4f, X1 = 8f, Y0 = -0.4f, Y1 = 6.6f;
        public Vector2 Centre = new Vector2(0f, 1.9f);
        public int Seed = 69;
        public Material TubeMat, DarkMat, FrostMat;
        public float Radius { get; private set; }
        public float Final { get; private set; }
        public float Depth { get; private set; }
        public bool Opened => Radius > 0.01f;
        Transform _tunnel, _rim;

        // ------------------------------------------------------------------ the wall's surface (shared by the builder)
        static float Bump(float x, float y, int seed) => 0.16f * Mathf.PerlinNoise(x * 0.33f + seed * 0.71f, y * 0.33f + 3.1f) + 0.05f * Mathf.PerlinNoise(x * 1.4f + 11f, y * 1.4f + seed * 0.13f);
        static float RockLine(float x, int seed) => 1.05f + 0.4f * Mathf.Sin(x * 0.83f + seed) + 0.22f * Mathf.Sin(x * 2.1f + 1.7f);
        static float FrostTop(float x) => 0.85f + 0.3f * Mathf.Sin(x * 1.6f + 0.4f);

        /// <summary>The wall face with a round hole of radius r at c (r = 0: whole). Three meshes: ice, rock, frost. Every triangle on its
        /// own vertices, facing the dock (-z); degenerate ones left out (no zero normals).</summary>
        public static Mesh[] Faces(float x0, float x1, float y0, float y1, Vector2 c, float r, int seed)
        {
            var angles = new List<float>();
            for (int i = 0; i < 80; i++) angles.Add(i * 360f / 80f);
            foreach (var k in new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) })
            { float a = Mathf.Atan2(k.y - c.y, k.x - c.x) * Mathf.Rad2Deg; if (a < 0f) a += 360f; angles.Add(a); }
            angles.Sort();
            Vector2 Edge(Vector2 d)
            {
                float t = float.MaxValue;
                if (d.x > 1e-5f) t = Mathf.Min(t, (x1 - c.x) / d.x); if (d.x < -1e-5f) t = Mathf.Min(t, (x0 - c.x) / d.x);
                if (d.y > 1e-5f) t = Mathf.Min(t, (y1 - c.y) / d.y); if (d.y < -1e-5f) t = Mathf.Min(t, (y0 - c.y) / d.y);
                return c + d * Mathf.Max(0f, t);
            }
            const int K = 10;
            var ring = new Vector3[angles.Count + 1, K + 1];
            for (int i = 0; i <= angles.Count; i++)
            {
                float a = angles[i % angles.Count] * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var outer = Edge(d); float ro = (outer - c).magnitude, ri = Mathf.Min(r, Mathf.Max(0f, ro - 0.02f));
                for (int k = 0; k <= K; k++)
                {
                    float s = Mathf.Pow(k / (float)K, 1.35f), rr = Mathf.Lerp(ri, ro, s); var p = c + d * rr;
                    float z = -Bump(p.x, p.y, seed);
                    if (r > 0.01f) { float lip = Mathf.Clamp01(1f - (rr - r) / 0.9f); z *= 1f - lip * lip; }   // the ice round the hole broken in (a shallow funnel meeting the tunnel's mouth at z 0)
                    ring[i, k] = new Vector3(p.x, p.y, z);
                }
            }
            var lists = new[] { (new List<Vector3>(), new List<int>()), (new List<Vector3>(), new List<int>()), (new List<Vector3>(), new List<int>()) };
            void Tri(int m, Vector3 a, Vector3 b, Vector3 d)
            {
                if (Vector3.Cross(b - a, d - a).sqrMagnitude < 1e-10f) return;
                var (v, t) = lists[m]; int n = v.Count; v.Add(a); v.Add(b); v.Add(d); t.Add(n); t.Add(n + 1); t.Add(n + 2);
            }
            for (int i = 0; i < angles.Count; i++)
                for (int k = 0; k < K; k++)
                {
                    Vector3 A = ring[i, k], B = ring[i, k + 1], C = ring[i + 1, k + 1], D = ring[i + 1, k];
                    var m = (A + B + C + D) * 0.25f; float dc = new Vector2(m.x - c.x, m.y - c.y).magnitude;
                    int mat = m.y < y0 + RockLine(m.x, seed) ? 1                                                               // rock underneath
                        : m.y > y1 - FrostTop(m.x) || Mathf.PerlinNoise(m.x * 0.55f + 40f, m.y * 0.55f + seed) > 0.66f || (r > 0.01f && dc < r + 0.35f) ? 2   // frost: the top, patches, the rim
                        : 0;
                    Tri(mat, A, D, B); Tri(mat, D, C, B);   // (faces -z: toward the dock)
                }
            var res = new Mesh[3];
            for (int q = 0; q < 3; q++)
            {
                var (v, t) = lists[q]; var mesh = new Mesh { name = "DockWallFace" + q };
                if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v); mesh.SetTriangles(t, 0);
                var uv = new List<Vector2>(v.Count); foreach (var p in v) uv.Add(new Vector2(p.x * 0.25f, p.y * 0.25f)); mesh.SetUVs(0, uv);
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); res[q] = mesh;
            }
            return res;
        }

        // ------------------------------------------------------------------ runtime
        /// <summary>Before the drive: where the hole is centred (local, from the rig's measured cross-section), its final radius (the rig's
        /// need + a margin) and how deep the tunnel behind it goes. The tunnel is built now and shown at the first contact.</summary>
        public void Prepare(Vector2 centre, float finalRadius, float depth)
        {
            Centre = centre; Final = finalRadius; Depth = depth; Radius = 0f;
            Remesh();
            if (_tunnel != null) Destroy(_tunnel.gameObject);
            _tunnel = new GameObject("BoreTunnel").transform; _tunnel.SetParent(transform, false); _tunnel.localPosition = new Vector3(centre.x, centre.y, 0f);
            Part("BoreTube", Tube(finalRadius, depth), TubeMat, _tunnel);
            Part("BoreDark", Disc(finalRadius * 1.06f, depth), DarkMat, _tunnel);
            float h = -centre.y;                                                       // the dock floor (local y 0) in the tunnel's frame
            if (h > -finalRadius + 0.2f)
            {
                float w = Mathf.Sqrt(Mathf.Max(0f, finalRadius * finalRadius - h * h)) - 0.05f;
                Part("BoreFloor", Strip(-w, w, h + 0.02f, 0.05f, depth), FrostMat != null ? FrostMat : TubeMat, _tunnel);
            }
            _tunnel.gameObject.SetActive(false);
            _rim = new GameObject("BoreFrostRim").transform; _rim.SetParent(transform, false); _rim.localPosition = new Vector3(centre.x, centre.y, 0f);
            Part("Rim", RimRing(finalRadius, Seed), FrostMat, _rim);
            _rim.gameObject.SetActive(false);
        }
        static void Part(string n, Mesh m, Material mat, Transform parent)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>The rig needs r through the wall now: the hole opens to it (with a little ice broken away round it), never past Final.</summary>
        public void Grow(float need)
        {
            if (need <= 0f) return;
            float want = Mathf.Min(Final, need + 0.12f);
            if (want <= Radius + 0.015f) return;
            if (!Opened && _tunnel != null) _tunnel.gameObject.SetActive(true);
            Radius = want; Remesh();
        }
        /// <summary>After the rig is through: the hole at its full size, frost on its rim.</summary>
        public void Finish()
        {
            if (_tunnel != null) _tunnel.gameObject.SetActive(true);
            if (Final > Radius) { Radius = Final; Remesh(); }
            if (_rim != null) _rim.gameObject.SetActive(true);
        }
        public Vector3 CentreWorld => transform.TransformPoint(new Vector3(Centre.x, Centre.y, 0f));

        void Remesh()
        {
            var f = Faces(X0, X1, Y0, Y1, Centre, Radius, Seed);
            if (Ice != null) Ice.sharedMesh = f[0]; if (Rock != null) Rock.sharedMesh = f[1]; if (Frost != null) Frost.sharedMesh = f[2];
        }

        // the tunnel: ribbed by the drill (every 0.5 m a shallow groove outward - never narrower than r), seen from inside
        static Mesh Tube(float r, float depth)
        {
            var v = new List<Vector3>(); var t = new List<int>(); const int S = 40;
            var zs = new List<float>(); var rs = new List<float>();
            for (float z = 0f; z < depth; z += 0.25f) { zs.Add(z); rs.Add(Mathf.RoundToInt(z / 0.25f) % 2 == 1 ? r * 1.045f : r); }
            zs.Add(depth); rs.Add(r);
            for (int j = 0; j < zs.Count; j++) for (int i = 0; i <= S; i++) { float a = i * Mathf.PI * 2f / S; v.Add(new Vector3(Mathf.Cos(a) * rs[j], Mathf.Sin(a) * rs[j], zs[j])); }
            for (int j = 0; j < zs.Count - 1; j++)
                for (int i = 0; i < S; i++)
                {
                    int a = j * (S + 1) + i, b = a + 1, c = a + (S + 1), d = c + 1;
                    t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d);       // (faces the axis)
                }
            var m = new Mesh { name = "BoreTube" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        static Mesh Disc(float r, float z)
        {
            var v = new List<Vector3> { new Vector3(0f, 0f, z) }; var t = new List<int>(); const int S = 40;
            for (int i = 0; i <= S; i++) { float a = i * Mathf.PI * 2f / S; v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z)); }
            for (int i = 0; i < S; i++) { t.Add(0); t.Add(i + 2); t.Add(i + 1); }   // (faces -z: back toward the dock)
            var m = new Mesh { name = "BoreDark" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        static Mesh Strip(float xa, float xb, float y, float z0, float z1)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (float z = z0; z < z1; z += 1f)
            {
                float zb = Mathf.Min(z1, z + 1f); int n = v.Count;
                v.Add(new Vector3(xa, y, z)); v.Add(new Vector3(xb, y, z)); v.Add(new Vector3(xb, y, zb)); v.Add(new Vector3(xa, y, zb));
                t.Add(n); t.Add(n + 2); t.Add(n + 1); t.Add(n); t.Add(n + 3); t.Add(n + 2);   // (faces up)
            }
            var m = new Mesh { name = "BoreFloor" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        /// <summary>Frost on the rim: a broken crust 0.45 m wide round the hole, standing a little proud of the wall.</summary>
        static Mesh RimRing(float r, int seed)
        {
            var v = new List<Vector3>(); var t = new List<int>(); const int S = 72;
            for (int i = 0; i < S; i++)
            {
                float a0 = i * Mathf.PI * 2f / S, a1 = (i + 1) * Mathf.PI * 2f / S;
                float w0 = 0.25f + 0.25f * Mathf.PerlinNoise(i * 0.31f + seed, 2f), w1 = 0.25f + 0.25f * Mathf.PerlinNoise((i + 1) * 0.31f + seed, 2f);
                Vector3 P(float a, float rr, float z) => new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, z);
                Vector3 A = P(a0, r, -0.05f), B = P(a0, r + w0, -0.27f), C = P(a1, r + w1, -0.27f), D = P(a1, r, -0.05f);   // (just in front of the broken funnel)
                int n = v.Count; v.Add(A); v.Add(B); v.Add(C); v.Add(D);
                t.Add(n); t.Add(n + 3); t.Add(n + 1); t.Add(n + 3); t.Add(n + 2); t.Add(n + 1);   // (faces the dock)
            }
            var m = new Mesh { name = "BoreRim" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
    }
}
