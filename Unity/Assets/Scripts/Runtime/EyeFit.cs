using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>
    /// QF55 (8): glowing eyes fitted to the eye sockets of the model they sit on (the Elarim - guardian, attendant, workers - and
    /// Ratwing), measured from the mesh at load, never a fixed offset. Until QF55 the Elarim's two glows were placed 0.165 m in
    /// front of / 0.11 m above / 0.062 m beside the head bone (on his cheekbones, ~4 cm below the eyes) and Ratwing's glints were two
    /// spheres the Blender script put on the front of his snout (on his upper lip, ~6 cm below his eyes).
    ///
    /// How a fit is measured (once per model mesh; every instance of the same mesh reuses it in its head bone's space):
    ///  1. the body is baked in its current (rest) pose and every triangle round the head is projected onto the face plane (lateral x,
    ///     up y; depth f = toward the face), keeping the front surface (largest f) per 0.4 r cell - a height field of the face;
    ///     cells with no front surface (the models have small holes at the eyes / nostrils) are filled from their neighbours, a little deep;
    ///  2. the socket measure per cell = how far it lies below the surface a socket-size step above and below it (brow and cheek), at
    ///     three socket sizes, never on a sideways ridge;
    ///  3. each side: the deepest socket near the model's eye region (a prior from the model's proportions, scaled with the model),
    ///     grown to its socket (cells at least 30 % as deep), the centre = the depth-weighted centroid, the socket radius from its area;
    ///  4. both sides are made symmetric about the face's midline; the glow's radius is 0.6 x the socket radius (clamped to 0.85-1.5
    ///     of the expected eye), its centre 0.35 radius behind the highest real surface over it (0.65 r shows: in the socket, never in
    ///     front of the face, never buried); each glow is parented to the head bone (follows every turn of the head).
    /// Log: `EYE FIT (QF55 8) &lt;kind&gt;: left / right local pos, size, distance from the face surface` once per character type.
    /// Close-ups: <see cref="Report"/> (world positions + the nearest face-surface distance NOW) and <see cref="CloseUp"/>.
    /// </summary>
    public static class EyeFit
    {
        public sealed class Fit
        {
            public string Kind; public Transform Owner, Head; public Transform L, R; public SkinnedMeshRenderer Body;
            /// <summary>The face's forward / up in the head bone's space (for close-up cameras).</summary>
            public Vector3 LocalForward, LocalUp; public float Radius;
        }
        sealed class Cached { public Vector3 L, R, Fwd, Up; public float Radius; }
        static readonly List<Fit> _fits = new List<Fit>();
        static readonly Dictionary<Mesh, Cached> _cache = new Dictionary<Mesh, Cached>();
        static readonly HashSet<string> _logged = new HashSet<string>();
        public static IReadOnlyList<Fit> All { get { _fits.RemoveAll(f => f == null || f.Owner == null || f.Head == null); return _fits; } }

        static void Log(string s) { Debug.Log("[Seven] " + s); ChapterCapture.I?.Log(s); }

        /// <summary>The face frame: head bone position, lateral X, up U, forward F (world, unit).</summary>
        public struct Frame { public Vector3 Head, X, U, F; }

        /// <summary>Fits two glows to the sockets and parents them to <paramref name="head"/>. hintLat / hintUp = where the eyes are
        /// roughly (metres from the head bone: to each side, up), r0 = the expected eye radius (metres) - the search stays within
        /// ~0.6 hintLat of the hint. Returns the fit (or null when it could not bake the body).</summary>
        public static Fit Place(string kind, Transform owner, SkinnedMeshRenderer body, Transform head, Frame fr, float hintLat, float hintUp, float r0, Material mat, string glowName = "EyeGlow")
        {
            if (body == null || head == null || mat == null || body.sharedMesh == null) return null;
            // a clone of an already fitted model brings its glows along: replace them
            for (int i = head.childCount - 1; i >= 0; i--) { var c = head.GetChild(i); if (c.name == glowName + "L" || c.name == glowName + "R") Object.Destroy(c.gameObject); }
            Vector3 wl, wr; float rad; Vector3 fwdW = fr.F, upW = fr.U;
            if (_cache.TryGetValue(body.sharedMesh, out var cc))
            {
                wl = head.TransformPoint(cc.L); wr = head.TransformPoint(cc.R); rad = cc.Radius * HeadScale(head);
                fwdW = head.TransformDirection(cc.Fwd).normalized; upW = head.TransformDirection(cc.Up).normalized;
            }
            else
            {
                if (!Measure(body, fr, hintLat, hintUp, r0, out wl, out wr, out rad, out var info)) return null;
                _cache[body.sharedMesh] = new Cached { L = head.InverseTransformPoint(wl), R = head.InverseTransformPoint(wr), Radius = rad / HeadScale(head),
                    Fwd = head.InverseTransformDirection(fr.F), Up = head.InverseTransformDirection(fr.U) };
                if (_logged.Add(kind))
                {
                    var lL = head.InverseTransformPoint(wl); var lR = head.InverseTransformPoint(wr);
                    Log($"EYE FIT (QF55 8) {kind}: left local pos {V(lL)}, right local pos {V(lR)} (head bone '{head.name}'), size radius {rad * 100f:0.00} cm (world), {info}");
                }
            }
            var fit = new Fit { Kind = kind, Owner = owner, Head = head, Body = body, Radius = rad, LocalForward = head.InverseTransformDirection(fwdW), LocalUp = head.InverseTransformDirection(upW) };
            fit.L = Glow(glowName + "L", head, wl, rad, mat); fit.R = Glow(glowName + "R", head, wr, rad, mat);
            _fits.Add(fit);
            return fit;
        }

        static float HeadScale(Transform head) => Mathf.Max(1e-5f, Mathf.Abs(head.lossyScale.x));
        static string V(Vector3 v) => $"({v.x:0.0000}, {v.y:0.0000}, {v.z:0.0000})";

        static Transform Glow(string n, Transform head, Vector3 at, float radius, Material mat)
        {
            var e = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(e.GetComponent<Collider>());
            e.name = n; var r = e.GetComponent<Renderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            e.transform.SetParent(head, false);
            e.transform.position = at;
            e.transform.localScale = Vector3.one * (2f * radius / HeadScale(head));      // the primitive sphere is 1 m across
            return e.transform;
        }

        // ------------------------------------------------------------------------------------------------ the measurement
        static readonly List<Vector3> _v = new List<Vector3>();
        static Mesh _bake;
        static Vector3[] BakeWorld(SkinnedMeshRenderer body, out int[] tris)
        {
            if (_bake == null) _bake = new Mesh { name = "EyeFit_Baked" };
            body.BakeMesh(_bake, true); _bake.GetVertices(_v);
            tris = _bake.triangles;
            var mx = DrawnBody.Placement(body, _v);
            var w = new Vector3[_v.Count]; for (int i = 0; i < w.Length; i++) w[i] = mx.MultiplyPoint3x4(_v[i]);
            return w;
        }

        static bool Measure(SkinnedMeshRenderer body, Frame fr, float hintLat, float hintUp, float r0, out Vector3 wl, out Vector3 wr, out float radius, out string info)
        {
            wl = wr = Vector3.zero; radius = r0; info = "";
            Vector3[] W; int[] T;
            try { W = BakeWorld(body, out T); } catch (System.Exception ex) { Log($"EYE FIT (QF55 8): could not bake '{body.name}' ({ex.Message}) - no eyes"); return false; }
            if (W.Length == 0 || T.Length == 0) { Log($"EYE FIT (QF55 8): '{body.name}' baked empty - no eyes"); return false; }
            int n = W.Length; var P = new Vector3[n];
            for (int i = 0; i < n; i++) { var d = W[i] - fr.Head; P[i] = new Vector3(Vector3.Dot(d, fr.X), Vector3.Dot(d, fr.U), Vector3.Dot(d, fr.F)); }
            float c = 0.4f * r0, win = Mathf.Max(2.2f * r0, 0.6f * hintLat), pad = 12f * c, Rsph = 3f * hintLat + hintUp;
            float x0 = -hintLat - win - pad, x1 = hintLat + win + pad, y0 = hintUp - win - pad, y1 = hintUp + win + pad;
            int nx = Mathf.Min(220, (int)((x1 - x0) / c) + 1), ny = Mathf.Min(220, (int)((y1 - y0) / c) + 1);
            float fmax = float.MinValue;
            for (int i = 0; i < n; i++) { var p = P[i]; if (p.x > x0 && p.x < x1 && p.y > y0 && p.y < y1 && p.sqrMagnitude < Rsph * Rsph && p.z > fmax) fmax = p.z; }
            if (fmax == float.MinValue) { Log($"EYE FIT (QF55 8): no face found in front of the head bone of '{body.name}'"); return false; }
            float flo = fmax - 0.6f * Rsph;
            var D = new float[nx, ny]; for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) D[i, j] = float.NegativeInfinity;
            // 1. the front surface (height field)
            for (int t = 0; t + 2 < T.Length; t += 3)
            {
                Vector3 a = P[T[t]], b = P[T[t + 1]], q = P[T[t + 2]];
                if (a.sqrMagnitude > Rsph * Rsph && b.sqrMagnitude > Rsph * Rsph && q.sqrMagnitude > Rsph * Rsph) continue;
                if (Mathf.Min(a.z, Mathf.Min(b.z, q.z)) < flo) continue;
                float mnx = Mathf.Min(a.x, Mathf.Min(b.x, q.x)), mxx = Mathf.Max(a.x, Mathf.Max(b.x, q.x)), mny = Mathf.Min(a.y, Mathf.Min(b.y, q.y)), mxy = Mathf.Max(a.y, Mathf.Max(b.y, q.y));
                if (mxx < x0 || mnx > x1 || mxy < y0 || mny > y1) continue;
                float den = (b.y - q.y) * (a.x - q.x) + (q.x - b.x) * (a.y - q.y); if (Mathf.Abs(den) < 1e-12f) continue;
                int i0 = Mathf.Max(0, Mathf.CeilToInt((mnx - x0) / c - 0.5f)), i1 = Mathf.Min(nx - 1, Mathf.FloorToInt((mxx - x0) / c - 0.5f));
                int j0 = Mathf.Max(0, Mathf.CeilToInt((mny - y0) / c - 0.5f)), j1 = Mathf.Min(ny - 1, Mathf.FloorToInt((mxy - y0) / c - 0.5f));
                for (int i = i0; i <= i1; i++)
                {
                    float px = x0 + (i + 0.5f) * c;
                    for (int j = j0; j <= j1; j++)
                    {
                        float py = y0 + (j + 0.5f) * c;
                        float w1 = ((b.y - q.y) * (px - q.x) + (q.x - b.x) * (py - q.y)) / den, w2 = ((q.y - a.y) * (px - q.x) + (a.x - q.x) * (py - q.y)) / den, w3 = 1f - w1 - w2;
                        if (w1 < -1e-6f || w2 < -1e-6f || w3 < -1e-6f) continue;
                        float f = w1 * a.z + w2 * b.z + w3 * q.z; if (f > D[i, j]) D[i, j] = f;
                    }
                }
            }
            // holes (no front surface): the neighbours' median, a little deep
            var Draw = (float[,])D.Clone(); var D2 = (float[,])D.Clone(); int holes = 0; var nb = new List<float>(49);
            for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
                {
                    if (!float.IsNegativeInfinity(D[i, j])) continue;
                    nb.Clear();
                    for (int a = Mathf.Max(0, i - 3); a < Mathf.Min(nx, i + 4); a++) for (int b = Mathf.Max(0, j - 3); b < Mathf.Min(ny, j + 4); b++) if (!float.IsNegativeInfinity(D[a, b])) nb.Add(D[a, b]);
                    if (nb.Count < 12) continue;
                    nb.Sort(); D2[i, j] = nb[nb.Count / 2] - r0; holes++;
                }
            D = D2;
            bool Ok(int i, int j) => i >= 0 && j >= 0 && i < nx && j < ny && !float.IsNegativeInfinity(D[i, j]);
            // 2. the socket measure: below the surface a step above and below, never on a sideways ridge
            var C = new float[nx, ny]; for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) C[i, j] = float.NegativeInfinity;
            var ks = new SortedSet<int>(); foreach (var m in new[] { 1.0f, 1.6f, 2.4f }) ks.Add(Mathf.Max(2, Mathf.RoundToInt(m * r0 / c)));
            foreach (int k in ks)
                for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
                    {
                        if (!Ok(i, j) || !Ok(i, j + k) || !Ok(i, j - k) || !Ok(i + k, j) || !Ok(i - k, j)) continue;
                        float v = (D[i, j + k] + D[i, j - k]) * 0.5f - D[i, j], h = (D[i + k, j] + D[i - k, j]) * 0.5f - D[i, j];
                        if (h < -0.5f * r0) continue;
                        if (v > C[i, j]) C[i, j] = v;
                    }
            // 3. each side: the deepest socket near the prior, grown to its extent
            var found = new bool[2]; var cx = new float[2]; var cy = new float[2]; var cf = new float[2]; var cr = new float[2]; var peak = new float[2];
            for (int sIdx = 0; sIdx < 2; sIdx++)
            {
                float gx = sIdx == 0 ? -hintLat : hintLat, best = 0f; int bi = -1, bj = -1;
                for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
                    {
                        float cv = C[i, j]; if (float.IsNegativeInfinity(cv) || cv <= 0f) continue;
                        float px = x0 + (i + 0.5f) * c, py = y0 + (j + 0.5f) * c, dist = Mathf.Sqrt((px - gx) * (px - gx) + (py - hintUp) * (py - hintUp));
                        if (dist > win) continue;
                        float sc = cv * (1f - 0.6f * (dist / win) * (dist / win));
                        if (sc > best) { best = sc; bi = i; bj = j; }
                    }
                if (bi < 0) continue;
                float thr = 0.3f * C[bi, bj]; double ax = 0, ay = 0, af = 0, aw = 0; int cells = 0;
                var seen = new HashSet<int> { bi * 1000 + bj }; var st = new Stack<Vector2Int>(); st.Push(new Vector2Int(bi, bj));
                while (st.Count > 0)
                {
                    var q = st.Pop(); float w = C[q.x, q.y]; float px = x0 + (q.x + 0.5f) * c, py = y0 + (q.y + 0.5f) * c;
                    ax += px * w; ay += py * w; af += D[q.x, q.y] * w; aw += w; cells++;
                    foreach (var o in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                    {
                        var r = q + o; if (r.x < 0 || r.y < 0 || r.x >= nx || r.y >= ny) continue;
                        int key = r.x * 1000 + r.y; if (seen.Contains(key)) continue;
                        float cvr = C[r.x, r.y]; if (float.IsNegativeInfinity(cvr) || cvr < thr) continue;
                        float rx = x0 + (r.x + 0.5f) * c, ry = y0 + (r.y + 0.5f) * c;
                        if (Mathf.Sqrt((rx - gx) * (rx - gx) + (ry - hintUp) * (ry - hintUp)) > win * 1.3f) continue;
                        seen.Add(key); st.Push(r);
                    }
                }
                found[sIdx] = true; cx[sIdx] = (float)(ax / aw); cy[sIdx] = (float)(ay / aw); cf[sIdx] = (float)(af / aw);
                cr[sIdx] = Mathf.Sqrt(cells * c * c / Mathf.PI); peak[sIdx] = C[bi, bj];
            }
            // 4. symmetric about the frame's midline (the face's: the head bone / the model's own glints), the size from the socket
            string how;
            float lat, y, sr;
            if (found[0] && found[1]) { lat = (cx[1] - cx[0]) * 0.5f; y = (cy[0] + cy[1]) * 0.5f; sr = (cr[0] + cr[1]) * 0.5f; how = $"both sockets found (depth {peak[0] * 1000f:0} / {peak[1] * 1000f:0} mm, asymmetry {Mathf.Abs(cx[0] + cx[1]) * 1000f:0} mm lateral, {Mathf.Abs(cy[0] - cy[1]) * 1000f:0} mm height)"; }
            else if (found[0] || found[1]) { int s = found[0] ? 0 : 1; lat = Mathf.Abs(cx[s]); y = cy[s]; sr = cr[s]; how = $"one socket found ({(s == 0 ? "left" : "right")}, depth {peak[s] * 1000f:0} mm) - mirrored"; }
            else { lat = hintLat; y = hintUp; sr = r0 / 0.6f; how = "NO SOCKET FOUND - on the face surface at the prior (FALLBACK)"; }
            float rad = Mathf.Clamp(0.6f * sr, 0.85f * r0, 1.5f * r0); radius = rad;
            // the depth: the real surface (holes not filled) highest within the glow's radius round each eye; the centre 0.35 r under
            // it, so the glow sits in the socket with 0.65 r showing - never in front of the face, never buried
            float Surf(float px)
            {
                float best = float.NegativeInfinity;
                for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
                    {
                        float qx = x0 + (i + 0.5f) * c - px, qy = y0 + (j + 0.5f) * c - y;
                        if (qx * qx + qy * qy <= rad * rad && Draw[i, j] > best) best = Draw[i, j];
                    }
                return float.IsNegativeInfinity(best) ? fmax - 2f * r0 : best;
            }
            float fsL = Surf(-lat), fsR = Surf(lat), fs = (fsL + fsR) * 0.5f, fc = fs - 0.35f * rad;
            Vector3 ToW(float px, float py, float pf) => fr.Head + fr.X * px + fr.U * py + fr.F * pf;
            wl = ToW(-lat, y, fc); wr = ToW(lat, y, fc);
            // the distance from the face surface: the nearest drawn vertex
            float nl = Nearest(W, wl), nr = Nearest(W, wr);
            info = $"{how}; socket radius {sr * 100f:0.00} cm, eyes {2f * lat * 100f:0.0} cm apart, {y * 100f:0.0} cm above the head bone; " +
                   $"distance from the face surface: centre {(fsL - fc) * 100f:0.00} / {(fsR - fc) * 100f:0.00} cm behind the surface over it (front of the glow {(fc + rad - fsL) * 100f:0.00} / {(fc + rad - fsR) * 100f:0.00} cm out), " +
                   $"nearest face vertex {nl * 100f:0.00} / {nr * 100f:0.00} cm; holes filled {holes}";
            return true;
        }

        static float Nearest(Vector3[] W, Vector3 p) { float b = float.MaxValue; for (int i = 0; i < W.Length; i++) { float d = (W[i] - p).sqrMagnitude; if (d < b) b = d; } return Mathf.Sqrt(b); }

        // ------------------------------------------------------------------------------------------------ close-ups / checks
        /// <summary>Each fitted character now: both eyes' world positions and their distance to the nearest face vertex (the body
        /// re-baked in its current pose). One line per character; for check runs / close-up captures.</summary>
        public static string Report()
        {
            var sb = new StringBuilder();
            foreach (var f in All)
            {
                if (f.L == null || f.R == null) continue;
                float dl = SurfaceDistance(f, true), dr = SurfaceDistance(f, false);
                sb.AppendLine($"EYE FIT (QF55 8) {f.Kind} '{f.Owner.name}': left {V(f.L.position)} right {V(f.R.position)}, radius {f.Radius * 100f:0.00} cm, nearest face vertex {dl * 100f:0.00} / {dr * 100f:0.00} cm");
            }
            return sb.ToString();
        }
        /// <summary>The distance from one eye glow's centre to the nearest vertex of the body as drawn now.</summary>
        public static float SurfaceDistance(Fit f, bool left)
        {
            if (f == null || f.Body == null) return -1f;
            var e = left ? f.L : f.R; if (e == null) return -1f;
            var W = BakeWorld(f.Body, out _); return Nearest(W, e.position);
        }
        /// <summary>The fit on this character (or one of its parents / children), or null.</summary>
        public static Fit Of(Transform who)
        {
            if (who == null) return null;
            foreach (var f in All) if (f.Owner == who || f.Owner.IsChildOf(who) || who.IsChildOf(f.Owner)) return f;
            return null;
        }
        /// <summary>A close-up camera on the eyes: in front of the face (its forward, as the head is turned now), a little to one
        /// side, at <paramref name="eyeSpans"/> times the eye spacing; look at the point between the eyes.</summary>
        public static bool CloseUp(Transform who, out Vector3 camPos, out Vector3 lookAt, float eyeSpans = 6f, float side = 0.25f)
        {
            camPos = lookAt = Vector3.zero; var f = Of(who); if (f == null || f.L == null || f.R == null) return false;
            lookAt = (f.L.position + f.R.position) * 0.5f;
            var fw = f.Head.TransformDirection(f.LocalForward).normalized; var lat = f.R.position - f.L.position; float sep = Mathf.Max(0.02f, lat.magnitude);
            camPos = lookAt + fw * sep * eyeSpans + lat.normalized * sep * eyeSpans * side;
            return true;
        }

        // ------------------------------------------------------------------------------------------------ Ratwing (every scene)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnScene; SceneManager.sceneLoaded += OnScene; OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void OnScene(Scene s, LoadSceneMode m)
        {
            // Ratwing's model (ratwing_v1_rigged.fbx) is in the cave, the mothership and the Grand Circuit; his glints are the
            // "ratwing_eyes" skinned mesh: each gets the fit (a component, so an inactive Ratwing is fitted when he appears)
            foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include))
                if (smr != null && smr.name == "ratwing_eyes" && smr.gameObject.scene == s && smr.GetComponent<RatwingEyes>() == null) smr.gameObject.AddComponent<RatwingEyes>();
        }
    }
}
