using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>
    /// BLOB PROPS (QF46 6): finds shapeless lumps by their SHAPE, never by the name of the code that made them (a search for one
    /// generator's name missed them three times: QF40 the Moon, QF45 Europa, QF46 the garden and the finale's curtain).
    /// A mesh is split into its separate pieces (triangles that share points). Each closed piece is first stretched until it is as
    /// round as it can be, so a flattened or a drawn-out lump counts like a round one, and then measured:
    ///  - Round: how close to a ball (volume against surface): an ellipsoid 1, a noisy lump 0.82-0.97, a cylinder 0.87, a cube 0.81;
    ///  - Flat: the share of its surface on its six largest flat faces: lumps under 0.15 (a jittered octahedron 0.34), cut stone,
    ///    shards and rock beds over 0.4;
    ///  - Rough: how far its points lie from the best-fitting ellipsoid (a clean ellipsoid or dome 0, lumps 0.03-0.11);
    ///  - Mirror / Turned: is one half the mirror of the other, was it turned on an axis (lathed)? Made things are; lumps are not.
    /// A NOISY LUMP = round, no flat faces, rough, neither mirrored nor turned: never allowed, whatever its material.
    /// A SMOOTH BALL = round, no flat faces, a clean (or nearly clean) ellipsoid: not allowed from 0.8 m in ANY material, from 0.5 m in
    /// rock, stone, ice, soil and leaf ones - a lamp, a helmet, a planet is on the check's short list by its object's name, with
    /// the reason. (Until build 4 only natural materials failed: the Grand Circuit's carpet and paper "toys" got past.)
    /// A GUMDROP = one flat or open base and otherwise one bare swelling, 2 m or more: the same rule.
    /// A HEAP = three or more small balls run together into a clump of 0.8 m or more: the same rule.
    /// The thresholds were set on every mesh of every built scene of 1.1.0-rc9 and checked again on the new props.
    /// </summary>
    public static class BlobShape
    {
        public const float MinSize = 0.2f, MaxSize = 400f, MaxNoisy = 60f, MinBall = 0.5f, MinBallAny = 0.8f, NearBall = 0.035f, MinDome = 2f;
        public const int MinTris = 16, MaxTris = 6000;

        /// <summary>Round things that are meant to be round: scene (* = any), part of the OBJECT's own name, why it is right. Keep it short
        /// and the names exact: an entry covers every ball in that object. There is no way to allow a noisy lump.</summary>
        public static readonly (string scene, string name, string why)[] Allowed =
        {
            ("*", "GuideLight", "the guide light"), ("*", "BubbleHelmet", "her glass helmet"),
            ("Mars", "_Roofs", "the Reptilian towers' and houses' masonry domes"), ("Mars", "TempleRoof", "the temple's dome on its stepped roof"),
            ("Mars", "IslandRock", "the island's core, clad all round in IslandStrata"),
            ("Venus", "Dais", "the Wormmaster's turned dais"),
            ("Europa", "BlastShell", "the escape's fireball, its pressure shell"), ("Europa", "BlastCore", "the escape's fireball"),
            ("Asteroid", "Cradle_Arm", "the padded ends of the repair cradle's arms"), ("Asteroid", "Foundry_Ast_metal", "the boilers' dished ends"),
            ("Asteroid", "Maint_Body_Ast_metal", "System's riveted body (legs, stack, grille)"), ("Asteroid", "Hall_FloorLanes_Ast_metal", "the banded hoppers on their chains"),
            ("Asteroid", "Machinist_Coupling", "the Machinist's power couplings, before they are put on him"), ("Asteroid", "Container_Body", "the banded cargo canister on the rollers"),
            ("Biaveh", "CityLight", "light globes over the city"), ("Biaveh", "District1Light", "the districts' light globes"), ("Biaveh", "District2Light", "the districts' light globes"), ("Biaveh", "District3Light", "the districts' light globes"), ("Biaveh", "Bia_TransitLights", "the transit lines' lights"),
            ("Biaveh", "Bia_ChamberQF24_Bia_glow", "light globes on cords"), ("Biaveh", "Bia_Temple_Bia_pale_soft", "the memory chamber's vault, seen from inside"),
            ("Cattalus", "TransitBallBody", "the transit tower's hanging ball (story; seams, a lit band, a cable)"), ("Cattalus", "MeadowHills", "the far meadow's rolling hills, 230-370 m each, in the haze"),
            ("Finale", "ArchivePlatform", "the archive's turned platform"), ("Finale", "SneakCover_Moon_metal", "the parked pump's drum on its skid (pipes, flywheel)"),
            ("GrandCircuit", "GcToy_YarnBall", "a ball of yarn: a core wound all over with strands, a loose tail"), ("GrandCircuit", "GcToy_JingleBall", "a jingle ball: raised bands, slots, a seam"),
            ("GrandCircuit", "GcToy_Mouse", "a toy mouse: ears, eyes, nose, whiskers, a tail"),
            ("GrandCircuit", "cetacean_aquarium_Glass", "the Cetacean aquarium's glass tank and its domed glass nose (QF64, Dan's approved model)"),
            ("GrandCircuit", "GcMothership_Gc_bia_globe", "light globes on posts and pylons"), ("GrandCircuit", "GcEuropa_Gc_europa_tube_ring", "the lamp on the shortcut's mast"),
            ("*", "ChairShell", "her egg chair"), ("*", "ChairLining", "her egg chair's lining"), ("*", "PilotShell", "the pilot's chair"), ("*", "PilotLining", "the pilot's chair's lining"), ("*", "PilotSeatCushion", "its cushion"),
            ("*", "TV_Sofa_Arms", "the sofas' rounded arms"), ("*", "Sofa0_Arms", "the sofas' rounded arms"), ("*", "Sofa1_Arms", "the sofas' rounded arms"), ("*", "Sofa2_Arms", "the sofas' rounded arms"), ("*", "Pods", "the console's chrome pods"), ("*", "WindowGlass", "the window's curved glass"),
            ("Saucer", "Asteroid_Rock", "the asteroid itself, 190 m"), ("Saucer", "Earth", "the Earth"), ("Saucer", "Asteroid_ArchiveLamp", "a lamp"), ("Saucer", "Asteroid_Ring", "rivets on the asteroid's ring, 60 m away and more"), ("Saucer", "Asteroid_RouteLights", "route lights"),
            ("Europa", "Transport0_Hull", "a plated submersible (frames, bow port, skids)"), ("Europa", "Transport1_Hull", "a plated submersible"), ("Europa", "Transport2_Hull", "a plated submersible"),
            ("GrandCircuit", "GcMothership_Gc_bia_dark", "the stepped podiums the towers stand on (their feet set into the curving shell)"),
            ("Venus", "Ground_", "the sculpted ground itself (a 49 m patch of the valley floor), not a prop on it"),
            ("Cattalus", "LeaningTree_Cat_bark", "the knuckles inside the leaning tree's limbs, at their bends"),
        };

        public class Piece
        {
            public int[] Tris;                  // the first index of each of its triangles
            public Vector3 Min, Max, Centre;    // in the space of the vertices given
            public float Size, Aspect, Open, Round, Flat, Rough, Mirror = -1f, Turned = -1f;
            public bool Noisy, Smooth, Dome;
            public override string ToString() => $"{Size:0.00} m, round {Round:0.00}, flat faces {Flat:0.00}, rough {Rough:0.000}" + (Mirror >= 0f ? $", mirrored {Mirror:0.00}, turned {Turned:0.00}" : "");
        }

        /// <summary>Rock, stone, ice, soil, leaves: what Dan's lumps were made of. (Never lights: "_light" / "glow" / "lamp".)</summary>
        public static bool NaturalMaterial(string n)
        {
            if (string.IsNullOrEmpty(n)) return false; n = n.ToLowerInvariant();
            if (n.Contains("glow") || n.Contains("lamp") || n.Contains("light_")) return false;
            foreach (var w in new[] { "rock", "stone", "rubble", "boulder", "debris", "leaf", "bark", "moss", "soil", "ground", "_ice", "ancient", "moon_rib" }) if (n.Contains(w)) return true;
            return false;
        }

        /// <summary>The separate pieces of a mesh: points within 1 mm are one point. weld = the point each vertex became.</summary>
        public static List<int[]> Split(Vector3[] v, int[] t, out int[] weld)
        {
            weld = new int[v.Length]; var seen = new Dictionary<(int, int, int), int>(v.Length);
            for (int i = 0; i < v.Length; i++)
            {
                var k = (Mathf.RoundToInt(v[i].x * 1000f), Mathf.RoundToInt(v[i].y * 1000f), Mathf.RoundToInt(v[i].z * 1000f));
                if (!seen.TryGetValue(k, out int w)) { w = seen.Count; seen[k] = w; }
                weld[i] = w;
            }
            var up = new int[seen.Count]; for (int i = 0; i < up.Length; i++) up[i] = i;
            int Find(int a) { while (up[a] != a) { up[a] = up[up[a]]; a = up[a]; } return a; }
            for (int i = 0; i + 2 < t.Length; i += 3) { int a = Find(weld[t[i]]); up[Find(weld[t[i + 1]])] = a; up[Find(weld[t[i + 2]])] = a; }
            var count = new Dictionary<int, int>();
            for (int i = 0; i + 2 < t.Length; i += 3) { int a = Find(weld[t[i]]); count.TryGetValue(a, out int c); count[a] = c + 1; }
            var lists = new Dictionary<int, List<int>>();
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int a = Find(weld[t[i]]); int c = count[a]; if (c < 12 || c > MaxTris) continue;       // (12 = a box: the floating check needs those)
                if (!lists.TryGetValue(a, out var l)) lists[a] = l = new List<int>(c); l.Add(i);
            }
            return lists.Values.Select(l => l.ToArray()).ToList();
        }

        /// <summary>Size and closedness only; null = nothing for either check (too small, too big, a sheet or a strip).</summary>
        public static Piece Box(Vector3[] v, int[] t, int[] weld, int[] tris)
        {
            var p = new Piece { Tris = tris, Min = Vector3.positiveInfinity, Max = Vector3.negativeInfinity };
            foreach (int i in tris) for (int k = 0; k < 3; k++) { p.Min = Vector3.Min(p.Min, v[t[i + k]]); p.Max = Vector3.Max(p.Max, v[t[i + k]]); }
            var e = p.Max - p.Min; p.Size = Mathf.Max(e.x, Mathf.Max(e.y, e.z)); p.Aspect = Mathf.Min(e.x, Mathf.Min(e.y, e.z)) / Mathf.Max(1e-6f, p.Size); p.Centre = (p.Min + p.Max) * 0.5f;
            return p.Size < MinSize || p.Size > MaxSize || p.Aspect < 0.1f ? null : p;
        }
        static float OpenEdges(Vector3[] v, int[] t, int[] weld, int[] tris)
        {
            var edges = new Dictionary<(int, int), int>(tris.Length * 2);
            foreach (int i in tris)
                for (int k = 0; k < 3; k++)
                {
                    int a = weld[t[i + k]], b = weld[t[i + (k + 1) % 3]]; if (a == b) continue;
                    var key = a < b ? (a, b) : (b, a); edges.TryGetValue(key, out int c); edges[key] = c + 1;
                }
            int open = 0; foreach (var c in edges.Values) if (c == 1) open++;
            return open / (float)Mathf.Max(1, edges.Count);
        }
        public static bool Closed(Vector3[] v, int[] t, int[] weld, Piece p) { p.Open = OpenEdges(v, t, weld, p.Tris); return p.Open < 0.15f; }

        /// <summary>Measures a piece (from <see cref="Box"/>) and sets Noisy / Smooth.</summary>
        public static void Measure(Vector3[] v, int[] t, int[] weld, Piece piece)
        {
            if (piece.Tris.Length < MinTris || !Closed(v, t, weld, piece)) return;
            // its points, once each
            var id = new Dictionary<int, int>(); var pts = new List<Vector3>(); var f = new List<int>(piece.Tris.Length * 3);
            foreach (int i in piece.Tris)
            {
                if (weld[t[i]] == weld[t[i + 1]] || weld[t[i + 1]] == weld[t[i + 2]] || weld[t[i]] == weld[t[i + 2]]) continue;       // (the poles of a lat-long ball)
                for (int k = 0; k < 3; k++) { int w = weld[t[i + k]]; if (!id.TryGetValue(w, out int q)) { q = pts.Count; id[w] = q; pts.Add(v[t[i + k]] - piece.Centre); } f.Add(q); }
            }
            int n = pts.Count; if (f.Count / 3 < MinTris || n < 12) return;
            // its own axes; stretched to -1..1 along each
            var mean = Vector3.zero; foreach (var p in pts) mean += p; mean /= n;
            var m = new double[3, 3];
            foreach (var p in pts) { var d = p - mean; for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) m[a, b] += d[a] * d[b]; }
            var ax = Axes(m); var lo = Vector3.positiveInfinity; var hi = Vector3.negativeInfinity;
            foreach (var p in pts) for (int a = 0; a < 3; a++) { float d = Vector3.Dot(p - mean, ax[a]); lo[a] = Mathf.Min(lo[a], d); hi[a] = Mathf.Max(hi[a], d); }
            var ext = hi - lo; float big = Mathf.Max(ext.x, Mathf.Max(ext.y, ext.z)), small = Mathf.Min(ext.x, Mathf.Min(ext.y, ext.z));
            piece.Aspect = small / Mathf.Max(1e-6f, big); if (piece.Aspect < 0.12f) return;
            var mid = (lo + hi) * 0.5f; var h = new Vector3[n];
            for (int i = 0; i < n; i++) { var d = pts[i] - mean; h[i] = new Vector3((Vector3.Dot(d, ax[0]) - mid.x) / (ext.x * 0.5f), (Vector3.Dot(d, ax[1]) - mid.y) / (ext.y * 0.5f), (Vector3.Dot(d, ax[2]) - mid.z) / (ext.z * 0.5f)); }
            double vol = 0, area = 0; int faces = f.Count / 3; var nrm = new Vector3[faces]; var ar = new float[faces];
            for (int i = 0; i < faces; i++)
            {
                var a = h[f[i * 3]]; var b = h[f[i * 3 + 1]]; var c = h[f[i * 3 + 2]]; var x = Vector3.Cross(b - a, c - a); float l = x.magnitude;
                ar[i] = l * 0.5f; nrm[i] = l > 1e-9f ? x / l : Vector3.zero; area += ar[i]; vol += Vector3.Dot(a, Vector3.Cross(b, c)) / 6.0;
            }
            if (area < 1e-6) return;
            piece.Round = (float)(System.Math.Pow(System.Math.PI, 1.0 / 3.0) * System.Math.Pow(6.0 * System.Math.Abs(vol), 2.0 / 3.0) / area);
            if (piece.Round <= 0.8f) return;
            if (piece.Size >= MinDome && piece.Aspect >= 0.3f && faces >= 40) piece.Dome = IsDome(h, f, nrm, ar, area);
            double flat = 0; var left = (float[])ar.Clone();
            for (int k = 0; k < 6; k++)
            {
                int best = 0; for (int i = 1; i < faces; i++) if (left[i] > left[best]) best = i;
                if (left[best] <= 0f) break; var dir = nrm[best];
                for (int i = 0; i < faces; i++) if (left[i] > 0f && Vector3.Dot(nrm[i], dir) > 0.99255f) { flat += left[i]; left[i] = 0f; }       // within 7 degrees
            }
            piece.Flat = (float)(flat / area); if (piece.Flat >= 0.36f) return;
            piece.Rough = EllipsoidMiss(h);
            if (piece.Rough <= 0.012f) { piece.Smooth = piece.Round >= 0.9f && piece.Aspect >= 0.2f; return; }
            // rough: is it a made thing (mirrored or turned), in its true proportions?
            var s = new Vector3[n]; var off = mean + ax[0] * mid.x + ax[1] * mid.y + ax[2] * mid.z; for (int i = 0; i < n; i++) s[i] = (pts[i] - off) / big;
            var grid = new Dictionary<(int, int, int), List<int>>(); const float cell = 0.02f;
            (int, int, int) Key(Vector3 p) => (Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell), Mathf.FloorToInt(p.z / cell));
            for (int i = 0; i < n; i++) { var k = Key(s[i]); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(i); }
            bool Near(Vector3 p)
            {
                var k = Key(p);
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                    if (grid.TryGetValue((k.Item1 + x, k.Item2 + y, k.Item3 + z), out var l)) foreach (int i in l) if ((s[i] - p).sqrMagnitude < cell * cell) return true;
                return false;
            }
            piece.Mirror = 0f; piece.Turned = 1f;
            foreach (var axis in new[] { Vector3.right, Vector3.up, Vector3.forward, ax[0], ax[1], ax[2] })
            {
                int hit = 0; var rings = new HashSet<(int, int)>();
                for (int i = 0; i < n; i++)
                {
                    float along = Vector3.Dot(s[i], axis); if (Near(s[i] - 2f * along * axis)) hit++;
                    rings.Add((Mathf.RoundToInt(along / 0.003f), Mathf.RoundToInt((s[i] - along * axis).magnitude / 0.003f)));
                }
                piece.Mirror = Mathf.Max(piece.Mirror, hit / (float)n); piece.Turned = Mathf.Min(piece.Turned, rings.Count / (float)n);
            }
            bool lumpy = piece.Mirror < 0.95f && piece.Turned > 0.4f; piece.Noisy = lumpy && piece.Size <= MaxNoisy;      // (bigger: a cavern's own walls, an asteroid)
            piece.Smooth = !lumpy && piece.Rough <= NearBall && piece.Round >= 0.92f && piece.Aspect >= 0.2f;      // a lathed egg, a fat capsule
        }

        /// <summary>A bare gumdrop: one flat base (or none, open underneath) and everything else one smooth swelling with no edges: an
        /// egg cut off at the bottom. Measured on the swelling alone, over its corners and its faces' middles (so a cylinder's or a
        /// cone's straight sides never pass for a curve).</summary>
        static bool IsDome(Vector3[] h, List<int> f, Vector3[] nrm, float[] ar, double area)
        {
            int faces = nrm.Length, best = 0; for (int i = 1; i < faces; i++) if (ar[i] > ar[best]) best = i;
            // the base: the largest flat face there is (a fan of small triangles counts together)
            double baseArea = 0; var dir = Vector3.zero;
            foreach (var d in new[] { nrm[best], Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            { double a = 0; for (int i = 0; i < faces; i++) if (Vector3.Dot(nrm[i], d) > 0.998f) a += ar[i]; if (a > baseArea) { baseArea = a; dir = d; } }
            bool cut = baseArea > 0.14 * area; if (!cut) dir = Vector3.zero;
            var left = new float[faces]; double side = 0; var pts = new List<Vector3>(); var used = new HashSet<int>();
            for (int i = 0; i < faces; i++)
            {
                if (cut && Vector3.Dot(nrm[i], dir) > 0.998f) continue;
                left[i] = ar[i]; side += ar[i]; if (ar[i] <= 1e-7f) continue;
                for (int k = 0; k < 3; k++) if (used.Add(f[i * 3 + k])) pts.Add(h[f[i * 3 + k]]);
                pts.Add((h[f[i * 3]] + h[f[i * 3 + 1]] + h[f[i * 3 + 2]]) / 3f);
            }
            if (side < 0.4 * area || pts.Count < 30) return false;
            double flat = 0;
            for (int k = 0; k < 4; k++)
            {
                int b = 0; for (int i = 1; i < faces; i++) if (left[i] > left[b]) b = i; if (left[b] <= 0f) break; var d = nrm[b];
                for (int i = 0; i < faces; i++) if (left[i] > 0f && Vector3.Dot(nrm[i], d) > 0.99255f) { flat += left[i]; left[i] = 0f; }
            }
            if (flat > 0.4 * side) return false;
            return EllipsoidMiss(pts.ToArray(), out bool closed) < 0.075f && closed;
        }

        static float EllipsoidMiss(Vector3[] h) => EllipsoidMiss(h, out _);
        /// <summary>The best general ellipsoid through the points (least squares); returns the spread of the points round it. closed =
        /// it really is an ellipsoid (not a cylinder, a cone or a saddle).</summary>
        static float EllipsoidMiss(Vector3[] h, out bool closed)
        {
            closed = false; const int N = 9; var a = new double[N, N + 1]; var row = new double[N];
            void Row(Vector3 p) { row[0] = p.x * p.x; row[1] = p.y * p.y; row[2] = p.z * p.z; row[3] = p.x * p.y; row[4] = p.y * p.z; row[5] = p.z * p.x; row[6] = p.x; row[7] = p.y; row[8] = p.z; }
            foreach (var p in h) { Row(p); for (int i = 0; i < N; i++) { for (int j = 0; j < N; j++) a[i, j] += row[i] * row[j]; a[i, N] += row[i]; } }
            for (int i = 0; i < N; i++) a[i, i] += 1e-7;
            for (int c = 0; c < N; c++)
            {
                int best = c; for (int r = c + 1; r < N; r++) if (System.Math.Abs(a[r, c]) > System.Math.Abs(a[best, c])) best = r;
                for (int j = 0; j <= N; j++) { var x = a[c, j]; a[c, j] = a[best, j]; a[best, j] = x; }
                if (System.Math.Abs(a[c, c]) < 1e-12) return 9f;
                for (int r = 0; r < N; r++) { if (r == c) continue; double k = a[r, c] / a[c, c]; for (int j = c; j <= N; j++) a[r, j] -= k * a[c, j]; }
            }
            // its own quadratic form: every axis curves the same way, none more than ~8 times flatter than another
            double X(int i) => a[i, N] / a[i, i];
            var q = new double[3, 3] { { X(0), X(3) / 2, X(5) / 2 }, { X(3) / 2, X(1), X(4) / 2 }, { X(5) / 2, X(4) / 2, X(2) } };
            var e = Axes((double[,])q.Clone()); double least = double.MaxValue, most = double.MinValue;
            foreach (var x in e) { double y = 0; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) y += x[i] * q[i, j] * x[j]; least = System.Math.Min(least, y); most = System.Math.Max(most, y); }
            // (the fit's own centre may lie outside the points: x'Qx + b'x = 1 is an ellipsoid when Q has one sign and the rest agrees)
            closed = least > 0 ? most / least < 60 : most < 0 && least / most < 60;
            double sum = 0, sq = 0;
            foreach (var p in h) { Row(p); double y = 0; for (int i = 0; i < N; i++) y += row[i] * a[i, N] / a[i, i]; sum += y; sq += y * y; }
            double mean = sum / h.Length; return (float)(System.Math.Sqrt(System.Math.Max(0, sq / h.Length - mean * mean)) / 2.0);
        }
        /// <summary>The eigenvectors of a symmetric 3x3 matrix (Jacobi).</summary>
        static Vector3[] Axes(double[,] m)
        {
            var q = new double[3, 3]; for (int i = 0; i < 3; i++) q[i, i] = 1;
            for (int sweep = 0; sweep < 24; sweep++)
            {
                int p = 0, r = 1; if (System.Math.Abs(m[0, 2]) > System.Math.Abs(m[p, r])) { p = 0; r = 2; } if (System.Math.Abs(m[1, 2]) > System.Math.Abs(m[p, r])) { p = 1; r = 2; }
                if (System.Math.Abs(m[p, r]) < 1e-14 * (System.Math.Abs(m[0, 0]) + System.Math.Abs(m[1, 1]) + System.Math.Abs(m[2, 2]) + 1e-30)) break;
                double th = 0.5 * System.Math.Atan2(2 * m[p, r], m[r, r] - m[p, p]), c = System.Math.Cos(th), s = System.Math.Sin(th);
                for (int k = 0; k < 3; k++) { double a = m[k, p], b = m[k, r]; m[k, p] = c * a - s * b; m[k, r] = s * a + c * b; }
                for (int k = 0; k < 3; k++) { double a = m[p, k], b = m[r, k]; m[p, k] = c * a - s * b; m[r, k] = s * a + c * b; }
                for (int k = 0; k < 3; k++) { double a = q[k, p], b = q[k, r]; q[k, p] = c * a - s * b; q[k, r] = s * a + c * b; }
            }
            var o = new Vector3[3]; for (int i = 0; i < 3; i++) o[i] = new Vector3((float)q[0, i], (float)q[1, i], (float)q[2, i]).normalized;
            return o;
        }

        // ---------------------------------------------------------------------------------------- balls
        /// <summary>One smooth ball in the world, for <see cref="Heaps"/>.</summary>
        public class Ball { public string Name, Mat; public Vector3 Centre, Half; internal int Up; }

        /// <summary>Is this piece a failure on its own (allow-list aside)? A noisy lump always; a smooth ball from 0.8 m in ANY material
        /// (the Grand Circuit's carpet and paper "toys" got past a rule about stone and leaves), from 0.5 m in natural ones.</summary>
        public static bool Fails(Piece p, string material) => p.Noisy || p.Dome || p.Smooth && p.Size >= (NaturalMaterial(material) ? MinBall : MinBallAny);

        /// <summary>Heaps: three or more smooth balls (each may be small) running into each other, together 0.8 m or more - a clump
        /// standing in for a thing (a yarn pile, a bush, a cloud).</summary>
        public static List<List<Ball>> Heaps(List<Ball> all)
        {
            // (several in one place - a helmet per guard, parts waiting to be attached - are one)
            var balls = new List<Ball>(); var taken = new HashSet<(int, int, int)>(); foreach (var b in all) if (taken.Add((Mathf.RoundToInt(b.Centre.x * 20f), Mathf.RoundToInt(b.Centre.y * 20f), Mathf.RoundToInt(b.Centre.z * 20f)))) balls.Add(b);
            for (int i = 0; i < balls.Count; i++) balls[i].Up = i;
            int Root(int a) { while (balls[a].Up != a) { balls[a].Up = balls[balls[a].Up].Up; a = balls[a].Up; } return a; }
            var order = Enumerable.Range(0, balls.Count).OrderBy(i => balls[i].Centre.x - balls[i].Half.x).ToList();
            for (int i = 0; i < order.Count; i++)
                for (int j = i + 1; j < order.Count; j++)
                {
                    var a = balls[order[i]]; var b = balls[order[j]]; if (b.Centre.x - b.Half.x > a.Centre.x + a.Half.x) break;
                    var d = b.Centre - a.Centre; var s = a.Half + b.Half; d = new Vector3(d.x / Mathf.Max(1e-5f, s.x), d.y / Mathf.Max(1e-5f, s.y), d.z / Mathf.Max(1e-5f, s.z));
                    if (d.magnitude < 0.9f) balls[Root(order[j])].Up = Root(order[i]);
                }
            var res = new List<List<Ball>>();
            foreach (var g in Enumerable.Range(0, balls.Count).GroupBy(Root))
            {
                var l = g.Select(i => balls[i]).ToList(); if (l.Count < 3) continue;
                var lo = Vector3.positiveInfinity; var hi = Vector3.negativeInfinity; foreach (var b in l) { lo = Vector3.Min(lo, b.Centre - b.Half); hi = Vector3.Max(hi, b.Centre + b.Half); }
                var e = hi - lo; if (Mathf.Max(e.x, Mathf.Max(e.y, e.z)) >= MinBallAny) res.Add(l);
            }
            return res;
        }

        // ---------------------------------------------------------------------------------------- floating
        /// <summary>One renderer for the floating check, its vertices in world space. Loose = its pieces may be props (rock, stone,
        /// plants: not a plain box primitive).</summary>
        public class Body
        {
            public string Name, Mat; public Vector3[] V; public int[] T; public Vector3 Min, Max; public bool Loose;
            internal int[] PieceOf;
        }
        class Cand { public Body B; public Piece P; public Vector3[] Pts; public int Up; public bool Held; }

        /// <summary>Loose-prop-like pieces (closed, solid - they fill 15 % of their box, so no leaves or stems -, 0.25-12 m, in natural
        /// materials) that touch nothing: no other geometry
        /// within `gap` of them or through them, not even through the other loose pieces they touch.</summary>
        public static List<(Body body, Piece piece)> Floating(List<Body> bodies, float gap, out int candidates)
        {
            var cands = new List<Cand>();
            foreach (var b in bodies)
            {
                if (!b.Loose) continue;
                foreach (var tris in Split(b.V, b.T, out var weld))
                {
                    if (tris.Length > 2000) continue;
                    var p = Box(b.V, b.T, weld, tris); if (p == null || p.Size < 0.25f || p.Size > 12f || p.Aspect < 0.25f || Fill(b.V, b.T, p) < 0.15f || !Closed(b.V, b.T, weld, p)) continue;
                    if (b.PieceOf == null) { b.PieceOf = new int[b.T.Length / 3]; for (int i = 0; i < b.PieceOf.Length; i++) b.PieceOf[i] = -1; }
                    foreach (int i in tris) b.PieceOf[i / 3] = cands.Count;
                    var once = new HashSet<int>(); var pts = new List<Vector3>(); foreach (int i in tris) for (int k = 0; k < 3; k++) if (once.Add(weld[b.T[i + k]])) pts.Add(b.V[b.T[i + k]]);
                    cands.Add(new Cand { B = b, P = p, Pts = pts.ToArray(), Up = cands.Count });
                }
            }
            candidates = cands.Count; var res = new List<(Body, Piece)>(); if (cands.Count == 0) return res;
            int Root(int a) { while (cands[a].Up != a) { cands[a].Up = cands[cands[a].Up].Up; a = cands[a].Up; } return a; }
            var g = Vector3.one * gap;
            foreach (var b in bodies)
            {
                var near = new List<int>(); for (int c = 0; c < cands.Count; c++) if (!cands[Root(c)].Held && Over(cands[c].P.Min - g, cands[c].P.Max + g, b.Min, b.Max)) near.Add(c);
                if (near.Count == 0) continue;
                for (int i = 0; i + 2 < b.T.Length; i += 3)
                {
                    var x = b.V[b.T[i]]; var y = b.V[b.T[i + 1]]; var z = b.V[b.T[i + 2]]; var lo = Vector3.Min(x, Vector3.Min(y, z)); var hi = Vector3.Max(x, Vector3.Max(y, z));
                    int mine = b.PieceOf != null ? b.PieceOf[i / 3] : -1;
                    for (int q = 0; q < near.Count; q++)
                    {
                        int c = near[q]; var cd = cands[c]; if (!Over(cd.P.Min - g, cd.P.Max + g, lo, hi)) continue;
                        int rc = Root(c); if (cands[rc].Held) { near.RemoveAt(q--); continue; }
                        if (mine >= 0 && Root(mine) == rc) continue;
                        if (!Touches(cd, x, y, z, gap)) continue;
                        if (mine >= 0) { int rm = Root(mine); cands[rm].Up = rc; cands[rc].Held |= cands[rm].Held; } else cands[rc].Held = true;
                    }
                }
            }
            for (int c = 0; c < cands.Count; c++) if (!cands[Root(c)].Held) res.Add((cands[c].B, cands[c].P));
            foreach (var b in bodies) b.PieceOf = null;
            return res;
        }
        static float Fill(Vector3[] v, int[] t, Piece p)
        {
            double vol = 0; foreach (int i in p.Tris) vol += Vector3.Dot(v[t[i]] - p.Centre, Vector3.Cross(v[t[i + 1]] - p.Centre, v[t[i + 2]] - p.Centre)) / 6.0;
            var e = p.Max - p.Min; return (float)(System.Math.Abs(vol) / System.Math.Max(1e-9, (double)e.x * e.y * e.z));
        }
        static bool Over(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1) => a0.x <= b1.x && a1.x >= b0.x && a0.y <= b1.y && a1.y >= b0.y && a0.z <= b1.z && a1.z >= b0.z;
        static bool Touches(Cand c, Vector3 x, Vector3 y, Vector3 z, float gap)
        {
            float g2 = gap * gap; foreach (var p in c.Pts) if (PointTriangle(p, x, y, z) < g2) return true;
            var v = c.B.V; var t = c.B.T; var lo = c.P.Min - Vector3.one * gap; var hi = c.P.Max + Vector3.one * gap;
            bool ix = Over(x, x, lo, hi), iy = Over(y, y, lo, hi), iz = Over(z, z, lo, hi);
            foreach (int i in c.P.Tris)
            {
                var p = v[t[i]]; var q = v[t[i + 1]]; var r = v[t[i + 2]];
                if (ix && PointTriangle(x, p, q, r) < g2 || iy && PointTriangle(y, p, q, r) < g2 || iz && PointTriangle(z, p, q, r) < g2) return true;
                if (Crosses(p, q, x, y, z) || Crosses(q, r, x, y, z) || Crosses(r, p, x, y, z) || Crosses(x, y, p, q, r) || Crosses(y, z, p, q, r) || Crosses(z, x, p, q, r)) return true;
            }
            return false;
        }
        static bool Crosses(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c)
        {
            var d = q - p; var e1 = b - a; var e2 = c - a; var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h); if (Mathf.Abs(det) < 1e-12f) return false;
            float f = 1f / det; var s = p - a; float u = f * Vector3.Dot(s, h); if (u < 0f || u > 1f) return false;
            var k = Vector3.Cross(s, e1); float w = f * Vector3.Dot(d, k); if (w < 0f || u + w > 1f) return false;
            float at = f * Vector3.Dot(e2, k); return at >= 0f && at <= 1f;
        }
        /// <summary>The squared distance from a point to a triangle.</summary>
        static float PointTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return ap.sqrMagnitude;
            var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return bp.sqrMagnitude;
            float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) return (p - (a + ab * (d1 / Mathf.Max(1e-12f, d1 - d3)))).sqrMagnitude;
            var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return cp.sqrMagnitude;
            float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) return (p - (a + ac * (d2 / Mathf.Max(1e-12f, d2 - d6)))).sqrMagnitude;
            float va = d3 * d6 - d5 * d4; if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return (p - (b + (c - b) * ((d4 - d3) / Mathf.Max(1e-12f, d4 - d3 + (d5 - d6))))).sqrMagnitude;
            float dn = 1f / Mathf.Max(1e-12f, va + vb + vc); return (p - (a + ab * (vb * dn) + ac * (vc * dn))).sqrMagnitude;
        }

        /// <summary>Every blob in one mesh at a scale (both kinds; the caller decides about the smooth ones by their material).</summary>
        public static List<Piece> Blobs(Mesh mesh, Vector3 scale)
        {
            var res = new List<Piece>(); if (mesh == null || !mesh.isReadable || mesh.vertexCount < 12) return res;
            var b = Vector3.Scale(mesh.bounds.size, scale); if (Mathf.Max(Mathf.Abs(b.x), Mathf.Max(Mathf.Abs(b.y), Mathf.Abs(b.z))) < MinSize) return res;
            var v = mesh.vertices; for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], scale);
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                var t = mesh.GetTriangles(s);
                foreach (var tris in Split(v, t, out var weld)) { if (tris.Length < MinTris) continue; var p = Box(v, t, weld, tris); if (p == null) continue; Measure(v, t, weld, p); if (p.Noisy || p.Smooth || p.Dome) res.Add(p); }
            }
            return res;
        }
    }

    /// <summary>
    /// BLOB PROPS (QF46 6) runtime: in check runs, every mesh that was not in the scene when it loaded (debris, rubble, curtains, the
    /// pieces code makes: the build's check can never see those - Dan's curtain in the finale was one) goes through the same
    /// shape test once: at each boss fight's start, and every few seconds. A blob logs FAIL with its object's name.
    /// It also takes one capture of each place that had lumps (q46_06_*): from where the gameplay camera is when she comes near it
    /// with control and it is in the clear.
    /// </summary>
    public class BlobWatch : MonoBehaviour
    {
        static readonly HashSet<Mesh> Known = new HashSet<Mesh>(); static readonly HashSet<string> Names = new HashSet<string>();
        /// <summary>Round things made while playing that are meant to be round: how the object's name starts, and why.</summary>
        static readonly (string name, string why)[] Allowed =
        {
            ("Veyra", "the planet"), ("Mothership", "the egg-shaped mothership (seams, hull lights, the iris)"), ("GuardianOrb", "the mothership's guardian orbs (story)"),
            ("MsIn_Tower", "the mothership's towers, ringed with terraces"), ("GuideLight", "the guide light"), ("PassageShape", "the travel passage's records (the sphere is one)"), ("Shield", "the Grand Circuit's shield"), ("BubbleHelmet", "her helmet"),
        };
        static int _checked, _bad; float _at; BossFight _fight; float _fightAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!System.Environment.GetCommandLineArgs().Contains("-capture")) return;
            SceneManager.sceneLoaded += (scene, mode) => { foreach (var f in Resources.FindObjectsOfTypeAll<MeshFilter>()) if (f.sharedMesh != null && f.gameObject.scene == scene) Known.Add(f.sharedMesh); };
            var go = new GameObject("BlobWatch"); DontDestroyOnLoad(go); go.AddComponent<BlobWatch>();
        }
        void Update()
        {
            if (!ChapterCapture.Active) return;
            if (BossFight.Active != _fight) { _fight = BossFight.Active; _fightAt = _fight != null ? Time.time + 0.3f : -1f; }
            if (_fightAt > 0f && Time.time > _fightAt) { _fightAt = -1f; Scan(); QF45Watch.Log($"BLOB PROPS (QF46 6) runtime {SceneManager.GetActiveScene().name}: at the start of the {_fight.GetType().Name} - {_checked} meshes made or loaded while playing, shapeless lumps {_bad} (must be 0) - {(_bad == 0 ? "PASS" : "FAIL")}"); }
            Look();
            if (Time.time < _at) return; _at = Time.time + 5f; Scan();
        }

        // the places, per scene: capture name, the thing, how near she must be
        static readonly Dictionary<string, (string name, System.Func<Vector3> at, float near, string what)[]> Places = new Dictionary<string, (string, System.Func<Vector3>, float, string)[]>
        {
            { "Chapter1", new (string, System.Func<Vector3>, float, string)[] {
                ("q46_06_moon_chasm", () => new Vector3(13f, -9.8f, -5f), 14f, "the broken blocks and drums on the chasm's floor"),
                ("q46_06_moon_hall", () => new Vector3(23.1f, MoonLayout.Lower + 0.35f, -17.95f), 15f, "the fallen rib and blocks in the hall"),
                ("q46_06_moon_loose_stone", () => MoonLayout.StoneRest, 13f, "the loose block on the pillar"),
                ("q46_06_moon_lock", () => new Vector3(13.4f, MoonLayout.Lower + 0.5f, -37.0f), 8f, "the collapse over the lock") } },
            { "Venus", new (string, System.Func<Vector3>, float, string)[] {
                ("q46_06_venus_lamp_post", () => Beside(26f, -VenusTerrain.PathHalf - 1.1f, 1.9f), 14f, "the curled root lamp post and the plants"),
                ("q46_06_venus_arch", () => Beside(46f, -3f, 6.6f), 30f, "the vines on the garden arch"),
                ("q46_06_venus_gully", () => Beside(VenusLayout.SlabBridge, -6f, 1.0f), 17f, "the fallen beds in the gully"),
                ("q46_06_venus_basin", () => Beside(VenusLayout.BasinCentre, 0f, 1.2f), 44f, "the ledges in the basin"),
                ("q46_06_venus_device", () => VenusLayout.DeviceAt[0] + Vector3.up * 3f, 12f, "the device's cut crystal") } },
            { "Mars", new (string, System.Func<Vector3>, float, string)[] {
                ("q46_06_mars_market", () => MarsLayout.MarketAt + new Vector3(9.58f, 1.25f, 8.03f), 20f, "the grain sacks and jars on a stall"),
                ("q46_06_mars_ravine", () => new Vector3(47f, MarsLayout.FloorY + 7f, -112f), 48f, "the strata on the ravine's wall"),
                ("q46_06_mars_plaza", () => new Vector3(9.5f, 0.4f, 137.5f), 14f, "a fallen block of the lane walls") } },
        };
        static Vector3 Beside(float s, float side, float up) { var d = VenusTerrain.DirAtS(s); var p = VenusTerrain.AtS(s) + new Vector3(d.z, 0f, -d.x) * side; p.y = VenusTerrain.Height(p.x, p.z) + up; return p; }
        static Vector3 Beside(Vector3 at, float x, float up) { var p = at + Vector3.right * x; p.y = VenusTerrain.Height(p.x, p.z) + up; return p; }
        static readonly HashSet<string> Taken = new HashSet<string>(); ChapterSeven _seven; float _lookAt;
        void Look()
        {
            if (Time.time < _lookAt) return; _lookAt = Time.time + 0.5f;
            if (!Places.TryGetValue(SceneManager.GetActiveScene().name, out var list)) return;
            if (_seven == null) _seven = FindFirstObjectByType<ChapterSeven>();
            var cam = Camera.main; if (_seven == null || cam == null) return;
            bool control = false; try { control = MusicSystem.HasControl != null && MusicSystem.HasControl(); } catch { }
            if (!control) return;
            foreach (var (name, at, near, what) in list)
            {
                if (Taken.Contains(name)) continue;
                if (name == "q46_06_moon_lock") { var ch1 = FindFirstObjectByType<Chapter1Director>(); if (ch1 != null && ch1.LockUncovered) continue; }      // the collapse is gone by then
                var p = at(); if ((_seven.transform.position - p).magnitude > near) continue;
                var eye = cam.transform.position; if ((p - eye).magnitude < 1.5f || !ChapterCamera.ClearLine(eye, p + (eye - p).normalized * 0.5f)) continue;
                // the gate measures its subject by its renderers: a mark round the thing with no material (it draws nothing)
                Taken.Add(name); var mark = new GameObject(name).transform; mark.position = p; Destroy(mark.gameObject, 5f);
                mark.gameObject.AddComponent<MeshFilter>().sharedMesh = Markers.Dot((p - eye).magnitude * 0.06f); var none = mark.gameObject.AddComponent<MeshRenderer>(); none.sharedMaterials = new Material[0]; none.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ImageGate.ExpectSide(name, mark, what); StartCoroutine(ChapterCapture.I.ShotFrom(name, eye, p, 50f));
                return;
            }
        }
        static void Scan()
        {
            foreach (var f in Resources.FindObjectsOfTypeAll<MeshFilter>())
            {
                // (Unity's own sphere is one mesh for everything: those are told apart by their names)
                var m = f.sharedMesh; if (m == null || !f.gameObject.activeInHierarchy || !f.gameObject.scene.IsValid()) continue;
                bool unitys = m.name == "Sphere" || m.name == "Capsule";
                if (unitys ? !Names.Add(SceneManager.GetActiveScene().name + "/" + f.name) : !Known.Add(m)) continue;
                if (m.vertexCount > 6000) continue;
                var r = f.GetComponent<Renderer>(); if (r == null || r.sharedMaterial == null) continue;      // draws nothing (the marks round a capture's subject)
                _checked++; string mat = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "";
                // light, not a thing: what is drawn additively (glows, shields, beams)
                bool light = r != null && r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name.Contains("Additive");
                foreach (var p in BlobShape.Blobs(m, f.transform.lossyScale))
                {
                    if (!BlobShape.Fails(p, mat) || !p.Noisy && (light || (Allowed.Any(a => f.name.StartsWith(a.name)) || BlobShape.Allowed.Any(a => f.name.Contains(a.name)) || f.transform.parent != null && f.transform.parent.name.StartsWith("GcToy_")))) continue;
                    _bad++; if (_bad <= 40) QF45Watch.Log($"BLOB PROPS (QF46 6) runtime {SceneManager.GetActiveScene().name}: '{f.name}' ({mat}) at {f.transform.position} is a {(p.Noisy ? "noisy lump" : p.Smooth ? "smooth ball" : "bare gumdrop")} ({p}) - FAIL");
                }
            }
        }
    }
}
