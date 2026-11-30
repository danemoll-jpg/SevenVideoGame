using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>QF46: what is DRAWN in the level, triangle by triangle - every MeshRenderer that is on screen material (collider or
    /// not, every scene, the saucer too). The earlier checks asked the ground-height function (Ground.Height), the colliders or the
    /// camera's occluder copies; a prop without a collider, or a step that was never built, looked the same to them. A mesh that is
    /// not readable counts as its box. Check runs only.</summary>
    public static class DrawnMesh
    {
        public class Tris { public Vector3[] V; public int[] T; public Bounds B; public bool Exact; }
        static readonly Dictionary<Mesh, Tris> _tris = new Dictionary<Mesh, Tris>();
        static readonly List<MeshRenderer> _all = new List<MeshRenderer>();
        static float _at = -99f; static int _scene = -1;

        public static Tris Of(Mesh m)
        {
            if (m == null) return null;
            if (_tris.TryGetValue(m, out var d)) return d;
            d = new Tris { B = m.bounds };
            if (m.isReadable) { d.V = m.vertices; d.T = m.triangles; d.Exact = true; }
            else
            {
                var c = m.bounds.center; var e = m.bounds.extents; d.V = new Vector3[8];
                for (int i = 0; i < 8; i++) d.V[i] = c + new Vector3((i & 1) != 0 ? e.x : -e.x, (i & 2) != 0 ? e.y : -e.y, (i & 4) != 0 ? e.z : -e.z);
                d.T = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 };
            }
            _tris[m] = d; return d;
        }
        /// <summary>Is it drawn now?</summary>
        public static bool Drawn(Renderer r) => r != null && r.enabled && !r.forceRenderingOff && r.gameObject.activeInHierarchy;
        /// <summary>A surface (not a glow, a haze sheet, grass or a decal of light).</summary>
        public static bool Surface(Renderer r)
        {
            var m = r.sharedMaterial; if (m == null) return false;
            if (m.shader != null && (m.shader.name.Contains("Additive") || m.shader.name.Contains("Grass"))) return false;
            if (m.renderQueue > 2500 && !r.name.Contains("Glass")) return false;      // a glass floor / window is something to stand on or hit
            return !r.name.StartsWith("Grass");
        }
        static void Refresh()
        {
            int sc = SceneManager.GetActiveScene().GetHashCode();
            if (sc == _scene && Time.unscaledTime - _at < 2f) return;
            if (sc != _scene) _tris.Clear();
            _scene = sc; _at = Time.unscaledTime; _all.Clear();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (Surface(r) && r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null) _all.Add(r);
        }
        /// <summary>The drawn surfaces whose bounds meet <paramref name="b"/>, without anything under the given roots.</summary>
        public static List<MeshRenderer> Near(Bounds b, params Transform[] without)
        {
            Refresh(); var l = new List<MeshRenderer>();
            foreach (var r in _all)
            {
                if (r == null || !Drawn(r) || !r.bounds.Intersects(b)) continue;
                bool skip = false; if (without != null) foreach (var w in without) if (w != null && r.transform.IsChildOf(w)) { skip = true; break; }
                if (!skip) l.Add(r);
            }
            return l;
        }
        /// <summary>The nearest drawn triangle along a ray (both faces), among <paramref name="set"/>.</summary>
        public static bool Ray(List<MeshRenderer> set, Vector3 o, Vector3 dir, float len, out float dist, out MeshRenderer hit)
        {
            dist = len; hit = null; dir.Normalize();
            foreach (var r in set)
            {
                if (r == null || !Drawn(r)) continue;
                if (!r.bounds.Contains(o) && (!r.bounds.IntersectRay(new Ray(o, dir), out float bd) || bd > dist)) continue;
                var d = Of(r.GetComponent<MeshFilter>().sharedMesh); if (d == null) continue;
                var m = r.transform.worldToLocalMatrix; var lo = m.MultiplyPoint3x4(o); var ld = m.MultiplyVector(dir);      // not normalized: t stays in world metres
                for (int i = 0; i + 2 < d.T.Length; i += 3)
                    if (RayTri(lo, ld, d.V[d.T[i]], d.V[d.T[i + 1]], d.V[d.T[i + 2]], out float t) && t < dist) { dist = t; hit = r; }
            }
            return hit != null;
        }
        public static bool RayTri(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t)
        {
            t = 0f; var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p);
            if (det > -1e-12f && det < 1e-12f) return false;
            float inv = 1f / det; var s = o - a; float u = Vector3.Dot(s, p) * inv; if (u < 0f || u > 1f) return false;
            var q = Vector3.Cross(s, e1); float v = Vector3.Dot(d, q) * inv; if (v < 0f || u + v > 1f) return false;
            t = Vector3.Dot(e2, q) * inv; return t > 1e-5f;
        }
        /// <summary>Does a triangle (already in the box's own space, the box centred at 0) touch a box of half size h? (separating axes)</summary>
        public static bool TriBox(Vector3 h, Vector3 a, Vector3 b, Vector3 c)
        {
            if (Mathf.Min(a.x, Mathf.Min(b.x, c.x)) > h.x || Mathf.Max(a.x, Mathf.Max(b.x, c.x)) < -h.x) return false;
            if (Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > h.y || Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < -h.y) return false;
            if (Mathf.Min(a.z, Mathf.Min(b.z, c.z)) > h.z || Mathf.Max(a.z, Mathf.Max(b.z, c.z)) < -h.z) return false;
            var e0 = b - a; var e1 = c - b; var e2 = a - c;
            if (!Over(Vector3.Cross(e0, e1), h, a, b, c)) return false;
            for (int k = 0; k < 3; k++)
            {
                var e = k == 0 ? e0 : k == 1 ? e1 : e2;
                if (!Over(new Vector3(0f, -e.z, e.y), h, a, b, c) || !Over(new Vector3(e.z, 0f, -e.x), h, a, b, c) || !Over(new Vector3(-e.y, e.x, 0f), h, a, b, c)) return false;
            }
            return true;
        }
        static bool Over(Vector3 ax, Vector3 h, Vector3 a, Vector3 b, Vector3 c)
        {
            float pa = Vector3.Dot(ax, a), pb = Vector3.Dot(ax, b), pc = Vector3.Dot(ax, c);
            float r = h.x * Mathf.Abs(ax.x) + h.y * Mathf.Abs(ax.y) + h.z * Mathf.Abs(ax.z);
            return !(Mathf.Min(pa, Mathf.Min(pb, pc)) > r || Mathf.Max(pa, Mathf.Max(pb, pc)) < -r);
        }
    }

    /// <summary>QF46: a character's drawn body: its skinned meshes baked as they are on screen (or its plain meshes when it has no skin).</summary>
    public static class DrawnBody
    {
        static Mesh _tmp; static readonly List<Vector3> _v = new List<Vector3>();
        static bool IsCape(string n) => n.EndsWith("CapeA") || n.EndsWith("CapeB") || n.EndsWith("CapeA2") || n.EndsWith("CapeB2") || n.StartsWith("Cape") || n.StartsWith("Cloth_");      // (Cloth_r_c: the bones ElarimCape hangs the cape on at load)
        /// <summary>Where a mesh baked with its scale (BakeMesh(m, true)) is drawn. Which placement is the drawn one (the FUR SURFACE lesson,
        /// QF32): the one whose size matches the renderer's own bounds.</summary>
        public static Matrix4x4 Placement(SkinnedMeshRenderer s, List<Vector3> v)
        {
            float sc = Mathf.Abs(s.transform.lossyScale.x), want = s.bounds.size.magnitude;
            if (v.Count > 8 && want > 1e-4f && Mathf.Abs(sc - 1f) > 0.02f)
            {
                var lb = new Bounds(v[0], Vector3.zero); for (int i = 1; i < v.Count; i += 5) lb.Encapsulate(v[i]);
                float l = Mathf.Max(1e-6f, lb.size.magnitude);
                if (Mathf.Abs(Mathf.Log(l / want)) < Mathf.Abs(Mathf.Log(l * sc / want))) return Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one);
            }
            return s.transform.localToWorldMatrix;
        }
        /// <summary>Up to about <paramref name="max"/> points of the body, in the world.</summary>
        public static void Sample(Transform root, List<Vector3> into, int max = 1200)
        {
            into.Clear(); if (root == null) return;
            if (_tmp == null) _tmp = new Mesh { name = "QF46_Baked" };
            var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(); int total = 0;
            foreach (var s in skins) if (DrawnMesh.Drawn(s) && s.sharedMesh != null) total += s.sharedMesh.vertexCount;
            if (total > 0)
            {
                int stride = Mathf.Max(1, total / Mathf.Max(1, max));
                foreach (var s in skins)
                {
                    if (!DrawnMesh.Drawn(s) || s.sharedMesh == null) continue;
                    s.BakeMesh(_tmp, true); _tmp.GetVertices(_v);
                    var m = Placement(s, _v);
                    // a cape in the same mesh is not her / his body (its hem lies on the floor beside a kneeling foot)
                    var sb = s.bones; BoneWeight[] bw = null; bool[] cape = null;
                    if (s.sharedMesh.isReadable && System.Array.Exists(sb, q => q != null && IsCape(q.name))) { bw = s.sharedMesh.boneWeights; cape = System.Array.ConvertAll(sb, q => q != null && IsCape(q.name)); }
                    for (int i = 0; i < _v.Count; i += stride) { if (bw != null && i < bw.Length && bw[i].boneIndex0 < cape.Length && cape[bw[i].boneIndex0]) continue; into.Add(m.MultiplyPoint3x4(_v[i])); }
                }
                return;
            }
            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            {
                var r = f.GetComponent<MeshRenderer>(); if (r == null || !DrawnMesh.Drawn(r) || !DrawnMesh.Surface(r) || f.sharedMesh == null) continue;
                var d = DrawnMesh.Of(f.sharedMesh); int stride = Mathf.Max(1, d.V.Length / Mathf.Max(1, max / 2));
                for (int i = 0; i < d.V.Length; i += stride) into.Add(f.transform.TransformPoint(d.V[i]));
            }
        }
        /// <summary>Everyone in the scene (name, root): people, cats, Cetaceans, Tunneler, Ratwing - the one place the checks list them.</summary>
        public static List<(Transform root, Animator anim)> Everyone()
        {
            var l = new List<(Transform, Animator)>(); var seen = new HashSet<Transform>();
            void Add(Transform t, Animator a) { if (t != null && t.gameObject.activeInHierarchy && seen.Add(t)) l.Add((t, a)); }
            foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                var t = Root(a); if (t == null) continue;
                if (a.isHuman || a.GetComponentInParent<CatFolk>() != null || a.GetComponentInParent<ChapterCat>() != null || a.GetComponentInParent<CatCompanion>() != null || a.GetComponentInParent<CatPoseOverlay>() != null) Add(t, a);
            }
            foreach (var c in Cetacean.All) if (c != null) Add(c.transform, null);
            foreach (var b in Object.FindObjectsByType<TunnelerBody>(FindObjectsSortMode.None)) Add(b.transform, null);
            foreach (var r in Object.FindObjectsByType<RatwingRig>(FindObjectsSortMode.None)) Add(r.transform, null);
            return l;
        }
        public static Transform Root(Animator a)
        {
            if (a == null) return null;
            var c = (Component)a.GetComponentInParent<MarsFolk>() ?? (Component)a.GetComponentInParent<CatFolk>();
            if (c == null) c = a.GetComponentInParent<ChapterCat>(); if (c == null) c = a.GetComponentInParent<CatCompanion>(); if (c == null) c = a.GetComponentInParent<FighterBase>();
            return c != null ? c.transform : a.transform;
        }
        /// <summary>Carried by a vehicle: declared (NpcGlideProbe.Riding), under a bike or a racer, or posed on a saddle
        /// (GcSevenRider: straddling it, whatever clip the pose starts from - in the Grand Circuit's races and its menus).</summary>
        public static bool Rides(Transform root)
        {
            foreach (var r in NpcGlideProbe.Riding) if (r != null && root.IsChildOf(r)) return true;
            return root.GetComponentInParent<HoverBike>() != null || root.GetComponentInParent<GcRacer>() != null || root.GetComponentInParent<GcSevenRider>() != null || root.GetComponentInChildren<GcSevenRider>() != null;
        }
        /// <summary>Which way the BODY faces, read off its bones (never transform.forward): a person = across the shoulders and hips;
        /// an animal = from its hips / tail end to its head. False when the rig cannot say.</summary>
        public static bool Front(Transform root, Animator a, out Vector3 front)
        {
            front = Vector3.zero;
            if (a != null && a.isHuman)
            {
                var r = Vector3.zero;
                foreach (var (l, rr) in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm), (HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg) })
                { var tl = a.GetBoneTransform(l); var tr = a.GetBoneTransform(rr); if (tl != null && tr != null) r += (tr.position - tl.position).normalized; }
                // right x the BODY's own up (hips to head), so it holds for someone upside down or leaning (Tunneler's studio hangs)
                var hp = a.GetBoneTransform(HumanBodyBones.Hips); var hd = a.GetBoneTransform(HumanBodyBones.Head);
                front = Vector3.Cross(r, hp != null && hd != null ? hd.position - hp.position : a.transform.up); front.y = 0f;
                if (r.sqrMagnitude < 0.04f || front.sqrMagnitude < 1e-4f) return false;
                front.Normalize(); return true;
            }
            if (root == null) return false;
            Transform head = null, back = null;
            if (!_ends.TryGetValue(root, out var e) || e.head == null || e.back == null)
            {
                foreach (var t in root.GetComponentsInChildren<Transform>())
                {
                    var n = t.name.ToLowerInvariant();
                    if (head == null && (n == "head" || n.EndsWith(":head") || n.EndsWith("_head"))) head = t;
                    if (back == null && (n == "hips" || n == "pelvis" || n == "tail1" || n == "tail_1" || n == "tail01")) back = t;
                }
                if (head == null) return false;
                if (back == null) foreach (var t in root.GetComponentsInChildren<Transform>()) { var n = t.name.ToLowerInvariant(); if (n.StartsWith("tail") || n == "spine" || n == "root") { back = t; break; } }
                if (back == null) return false;
                _ends[root] = e = (head, back);
            }
            front = e.head.position - e.back.position; front.y = 0f;
            if (front.magnitude < 0.02f) return false;
            front.Normalize(); return true;
        }
        static readonly Dictionary<Transform, (Transform head, Transform back)> _ends = new Dictionary<Transform, (Transform, Transform)>();
        public static void Forget() { _ends.Clear(); }
    }
}
