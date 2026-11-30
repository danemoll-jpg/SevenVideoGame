using System;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// SCREEN MOUNT, seen from behind (QF46 1). QF45's check stood in front of each screen and asked whether something was behind it;
    /// it never looked from the other side, and never with the walls the Europa camera cuts away.
    /// <see cref="Routes"/> (once per scene and screen): every place one can walk near it (each walkable zone, also the ones that open
    /// later, so both directions of every route; plus the ride past the base), from her eyes and from the follow camera in 8 directions
    /// round her. From every such viewpoint behind its wall, rays to its back, sides, frame and cables against the real meshes: none
    /// may arrive - with the walls standing, and with the walls that camera would cut away cut.
    /// <see cref="Tick"/> (every run, in play): the same from the real camera against what is really drawn at that moment.
    /// </summary>
    public static class ScreenMountCheck
    {
        /// <summary>Would this world's camera cut the wall away? (renderer, camera, her position) - the director's own rule.</summary>
        public static Func<Renderer, Vector3, Vector3, bool> WouldCut;
        /// <summary>The renderers that rule is about, and where (her position) it applies.</summary>
        public static Renderer[] CutSet; public static Func<Vector3, bool> CutWhere;
        public static int Frames, Exposed; static readonly List<string> _seen = new List<string>();
        static MountedScreen[] _screens; static float _at; static readonly Dictionary<MountedScreen, Vector3[]> _pts = new Dictionary<MountedScreen, Vector3[]>();
        static string Scene => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        internal static void Forget() { _screens = null; _at = 0f; _pts.Clear(); }

        /// <summary>Real vertices of the assembly: the ones nearest to its back's corners, edges and middle, and its outer sides.</summary>
        static Vector3[] Points(MountedScreen m)
        {
            if (_pts.TryGetValue(m, out var done)) return done;
            var all = new List<Vector3>(); var q = Quaternion.LookRotation(m.FrontDir); var inv = Quaternion.Inverse(q); var c = m.Centre;
            foreach (var r in m.Parts())
            {
                var f = r != null ? r.GetComponent<MeshFilter>() : null; if (f == null || f.sharedMesh == null) continue;
                foreach (var v in DrawnMesh.Of(f.sharedMesh).V) { var l = inv * (f.transform.TransformPoint(v) - c); if (l.z < 0.02f) all.Add(l); }
            }
            var res = new List<Vector3>();
            if (all.Count > 0)
            {
                var b = new Bounds(all[0], Vector3.zero); foreach (var v in all) b.Encapsulate(v);
                for (int i = 0; i < 18; i++)
                {
                    float x = i % 3 - 1, y = i / 3 % 3 - 1, z = i < 9 ? -1f : 1f; if (z > 0f && x == 0f && y == 0f) continue;
                    var want = b.center + Vector3.Scale(b.extents, new Vector3(x, y, z)); float bd = float.MaxValue; var best = want;
                    foreach (var v in all) { float d = (v - want).sqrMagnitude; if (d < bd) { bd = d; best = v; } }
                    var w = c + q * best; if (!res.Contains(w)) res.Add(w);
                }
            }
            return _pts[m] = res.ToArray();
        }
        static Transform[] Own(MountedScreen m)
        {
            var l = new List<Transform> { m.Assembly != null ? m.Assembly : m.transform };
            foreach (var r in m.Parts()) if (r != null) l.Add(r.transform);
            return l.ToArray();
        }
        static Vector3 Short(Vector3 p, Vector3 v) => p + (v - p).normalized * 0.01f;

        /// <summary>From behind and the sides, along every route: true = nothing of it can be seen there but its own front.</summary>
        public static bool Routes(MountedScreen m, out string say)
        {
            const float reach = 32f;
            var pts = Points(m); var own = Own(m); var c = m.Centre; var skip = new HashSet<Renderer>();
            int views = 0, behind = 0, bare = 0, cut = 0, saved = 0; string bareAt = null, cutAt = null;
            void From(Vector3 v, Vector3 her)
            {
                views++; if (!m.IsBehind(v)) return;
                // a camera is never left inside a wall unless that wall is cut away: such a point counts only in the cut-away test
                bool inWall = CameraOccluders.Ready && RideProbe.Overlap(v, 0.12f, own, null, false);
                if (!inWall) behind++;
                if (!inWall) foreach (var p in pts) if (!Blocked(v, Short(p, v), own, null)) { bare++; if (bareAt == null) bareAt = v.ToString("0.0"); return; }
                if (WouldCut == null || CutSet == null || CutWhere != null && !CutWhere(her)) return;
                skip.Clear(); foreach (var r in CutSet) if (r != null && WouldCut(r, v, her)) skip.Add(r);
                if (skip.Count == 0) return;
                foreach (var p in pts)
                {
                    if (Blocked(v, Short(p, v), own, skip)) continue;
                    if (m.HideFromBehind) saved++; else { cut++; if (cutAt == null) cutAt = v.ToString("0.0"); }
                    return;
                }
            }
            void At(Vector3 foot)
            {
                var head = foot + Vector3.up * 1.6f; From(head, foot);
                bool cutting = WouldCut != null && (CutWhere == null || CutWhere(foot));
                for (int k = 0; k < 8; k++)
                {
                    var d = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * (cutting ? 2.5f : 3.7f) + Vector3.up * (cutting ? 1.1f : 0.95f); float u1 = 1f;      // the base's camera / the follow camera
                    if (!cutting && m.IsBehind(head + d) && Blocked(head, head + d, own, null))      // an ordinary follow camera comes in before a wall
                    {
                        float a = 0f, b = 1f;
                        for (int i = 0; i < 5; i++) { float u = (a + b) * 0.5f; if (Blocked(head, head + d * u, own, null)) b = u; else a = u; }
                        u1 = Mathf.Max(0f, a - 0.05f);
                    }
                    From(head + d * u1, foot);
                }
            }
            if (CameraOccluders.Ready)
            {
                var used = new HashSet<Vector3Int>();
                foreach (var z in Ground.Zones)
                {
                    float x0 = Mathf.Max(z.Min.x, c.x - reach), x1 = Mathf.Min(z.Max.x, c.x + reach), z0 = Mathf.Max(z.Min.y, c.z - reach), z1 = Mathf.Min(z.Max.y, c.z + reach);
                    if (x1 - x0 < 0.3f || z1 - z0 < 0.3f) continue;
                    float st = (x1 - x0) * (z1 - z0) > 900f ? 2.5f : 1.3f; int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / st)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / st));
                    for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++)
                    {
                        float x = Mathf.Lerp(x0 + 0.1f, x1 - 0.1f, i / (float)nx), zz = Mathf.Lerp(z0 + 0.1f, z1 - 0.1f, j / (float)nz);
                        if (!z.Contains(x, zz)) continue;
                        var foot = new Vector3(x, z.HeightAt(x, zz), zz);
                        if (Mathf.Abs(foot.y - c.y) < 12f && used.Add(Vector3Int.RoundToInt(foot))) At(foot);
                    }
                }
            }
            else
            {
                // the saucer (no zones, no occluder set): its round deck, against the drawn triangles
                for (float x = -8f; x <= 8f; x += 2f) for (float zz = -8f; zz <= 8f; zz += 2f)
                {
                    var foot = new Vector3(x, 0f, zz); var cl = Ground.ClampToArena(foot); cl.y = 0f;
                    if ((cl - foot).sqrMagnitude < 0.01f) At(new Vector3(x, Ground.Height(x, zz), zz));
                }
            }
            // the ride past the base (Europa: the bay, the escape tunnel); a point on it is the same either way round
            if (Scene == "Europa")
                for (int i = 0; i + 1 < EuropaLayout.Escape.Length; i++)
                    for (float u = 0f; u < 1f; u += 0.1f) { var p = Vector3.Lerp(EuropaLayout.Escape[i], EuropaLayout.Escape[i + 1], u); if ((p - c).magnitude < 120f) From(p + Vector3.up * 1.2f, p); }
            float slit = Slit(m);                                          // close to its wall: no slit behind it that shows its back from the side
            bool ok = m.OwnBack || bare == 0 && cut == 0 && slit < 0.05f;
            say = $"{views} viewpoints along the routes (her eyes and the follow camera 8 ways round), {behind} of them behind its wall: ";
            if (m.OwnBack) say += $"a structure of its own in the open, its back is built to be seen (in view from {bare})";
            else say += $"more than its front visible from {bare}{(bareAt != null ? " (first from " + bareAt + ")" : "")}, through walls the camera cuts away from {cut}{(cutAt != null ? " (first from " + cutAt + ")" : "")} (both must be 0){(saved > 0 ? $"; from {saved} a cut-away wall would have bared it - it is not drawn from there" : "")}; gap to its wall {(slit > 0.9f ? "- no wall found" : $"{slit * 100f:0.0} cm")} (must be under 5 cm)";
            return ok;
        }
        static bool Blocked(Vector3 a, Vector3 b, Transform[] own, HashSet<Renderer> skip)
        {
            if (CameraOccluders.Ready) return RideProbe.Crosses(a, b, own, skip, false, out _);
            var d = b - a; var box = new Bounds((a + b) * 0.5f, new Vector3(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z)) + Vector3.one * 0.1f);
            return DrawnMesh.Ray(DrawnMesh.Near(box, own), a, d, d.magnitude, out _, out _);
        }
        /// <summary>From the assembly's back to the wall (m); 0 = set into it.</summary>
        static float Slit(MountedScreen m)
        {
            var c = m.Centre; var f = m.FrontDir; float back = 0f;
            foreach (var r in m.Parts())
            {
                var mf = r != null ? r.GetComponent<MeshFilter>() : null; if (mf == null || mf.sharedMesh == null) continue;
                foreach (var v in DrawnMesh.Of(mf.sharedMesh).V) back = Mathf.Max(back, -Vector3.Dot(mf.transform.TransformPoint(v) - c, f));
            }
            var set = DrawnMesh.Near(new Bounds(c, Vector3.one * 2.5f), Own(m));
            return DrawnMesh.Ray(set, c, -f, back + 1.2f, out float d, out _) ? Mathf.Max(0f, d - back) : 9f;
        }

        /// <summary>In play: the real camera, what is really drawn (every 4th frame).</summary>
        internal static void Tick(Camera cam)
        {
            if (cam == null || Time.frameCount % 4 != 0 || !CameraOccluders.Ready) return;
            var ui = ChapterUI.Live; if (ui != null && (ui.FadeAlpha > 0.9f || ui.VideoAlpha > 0.9f)) return;
            if (_screens == null || Time.unscaledTime > _at) { _at = Time.unscaledTime + 5f; _screens = UnityEngine.Object.FindObjectsByType<MountedScreen>(FindObjectsSortMode.None); }
            var v = cam.transform.position;
            foreach (var m in _screens)
            {
                if (m == null || m.OwnBack || (m.Centre - v).sqrMagnitude > 35f * 35f || !m.IsBehind(v)) continue;
                Frames++; bool drawn = false; foreach (var r in m.Parts()) if (DrawnMesh.Drawn(r)) { drawn = true; break; }
                if (!drawn) continue;
                var own = Own(m);
                foreach (var p in Points(m))
                {
                    var vp = cam.WorldToViewportPoint(p); if (vp.z < 0.1f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;
                    if (RideProbe.Crosses(v, Short(p, v), own, null, true, out _)) continue;
                    Exposed++; string s = Scene + " " + m.What;
                    if (!_seen.Contains(s)) { _seen.Add(s); QF45Watch.Log($"SCREEN MOUNT (QF46 1) in play: {s} - its back is in view from the player's camera at {v:0.0} (frame {Time.frameCount}) - FAIL"); }
                    break;
                }
            }
        }
        public static string Summary() => $"in play: {Frames} frames with the camera behind a screen's wall, its back in view in {Exposed} (must be 0){(_seen.Count > 0 ? ": " + string.Join(", ", _seen) : "")}";
    }
}
