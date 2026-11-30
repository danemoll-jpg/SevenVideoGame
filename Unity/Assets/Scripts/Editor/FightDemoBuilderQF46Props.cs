using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF46 (6): what stands where the dark lumps were. The noisy ellipsoid that made them (QF40 8 the Moon, QF45 3 Europa, QF46 6
    /// everywhere else) is deleted, and the BLOB PROPS check fails the build on anything shaped like it. The kinds, per area:
    ///  - the Moon: <see cref="CutStone"/> (broken dressed blocks) and <see cref="DrumPiece"/> (broken column drums);
    ///  - Venus: <see cref="Shrub"/> (a rosette of broad leaves with pods on stems), <see cref="Tree"/> (a tree fern: a bare trunk and
    ///    tiers of arching fronds), <see cref="Vine"/> (trailing vines), <see cref="CurledPost"/> (a root post curled like a young
    ///    fern), <see cref="Ledge"/> / <see cref="Plate"/> (layered slabs set into the ground);
    ///  - Mars: <see cref="Ledge"/> with an undercut (wind-cut ledges standing in the sand), <see cref="Buttress"/> (the ravine walls'
    ///    strata), <see cref="CutStone"/> (fallen masonry);
    ///  - the Round 4 cave: <see cref="Plate"/> ledges, <see cref="Buttress"/> round the mouth;
    ///  - the Grand Circuit: <see cref="Plate"/> / <see cref="Ledge"/> rocks, <see cref="LeafCrown"/> canopies.
    /// Stone has flat faces on their own vertices (hard edges with Finish and SmoothFinish alike); leaves are thin closed blades.
    /// Every shape draws only from its own seed, so a caller's random stream stays as it was.
    /// </summary>
    public static partial class FightDemoBuilder
    {
        // ---------------------------------------------------------------------------------------- stone
        /// <summary>A flat-faced solid between two rings (a closed convex prism / frustum). bottom = false: open underneath (a piece
        /// that is always sunk into the ground).</summary>
        static void PrismSolid(List<Vector3> v, List<int> t, Vector3[] bot, Vector3[] top, bool bottom = true)
        {
            int n = bot.Length; var mid = Vector3.zero; for (int i = 0; i < n; i++) mid += bot[i] + top[i]; mid /= n * 2;
            void Face(params Vector3[] p)
            {
                int b = v.Count; v.AddRange(p);
                var nf = Vector3.zero; for (int i = 1; i + 1 < p.Length; i++) nf += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]);
                bool flip = Vector3.Dot(nf, p[0] - mid) < 0f;
                for (int i = 1; i + 1 < p.Length; i++) { t.Add(b); t.Add(b + (flip ? i + 1 : i)); t.Add(b + (flip ? i : i + 1)); }
            }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; Face(bot[i], bot[j], top[j], top[i]); }
            Face(top); if (bottom) Face(bot);
        }

        /// <summary>A broken dressed block (the same piece as the fights' debris, <see cref="Seven.Markers.ChippedBlock"/>): centre, full size.</summary>
        static void CutStone(List<Vector3> v, List<int> t, Vector3 c, Vector3 size, Quaternion rot, int seed, int cuts = 3)
            => Seven.Markers.ChippedBlock(v, t, c, size * 0.5f, rot, seed, cuts);

        /// <summary>A broken dressed block lying on the ground: `at` = the ground under it, sunk in a little, hardly tilted.</summary>
        static void LyingStone(List<Vector3> v, List<int> t, Vector3 at, Vector3 size, int seed)
        {
            var r = new System.Random(seed + 4099); float R() => (float)r.NextDouble();
            float tilt = 7f, sink = size.y * 0.06f + Mathf.Max(size.x, size.z) * 0.5f * Mathf.Sin(tilt * Mathf.Deg2Rad) * 0.7f;
            CutStone(v, t, at + Vector3.up * (size.y * 0.5f - sink), size, Quaternion.Euler((R() - 0.5f) * 2f * tilt, R() * 360f, (R() - 0.5f) * 2f * tilt), seed);
        }

        /// <summary>One bed of layered rock: an irregular flat slab with 6-7 straight sides. at = the middle of its underside.</summary>
        static void Plate(List<Vector3> v, List<int> t, Vector3 at, Vector3 size, Quaternion rot, int seed, float taper = 0.9f, bool bottom = true)
        {
            var r = new System.Random(seed * 6151 + 29); float R() => (float)r.NextDouble();
            int n = 6 + r.Next(2); float a0 = R() * 360f; var bo = new Vector3[n]; var to = new Vector3[n];
            float tx = (R() - 0.5f) * 0.16f, tz = (R() - 0.5f) * 0.16f;                              // the bed dips a little
            for (int i = 0; i < n; i++)
            {
                float a = (a0 + (i + (R() - 0.5f) * 0.45f) * 360f / n) * Mathf.Deg2Rad, w = 0.43f + R() * 0.11f;
                var p = new Vector3(Mathf.Cos(a) * w, 0f, Mathf.Sin(a) * w);
                bo[i] = at + rot * Vector3.Scale(p, size);
                to[i] = at + rot * Vector3.Scale(new Vector3(p.x * taper, 1f + p.x * tx + p.z * tz, p.z * taper), size);
            }
            PrismSolid(v, t, bo, to, bottom);
        }

        /// <summary>A low outcrop of layered rock standing in the ground: 2-4 beds, each set back from (or, undercut, jutting out over)
        /// the one below. at = the ground, size = its full width, height above the ground, depth.</summary>
        static void Ledge(List<Vector3> v, List<int> t, Vector3 at, Vector3 size, float yaw, int seed, int beds = 3, bool undercut = false)
        {
            var r = new System.Random(seed * 3571 + 7); float R() => (float)r.NextDouble();
            float sunk = Mathf.Max(0.12f, size.y * 0.3f), y = -sunk, total = size.y + sunk;
            for (int i = 0; i < beds; i++)
            {
                float u = i / (float)Mathf.Max(1, beds - 1), h = total / beds * (0.85f + R() * 0.3f); if (i == beds - 1) h = Mathf.Max(size.y - y, size.y * 0.15f);
                // wind-cut: the sand has worn the foot away and the hard cap sticks out; otherwise each bed steps back
                float k = undercut ? Mathf.Lerp(0.66f, 1f, u) : Mathf.Lerp(1f, 0.62f, u);
                var off = new Vector3((R() - 0.5f) * 0.14f * size.x, 0f, (R() - 0.5f) * 0.14f * size.z) * (i == 0 ? 0f : 1f);
                var q = Quaternion.Euler(0f, yaw + (R() - 0.5f) * 14f, 0f);
                Plate(v, t, at + Quaternion.Euler(0f, yaw, 0f) * off + Vector3.up * (y - 0.02f), new Vector3(size.x * k, h + 0.02f, size.z * k), q, seed * 11 + i, undercut ? 1.04f : 0.92f);
                y += h;
            }
        }

        /// <summary>A strata buttress against a wall: beds of uneven thickness and depth from y0 up to y1. (wallX, z) = the wall's face,
        /// into = the direction out of the wall (+1 / -1 on x), width = along the wall, depth = how far the beds stand out.</summary>
        static void Buttress(List<Vector3> v, List<int> t, float wallX, float into, float z, float y0, float y1, float width, float depth, int seed)
        {
            var r = new System.Random(seed * 2741 + 3); float R() => (float)r.NextDouble();
            float y = y0;
            while (y < y1 - 0.3f)
            {
                float h = Mathf.Min(y1 - y, 1.1f + R() * 2.3f); if (y1 - y - h < 0.6f) h = y1 - y;
                float u = Mathf.InverseLerp(y0, y1, y), d = depth * (1.05f - u * 0.45f) * (0.62f + R() * 0.45f), w = width * (1.05f - u * 0.35f) * (0.8f + R() * 0.3f);
                MBox(v, t, new Vector3(wallX + into * (d - 1.5f) * 0.5f, y + h * 0.5f, z + (R() - 0.5f) * width * 0.16f), new Vector3(d + 1.5f, h - 0.05f, w), (R() - 0.5f) * 9f, 0.02f + R() * 0.03f);
                y += h;
            }
        }

        /// <summary>A drum of a broken column: 14 straight flutes, one end snapped off at an angle. c = its middle, rot * up = its axis.</summary>
        static void DrumPiece(List<Vector3> v, List<int> t, Vector3 c, float radius, float length, Quaternion rot, int seed)
        {
            var r = new System.Random(seed + 811); const int n = 14; var bo = new Vector3[n]; var to = new Vector3[n];
            float a1 = (float)r.NextDouble() * Mathf.PI * 2f, slant = 0.35f + (float)r.NextDouble() * 0.3f;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f; var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                bo[i] = c + rot * (p + Vector3.down * length * 0.5f);
                to[i] = c + rot * (p + Vector3.up * (length * 0.5f + Mathf.Cos(a - a1) * radius * slant));
            }
            PrismSolid(v, t, bo, to);
        }

        /// <summary>A cut crystal: six long facets between an upper and a lower point. c = its middle.</summary>
        static void DeviceCrystal(List<Vector3> v, List<int> t, Vector3 c, float radius, float half, int seed)
        {
            var r = new System.Random(seed); const int n = 6; float a0 = (float)r.NextDouble() * 60f;
            Vector3 P(int i, float y, float k) { float a = (a0 + i * 60f) * Mathf.Deg2Rad; return c + new Vector3(Mathf.Cos(a) * radius * k, y * half, Mathf.Sin(a) * radius * k); }
            Vector3 top = c + Vector3.up * half, bot = c + Vector3.down * half;
            for (int i = 0; i < n; i++)
            {
                FaceOut(v, t, c, P(i, 0.45f, 1f), P(i + 1, 0.45f, 1f), top);
                FaceOut(v, t, c, P(i, -0.25f, 0.92f), P(i + 1, -0.25f, 0.92f), P(i + 1, 0.45f, 1f), P(i, 0.45f, 1f));
                FaceOut(v, t, c, P(i, -0.25f, 0.92f), P(i + 1, -0.25f, 0.92f), bot);
            }
        }

        // ---------------------------------------------------------------------------------------- built things that were bare ellipsoids / domes
        /// <summary>A plated hull along z through stations (z, half width, half height, centre y, squareness 2 = round .. 6 = boxy): each
        /// plate has its own points, so its seams show; both ends are closed flat.</summary>
        static void PlatedHull(List<Vector3> v, List<int> t, (float z, float w, float h, float y, float sq)[] st, int sides = 20)
        {
            Vector3[] Section(int i)
            {
                var s = st[i]; var r = new Vector3[sides];
                for (int k = 0; k < sides; k++)
                {
                    float a = (k + 0.5f) / sides * Mathf.PI * 2f, c = Mathf.Cos(a), n = Mathf.Sin(a), e = 2f / s.sq;
                    r[k] = new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * s.w, s.y + Mathf.Sign(n) * Mathf.Pow(Mathf.Abs(n), e) * s.h, s.z);
                }
                return r;
            }
            for (int i = 0; i + 1 < st.Length; i++)
            {
                int b = v.Count; v.AddRange(Section(i)); v.AddRange(Section(i + 1));
                for (int k = 0; k < sides; k++) { int q = (k + 1) % sides; t.AddRange(new[] { b + k, b + q, b + sides + k, b + q, b + sides + q, b + sides + k }); }
            }
            foreach (int end in new[] { 0, st.Length - 1 })
            {
                int b = v.Count; v.AddRange(Section(end));
                for (int k = 1; k + 1 < sides; k++) { t.Add(b); t.Add(b + (end == 0 ? k + 1 : k)); t.Add(b + (end == 0 ? k : k + 1)); }
            }
        }

        /// <summary>A submersible's hull (QF46 6: it was one ellipsoid): a plated pressure hull with frames round it, a blunt bow with a
        /// framed port, ballast tanks strapped along its sides, skids, tail planes. Bow at +z; len / wid / hgt = the old craft's size.</summary>
        static void SubmersibleHull(List<Vector3> v, List<int> t, float len, float wid, float hgt, bool big)
        {
            float l = len * 0.5f, w = wid * 0.42f, h = hgt * 0.46f;
            PlatedHull(v, t, new[] { (-l, w * 0.34f, h * 0.36f, 0f, 2f), (-l * 0.9f, w * 0.4f, h * 0.42f, 0f, 2.4f), (-l * 0.52f, w * 0.92f, h * 0.94f, 0f, 4.4f), (-l * 0.1f, w, h, 0f, 5f),
                                     (l * 0.5f, w, h, 0f, 5f), (l * 0.8f, w * 0.84f, h * 0.8f, -h * 0.06f, 4f), (l * 0.94f, w * 0.56f, h * 0.54f, -h * 0.1f, 2.4f) });
            List<Vector3> Loop(float z, float lw, float lh, float y, float sq) { var r = new List<Vector3>(); for (int k = 0; k < 24; k++) { float a = k * 15f * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a); r.Add(new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / sq) * lw, y + Mathf.Sign(n) * Mathf.Pow(Mathf.Abs(n), 2f / sq) * lh, z)); } return r; }
            foreach (float z in new[] { -0.5f, -0.1f, 0.16f, 0.42f }) Sweep(v, t, Loop(z * l, w * (z < -0.4f ? 0.93f : 1.01f), h * (z < -0.4f ? 0.95f : 1.01f), 0f, z < -0.4f ? 4.4f : 5f), wid * 0.022f, true, 6);      // the frames
            Sweep(v, t, Loop(l * 0.945f, w * 0.5f, h * 0.48f, -h * 0.1f, 2.2f), wid * 0.04f, true, 8);                                                                                // the bow port's frame
            foreach (float sx in new[] { -1f, 1f })
            {
                // a ballast tank along the side, held by two straps
                float tr = hgt * 0.13f, tx = sx * (w + tr * 0.75f), ty = -h * 0.42f;
                int from = v.Count; PlatedHull(v, t, new[] { (-l * 0.5f, tr * 0.5f, tr * 0.5f, 0f, 2f), (-l * 0.44f, tr, tr, 0f, 2f), (l * 0.36f, tr, tr, 0f, 2f), (l * 0.48f, tr * 0.35f, tr * 0.35f, 0f, 2f) }, 12);
                for (int i = from; i < v.Count; i++) v[i] += new Vector3(tx, ty, 0f);
                foreach (float z in new[] { -0.3f, 0.2f }) Sweep(v, t, Enumerable.Range(0, 14).Select(k => { float a = k / 14f * Mathf.PI * 2f; return new Vector3(tx + Mathf.Cos(a) * tr * 1.04f, ty + Mathf.Sin(a) * tr * 1.04f, z * l); }).ToList(), tr * 0.12f, true, 5);
                // a skid under it on two legs
                float kx = sx * w * 0.72f, ky = -hgt * 0.56f;
                Sweep(v, t, new[] { new Vector3(kx, ky + hgt * 0.08f, l * 0.62f), new Vector3(kx, ky, l * 0.45f), new Vector3(kx, ky, -l * 0.42f) }, wid * 0.025f, false, 6);
                foreach (float z in new[] { -0.28f, 0.3f }) Sweep(v, t, new[] { new Vector3(kx, ky, z * l), new Vector3(kx * 0.8f, -h * 0.7f, z * l) }, wid * 0.02f, false, 6);
                // tail planes
                float span = big ? 0.62f : 0.4f;
                PrismSolid(v, t, new[] { new Vector3(sx * w * 0.4f, -hgt * 0.02f, -l * 0.6f), new Vector3(sx * (w * 0.4f + wid * span * 0.6f), -hgt * 0.02f, -l * 0.82f), new Vector3(sx * (w * 0.4f + wid * span * 0.6f), -hgt * 0.02f, -l * 0.98f), new Vector3(sx * w * 0.3f, -hgt * 0.02f, -l * 0.96f) },
                                 new[] { new Vector3(sx * w * 0.4f, hgt * 0.03f, -l * 0.6f), new Vector3(sx * (w * 0.4f + wid * span * 0.6f), hgt * 0.015f, -l * 0.82f), new Vector3(sx * (w * 0.4f + wid * span * 0.6f), hgt * 0.015f, -l * 0.98f), new Vector3(sx * w * 0.3f, hgt * 0.03f, -l * 0.96f) });
            }
            // the rudder
            PrismSolid(v, t, new[] { new Vector3(-wid * 0.02f, h * 0.35f, -l * 0.62f), new Vector3(-wid * 0.02f, h * 1.25f, -l * 0.84f), new Vector3(-wid * 0.02f, h * 1.25f, -l * 0.99f), new Vector3(-wid * 0.02f, h * 0.25f, -l * 0.97f) },
                             new[] { new Vector3(wid * 0.02f, h * 0.35f, -l * 0.62f), new Vector3(wid * 0.02f, h * 1.25f, -l * 0.84f), new Vector3(wid * 0.02f, h * 1.25f, -l * 0.99f), new Vector3(wid * 0.02f, h * 0.25f, -l * 0.97f) });
        }
        /// <summary>The submersible's wheelhouse (it was a second ellipsoid on top): raked walls, a flat roof with a hatch ring and a mast.</summary>
        static void SubmersibleCabin(List<Vector3> v, List<int> t, float len, float wid, float hgt)
        {
            float y0 = hgt * 0.36f, y1 = hgt * 0.62f, w = wid * 0.27f, z0 = -len * 0.02f, z1 = len * 0.36f;
            PrismSolid(v, t, new[] { new Vector3(-w, y0, z0), new Vector3(w, y0, z0), new Vector3(w, y0, z1 - len * 0.04f), new Vector3(w * 0.6f, y0, z1), new Vector3(-w * 0.6f, y0, z1), new Vector3(-w, y0, z1 - len * 0.04f) },
                             new[] { new Vector3(-w * 0.8f, y1, z0 + len * 0.03f), new Vector3(w * 0.8f, y1, z0 + len * 0.03f), new Vector3(w * 0.8f, y1, z1 - len * 0.12f), new Vector3(w * 0.5f, y1, z1 - len * 0.09f), new Vector3(-w * 0.5f, y1, z1 - len * 0.09f), new Vector3(-w * 0.8f, y1, z1 - len * 0.12f) });
            var hc = new Vector3(0f, y1, z0 + len * 0.1f); float hr = wid * 0.12f;
            Sweep(v, t, Enumerable.Range(0, 16).Select(k => hc + new Vector3(Mathf.Cos(k / 16f * Mathf.PI * 2f) * hr, hgt * 0.015f, Mathf.Sin(k / 16f * Mathf.PI * 2f) * hr)).ToList(), wid * 0.018f, true, 6);
            Sweep(v, t, new[] { new Vector3(w * 0.55f, y1 - 0.01f, z0 + len * 0.05f), new Vector3(w * 0.55f, y1 + hgt * 0.22f, z0 + len * 0.04f) }, wid * 0.012f, false, 5);
        }

        /// <summary>Cattalus's little cable car (it was one ellipsoid): a plated cabin with a raked nose at both ends, a hung roof rail,
        /// a bumper, its hanger's shoe. Hangs from the origin, its middle 0.9 m down.</summary>
        static void CableCar(List<Vector3> v, List<int> t)
        {
            int b = v.Count;
            PlatedHull(v, t, new[] { (-1.8f, 0.62f, 0.5f, 0f, 5f), (-1.45f, 0.92f, 0.66f, 0f, 6f), (-0.5f, 0.92f, 0.66f, 0f, 6f), (0.5f, 0.92f, 0.66f, 0f, 6f), (1.45f, 0.92f, 0.66f, 0f, 6f), (1.8f, 0.62f, 0.5f, 0f, 5f) }, 24);
            for (int i = b; i < v.Count; i++) v[i] += Vector3.down * 0.9f;
            MBox(v, t, new Vector3(0f, -0.2f, 0f), new Vector3(1.0f, 0.12f, 2.5f), 0f, 0f);
            MBox(v, t, new Vector3(0f, -1.6f, 0f), new Vector3(1.5f, 0.12f, 3.3f), 0f, 0f);
            foreach (float s in new[] { -1f, 1f }) Sweep(v, t, new[] { new Vector3(s * 0.97f, -1.2f, -1.5f), new Vector3(s * 0.97f, -1.2f, 1.5f) }, 0.05f, false, 6);
        }

        /// <summary>A lathe profile whose corners stay sharp: every inner point twice, so the faces either side never share a normal (a
        /// stepped profile shaded as one smooth swelling looks like a gumdrop again).</summary>
        static Vector2[] Crisp(params Vector2[] p) => p.SelectMany((x, i) => i == 0 || i == p.Length - 1 ? new[] { x } : new[] { x, x }).ToArray();

        /// <summary>An ice-block hut: three courses of eight cut blocks stepping in, a capstone, a low entrance with a lintel toward `yaw`.</summary>
        static void IceHut(List<Vector3> v, List<int> t, Vector3 at, float r, float h, float yaw)
        {
            var y = new[] { -0.6f, h * 0.38f, h * 0.72f, h * 0.95f }; var k = new[] { 1f, 0.8f, 0.52f };
            for (int c = 0; c < 3; c++)
                for (int i = 0; i < 8; i++)
                    MBox(v, t, at + Polar(r * k[c] * 0.82f, -yaw + 90f + (i + 0.5f + c * 0.5f) * 45f, (y[c] + y[c + 1]) * 0.5f), new Vector3(r * k[c] * 0.36f, y[c + 1] - y[c] + 0.15f, r * k[c] * 0.72f), yaw - 90f - (i + 0.5f + c * 0.5f) * 45f, 0.06f);
            MBox(v, t, at + Vector3.up * h * 0.93f, new Vector3(r * 0.62f, h * 0.16f, r * 0.62f), yaw, 0.1f);
            MBox(v, t, at + Vector3.up * h * 0.3f, new Vector3(r * 1.15f, h * 0.75f, r * 1.15f), yaw, 0.02f);      // (the dark inside, so no gap shows through)
            var f = Quaternion.Euler(0f, yaw, 0f);
            foreach (float s in new[] { -1f, 1f }) MBox(v, t, at + f * new Vector3(s * r * 0.3f, h * 0.2f, r * 1.1f), new Vector3(r * 0.16f, h * 0.48f, r * 0.5f), yaw, 0.02f);
            MBox(v, t, at + f * new Vector3(0f, h * 0.48f, r * 1.1f), new Vector3(r * 0.86f, h * 0.12f, r * 0.58f), yaw, 0.02f);
        }

        /// <summary>A mothership tower for the Grand Circuit (QF46 6: these were 131 bare gumdrops whose feet were lost in the haze): a
        /// dark stepped podium set into the floor, a ribbed shaft, three set-back storeys with overhanging terraces and bands of
        /// light, a needle.</summary>
        static void BiaCityTower(AK k, Material body, Material dark, Material glow, Vector3 at, float w, float h, int seed)
        {
            var r = new System.Random(seed * 91 + 4); float R() => (float)r.NextDouble();
            var (dv, dt) = k.Of(dark); var (v, t) = k.Of(body); var (gv, gt) = k.Of(glow);
            Append(dv, dt, Lathe(Crisp(new Vector2(w * 1.65f, -6f), new Vector2(w * 1.65f, 0.7f), new Vector2(w * 1.3f, 0.7f), new Vector2(w * 1.3f, 1.8f), new Vector2(0f, 1.8f)), 0f, 360f, 16, null, at));
            float y = 1.8f, rad = w * 0.82f; float[] part = { 0.44f, 0.33f, 0.23f }; int sides = 12;
            for (int s = 0; s < 3; s++)
            {
                float sh = h * part[s] * (0.9f + R() * 0.2f), top = y + sh;
                Append(v, t, Lathe(Crisp(new Vector2(rad, y), new Vector2(rad * 0.93f, top - 1f), new Vector2(rad * 1.22f, top - 0.5f), new Vector2(rad * 1.22f, top + 0.35f), new Vector2(0f, top + 0.35f)), 0f, 360f, sides, null, at));
                for (int q = 0; q < sides; q += s == 0 ? 1 : 2) { float a = q * Mathf.PI * 2f / sides; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Sweep(dv, dt, new[] { at + d * rad + Vector3.up * y, at + d * rad * 0.94f + Vector3.up * (top - 0.8f) }, w * 0.035f, false, 4); }
                Append(gv, gt, Lathe(new[] { new Vector2(rad * 0.97f, top - sh * 0.36f), new Vector2(rad * 0.965f, top - sh * 0.36f + 0.5f) }, 0f, 360f, sides, null, at));
                y = top; rad *= 0.66f;
            }
            Sweep(v, t, new[] { at + Vector3.up * y, at + Vector3.up * (y + h * 0.16f + 2f) }, w * 0.035f, false, 6);
        }

        // ---------------------------------------------------------------------------------------- plants
        /// <summary>A grown stem along a smooth curve, tapering r0 -> r1, closed ends. (Its frame is carried along the curve: <see cref="Tube"/>
        /// measures its frame against straight up, so it pinches wherever an upright stem leans the other way.)</summary>
        static void Stem(List<Vector3> v, List<int> t, IList<Vector3> ctrl, float r0, float r1, int sides = 8, int per = 4)
        {
            var pts = new List<Vector3>(); int c = ctrl.Count;
            for (int i = 0; i < c - 1; i++)
                for (int k = 0; k < per; k++)
                {
                    var p0 = ctrl[Mathf.Max(0, i - 1)]; var p1 = ctrl[i]; var p2 = ctrl[i + 1]; var p3 = ctrl[Mathf.Min(c - 1, i + 2)]; float s = k / (float)per;
                    pts.Add(0.5f * (2f * p1 + (p2 - p0) * s + (2f * p0 - 5f * p1 + 4f * p2 - p3) * s * s + (3f * p1 - p0 - 3f * p2 + p3) * s * s * s));
                }
            pts.Add(ctrl[c - 1]);
            int n = pts.Count, b = v.Count; var side = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var d = (pts[Mathf.Min(n - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                if (i == 0) { side = Vector3.Cross(d, Vector3.forward); if (side.sqrMagnitude < 0.05f) side = Vector3.Cross(d, Vector3.right); }
                side = (side - d * Vector3.Dot(side, d)).normalized; var up = Vector3.Cross(side, d); float r = Mathf.Lerp(r0, r1, i / (float)(n - 1));
                for (int k = 0; k < sides; k++) { float a = k * Mathf.PI * 2f / sides; v.Add(pts[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r); }
            }
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < sides; k++) { int a = b + i * sides + k, e = b + i * sides + (k + 1) % sides; t.AddRange(new[] { a, a + sides, e, e, a + sides, e + sides }); }
            foreach (int end in new[] { 0, n - 1 })
            {
                int e0 = v.Count; for (int k = 0; k < sides; k++) v.Add(v[b + end * sides + k]);
                for (int k = 1; k + 1 < sides; k++) { t.Add(e0); t.Add(e0 + (end == 0 ? k : k + 1)); t.Add(e0 + (end == 0 ? k + 1 : k)); }
            }
        }

        /// <summary>A leaf: a thin closed blade from its root, rising along `dir` and drooping by `droop` (in lengths) at the tip, a raised
        /// rib along its middle.</summary>
        static void Leaf(List<Vector3> v, List<int> t, Vector3 root, Vector3 dir, float length, float width, float droop, int seg = 4)
        {
            dir.Normalize(); var side = Vector3.Cross(Vector3.up, dir); if (side.sqrMagnitude < 0.01f) side = Vector3.right; side.Normalize();
            Vector3 At(float u) => root + dir * length * u + Vector3.down * droop * length * u * u;
            int b = v.Count; float th = Mathf.Max(0.004f, width * 0.05f);
            for (int i = 0; i < seg; i++)
            {
                float u = i / (float)seg, w = width * 0.5f * Mathf.Max(0.12f, Mathf.Sin(Mathf.Pow(u, 0.75f) * Mathf.PI));
                var d = (At(u + 0.02f) - At(Mathf.Max(0f, u - 0.02f))).normalized; var up = Vector3.Cross(d, side).normalized;
                var p = At(u);
                // left, rib, right over it; right, keel, left under it: the two faces have their own points (each lit by its own side,
                // and no normal at the edge or the tip can cancel out to zero)
                var lf = p - side * w + up * w * 0.22f; var rg = p + side * w + up * w * 0.22f;
                v.Add(lf); v.Add(p + up * th); v.Add(rg); v.Add(rg); v.Add(p - up * th); v.Add(lf);
            }
            int tip = v.Count; v.Add(At(1f)); v.Add(At(1f));
            for (int i = 0; i < seg; i++)
                foreach (int k in new[] { 0, 1, 3, 4 })
                {
                    int a = b + i * 6 + k, e = a + 1;
                    if (i < seg - 1) { t.Add(a); t.Add(a + 6); t.Add(e); t.Add(e); t.Add(a + 6); t.Add(e + 6); }
                    else { t.Add(a); t.Add(tip + k / 3); t.Add(e); }
                }
        }

        /// <summary>Venus's garden plant: a rosette of broad arching leaves in two rings, two or three pods on curved stems.
        /// size = its radius; it stands at `at` (the old soft ball's size and place, its two random draws too).</summary>
        static void Shrub(List<Vector3> v, List<int> t, System.Random r, Vector3 at, float size)
        {
            float tall = 0.7f + (float)r.NextDouble() * 0.5f; int seed = r.Next(1000);
            var q = new System.Random(seed * 131 + 1); float R() => (float)q.NextDouble();
            var foot = at + Vector3.down * 0.1f; float a0 = R() * 360f;
            for (int ring = 0; ring < 2; ring++)
            {
                int n = ring == 0 ? 8 : 6;
                for (int i = 0; i < n; i++)
                {
                    float a = a0 + ring * 24f + i * 360f / n + (R() - 0.5f) * 16f;
                    var d = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, (ring == 0 ? 0.75f : 1.9f) * tall, 1f);
                    Leaf(v, t, foot, d, size * (ring == 0 ? 1.35f : 1.5f) * (0.85f + R() * 0.3f), size * (0.36f + R() * 0.1f), ring == 0 ? 0.42f : 0.3f);
                }
            }
            int pods = 2 + q.Next(2);
            for (int i = 0; i < pods; i++)
            {
                var d = Quaternion.Euler(0f, a0 + i * 130f, 0f) * Vector3.forward; float h = size * tall * (1.6f + R() * 0.5f);
                var tip = foot + Vector3.up * h + d * size * 0.35f;
                Sweep(v, t, new[] { foot, foot + Vector3.up * h * 0.6f + d * size * 0.05f, tip }, size * 0.022f, false, 5);
                for (int k = 0; k < 4; k++) Leaf(v, t, tip, Quaternion.Euler(0f, k * 90f, 0f) * new Vector3(0f, 2.2f, 1f), size * 0.3f, size * 0.13f, 0f, 3);      // a pod opening in four
            }
        }

        /// <summary>Venus's garden tree: a tree fern - a slender, slightly bent trunk with leaf scars and tiers of long arching fronds
        /// (four random draws, like the stacked balls it replaces).</summary>
        static void Tree(List<Vector3> v, List<int> t, System.Random r, Vector3 at, float h)
        {
            int seed = 0; for (int i = 0; i < 4; i++) seed = seed * 7 + r.Next(1000);
            var q = new System.Random(seed); float R() => (float)q.NextDouble();
            var lean = new Vector3(R() - 0.5f, 0f, R() - 0.5f) * h * 0.1f; float top = h * 0.8f;
            Vector3 Trunk(float u) => at + Vector3.up * (top * u - 0.15f * (1f - u)) + lean * Mathf.Sin(u * Mathf.PI * 0.8f);
            Stem(v, t, new[] { Trunk(0f), Trunk(0.35f), Trunk(0.7f), Trunk(1f) }, h * 0.035f, h * 0.018f, 7, 3);
            for (int k = 0; k < 4; k++) { float u = 0.12f + k * 0.13f; Sweep(v, t, new[] { Trunk(u), Trunk(u + 0.03f) }, h * 0.04f, false, 7); }   // the scars of old fronds
            float a0 = R() * 360f;
            foreach (var (u, n, rise, len) in new[] { (0.58f, 7, 0.35f, 0.27f), (0.8f, 8, 0.6f, 0.3f), (0.98f, 9, 1.1f, 0.33f) })
            {
                for (int i = 0; i < n; i++)
                    Leaf(v, t, Trunk(u), Quaternion.Euler(0f, a0 + i * 360f / n + (R() - 0.5f) * 14f, 0f) * new Vector3(0f, rise * (0.85f + R() * 0.3f), 1f), h * len * (0.9f + R() * 0.25f), h * 0.085f, 0.55f, 4);
                a0 += 25f;
            }
        }

        /// <summary>A trailing vine hanging from `from`: a thin stem with pairs of hanging leaves, a bud at its end.</summary>
        static void Vine(List<Vector3> v, List<int> t, Vector3 from, float length, int seed)
        {
            var q = new System.Random(seed * 17 + 9); float R() => (float)q.NextDouble(); float ph = R() * 6f; const int N = 6;
            var path = new List<Vector3>(); for (int i = 0; i <= N; i++) { float u = i / (float)N; path.Add(from + new Vector3(Mathf.Sin(u * 3f + ph) - Mathf.Sin(ph), 0f, Mathf.Cos(u * 2.5f + ph) - Mathf.Cos(ph)) * 0.14f + Vector3.down * length * u); }
            Sweep(v, t, path, 0.035f, false, 5);
            for (int i = 1; i <= N; i++)
                foreach (float s in new[] { -1f, 1f })
                    Leaf(v, t, path[i], Quaternion.Euler(0f, ph * 60f + i * 50f + (s > 0f ? 180f : 0f), 0f) * new Vector3(0f, -0.35f, 1f), 0.5f * (1f - i * 0.06f) * (0.85f + R() * 0.3f), 0.2f, 0.45f, 3);
        }

        /// <summary>A root grown into a lamp post, curled over at the top like a young fern: from the ground beside `lamp` up and over,
        /// its tip holding the lamp. side = which way its foot stands (flat).</summary>
        static void CurledPost(List<Vector3> v, List<int> t, Vector3 lamp, float groundY, Vector3 side)
        {
            side.y = 0f; side.Normalize(); var g = new Vector3(lamp.x, groundY - 0.25f, lamp.z) + side * 0.5f; float h = lamp.y - g.y;
            Stem(v, t, new[] { g, g + Vector3.up * h * 0.5f + side * 0.1f, lamp + side * 0.42f + Vector3.up * 0.1f, lamp + side * 0.12f + Vector3.up * 0.46f, lamp - side * 0.16f + Vector3.up * 0.34f, lamp - side * 0.04f + Vector3.up * 0.09f }, 0.15f, 0.035f, 8, 5);
            for (int k = 0; k < 3; k++) { float a = k * 120f; var d = Quaternion.Euler(0f, a, 0f) * side; Stem(v, t, new[] { g + Vector3.up * 0.5f, g + Vector3.up * 0.28f + d * 0.22f, g + d * 0.5f }, 0.07f, 0.03f, 6, 3); }      // its root feet
        }

        /// <summary>A leaf crown for a big tree or an arch (the Grand Circuit): `n` broad leaves in two tiers round c, radii = its reach.</summary>
        static void LeafCrown(List<Vector3> v, List<int> t, Vector3 c, Vector3 radii, int n, int seed)
        {
            var q = new System.Random(seed * 53 + 11); float R() => (float)q.NextDouble(); float a0 = R() * 360f; int lower = n * 3 / 5;
            for (int i = 0; i < n; i++)
            {
                bool low = i < lower; int m = low ? lower : n - lower; float a = a0 + (low ? i : i - lower + 0.5f) * 360f / m;
                var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward; float reach = new Vector2(d.x * radii.x, d.z * radii.z).magnitude * (low ? 1f : 0.72f) * (0.88f + R() * 0.24f);
                float rise = radii.y * (low ? 1.1f : 1.7f);
                Leaf(v, t, c - Vector3.up * radii.y * 0.6f, d * reach + Vector3.up * rise, Mathf.Sqrt(reach * reach + rise * rise), reach * 0.55f, (low ? 1.2f : 0.9f) * radii.y / Mathf.Max(0.1f, Mathf.Sqrt(reach * reach + rise * rise)), 4);
            }
        }
    }
}
