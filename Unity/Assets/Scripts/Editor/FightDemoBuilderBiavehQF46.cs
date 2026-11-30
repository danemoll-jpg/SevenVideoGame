using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using B = Seven.BiavehLayout;
using K = Seven.BiavehLock;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF46 - the mothership:
    ///  (4) <see cref="BiaNetwork"/>: the links from the three districts to the compartment's barrier, its three marks;
    ///  (5) <see cref="BiaHangPlatform"/>: the service platform slung under the high bridge, its supports, the bar Ratwing hangs from,
    ///      the control cable he cuts;
    ///  (6) the garden's plants and furniture, every one a designed shape (<see cref="BiaLeaf"/> blades, petals, clipped forms,
    ///      turned stone): <see cref="BiaTreeQ"/>, <see cref="BiaTopiary"/>, <see cref="BiaFern"/>, <see cref="BiaFlower"/>,
    ///      <see cref="BiaVine"/>, <see cref="BiaSculpture"/>, <see cref="BiaBenchRing"/>, set stones in the ground;
    ///  (7) <see cref="BiaAirlock"/>: the quiet passage's airlock as a tall chamber with a round apse - the climb's geometry from the
    ///      same numbers as its moves (<see cref="Seven.BiavehLock"/>).
    /// </summary>
    public static partial class FightDemoBuilder
    {
        // ============================================================================================ (6) plants
        /// <summary>A leaf: a pointed blade folded along its middle, bending down to its tip.</summary>
        static void BiaLeaf(List<Vector3> v, List<int> t, Vector3 b, Vector3 dir, float len, float w, float droop = 0.25f)
        {
            dir.Normalize(); var side = Vector3.Cross(Vector3.up, dir); if (side.sqrMagnitude < 1e-4f) side = Vector3.right; side.Normalize(); var up = Vector3.Cross(dir, side).normalized;
            var m1 = b + dir * len * 0.45f - Vector3.up * droop * len * 0.12f; var tip = b + dir * len - Vector3.up * droop * len; var c = m1 - up * w * 0.28f;
            int i = v.Count; v.Add(b); v.Add(m1 + side * w * 0.5f); v.Add(c); v.Add(m1 - side * w * 0.5f); v.Add(tip);
            t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3, i + 1, i + 4, i + 2, i + 2, i + 4, i + 3 });
        }
        /// <summary>A spray of leaves at a branch's end.</summary>
        static void BiaSpray(List<Vector3> v, List<int> t, System.Random r, Vector3 at, Vector3 dir, float len, int n)
        {
            dir.Normalize();
            for (int i = 0; i < n; i++)
            {
                var q = Quaternion.AngleAxis(i * 137.5f, dir) * Quaternion.AngleAxis(28f + (float)r.NextDouble() * 50f, Vector3.Cross(dir, Vector3.up).sqrMagnitude > 1e-3f ? Vector3.Cross(dir, Vector3.up).normalized : Vector3.right);
                float l = len * (0.75f + (float)r.NextDouble() * 0.5f); BiaLeaf(v, t, at - dir * len * 0.35f * (i / (float)n), q * dir, l, l * 0.30f, 0.30f);
            }
        }
        /// <summary>A flower: five broad petals round a small cup, on its stem.</summary>
        static void BiaFlower(List<Vector3> sv, List<int> st, List<Vector3> pv, List<int> pt, Vector3 root, Vector3 head, float size, float open = 0.6f)
        {
            Sweep(sv, st, new[] { root, Vector3.Lerp(root, head, 0.55f) + Vector3.up * 0.02f, head }, 0.008f + size * 0.02f, false, 5);
            for (int k = 0; k < 5; k++) { var d = Quaternion.Euler(0f, k * 72f, 0f) * new Vector3(0f, Mathf.Lerp(1.4f, 0.35f, open), 1f); BiaLeaf(pv, pt, head, d, size, size * 0.62f, 0.08f); }
            Append(pv, pt, Lathe(new[] { new Vector2(0f, 0f), new Vector2(size * 0.10f, size * 0.04f), new Vector2(size * 0.07f, size * 0.20f), new Vector2(0f, size * 0.22f) }, 0f, 360f, 6, null, head));
        }
        /// <summary>A garden tree: a tapering trunk that forks into limbs, each limb ending in sprays of leaves; flowers among them.</summary>
        static void BiaTreeQ(List<Vector3> tv, List<int> tt, List<Vector3> lv, List<int> lt, List<Vector3> bv, List<int> bt, System.Random r, Vector3 at, float h, int limbs = 7, int leaves = 13)
        {
            float R() => (float)r.NextDouble();
            var bend = new Vector3(R() - 0.5f, 0f, R() - 0.5f) * h * 0.10f;
            var trunk = new[] { at, at + Vector3.up * h * 0.22f + bend * 0.5f, at + Vector3.up * h * 0.48f + bend, at + Vector3.up * h * 0.74f + bend * 0.7f };
            Sweep(tv, tt, trunk.Take(2).ToList(), h * 0.026f, false, 8); Sweep(tv, tt, new[] { trunk[1], trunk[2] }, h * 0.021f, false, 8); Sweep(tv, tt, new[] { trunk[2], trunk[3] }, h * 0.015f, false, 7);
            // the roots spread into the soil
            for (int k = 0; k < 5; k++) { var d = Quaternion.Euler(0f, k * 72f + R() * 20f, 0f) * Vector3.forward; Sweep(tv, tt, new[] { at + Vector3.up * h * 0.06f, at + d * h * 0.05f + Vector3.up * 0.03f, at + d * h * 0.10f - Vector3.up * 0.03f }, h * 0.011f, false, 5); }
            for (int k = 0; k < limbs; k++)
            {
                float u = 0.30f + 0.70f * k / (limbs - 1f); var from = u < 0.55f ? Vector3.Lerp(trunk[1], trunk[2], Mathf.InverseLerp(0.1f, 0.55f, u)) : Vector3.Lerp(trunk[2], trunk[3], Mathf.InverseLerp(0.55f, 1f, u));
                var d = Quaternion.Euler(0f, k * 137.5f + R() * 25f, 0f) * Vector3.forward; float len = h * Mathf.Lerp(0.36f, 0.17f, u);
                var mid = from + d * len * 0.55f + Vector3.up * len * 0.30f; var end = from + d * len + Vector3.up * len * 0.75f;
                Sweep(tv, tt, new[] { from, mid, end }, h * 0.0075f, false, 5);
                foreach (var (p, dir) in new[] { (end, (end - mid).normalized + Vector3.up * 0.2f), (mid + d * len * 0.12f, (d + Vector3.up * 0.5f).normalized), ((mid + end) * 0.5f, (Quaternion.Euler(0f, 70f * (k % 2 == 0 ? 1f : -1f), 0f) * d + Vector3.up * 0.5f).normalized) })
                    if (lv != null) BiaSpray(lv, lt, r, p, dir, h * 0.105f, leaves);
                if (bv != null && k % 2 == 0) { BiaFlower(tv, tt, bv, bt, end, end + (end - mid).normalized * 0.10f + Vector3.up * 0.05f, h * 0.045f); BiaFlower(tv, tt, bv, bt, mid, mid + d * 0.12f + Vector3.up * 0.16f, h * 0.038f); }
            }
            if (lv != null) BiaSpray(lv, lt, r, trunk[3], Vector3.up, h * 0.12f, leaves + 3);
        }
        /// <summary>A clipped shrub in the Biavian manner: three level, sharp-edged leaf discs stepping up a bare stem, a rim of real
        /// leaves round each.</summary>
        static void BiaTopiary(List<Vector3> tv, List<int> tt, List<Vector3> lv, List<int> lt, Vector3 at, float h, int tiers = 3)
        {
            Sweep(tv, tt, new[] { at, at + Vector3.up * h * 0.96f }, h * 0.018f, false, 7);
            for (int k = 0; k < tiers; k++)
            {
                float y = h * (0.40f + 0.56f * k / Mathf.Max(1, tiers - 1)), r = h * Mathf.Lerp(0.36f, 0.15f, k / Mathf.Max(1f, tiers - 1f)), th = h * 0.075f;
                Append(lv, lt, Lathe(new[] { new Vector2(0.02f, y - th), new Vector2(r * 0.86f, y - th), new Vector2(r, y - th * 0.35f), new Vector2(r, y - th * 0.1f), new Vector2(r * 0.94f, y), new Vector2(0.02f, y + th * 0.15f) }, 0f, 360f, 18, null, at));
                int n = Mathf.Max(12, Mathf.RoundToInt(r * 60f));
                for (int i = 0; i < n; i++) { var d = Quaternion.Euler(0f, i * 360f / n + k * 11f, 0f) * Vector3.forward; BiaLeaf(lv, lt, at + d * r * 0.96f + Vector3.up * (y - th * (0.15f + 0.5f * (i % 2))), d + Vector3.up * 0.15f, h * 0.065f, h * 0.032f, 0.2f); }
            }
        }
        /// <summary>A fern: long arching fronds from one crown, each with paired leaflets.</summary>
        static void BiaFern(List<Vector3> tv, List<int> tt, List<Vector3> lv, List<int> lt, System.Random r, Vector3 at, float size, int fronds = 9, int pairs = 7)
        {
            for (int k = 0; k < fronds; k++)
            {
                var d = Quaternion.Euler(0f, k * 360f / fronds + (float)r.NextDouble() * 18f, 0f) * Vector3.forward; var side = Vector3.Cross(Vector3.up, d); float s = size * (0.8f + (float)r.NextDouble() * 0.4f);
                Vector3 F(float u) => at + d * s * u + Vector3.up * s * (1.15f * u - 1.05f * u * u);
                Sweep(tv, tt, Enumerable.Range(0, 6).Select(i => F(i / 5f)).ToList(), size * 0.010f, false, 4);
                for (int i = 1; i <= pairs; i++) { float u = i / (float)pairs; float l = s * 0.26f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 0.86f + 0.1f)); foreach (var q in new[] { 1f, -1f }) BiaLeaf(lv, lt, F(u), side * q + d * 0.55f, l, l * 0.34f, 0.2f); }
            }
        }
        /// <summary>A hanging vine: a thin stem with leaf pairs all the way down and a flower at its end.</summary>
        static void BiaVine(List<Vector3> tv, List<int> tt, List<Vector3> lv, List<int> lt, List<Vector3> bv, List<int> bt, System.Random r, Vector3 at, float len, Vector3 outward, float leaf = 0.2f)
        {
            float ph = (float)r.NextDouble() * 6f; var side = Vector3.Cross(Vector3.up, outward).normalized;
            Vector3 F(float u) => at + Vector3.down * len * u + outward * (0.16f * Mathf.Sin(u * 2.6f)) + side * (0.10f * Mathf.Sin(u * 5f + ph) * u);
            Sweep(tv, tt, Enumerable.Range(0, 9).Select(i => F(i / 8f)).ToList(), 0.014f, false, 4);
            int n = Mathf.Max(3, Mathf.RoundToInt(len / 0.24f));
            for (int i = 1; i < n; i++) { var p = F(i / (float)n); var d = Quaternion.AngleAxis(i * 95f, Vector3.up) * outward; BiaLeaf(lv, lt, p, d + Vector3.up * 0.2f, leaf, leaf * 0.5f, 0.6f); BiaLeaf(lv, lt, p, -d + outward * 0.8f + Vector3.up * 0.1f, leaf * 0.85f, leaf * 0.42f, 0.6f); }
            var e = F(1f); for (int k = 0; k < 5; k++) BiaLeaf(bv, bt, e, Quaternion.Euler(0f, k * 72f, 0f) * new Vector3(0f, -0.9f, 0.7f), leaf * 0.7f, leaf * 0.38f, -0.05f);
        }
        /// <summary>The white rim and soil every bed shares.</summary>
        static void BiaRim(AK k, BiMats m, Vector3 p)
        {
            { var (v, t) = k.Of(m.pale); Append(v, t, Lathe(new[] { new Vector2(1.05f, 0f), new Vector2(1.32f, 0.02f), new Vector2(1.34f, 0.32f), new Vector2(1.25f, 0.42f), new Vector2(1.12f, 0.4f), new Vector2(1.08f, 0.3f) }, 0f, 360f, 32, null, p)); }
            { var (v, t) = k.Of(_soil); Append(v, t, Lathe(new[] { new Vector2(1.1f, 0.2f), new Vector2(1.1f, 0.32f), new Vector2(0f, 0.32f) }, 0f, 360f, 24, null, p)); }
            { var (v, t) = k.Of(m.glowSoft); Append(v, t, Lathe(new[] { new Vector2(1.338f, 0.12f), new Vector2(1.345f, 0.14f) }, 0f, 360f, 32, null, p)); }
        }
        /// <summary>A low clipped hedge ring: square-cut sides, a flat top, leaves along its edges.</summary>
        static void BiaHedgeRing(AK k, Vector3 p, float r0, float r1, float y0, float y1, Material mat)
        {
            var (v, t) = k.Of(mat);
            Append(v, t, Lathe(new[] { new Vector2(r1, y0), new Vector2(r1, y1 - 0.03f), new Vector2(r1 - 0.03f, y1), new Vector2(r0 + 0.03f, y1), new Vector2(r0, y1 - 0.03f), new Vector2(r0, y0) }, 0f, 360f, 36, null, p));
            var (lv, lt) = k.Of(_leafPale); int n = Mathf.RoundToInt(r1 * 64f);
            for (int i = 0; i < n; i++) { var d = Quaternion.Euler(0f, i * 360f / n, 0f) * Vector3.forward; BiaLeaf(lv, lt, p + d * r1 * 0.985f + Vector3.up * Mathf.Lerp(y0 + 0.06f, y1, (i * 7 % 5) / 4f), d + Vector3.up * 0.4f, 0.10f, 0.05f, 0.1f); }
        }
        /// <summary>A small sculpture: three interlocking rings (the three districts) on a turned pedestal, low ferns round its foot.</summary>
        static void BiaSculpture(AK k, BiMats m, System.Random r, Vector3 p)
        {
            var (v, t) = k.Of(m.pale);
            Append(v, t, Lathe(new[] { new Vector2(1.30f, 0f), new Vector2(1.30f, 0.16f), new Vector2(1.22f, 0.22f), new Vector2(0.62f, 0.22f), new Vector2(0.42f, 0.34f), new Vector2(0.30f, 0.72f), new Vector2(0.36f, 0.98f), new Vector2(0.44f, 1.06f), new Vector2(0f, 1.06f) }, 0f, 360f, 32, null, p));
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(i == 0 ? 0f : 24f, i * 120f, 0f); var c = p + Vector3.up * 1.72f + q * new Vector3(0f, 0f, 0.16f); var pts = new List<Vector3>();
                for (int s = 0; s < 40; s++) { float a = s / 40f * Mathf.PI * 2f; pts.Add(c + q * new Vector3(Mathf.Cos(a) * 0.52f, Mathf.Sin(a) * 0.62f, 0f)); }
                Sweep(v, t, pts, 0.055f, true, 10);
            }
            var (gv, gt) = k.Of(m.glowSoft); Append(gv, gt, Lathe(new[] { new Vector2(0.445f, 1.00f), new Vector2(0.445f, 1.03f) }, 0f, 360f, 28, null, p));
            var oct = Seven.Octahedron.Mesh(1f); { int b = gv.Count; foreach (var q in oct.vertices) gv.Add(p + Vector3.up * 1.72f + new Vector3(q.x * 0.10f, q.y * 0.17f, q.z * 0.10f)); gt.AddRange(oct.triangles.Select(x => x + b)); }
        }
        /// <summary>A round bench: a smooth seat on turned feet round a raised flower bed.</summary>
        static void BiaBenchRing(AK k, BiMats m, System.Random r, Vector3 p)
        {
            var (v, t) = k.Of(m.pale);
            Append(v, t, Lathe(new[] { new Vector2(1.34f, 0.40f), new Vector2(1.36f, 0.44f), new Vector2(1.32f, 0.49f), new Vector2(0.92f, 0.50f), new Vector2(0.88f, 0.46f), new Vector2(0.90f, 0.40f), new Vector2(1.34f, 0.40f) }, 0f, 360f, 40, null, p));
            for (int i = 0; i < 6; i++) { var f = p + Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 1.14f; Append(v, t, Lathe(new[] { new Vector2(0.15f, 0f), new Vector2(0.13f, 0.04f), new Vector2(0.06f, 0.16f), new Vector2(0.08f, 0.36f), new Vector2(0.14f, 0.41f) }, 0f, 360f, 12, null, f)); }
            Append(v, t, Lathe(new[] { new Vector2(0.80f, 0f), new Vector2(0.78f, 0.62f), new Vector2(0.74f, 0.70f), new Vector2(0.68f, 0.70f), new Vector2(0.66f, 0.60f) }, 0f, 360f, 32, null, p));
            var (sv, st) = k.Of(_soil); Append(sv, st, Lathe(new[] { new Vector2(0.67f, 0.60f), new Vector2(0f, 0.60f) }, 0f, 360f, 20, null, p));
            var (gv, gt) = k.Of(m.leaf); var (lv, lt) = k.Of(_leafPale); var (bv, bt) = k.Of(_blossom);
            for (int i = 0; i < 26; i++) { float a = i * 137.5f, rr = 0.11f * Mathf.Sqrt(i + 0.5f); var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward; var root = p + d * rr + Vector3.up * 0.6f; float h = 0.34f + 0.16f * (float)r.NextDouble() + (0.6f - rr) * 0.25f; BiaFlower(gv, gt, bv, bt, root, root + Vector3.up * h + d * 0.06f, 0.085f, 0.35f + 0.4f * (i % 3) / 2f); for (int q = 0; q < 3; q++) BiaLeaf(lv, lt, root, Quaternion.Euler(0f, q * 120f + a, 0f) * new Vector3(0f, 1.2f, 0.7f), 0.24f, 0.07f, 0.2f); }
        }
        /// <summary>Flat stones set flush into the ground (a stepping path between the beds).</summary>
        static void BiaSetStone(List<Vector3> v, List<int> t, System.Random r, Vector3 c, float size)
        {
            int n = 7; float a0 = (float)r.NextDouble() * 360f; var top = new Vector3[n]; var foot = new Vector3[n];
            for (int i = 0; i < n; i++) { float a = (a0 + i * 360f / n) * Mathf.Deg2Rad, rr = size * (0.82f + 0.30f * (float)r.NextDouble()); var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.8f); top[i] = c + d * rr * 0.95f + Vector3.up * 0.028f; foot[i] = c + d * rr - Vector3.up * 0.06f; }
            var inside = c - Vector3.up * 0.04f; FaceOut(v, t, inside, top); for (int i = 0; i < n; i++) FaceOut(v, t, inside, foot[i], foot[(i + 1) % n], top[(i + 1) % n], top[i]);
        }

        /// <summary>One planter spot of the garden (all have the same 1.35 m footprint = its obstacle): a flowering tree, a clipped shrub
        /// in a hedge ring, the seedlings' nursery, a sculpture, or a round bench with a flower bed.</summary>
        static void BiaBed(AK k, BiMats m, System.Random r, Vector3 p, int kind)
        {
            if (kind == 3) { BiaSculpture(k, m, r, p); return; }
            if (kind == 4) { BiaBenchRing(k, m, r, p); return; }
            BiaRim(k, m, p);
            var top = p + Vector3.up * 0.31f;
            var (tv, tt) = k.Of(_leafDark); var (lv, lt) = k.Of(m.leaf); var (pv, pt) = k.Of(_leafPale); var (bv, bt) = k.Of(_blossom);
            if (kind == 0)
            {
                BiaTreeQ(tv, tt, pv, pt, bv, bt, r, top, 3.6f + (float)r.NextDouble() * 1.3f);
                for (int i = 0; i < 6; i++) { var d = Quaternion.Euler(0f, i * 60f + 20f, 0f) * Vector3.forward; BiaFern(tv, tt, lv, lt, r, top + d * 0.72f, 0.36f, 7, 5); }
            }
            else if (kind == 1)
            {
                BiaHedgeRing(k, p, 0.80f, 1.04f, 0.30f, 0.62f, m.leaf);
                BiaTopiary(tv, tt, lv, lt, top, 1.9f + (float)r.NextDouble() * 0.4f);
                for (int i = 0; i < 10; i++) { var d = Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward; var root = top + d * 0.60f; BiaFlower(tv, tt, bv, bt, root, root + Vector3.up * (0.34f + 0.08f * (i % 3)) + d * 0.05f, 0.10f); }
            }
            else
            {
                // the nursery: rows of the seedlings' species (the same plants the resident carried): a stem, three soft leaves with lit tips
                var (gv, gt) = k.Of(m.glow);
                for (int i = 0; i < 21; i++)
                {
                    int row = i % 5 - 2, col = i / 5 - 2; var o = new Vector3(row * 0.36f, 0f, col * 0.36f); if (o.magnitude > 0.95f) continue;
                    float h = 0.20f + (float)r.NextDouble() * 0.18f; var b0 = top + o; var tip = b0 + Vector3.up * h;
                    Sweep(tv, tt, new[] { b0, tip }, 0.008f, false, 4);
                    for (int q = 0; q < 3; q++) { var d = Quaternion.Euler(0f, q * 120f + i * 37f, 0f) * new Vector3(0f, 0.55f, 1f); BiaLeaf(pv, pt, tip, d, 0.17f, 0.075f, 0.25f); Append(gv, gt, Lathe(new[] { new Vector2(0f, -0.010f), new Vector2(0.007f, 0f), new Vector2(0f, 0.010f) }, 0f, 360f, 5, null, tip + d.normalized * 0.17f - Vector3.up * 0.04f)); }
                }
            }
        }
        /// <summary>A hanging bowl garden's plants: vines spilling over its rim, ferns on top (near = full detail).</summary>
        static void BiaBowlPlants(AK k, BiMats m, Vector3 at, float r, bool near)
        {
            BiaGardenMats();
            var rnd = new System.Random(Mathf.RoundToInt(at.x * 7f + at.z * 13f)); var (tv, tt) = k.Of(m.dark); var (lv, lt) = k.Of(m.leaf);
            int n = near ? 14 : 8;
            for (int i = 0; i < n; i++)
            {
                var d = Quaternion.Euler(0f, i * 360f / n, 0f) * Vector3.forward; var from = at + d * r * 0.94f + Vector3.up * 0.1f;
                if (near) BiaVine(tv, tt, lv, lt, lv, lt, rnd, from + d * 0.08f, r * (0.6f + 0.5f * (float)rnd.NextDouble()), d, 0.24f);
                else for (int s = 0; s < 4; s++) BiaLeaf(lv, lt, from + Vector3.down * r * 0.26f * s, d + Vector3.down * 0.9f, r * 0.42f, r * 0.15f, 0.3f);
            }

        }

        static void BiaGarden(Transform gar, BiMats m)
        {
            BiaGardenMats();
            var k = new AK(); var r = new System.Random(2417);
            int i = 0; var kinds = new int[5]; foreach (var p in B.GardenPlanters()) { kinds[i % 5]++; BiaBed(k, m, r, p, (i++) % 5); }
            // a long planted trough along the top of the garden's north wall, its vines hanging down the wall
            {
                var (v, t) = k.Of(m.pale); var (tv, tt) = k.Of(_leafDark); var (lv, lt) = k.Of(_leafPale); var (bv, bt) = k.Of(_blossom);
                foreach (var (x0, x1) in new[] { (237f, 262f), (280.4f, 283.6f) })
                {
                    MBox(v, t, new Vector3((x0 + x1) * 0.5f, 9.42f, 91.72f), new Vector3(x1 - x0, 0.42f, 0.56f), 0f, 0f);
                    for (float x = x0 + 0.5f; x < x1 - 0.3f; x += 0.85f)
                    {
                        float len = 1.1f + (float)r.NextDouble() * 2.7f; BiaVine(tv, tt, lv, lt, bv, bt, r, new Vector3(x, 9.62f, 91.42f), len, Vector3.back, 0.24f);
                        if (Mathf.RoundToInt(x * 2f) % 3 == 0) BiaFern(tv, tt, lv, lt, r, new Vector3(x, 9.62f, 91.72f), 0.5f, 8, 6);
                    }
                }
            }
            for (int j = 0; j < 5; j++) HangingGarden(k, m, new Vector3(242f + j * 9.5f, 13f + (j % 2) * 3f, 58f + (j % 3) * 10f), 2.2f, true);
            foreach (var g in k.Save("Bia_GardenQF24", gar, true)) g.transform.localPosition = Vector3.zero;
            // flat stones set into the ground between the beds, beside the avenue
            int stones = 0;
            {
                var sv = new List<Vector3>(); var st = new List<int>();
                foreach (var x0 in new[] { 252.6f, 267.4f })
                    for (float z = 46f; z < 59f; z += 1.25f) { BiaSetStone(sv, st, r, new Vector3(x0 + Mathf.Sin(z * 0.8f) * 0.7f, 0f, z), 0.40f); stones++; }
                for (float z = 73.5f; z < 87f; z += 1.25f) { BiaSetStone(sv, st, r, new Vector3(259f + Mathf.Sin(z * 0.6f) * 0.8f, 0f, z), 0.44f); stones++; }
                MeshObject("Garden_SetStones", SaveMesh(Finish(sv, st), "Bia_GardenSetStones"), m.stone, gar, false).transform.localPosition = Vector3.zero;
            }
            // the soft grass that moves (Venus's Seven/Grass) on the ground between the beds and the stones
            var patches = new List<GrassPatch> { new GrassPatch { Name = "BiaGarden", Area = new Rect(236.5f, 41.8f, 47f, 49f), Density = 9f, MinH = 0.25f, MaxH = 0.6f,
                Height = (x, z) =>
                {
                    if (BiaWalk(x, z, 0.4f, "GardenAvenue", "GardenRoad", "GardenGateZ", "RoadNorth")) return float.NaN;
                    foreach (var p in B.GardenPlanters()) if ((new Vector2(x - p.x, z - p.z)).sqrMagnitude < 1.5f * 1.5f) return float.NaN;
                    if (z > 88.5f && x > 262f) return float.NaN;
                    if (z < 60f && (Mathf.Abs(x - 252.6f) < 1.3f || Mathf.Abs(x - 267.4f) < 1.3f) || z > 72.5f && z < 88f && Mathf.Abs(x - 259f) < 1.4f) return float.NaN;
                    return 0.0f;
                } } };
            int blades = BuildGrass(gar, patches, 31);
            Log($"GARDEN (QF46 6): {i} planter spots - {kinds[0]} flowering trees with ferns, {kinds[1]} clipped shrubs in hedge rings, {kinds[2]} seedling nurseries, {kinds[3]} ring sculptures, {kinds[4]} round benches with flower beds; vines from a planted trough along the north wall, 5 hanging bowls, {stones} set stones, {blades} blades of grass - leaves, petals and turned stone only, no generated lumps");
        }
        /// <summary>The old garden in the memory echo: translucent outlines of the same plants, rooted in the ground.</summary>
        static void BiaEchoPlants(List<Vector3> v, List<int> t)
        {
            var r = new System.Random(77);
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3(242f + i * 5f, 0f, 60f + (i % 3) * 9f);
                if (i % 2 == 0) BiaTreeQ(v, t, v, t, v, t, r, p, 3.6f, 6, 7); else BiaFern(v, t, v, t, r, p, 1.3f, 9, 6);
            }
        }

        // ============================================================================================ (5) the platform Ratwing hangs under
        static void BiaHangPlatform(Transform parent, BiMats m, out GameObject whole, out GameObject cut)
        {
            var k = new AK(); var c = B.RatwingPerch; float y = B.RatDeckY, hx = B.RatDeckHalf.x, hz = B.RatDeckHalf.y;
            var (dv, dt) = k.Of(m.mid); var (kv, kt) = k.Of(m.dark); var (gv, gt) = k.Of(m.glowSoft); var (pv, pt) = k.Of(m.pale);
            // the deck (a chamfered slab, its edge light), two long beams and cross ribs under it
            MBox(dv, dt, new Vector3(c.x, y + 0.16f, c.z), new Vector3(hx * 2f, 0.32f, hz * 2f), 0f, 0f);
            foreach (var s in new[] { -1f, 1f }) { AddBox(gv, gt, new Vector3(c.x, y + 0.17f, c.z + s * (hz + 0.055f)), new Vector3(hx * 1.8f, 0.04f, 0.02f)); MBox(kv, kt, new Vector3(c.x, y - 0.11f, c.z + s * 1.95f), new Vector3(hx * 1.9f, 0.24f, 0.16f), 0f, 0f); }
            for (float x = -2.8f; x < 3f; x += 1.4f) if (Mathf.Abs(x) > 0.4f) MBox(kv, kt, new Vector3(c.x + x, y - 0.06f, c.z), new Vector3(0.10f, 0.14f, 3.8f), 0f, 0f);
            // the bar: a round steel bar hung under the deck on two cheek plates
            Sweep(pv, pt, new[] { c + Vector3.back * B.RatBarHalf, c + Vector3.forward * B.RatBarHalf }, B.RatBarR, false, 20);
            foreach (var s in new[] { -1f, 1f })
            {
                MBox(kv, kt, new Vector3(c.x, (y + c.y - 0.12f) * 0.5f, c.z + s * (B.RatBarHalf - 0.12f)), new Vector3(0.26f, y - c.y + 0.12f, 0.07f), 0f, 0f);
                Append(kv, kt, BiaAxisZ(Lathe(new[] { new Vector2(0.10f, -0.05f), new Vector2(0.10f, 0.05f), new Vector2(0f, 0.05f) }, 0f, 360f, 16), c + Vector3.forward * s * B.RatBarHalf));
            }
            // the supports he hides between: four legs down from the corners, braced on three sides (the west one, toward her, is open)
            var legs = new[] { new Vector3(-2.7f, 0f, -1.95f), new Vector3(2.7f, 0f, -1.95f), new Vector3(2.7f, 0f, 1.95f), new Vector3(-2.7f, 0f, 1.95f) };
            for (int i = 0; i < 4; i++)
            {
                var a = new Vector3(c.x + legs[i].x, y - 0.1f, c.z + legs[i].z); var b = a + Vector3.down * 1.75f; Sweep(kv, kt, new[] { a, b }, 0.10f, false, 8);
                Append(kv, kt, Lathe(new[] { new Vector2(0.10f, 0f), new Vector2(0.17f, -0.05f), new Vector2(0.12f, -0.16f), new Vector2(0f, -0.18f) }, 0f, 360f, 10, null, b));
                // up to the bridge
                Sweep(kv, kt, new[] { a + Vector3.up * 0.4f, new Vector3(Mathf.Lerp(a.x, c.x, 0.35f), B.HighBridgeY - 2.1f, Mathf.Lerp(a.z, -2f, 0.65f)) }, 0.075f, false, 7);
                if (i == 3) continue;
                var n = new Vector3(c.x + legs[(i + 1) % 4].x, y - 0.1f, c.z + legs[(i + 1) % 4].z); if (i == 0 || i == 1 || i == 2) { Sweep(kv, kt, new[] { a, n + Vector3.down * 1.75f }, 0.055f, false, 6); Sweep(kv, kt, new[] { a + Vector3.down * 1.75f, n }, 0.055f, false, 6); Sweep(kv, kt, new[] { a + Vector3.down * 1.75f, n + Vector3.down * 1.75f }, 0.055f, false, 6); }
            }
            // the junction's control cable: its terminals, whole and cut
            Vector3 A = B.ControlCableA, Z = B.ControlCableB;
            MBox(dv, dt, A + new Vector3(0.1f, 0.02f, -0.05f), new Vector3(0.36f, 0.30f, 0.30f), 0f, 0f); MBox(dv, dt, Z, new Vector3(0.34f, 0.44f, 0.34f), -44f, 0f);
            foreach (var g in k.Save("Bia_HangPlatform", parent)) g.transform.localPosition = Vector3.zero;
            GameObject Cable(string n, params Vector3[][] runs)
            {
                var v = new List<Vector3>(); var t = new List<int>(); foreach (var run in runs) Sweep(v, t, run, 0.035f, false, 7);
                var go = MeshObject(n, SaveMesh(SmoothFinish(v, t), "Bia_" + n), new Material(m.glowSoft) { name = "Bia_" + n.ToLower() }, parent, false); go.transform.position = Vector3.zero; return go;
            }
            var sag = Enumerable.Range(0, 13).Select(i => { float u = i / 12f; return Vector3.Lerp(A, Z, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 0.5f; }).ToArray();
            whole = Cable("ControlCable_Whole", sag);
            cut = Cable("ControlCable_Cut", new[] { A, A + new Vector3(-0.12f, -0.5f, 0.05f), A + new Vector3(-0.10f, -1.3f, 0.08f), A + new Vector3(-0.02f, -2.0f, 0.12f) },
                new[] { Z, Z + new Vector3(0.16f, -0.35f, -0.16f), Z + new Vector3(0.18f, -1.2f, -0.18f), Z + new Vector3(0.10f, -1.9f, -0.14f) });
            cut.SetActive(false);
            PointLight("HangPlatform_Light", c + new Vector3(-3.2f, -3.4f, 1.8f), 8f, 0.9f, parent);
            Log($"RATWING PLATFORM (QF46 5): a service platform slung under the high bridge at {c} - its underside at {y:0.0} m, the bar he hangs from at {c.y:0.0} m (radius {B.RatBarR * 100f:0.0} cm), four legs braced on three sides (open toward the road), the control cable to the pillar");
        }
        static Mesh BiaAxisZ(Mesh mesh, Vector3 at) { var q = Quaternion.Euler(90f, 0f, 0f); var v = mesh.vertices; for (int i = 0; i < v.Length; i++) v[i] = q * v[i] + at; mesh.vertices = v; mesh.RecalculateNormals(); return mesh; }

        // ============================================================================================ (4) the districts' links to the barrier
        static void BiaNetwork(Transform parent, BiMats m, out Renderer[] lines, out Renderer[] marks)
        {
            var ln = new List<Renderer>(); var mk = new List<Renderer>(); var foot = B.OuterBarrier + new Vector3(1.2f, 0f, 0f);
            var from = new[] { new[] { new Vector3(172f, 0f, 103f), new Vector3(163f, 0f, 114f) }, new[] { new Vector3(212f, 0f, 112f), new Vector3(180f, 0f, 124f) }, new[] { new Vector3(168f, 0f, 147f), new Vector3(160f, 0f, 138f) } };
            const int per = 22;
            for (int i = 0; i < 3; i++)
            {
                var p = new List<Vector3>(from[i]) { foot + new Vector3(2f, 0f, (i - 1) * 1.1f), foot + new Vector3(0f, 0f, (i - 1) * 1.1f) };
                float len = 0f; for (int q = 1; q < p.Count; q++) len += (p[q] - p[q - 1]).magnitude;
                Vector3 At(float s) { for (int q = 1; q < p.Count; q++) { float l = (p[q] - p[q - 1]).magnitude; if (s <= l || q == p.Count - 1) return Vector3.Lerp(p[q - 1], p[q], s / l); s -= l; } return p[p.Count - 1]; }
                for (int s = 0; s < per; s++)
                {
                    float a = len * s / per, b = len * (s + 0.86f) / per; var v = new List<Vector3>(); var t = new List<int>();
                    Sweep(v, t, new[] { At(a) + Vector3.up * 0.014f, At((a + b) * 0.5f) + Vector3.up * 0.014f, At(b) + Vector3.up * 0.014f }, 0.04f, false, 4);
                    ln.Add(MeshObject($"DistrictLink{i + 1}_{s}", SaveMesh(Finish(v, t), $"Bia_DistrictLink{i}_{s}"), new Material(m.glowSoft) { name = $"Bia_link{i}_{s}" }, parent, false).GetComponent<Renderer>());
                }
                // its mark beside the barrier: a ring with one, two or three drops of light
                var mv = new List<Vector3>(); var mt = new List<int>(); var c = new Vector3(151.30f, 2.0f + i * 0.98f, 130.6f); var ring = new List<Vector3>();
                for (int s = 0; s < 32; s++) { float a = s / 32f * Mathf.PI * 2f; ring.Add(c + new Vector3(0f, Mathf.Sin(a) * 0.30f, Mathf.Cos(a) * 0.30f)); }
                Sweep(mv, mt, ring, 0.035f, true, 8);
                for (int q = 0; q <= i; q++) { var d = c + new Vector3(0f, 0f, (q - i * 0.5f) * 0.16f); Append(mv, mt, Lathe(new[] { new Vector2(0f, -0.11f), new Vector2(0.045f, -0.03f), new Vector2(0.03f, 0.05f), new Vector2(0f, 0.13f) }, 0f, 360f, 10, null, d)); }
                mk.Add(MeshObject("DistrictMark" + (i + 1), SaveMesh(SmoothFinish(mv, mt), "Bia_DistrictMark" + i), new Material(m.glowSoft) { name = "Bia_mark" + i }, parent, false).GetComponent<Renderer>());
            }
            var k = new AK(); { var (v, t) = k.Of(m.dark); MBox(v, t, new Vector3(151.12f, 2.98f, 130.6f), new Vector3(0.24f, 3.3f, 0.86f), 0f, 0f); }
            k.Save("Bia_DistrictMarksPlate", parent);
            foreach (var r in ln.Concat(mk)) r.transform.position = Vector3.zero;
            lines = ln.ToArray(); marks = mk.ToArray();
        }

        /// <summary>A big panel's faces: dark joints, two bright edge lines and the districts' ring mark (QF46: a blank wall said nothing).
        /// c = its middle, thickness across <paramref name="alongX"/> ? z : x.</summary>
        static void BiaPanelLines(AK k, BiMats m, Vector3 c, float w, float h, float th, bool alongX, float step)
        {
            var (dv, dt) = k.Of(m.dark); var (gv, gt) = k.Of(m.glow); var (pv, pt) = k.Of(m.pale);
            foreach (var s in new[] { -1f, 1f })
            {
                Vector3 P(float a, float y, float o) => c + (alongX ? new Vector3(a, y, s * (th * 0.5f + o)) : new Vector3(s * (th * 0.5f + o), y, a));
                Vector3 S(float a, float y, float o) => alongX ? new Vector3(a, y, o) : new Vector3(o, y, a);
                for (float a = -w * 0.5f + step; a < w * 0.5f - 0.3f; a += step) AddBox(dv, dt, P(a, 0f, 0f), S(0.16f, h * 0.90f, 0.34f));
                foreach (var y in new[] { -0.30f, 0.02f, 0.34f }) AddBox(dv, dt, P(0f, y * h, 0f), S(w * 0.95f, 0.14f, 0.29f));
                foreach (var y in new[] { -0.44f, 0.44f }) Sweep(gv, gt, new[] { P(-w * 0.46f, y * h, 0.16f), P(w * 0.46f, y * h, 0.16f) }, 0.09f, false, 5);
                for (int r = 0; r < 3; r++) { var ring = new List<Vector3>(); float rad = h * (0.13f + 0.055f * r); for (int i = 0; i < 40; i++) { float a = i / 40f * Mathf.PI * 2f; ring.Add(P(Mathf.Cos(a) * rad, h * 0.18f + Mathf.Sin(a) * rad, 0.22f)); } if (r == 1) Sweep(gv, gt, ring, 0.10f, true, 6); else Sweep(pv, pt, ring, 0.13f, true, 6); }
            }
        }
        /// <summary>The route display's picture: a dark glass top, the archive in its middle (an arch in two rings), three relays as
        /// standing crystals in their rings and three bright routes to them.</summary>
        static void BiaRouteDisplay(Transform disp, BiMats m, out Renderer[] marks, out Renderer line)
        {
            const float y = 1.012f; var list = new List<Renderer>();
            var top = new List<Vector3>(); var topT = new List<int>(); Append(top, topT, Lathe(new[] { new Vector2(0.735f, y - 0.03f), new Vector2(0.735f, y), new Vector2(0f, y) }, 0f, 360f, 48));
            MeshObject("RouteDisplay_Glass", SaveMesh(Finish(top, topT), "Bia_RouteGlass"), Dissolve("Bia_display_glass", Gray(0.035f), 0.25f, false), disp, false);
            List<Vector3> Circle(Vector3 c, float r, int n = 40) { var l = new List<Vector3>(); for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2f; l.Add(c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r)); } return l; }
            var hv = new List<Vector3>(); var ht = new List<int>(); var mid = new Vector3(0f, y + 0.012f, 0f);
            foreach (var r in new[] { 0.10f, 0.135f }) Sweep(hv, ht, Circle(mid, r), 0.006f, true, 6);
            Sweep(hv, ht, Circle(mid, 0.70f, 72), 0.006f, true, 6);
            for (int i = 0; i < 2; i++) Sweep(hv, ht, Enumerable.Range(0, 13).Select(q => { float a = q / 12f * Mathf.PI; var o = new Vector3(Mathf.Cos(a) * (0.06f - 0.022f * i), Mathf.Sin(a) * 0.05f + (0.085f - 0.02f * i), 0f); return mid + Quaternion.Euler(0f, 40f, 0f) * o; }).Prepend(mid + Quaternion.Euler(0f, 40f, 0f) * new Vector3(0.06f - 0.022f * i, 0f, 0f)).Append(mid + Quaternion.Euler(0f, 40f, 0f) * new Vector3(-0.06f + 0.022f * i, 0f, 0f)).ToList(), 0.0055f, false, 6);
            MeshObject("RouteDisplay_Holo", SaveMesh(SmoothFinish(hv, ht), "Bia_RouteHolo"), new Material(m.glowSoft) { name = "Bia_routeholo" }, disp, false);
            var rv = new List<Vector3>(); var rt = new List<int>(); var oct = Seven.Octahedron.Mesh(1f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 30f) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var side = new Vector3(-d.z, 0f, d.x); var at = mid + d * 0.52f;
                var mv = new List<Vector3>(); var mt = new List<int>(); int b0 = mv.Count;
                foreach (var q in oct.vertices) mv.Add(at + new Vector3(q.x * 0.034f, 0.085f + q.y * 0.07f, q.z * 0.034f)); mt.AddRange(oct.triangles.Select(x => x + b0));
                Sweep(mv, mt, Circle(at, 0.085f), 0.008f, true, 6);
                for (int q = 0; q < 6; q++) { var e = Quaternion.Euler(0f, q * 60f, 0f) * Vector3.forward; Sweep(mv, mt, new[] { at + e * 0.055f, at + e * 0.10f + Vector3.up * 0.045f }, 0.006f, false, 5); }
                list.Add(MeshObject("RouteMark" + i, SaveMesh(Finish(mv, mt), "Bia_RouteMark" + i), new Material(m.glowSoft) { name = "Bia_routemark" + i }, disp, false).GetComponent<Renderer>());
                // its route: from the archive's ring, a turn like the roads', to the relay's ring
                var p0 = mid + d * 0.15f; var p1 = mid + d * 0.27f + side * 0.07f * (i == 1 ? -1f : 1f); var p2 = mid + d * 0.37f + side * 0.05f * (i == 1 ? -1f : 1f); var p3 = mid + d * 0.43f;
                Sweep(rv, rt, new[] { p0, p1, p2, p3 }, 0.011f, false, 7);
                foreach (var q in new[] { 0.35f, 0.65f }) Append(rv, rt, Lathe(new[] { new Vector2(0.017f, -0.004f), new Vector2(0.012f, 0.012f), new Vector2(0f, 0.012f) }, 0f, 360f, 10, null, Vector3.Lerp(p1, p2, q) + Vector3.up * 0.008f));
            }
            line = MeshObject("RouteLine", SaveMesh(SmoothFinish(rv, rt), "Bia_RouteLine"), new Material(m.glowSoft) { name = "Bia_routeline" }, disp, false).GetComponent<Renderer>();
            marks = list.ToArray();
        }
        /// <summary>The relay-3 room's walls: the shielding's ribs, a rail of light between them.</summary>
        static void BiaRelayRoom(Transform pas, BiMats m)
        {
            var k = new AK(); var (v, t) = k.Of(m.mid); var (pv, pt) = k.Of(m.pale); var (gv, gt) = k.Of(m.glowSoft);
            void Wall(Vector3 a, Vector3 b, Vector3 inward)
            {
                float len = (b - a).magnitude; var d = (b - a) / len; int n = Mathf.RoundToInt(len / 2f);
                for (int i = 0; i <= n; i++)
                {
                    var p = a + d * (0.4f + (len - 0.8f) * i / n); Sweep(v, t, new[] { p + inward * 0.02f + Vector3.up * 0.05f, p + inward * 0.10f + Vector3.up * 0.6f, p + inward * 0.10f + Vector3.up * 5.0f, p + inward * 0.45f + Vector3.up * 5.9f }, 0.13f, false, 7);
                    if (i < n) { var q = p + d * (len - 0.8f) / n * 0.5f; Sweep(gv, gt, new[] { q + inward * 0.02f + Vector3.up * 1.2f, q + inward * 0.02f + Vector3.up * 4.4f }, 0.022f, false, 5); }
                }
                Sweep(pv, pt, new[] { a + inward * 0.16f + Vector3.up * 2.5f, b + inward * 0.16f + Vector3.up * 2.5f }, 0.07f, false, 6); Sweep(pv, pt, new[] { a + inward * 0.16f + Vector3.up * 0.35f, b + inward * 0.16f + Vector3.up * 0.35f }, 0.07f, false, 6);
            }
            Wall(new Vector3(170.1f, 0f, 58.0f), new Vector3(185.9f, 0f, 58.0f), Vector3.forward); Wall(new Vector3(170.1f, 0f, 74.0f), new Vector3(183.6f, 0f, 74.0f), Vector3.back); Wall(new Vector3(170.0f, 0f, 58.2f), new Vector3(170.0f, 0f, 73.8f), Vector3.right);
            k.Save("Bia_RelayRoomRibs", pas);
        }

        static AnimationClip BiaClip(UnityEditor.Animations.AnimatorController ctl, string state)
        {
            if (ctl == null) return null;
            foreach (var st in ctl.layers[0].stateMachine.states) if (st.state.name == state) return st.state.motion as AnimationClip;
            return null;
        }
        /// <summary>QF46 (4): one of the remembered people - Dan's own Biavian model in a real pose (a clip's frame; seated = hips and
        /// knees bent, hands toward the lap), baked to a still mesh standing on the floor. The echoes were ellipsoids: white blobs.</summary>
        static Mesh BiaRemembered(GameObject bia, UnityEditor.Animations.AnimatorController ctl, string state, float at, bool seated, out float seat)
        {
            seat = 0f; if (bia == null) return null;
            var go = Object.Instantiate(bia); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>(); an.avatar = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(UnityEditor.AssetDatabase.GetAssetPath(bia)).OfType<Avatar>().FirstOrDefault();
            var clip = BiaClip(ctl, state); var v = new List<Vector3>(); var t = new List<int>();
            UnityEditor.AnimationMode.StartAnimationMode();
            try
            {
                if (clip != null) { UnityEditor.AnimationMode.BeginSampling(); UnityEditor.AnimationMode.SampleAnimationClip(go, clip, clip.length * at); UnityEditor.AnimationMode.EndSampling(); }
                Transform Bn(HumanBodyBones b) => an.GetBoneTransform(b);
                if (seated)
                {
                    var right = go.transform.right;
                    foreach (var (u, l, f) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) })
                    {
                        var ub = Bn(u); var lb = Bn(l); var fb = Bn(f); if (ub == null || lb == null || fb == null) continue;
                        ub.rotation = Quaternion.FromToRotation((lb.position - ub.position).normalized, new Vector3(Mathf.Sign(ub.position.x) * 0.10f, -0.06f, 1f).normalized) * ub.rotation;
                        var fr = fb.rotation; lb.rotation = Quaternion.FromToRotation((fb.position - lb.position).normalized, new Vector3(0f, -1f, -0.06f).normalized) * lb.rotation;
                    }
                    foreach (var (u, l, h, s) in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, -1f), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1f) })
                    {
                        var ub = Bn(u); var lb = Bn(l); var hb = Bn(h); if (ub == null || lb == null || hb == null) continue;
                        ub.rotation = Quaternion.FromToRotation((lb.position - ub.position).normalized, new Vector3(s * 0.16f, -1f, 0.25f).normalized) * ub.rotation;
                        lb.rotation = Quaternion.FromToRotation((hb.position - lb.position).normalized, new Vector3(-s * 0.18f, -0.30f, 1f).normalized) * lb.rotation;
                    }
                    var hd = Bn(HumanBodyBones.Head); if (hd != null) hd.rotation = Quaternion.AngleAxis(12f, right) * hd.rotation;
                }
                float bones = Mathf.Max(0.5f, (Bn(HumanBodyBones.Head) != null ? Bn(HumanBodyBones.Head).position.y : 1.5f) - Mathf.Min(Bn(HumanBodyBones.LeftFoot) != null ? Bn(HumanBodyBones.LeftFoot).position.y : 0f, Bn(HumanBodyBones.RightFoot) != null ? Bn(HumanBodyBones.RightFoot).position.y : 0f));
                var hips = Bn(HumanBodyBones.Hips); var hip = hips != null ? hips.position : Vector3.up;
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (smr.sharedMesh == null) continue; var b = new Mesh(); smr.BakeMesh(b, false); var bv = b.vertices; if (bv.Length == 0) continue;
                    // the matrix whose result is as tall as the skeleton (the bake may or may not hold the scale)
                    var full = smr.transform.localToWorldMatrix; var plain = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    float Tall(Matrix4x4 q) { float lo = float.MaxValue, hi = float.MinValue; foreach (var x in bv) { float y = q.MultiplyPoint3x4(x).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } return Mathf.Max(1e-4f, hi - lo); }
                    var use = Mathf.Abs(Mathf.Log(Tall(full) / (bones * 1.15f))) <= Mathf.Abs(Mathf.Log(Tall(plain) / (bones * 1.15f))) ? full : plain;
                    int n = v.Count; foreach (var x in bv) v.Add(use.MultiplyPoint3x4(x)); t.AddRange(b.triangles.Select(i => i + n)); Object.DestroyImmediate(b);
                }
                if (v.Count > 0) { float lo = v.Min(q => q.y); seat = hip.y - lo - 0.10f; var o = new Vector3(hip.x, lo, hip.z); for (int i = 0; i < v.Count; i++) v[i] -= o; }
            }
            finally { UnityEditor.AnimationMode.StopAnimationMode(); Object.DestroyImmediate(go); }
            if (v.Count == 0) return null;
            Log($"REMEMBERED (QF46 4): the Biavian model as a memory - {(clip != null ? "clip " + clip.name : "NO CLIP " + state)}{(seated ? $", seated at {seat:0.00} m" : "")}, {v.Max(q => q.y):0.00} m tall, {t.Count / 3} triangles");
            return SmoothFinish(v, t);
        }
        static Mesh _remSeat, _remTalk; static float _remSeatY;
        /// <summary>A group of remembered people in an echo: some seated on a bench of light, one standing and talking to them.</summary>
        static void BiaRememberedGroup(Seven.MemoryEcho e, GameObject bia, UnityEditor.Animations.AnimatorController ctl, Material echo, string name, (Vector3 at, float yaw, bool seated)[] who)
        {
            if (_remSeat == null) { _remSeat = BiaRemembered(bia, ctl, "idle", 0.3f, true, out _remSeatY); if (_remSeat != null) _remSeat = SaveMesh(_remSeat, "Bia_RememberedSeated"); }
            if (_remTalk == null) { _remTalk = BiaRemembered(bia, ctl, BiaClip(ctl, "talk") != null ? "talk" : "idle", 0.45f, false, out _); if (_remTalk != null) _remTalk = SaveMesh(_remTalk, "Bia_RememberedStanding"); }
            e.Strength = 0.30f;                                          // (a whole body has several layers of light over each other)
            int i = 0;
            foreach (var (at, yaw, seated) in who)
            {
                var mesh = seated ? _remSeat : _remTalk; if (mesh == null) continue;
                var g = MeshObject($"{name}_Person{++i}", mesh, echo, e.transform, false); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                if (!seated) continue;
                // the bench under them: its edges only
                var v = new List<Vector3>(); var t = new List<int>(); float y = Mathf.Clamp(_remSeatY, 0.3f, 0.6f); var q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 P(float x, float h, float z) => at + q * new Vector3(x, h, z);
                foreach (var h in new[] { y, y - 0.07f }) Sweep(v, t, new[] { P(-0.42f, h, -0.28f), P(0.42f, h, -0.28f), P(0.42f, h, 0.24f), P(-0.42f, h, 0.24f) }, 0.012f, true, 5);
                foreach (var (x, z) in new[] { (-0.36f, -0.22f), (0.36f, -0.22f), (0.36f, 0.18f), (-0.36f, 0.18f) }) Sweep(v, t, new[] { P(x, 0.01f, z), P(x, y - 0.07f, z) }, 0.012f, false, 5);
                MeshObject($"{name}_Bench{i}", SaveMesh(SmoothFinish(v, t), $"Bia_{name}_Bench{i}"), echo, e.transform, false).transform.position = Vector3.zero;
            }
        }

        // ============================================================================================ (7) the airlock
        static void BiaAirlock(Transform pas, BiMats m, out Transform coupling, out Renderer[] conduit)
        {
            var k = new AK(); var root = new GameObject("AirlockChamber").transform; root.SetParent(pas, false);
            void Seg(Material mat, float r0, float y0, float r1, float y1, float a0, float a1)
            { var (v, t) = k.Of(mat); Append(v, t, Lathe(new[] { new Vector2(r0, y0), new Vector2(r1, y1) }, a0, a1, Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 2.5f)), null, K.C)); }
            void Box(Material mat, float x0, float y0, float z0, float x1, float y1, float z1) { var (v, t) = k.Of(mat); AddBox(v, t, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0)); }
            float top = K.Ceiling, roof = K.Ceiling + 0.4f, cx = K.C.x, cz = K.C.z, xe = cx + K.R, xw = cx - K.R;
            // each part is its own mesh and collider (the camera's sphere cast ignores a collider it starts inside: with the wall she
            // hangs on and the hanging rack in one mesh, the camera went into the rack)
            void Part(string name) { foreach (var g in k.Save("Bia_Airlock" + name, root, false)) { g.transform.localPosition = Vector3.zero; g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; } }
            // ---- the walls: the round apse (the lower wall, the ledge, the wall set back above it, the two alcoves), the lintels over
            // the doors (the door leaves rise behind them), the south wall, the roof; a smooth outer shell
            // the lower wall, like the archive's shielding: tall narrow plates side by side, all flush (nothing stands proud of it: she
            // climbs on it), in two close grays that change only every few plates, with hair-fine dark seams; two fine joints run
            // round it, and a thin channel of light stands in every sixth seam (not behind the brackets). The lamps give the gradient
            var plate = Dissolve("Bia_shield_plate", Gray(0.50f), 0.45f, false, 0.2f); plate.SetFloat("_Cull", 0f); UnityEditor.EditorUtility.SetDirty(plate);
            for (int i = 0; i < 36; i++)
            {
                float a = i * 5f, seam = 0.36f; var mat = (i * 7 + i / 5) % 4 == 1 ? m.mid : plate;
                foreach (var (y0, y1) in new[] { (0.16f, 0.86f), (0.885f, 3.30f), (3.325f, 3.74f) }) Seg(mat, K.R, y1, K.R, y0, a, a + 5f - seam);
                foreach (var (y0, y1) in new[] { (0.86f, 0.885f), (3.30f, 3.325f) }) Seg(m.dark, K.R, y1, K.R, y0, a, a + 5f - seam);
                float s0 = a + 5f - seam, s1 = a + 5f;
                if (i % 6 == 4 && Mathf.Abs(s0 - K.Brackets) > 8f)
                {
                    float g0 = Mathf.Lerp(s0, s1, 0.28f), g1 = Mathf.Lerp(s0, s1, 0.72f);
                    Seg(m.dark, K.R, 3.74f, K.R, 0.16f, s0, g0); Seg(m.dark, K.R, 3.74f, K.R, 0.16f, g1, s1);
                    Seg(m.dark, K.R, 1.10f, K.R, 0.16f, g0, g1); Seg(m.glowSoft, K.R, 3.10f, K.R, 1.10f, g0, g1); Seg(m.dark, K.R, 3.74f, K.R, 3.10f, g0, g1);
                }
                else Seg(m.dark, K.R, 3.74f, K.R, 0.16f, s0, s1);
            }
            Seg(m.dark, K.R, 0.16f, K.R, 0f, 0f, 180f); Seg(m.dark, K.R, K.Y1, K.R, 3.74f, 0f, 180f);
            foreach (var (a0, a1) in new[] { (0f, K.N1A), (K.N1B, K.N2A), (K.N2B, 180f) }) { Seg(m.mid, K.RUp, top, K.RUp, K.Y1, a0, a1); Seg(m.paleSoft, K.RUp, K.Y1, K.R, K.Y1, a0, a1); }
            foreach (var (a0, a1) in new[] { (K.N1A, K.N1B), (K.N2A, K.N2B) })
            {
                Seg(m.mid, K.RUp, top, K.RUp, K.NicheTop, a0, a1); Seg(m.dark, K.RUp, K.NicheTop, K.RNiche, K.NicheTop, a0, a1); Seg(m.dark, K.RNiche, K.NicheTop, K.RNiche, K.Y1, a0, a1); Seg(m.paleSoft, K.RNiche, K.Y1, K.R, K.Y1, a0, a1);
                var (v, t) = k.Of(m.dark);
                foreach (var (a, outA) in new[] { (a0, a0 - 6f), (a1, a1 + 6f) }) FaceOut(v, t, K.P(outA, 5.1f, 5.3f), K.P(a, K.RUp, K.Y1), K.P(a, K.RNiche, K.Y1), K.P(a, K.RNiche, K.NicheTop), K.P(a, K.RUp, K.NicheTop));
                // the alcove's vent: dark louvres across its back, a pale frame round its mouth
                for (float y = K.Y1 + 0.5f; y < K.NicheTop - 0.3f; y += 0.28f) { var (sv, st) = k.Of(m.mid); Sweep(sv, st, Enumerable.Range(0, 7).Select(i => K.P(Mathf.Lerp(a0 + 2f, a1 - 2f, i / 6f), K.RNiche - 0.05f, y)).ToList(), 0.045f, false, 5); }
                var (fv, ft) = k.Of(m.pale); Sweep(fv, ft, new[] { K.P(a0 - 0.4f, K.RUp - 0.02f, K.Y1 + 0.02f), K.P(a0 - 0.4f, K.RUp - 0.02f, K.NicheTop + 0.05f), K.P((a0 + a1) * 0.5f, K.RUp - 0.02f, K.NicheTop + 0.16f), K.P(a1 + 0.4f, K.RUp - 0.02f, K.NicheTop + 0.05f), K.P(a1 + 0.4f, K.RUp - 0.02f, K.Y1 + 0.02f) }, 0.07f, false, 8);
            }
            Seg(m.dark, 0f, top, K.RUp + 0.2f, top, 0f, 180f); foreach (var (r0, r1, fm) in new[] { (4.35f, 3.72f, m.mid), (3.72f, 3.60f, m.dark), (3.60f, 2.45f, m.paleSoft), (2.45f, 2.33f, m.dark), (2.33f, 0f, m.floor) }) Seg(fm, r0, 0f, r1, 0f, 0f, 180f);
            Seg(m.paleSoft, 6.1f, 0f, 6.1f, roof, 0f, 180f); Seg(m.paleSoft, 6.1f, roof, 0f, roof, 0f, 180f);
            Part("Apse");
            // (each shell block is a few mm larger than the last, so no two share a face: the first build had 382 fighting faces here)
            int wn = 0; void WBox(Material mat, float x0, float y0, float z0, float x1, float y1, float z1) { float e = 0.006f * ++wn; Box(mat, x0 - e, y0 - e, z0 - e, x1 + e, y1 + e, z1 + e); }
            // beside the apse's mouth, over the doors, the south wall above the passage's height, the roof
            WBox(m.dark, xe, 0f, cz, xe + 1.6f, roof, cz + 0.8f); WBox(m.dark, xw - 1.1f, 0f, cz, xw, roof, cz + 0.8f);
            WBox(m.mid, xe, 4.25f, 62.6f, xe + 0.55f, roof, cz + 0.8f); WBox(m.paleSoft, xe + 1.1f, 4.45f, 62.6f, xe + 1.6f, roof, cz + 0.8f);
            WBox(m.mid, xw - 0.55f, 4.25f, 62.6f, xw, roof, cz + 0.8f); WBox(m.paleSoft, xw - 1.5f, 4.45f, 62.6f, xw - 1.05f, roof, cz + 0.8f);
            WBox(m.mid, xw - 1.1f, 4.4f, 62.6f, xe + 1.6f, roof, 63.4f); WBox(m.dark, xw - 1.5f, top, 62.6f, xe + 1.6f, roof, cz);
            Part("Shell");
            // the shielding's ribs and light channels up the set-back wall, two rings, the south wall's ribs
            for (float a = 6f; a < 176f; a += 12f)
            {
                bool niche = a > K.N1A - 2f && a < K.N1B + 2f || a > K.N2A - 2f && a < K.N2B + 2f; float y0 = niche ? K.NicheTop + 0.3f : K.Y1 + 0.25f;
                if (a < 96f || a > 112f) { var (v, t) = k.Of(m.pale); Sweep(v, t, new[] { K.P(a, K.RUp + 0.01f, y0), K.P(a, K.RUp - 0.06f, y0 + 0.3f), K.P(a, K.RUp - 0.06f, top - 0.4f), K.P(a, K.RUp - 0.3f, top) }, 0.07f, false, 7); }
                if (!niche && Mathf.RoundToInt(a / 12f) % 2 == 0) { var (gv, gt) = k.Of(m.glowSoft); Sweep(gv, gt, new[] { K.P(a + 6f, K.RUp - 0.005f, y0 + 0.4f), K.P(a + 6f, K.RUp - 0.005f, top - 1.9f) }, 0.018f, false, 4); }
            }
            for (float x = xw + 0.9f; x < xe; x += 1.65f) { var (v, t) = k.Of(m.pale); Sweep(v, t, new[] { new Vector3(x, 0.05f, 63.42f), new Vector3(x, top - 0.5f, 63.42f), new Vector3(x, top - 0.1f, 63.8f) }, 0.09f, false, 7); if (Mathf.RoundToInt(x) % 2 == 0) { var (gv, gt) = k.Of(m.glowSoft); Sweep(gv, gt, new[] { new Vector3(x + 0.8f, 0.5f, 63.41f), new Vector3(x + 0.8f, top - 1.2f, 63.41f) }, 0.02f, false, 4); } }
            // ---- the holds. The conduit brackets up the wall: rungs just proud of it, between two half-sunk conduits
            {
                var (v, t) = k.Of(m.pale); var (dv, dt) = k.Of(m.dark); var (gv, gt) = k.Of(m.glow); float a = K.Brackets, half = 0.30f / K.R * Mathf.Rad2Deg;
                foreach (var s in new[] { -1f, 1f }) Sweep(dv, dt, new[] { K.P(a + s * half * 1.25f, K.R + 0.012f, 0.02f), K.P(a + s * half * 1.25f, K.R + 0.012f, K.Y1 - 0.34f) }, 0.036f, false, 8);
                int n = 0; for (float y = 0.55f; y < K.Y1 - 0.3f; y += 0.40f, n++)
                {
                    Sweep(v, t, new[] { K.P(a - half, K.R + 0.02f, y), K.P(a - half, K.R - 0.032f, y), K.P(a, K.R - 0.036f, y), K.P(a + half, K.R - 0.032f, y), K.P(a + half, K.R + 0.02f, y) }, 0.019f, false, 8);
                    if (n % 2 == 1) Sweep(gv, gt, new[] { K.P(a - half * 0.6f, K.R - 0.052f, y - 0.004f), K.P(a + half * 0.6f, K.R - 0.052f, y - 0.004f) }, 0.007f, false, 4);
                }
            }
            // the lit line under the whole ledge, and under the alcoves' lips
            { var (gv, gt) = k.Of(m.glow); Append(gv, gt, Lathe(new[] { new Vector2(K.R - 0.008f, K.Y1 - 0.155f), new Vector2(K.R - 0.008f, K.Y1 - 0.185f) }, K.A0 + 3f, K.A1 - 2f, 56, null, K.C)); }
            Part("Holds");
            // ---- the hanging service frame: a deck on a rack of panels (its west and south faces are what her boots brace on), four
            // hangers to the roof, a rail on the east side; the step hung under its south edge; the conduit stack below
            float fx0 = cx + K.FX0, fx1 = cx + K.FX1, fz0 = cz + K.FZ0, fz1 = cz + K.FZ1, sx0 = cx + K.SX0, sx1 = cx + K.SX1, sz0 = cz + K.SZ0, sz1 = cz + K.SZ1;
            Box(m.paleSoft, fx0, K.Y2 - K.DeckT, fz0, fx1, K.Y2, fz1); Box(m.mid, fx0, K.FrameBottom, fz0, fx1, K.Y2 - K.DeckT, fz1);
            {
                var (v, t) = k.Of(m.dark); var (gv, gt) = k.Of(m.glow); var (sv, st) = k.Of(m.glowSoft);
                for (int i = 0; i <= 4; i++) { float z = Mathf.Lerp(fz0, fz1, i / 4f); AddBox(v, t, new Vector3(fx0 - 0.003f, (K.FrameBottom + K.Y2) * 0.5f - 0.12f, z), new Vector3(0.006f, 1.8f, 0.035f)); float x = Mathf.Lerp(fx0, fx1, i / 4f); AddBox(v, t, new Vector3(x, (K.FrameBottom + K.Y2) * 0.5f - 0.12f, fz0 - 0.003f), new Vector3(0.035f, 1.8f, 0.006f)); }
                foreach (var y in new[] { 4.75f, 5.45f }) { AddBox(v, t, new Vector3(fx0 - 0.003f, y, (fz0 + fz1) * 0.5f), new Vector3(0.006f, 0.03f, fz1 - fz0)); AddBox(v, t, new Vector3((fx0 + fx1) * 0.5f, y, fz0 - 0.003f), new Vector3(fx1 - fx0, 0.03f, 0.006f)); }
                for (int i = 0; i < 4; i++) AddBox(sv, st, new Vector3(fx0 - 0.005f, 5.1f, fz0 + 0.3f + i * 0.5f), new Vector3(0.01f, 0.06f, 0.16f));
                AddBox(gv, gt, new Vector3(fx0 - 0.008f, K.Y2 - 0.19f, (fz0 + fz1) * 0.5f), new Vector3(0.016f, 0.034f, fz1 - fz0 - 0.2f));
                AddBox(gv, gt, new Vector3((fx0 + fx1) * 0.5f, K.Y2 - 0.19f, fz0 - 0.008f), new Vector3(fx1 - fx0 - 0.4f, 0.034f, 0.016f));
                // the deck's tread lines
                for (float x = fx0 + 0.25f; x < fx1 - 0.1f; x += 0.25f) AddBox(v, t, new Vector3(x, K.Y2 + 0.002f, (fz0 + fz1) * 0.5f), new Vector3(0.02f, 0.004f, fz1 - fz0 - 0.2f));
                var (rv, rt) = k.Of(m.pale);
                foreach (var x in new[] { fx0 + 0.10f, fx1 - 0.10f }) foreach (var z in new[] { fz0 + 0.10f, fz1 - 0.10f }) { if (x < cx - 1f && z < cz + 1f) continue; Sweep(rv, rt, new[] { new Vector3(x, K.Y2 - 0.05f, z), new Vector3(x, top, z) }, 0.032f, false, 7); }
                Sweep(rv, rt, new[] { new Vector3(fx0 + 0.10f, K.FrameBottom + 0.3f, fz0 + 0.5f), new Vector3(fx0 + 0.35f, K.Y2 - 0.1f, fz0 + 0.10f) }, 0.02f, false, 5);
                Sweep(rv, rt, new[] { new Vector3(fx1 - 0.10f, K.Y2 + 1.0f, fz0 + 0.10f), new Vector3(fx1 - 0.10f, K.Y2 + 1.0f, fz1 - 0.10f) }, 0.03f, false, 7);
                // the step
                Box(m.paleSoft, sx0, K.Y1 - 0.10f, sz0, sx1, K.Y1, sz1); AddBox(gv, gt, new Vector3((sx0 + sx1) * 0.5f, K.Y1 - 0.05f, sz0 - 0.008f), new Vector3(sx1 - sx0 - 0.3f, 0.03f, 0.016f));
                for (float x = sx0 + 0.25f; x < sx1 - 0.1f; x += 0.25f) AddBox(v, t, new Vector3(x, K.Y1 + 0.002f, (sz0 + sz1) * 0.5f), new Vector3(0.02f, 0.004f, sz1 - sz0 - 0.2f));
                // (carried by two rails slung under the rack: its two rods to the roof stood between her and the climb's camera)
                foreach (var x in new[] { sx0 + 0.45f, sx1 - 0.45f }) { Sweep(rv, rt, new[] { new Vector3(x, K.Y1 - 0.052f, sz1 - 0.3f), new Vector3(x, K.Y1 - 0.052f, fz0 + 1.5f) }, 0.042f, false, 8); foreach (var z in new[] { fz0 + 0.5f, fz0 + 1.42f }) Sweep(rv, rt, new[] { new Vector3(x, K.Y1 - 0.052f, z), new Vector3(x, K.FrameBottom + 0.06f, z) }, 0.026f, false, 7); }
                foreach (var x in new[] { sx0 + 0.05f, sx1 - 0.05f }) { Sweep(rv, rt, new[] { new Vector3(x, K.Y1 - 0.06f, sz1 - 0.1f), new Vector3(x, K.FrameBottom + 0.25f, fz0 + 0.05f) }, 0.03f, false, 6); }
                // the conduit stack: a low plinth, three slim conduits rising from its corner into the rack (they stood across the middle,
                // between the climb's camera and the ledge)
                MBox(v, t, new Vector3((fx0 + fx1) * 0.5f, K.PlinthH * 0.5f, (fz0 + fz1) * 0.5f), new Vector3(fx1 - fx0 - 0.25f, K.PlinthH, fz1 - fz0 - 0.25f), 0f, 0.06f);
                for (int i = 0; i < 3; i++) { var p = new Vector3(fx0 + 0.19f + 0.15f * i, 0f, fz0 + 0.21f); Sweep(rv, rt, new[] { p + Vector3.up * (K.PlinthH - 0.12f), p + Vector3.up * (K.FrameBottom + 0.05f) }, 0.055f, false, 10); foreach (var y in new[] { 1.8f, 3.2f }) Append(v, t, Lathe(new[] { new Vector2(0.052f, y - 0.07f), new Vector2(0.07f, y - 0.055f), new Vector2(0.07f, y + 0.055f), new Vector2(0.052f, y + 0.07f) }, 0f, 360f, 14, null, p)); }
            }
            Part("Rack");
            // ---- the coupling's housing on the wall beside the frame, its socket
            {
                var s0 = K.Socket; float z1 = cz + 4.6f; var (v, t) = k.Of(m.paleSoft); var (dv, dt) = k.Of(m.dark);
                MBox(v, t, new Vector3(s0.x, 8.45f, (s0.z + z1) * 0.5f), new Vector3(1.3f, 2.9f, z1 - s0.z), 0f, 0f);
                MBox(v, t, new Vector3(s0.x, 6.80f, (s0.z + 0.35f + z1) * 0.5f), new Vector3(0.9f, 0.44f, z1 - s0.z - 0.35f), 0f, 0f);
                Append(dv, dt, BiaAxisZ(Lathe(new[] { new Vector2(0.145f, 0.02f), new Vector2(0.145f, -0.07f), new Vector2(0.20f, -0.09f), new Vector2(0.25f, -0.05f), new Vector2(0.25f, 0.02f) }, 0f, 360f, 28), s0));
                Append(dv, dt, BiaAxisZ(Lathe(new[] { new Vector2(0.15f, -0.006f), new Vector2(0f, -0.006f) }, 0f, 360f, 24), s0));
                var (gv, gt) = k.Of(m.glowSoft); Sweep(gv, gt, new[] { s0 + new Vector3(-0.5f, 0.75f, -0.012f), s0 + new Vector3(0.5f, 0.75f, -0.012f) }, 0.016f, false, 4);
            }
            Part("Housing");
            AstLamp("Airlock_Lamp1", new Vector3(193.4f, top - 0.26f, 65.0f), 17f, 3.0f, m.glow, m.dark, root, 0.22f); AstLamp("Airlock_Lamp2", new Vector3(193.1f, top - 0.26f, 70.6f), 15f, 2.6f, m.glow, m.dark, root, 0.22f);
            // the wall she climbs is lit from inside the apse, low on one side (the light falls off round it: light to dark), and the doors
            PointLight("Airlock_LowFill", new Vector3(190.2f, 2.6f, 65.2f), 11f, 1.8f, root);
            PointLight("Airlock_ApseEast", K.C + new Vector3(1.7f, 2.4f, 1.0f), 7.5f, 2.6f, root); PointLight("Airlock_ApseWest", K.C + new Vector3(-2.95f, 3.1f, 0.2f), 5.5f, 1.9f, root);
            PointLight("Airlock_Upper", K.C + new Vector3(1.9f, 7.4f, 0.6f), 8f, 2.2f, root);

            // the coupling itself (its own object - she pushes it home): a ribbed drum with a flat, studded face, a ring of light
            coupling = new GameObject("LockCoupling").transform; coupling.SetParent(root, false);
            {
                float h = K.CouplingL * 0.5f; var cv = new List<Vector3>(); var ct = new List<int>();
                Append(cv, ct, BiaAxisZ(Lathe(new[] { new Vector2(0f, -h), new Vector2(0.17f, -h), new Vector2(0.175f, -h + 0.03f), new Vector2(0.125f, -h + 0.06f), new Vector2(0.12f, -0.05f), new Vector2(0.135f, -0.03f), new Vector2(0.135f, 0.01f), new Vector2(0.12f, 0.03f), new Vector2(0.12f, h - 0.05f), new Vector2(0.10f, h), new Vector2(0f, h) }, 0f, 360f, 26), Vector3.zero));
                for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0f, 0f, i * 45f) * Vector3.up * 0.145f; Append(cv, ct, BiaAxisZ(Lathe(new[] { new Vector2(0.014f, 0f), new Vector2(0.010f, -0.006f), new Vector2(0f, -0.007f) }, 0f, 360f, 8), q + Vector3.forward * -h)); }
                var cg = MeshObject("LockCoupling_Body", SaveMesh(Finish(cv, ct), "Bia_LockCoupling"), m.mid, coupling, false); cg.transform.localPosition = Vector3.zero;
                var gv = new List<Vector3>(); var gt = new List<int>(); Append(gv, gt, BiaAxisZ(Lathe(new[] { new Vector2(0.124f, -0.115f), new Vector2(0.131f, -0.10f), new Vector2(0.124f, -0.085f) }, 0f, 360f, 26), Vector3.zero));
                var glo = MeshObject("LockCoupling_Glow", SaveMesh(SmoothFinish(gv, gt), "Bia_LockCouplingGlow"), new Material(m.glowSoft) { name = "Bia_coupling_glow" }, coupling, false); glo.transform.localPosition = Vector3.zero;
            }
            K.CouplingPose(0f, out var cAt, out var cRot); coupling.SetPositionAndRotation(cAt, cRot);
            // the conduit from the housing to the inner door, in pieces (the light runs along it)
            var path = K.ConduitPath(); float total = 0f; for (int i = 1; i < path.Length; i++) total += (path[i] - path[i - 1]).magnitude;
            Vector3 At(float s) { for (int i = 1; i < path.Length; i++) { float l = (path[i] - path[i - 1]).magnitude; if (s <= l || i == path.Length - 1) return Vector3.Lerp(path[i - 1], path[i], Mathf.Clamp01(s / l)); s -= l; } return path[path.Length - 1]; }
            var segs = new List<Renderer>(); const int n2 = 26;
            for (int i = 0; i < n2; i++)
            {
                float a = total * i / n2, b = total * (i + 0.9f) / n2; var v = new List<Vector3>(); var t = new List<int>();
                Sweep(v, t, Enumerable.Range(0, 5).Select(q => At(Mathf.Lerp(a, b, q / 4f))).ToList(), 0.05f, false, 8);
                var go = MeshObject("AirlockConduit" + i, SaveMesh(SmoothFinish(v, t), "Bia_AirlockConduit" + i), new Material(m.glowSoft) { name = "Bia_airlockconduit" + i }, root, false); go.transform.position = Vector3.zero; segs.Add(go.GetComponent<Renderer>());
            }
            conduit = segs.ToArray();
            Log($"AIRLOCK (QF46 7): a chamber {top:0.0} m tall with a round apse (radius {K.R} m): brackets to landing 1 ({K.Y1} m), a {(K.LedgeB - K.LedgeA) * Mathf.Deg2Rad * K.R:0.0} m ledge round the wall, landing 2, a {K.FX0 + K.R:0.0} m gap to the hanging frame ({K.Y2} m), the coupling at {K.Socket}, down by the frame's south edge and the step ({K.Y1} m); the conduit {total:0.0} m to the inner door");
        }
    }
}
