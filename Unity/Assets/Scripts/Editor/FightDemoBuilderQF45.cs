using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using E = Seven.EuropaLayout;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF45 - Europa and the things it shares with the other chapters:
    ///  (3) <see cref="Shard"/>: faceted, frosty ice-and-rock pieces (flat faces, sharp edges) - they replace Lump(), the noisy
    ///      ellipsoid that made the black "potatoes" hanging in Europa's water (generator: Lump() in FightDemoBuilderEuropa,
    ///      mesh "ShatteredSupportsDebris", 26 of them at random heights); the debris now lies on a rock shelf, with mineral
    ///      growths and glow-kelp; <see cref="EuropaNoBlobs"/> fails the build if Lump() comes back there;
    ///  (5) the wall-mounted screen bank and <see cref="TunnelerCommandCentre"/> - the room behind Tunneler on both his screens;
    ///  (6) <see cref="BaseConsole"/>: Tunneler's terminals (desk / wall / cabinet);
    ///  (7) <see cref="EuropaDockBulkhead"/>: his dock is a closed chamber;
    ///  (8/9) <see cref="EuropaRuneDais"/>: the ruin she stands on, its pronged socket.
    /// </summary>
    public static partial class FightDemoBuilder
    {
        /// <summary>QF45 (5): true = Tunneler hangs upside down on Europa's screen (his room the right way up behind him). It began as an
        /// accident (the picture was a cube's -z face, whose texture coordinates are turned round; Chapter 1's screen uses the +z
        /// face and shows him upright). Dan likes it: kept on purpose. False = upright, as on the Moon.</summary>
        const bool EuropaTunnelerHangs = true;

        // ------------------------------------------------------------------------------------ flat-faced pieces
        static void FaceOut(List<Vector3> v, List<int> t, Vector3 inside, params Vector3[] p)
        {
            for (int k = 1; k + 1 < p.Length; k++)
            {
                var n = Vector3.Cross(p[k] - p[0], p[k + 1] - p[0]); if (n.sqrMagnitude < 1e-12f) continue;
                int b = v.Count; v.Add(p[0]); v.Add(p[k]); v.Add(p[k + 1]);
                if (Vector3.Dot(n, (p[0] + p[k] + p[k + 1]) / 3f - inside) >= 0f) { t.Add(b); t.Add(b + 1); t.Add(b + 2); } else { t.Add(b); t.Add(b + 2); t.Add(b + 1); }
            }
        }
        /// <summary>A broken piece of ice / rock: an irregular 5-7 sided column of flat faces, sheared, its top broken off at an angle.
        /// size = width, height, depth; the piece stands on c (its base) and is turned by rot.</summary>
        static void Shard(List<Vector3> v, List<int> t, Vector3 c, Vector3 size, Quaternion rot, int seed)
        {
            var r = new System.Random(seed * 7919 + 13); float R() => (float)r.NextDouble();
            int n = 5 + r.Next(3); float a0 = R() * 360f; var ring = new Vector3[3][];
            var lean = new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 0.5f; var cut = new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 0.9f;
            float[] hs = { 0f, 0.45f + R() * 0.2f, 1f }, rs = { 0.5f, 0.52f + R() * 0.08f, 0.2f + R() * 0.16f };
            var wob = new float[n]; for (int i = 0; i < n; i++) wob[i] = 0.82f + R() * 0.36f;
            for (int l = 0; l < 3; l++)
            {
                ring[l] = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float a = (a0 + i * 360f / n) * Mathf.Deg2Rad; var p = new Vector3(Mathf.Cos(a) * rs[l] * wob[i], hs[l], Mathf.Sin(a) * rs[l] * wob[i]) + lean * hs[l];
                    if (l == 2) p.y += (p.x * cut.x + p.z * cut.z) * 0.8f;
                    ring[l][i] = c + rot * Vector3.Scale(p, size);
                }
            }
            var mid = c + rot * Vector3.Scale(lean * 0.5f + Vector3.up * 0.5f, size);
            for (int l = 0; l < 2; l++) for (int i = 0; i < n; i++) { int j = (i + 1) % n; FaceOut(v, t, mid, ring[l][i], ring[l][j], ring[l + 1][j], ring[l + 1][i]); }
            FaceOut(v, t, mid, ring[2]); FaceOut(v, t, mid, ring[0]);
        }

        // ------------------------------------------------------------------------------------ (3) the damaged passage
        /// <summary>The debris of the shattered supports, settled: a rock shelf standing on the seabed under the passage's mouth, the
        /// broken supports rooted in it, frosty shards lying on it, pale mineral growths, glow-kelp, plankton motes in the water.</summary>
        static void EuropaDamagedDebris(Transform dmg, EuMats m, System.Random rnd)
        {
            var o = E.DamagedPassage; float top = o.y - 10.2f; var rv = new List<Vector3>(); var rt = new List<int>();
            // the shelf: flat-topped blocks side by side, on a broad foot down to the seabed
            var r2 = new System.Random(4501); float R() => (float)r2.NextDouble();
            for (int ix = 0; ix < 5; ix++) for (int iz = 0; iz < 5; iz++)
                { var p = o + new Vector3(-11f + ix * 6f, 0f, -1f + iz * 6f); float h = 3.2f + R() * 2.2f; MBox(rv, rt, new Vector3(p.x, top - h * 0.5f - R() * 0.35f, p.z), new Vector3(6.6f + R(), h, 6.6f + R()), R() * 9f - 4f, 0.12f); }
            for (int k = 0; k < 7; k++) { var p = new Vector3(o.x + (k - 3) * 3.8f, -124f, o.z + 10f + (k % 3 - 1) * 6f); Shard(rv, rt, p, new Vector3(11f + R() * 4f, top - 3f + 124f, 11f + R() * 4f), Quaternion.Euler(0f, R() * 360f, 0f), 300 + k); }
            MeshObject("PassageShelf", SaveMesh(Finish(rv, rt), "Europa_PassageShelf"), m.rock, dmg);
            // the shattered supports: pitted columns rooted in the shelf, snapped at different heights, leaning
            var sv = new List<Vector3>(); var st = new List<int>();
            for (int i = 0; i < 9; i++)
            {
                var a = o + new Vector3((float)rnd.NextDouble() * 20f - 10f, -8f, (float)rnd.NextDouble() * 20f); var b = a + new Vector3((float)rnd.NextDouble() * 6f - 3f, 12f, (float)rnd.NextDouble() * 6f - 3f);
                var foot = new Vector3(a.x, top - 0.5f, a.z); var d = (b - a).normalized; float len = 4f + (i % 4) * 2.6f;
                Sweep(sv, st, new[] { foot, foot + d * len * 0.5f, foot + d * len }, 0.6f, false, 12);
                for (int q = 0; q < 3; q++) Sweep(sv, st, new[] { foot + d * (1f + q * len * 0.3f), foot + d * (1.35f + q * len * 0.3f) }, 0.78f, false, 12);      // its bands
                Shard(sv, st, foot + d * (len - 0.5f), new Vector3(1.25f, 1.3f, 1.25f), Quaternion.FromToRotation(Vector3.up, d), 40 + i);                           // the jagged break
            }
            MeshObject("ShatteredSupports", SaveMesh(Finish(sv, st), "Europa_ShatteredSupports"), m.metalDark, dmg, false);
            // frosty shards lying on the shelf (half sunk in, never hanging in the water)
            var fv = new List<Vector3>(); var ft = new List<int>(); var dv = new List<Vector3>(); var dt = new List<int>();
            for (int i = 0; i < 26; i++)
            {
                var p = o + new Vector3((float)rnd.NextDouble() * 24f - 12f, (float)rnd.NextDouble() * 16f - 8f, (float)rnd.NextDouble() * 24f); float s = 0.6f + (float)rnd.NextDouble() * 1.6f; int seed = rnd.Next(1000);
                bool ice = i % 3 != 0; var q = Quaternion.Euler(R() * 70f - 35f, R() * 360f, R() * 70f - 35f);
                Shard(ice ? fv : dv, ice ? ft : dt, new Vector3(p.x, top - 0.35f * s, p.z), new Vector3(s * 1.3f, s * 1.5f, s * 1.1f), q, seed);
            }
            MeshObject("PassageIceShards", SaveMesh(Finish(fv, ft), "Europa_PassageIceShards"), m.iceDark, dmg, false);
            MeshObject("PassageRockShards", SaveMesh(Finish(dv, dt), "Europa_PassageRockShards"), m.rock, dmg, false);
            EuropaGrowth(dmg, m, "Passage", Enumerable.Range(0, 9).Select(i => new Vector3(o.x - 12f + i * 3f + R() * 1.5f, top, o.z - 2.5f + (i % 3) * 2.2f)).ToArray(), 77);
            var ps = new GameObject("PassagePlankton").AddComponent<ParticleSystem>(); ps.transform.SetParent(dmg, false); ps.transform.position = o + new Vector3(-4f, 0f, 0f);
            var mn = ps.main; mn.startLifetime = 14f; mn.startSpeed = 0.12f; mn.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f); mn.maxParticles = 420; mn.startColor = new Color(1f, 1f, 1f, 0.5f); mn.prewarm = true;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40f, 18f, 40f); var em = ps.emission; em.rateOverTime = 30f;
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.25f; nz.frequency = 0.15f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = m.bubble;
        }
        /// <summary>Life under the ice, rooted: fans of pale branching mineral growth and tall kelp blades with small glowing tips.</summary>
        static void EuropaGrowth(Transform parent, EuMats m, string tag, Vector3[] roots, int seed)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble();
            var cv = new List<Vector3>(); var ct = new List<int>(); var kv = new List<Vector3>(); var kt = new List<int>(); var gv = new List<Vector3>(); var gt = new List<int>();
            for (int i = 0; i < roots.Length; i++)
            {
                var p = roots[i] + Vector3.down * 0.15f;
                if (i % 2 == 0)
                    for (int b = 0; b < 6; b++)
                    {
                        var d = Quaternion.Euler(0f, b * 60f + R() * 30f, 0f) * new Vector3(0.45f + R() * 0.3f, 1f, 0f); float h = 0.8f + R() * 1.1f;
                        var k = p + d * h * 0.5f; var e = p + d * h + Vector3.up * h * 0.25f; Sweep(cv, ct, new[] { p, k, e }, 0.09f, false, 5);
                        foreach (var s in new[] { -1f, 1f }) Sweep(cv, ct, new[] { k, k + (Quaternion.Euler(0f, 70f * s, 0f) * d) * h * 0.35f + Vector3.up * h * 0.2f }, 0.055f, false, 5);
                    }
                else
                    for (int b = 0; b < 5; b++)
                    {
                        var q = p + new Vector3(R() * 1.2f - 0.6f, 0f, R() * 1.2f - 0.6f); float h = 3f + R() * 3.5f, ph = R() * 6f; var path = new List<Vector3>();
                        for (int s = 0; s <= 8; s++) { float u = s / 8f; path.Add(q + new Vector3(Mathf.Sin(u * 3f + ph) * 0.45f * u, h * u, Mathf.Cos(u * 2.4f + ph) * 0.35f * u)); }
                        Sweep(kv, kt, path, 0.06f, false, 5);
                        for (int s = 2; s <= 8; s += 2) Ellipsoid(kv, kt, path[s] + new Vector3(0.14f * (s % 4 == 0 ? 1f : -1f), 0f, 0f), new Vector3(0.2f, 0.34f, 0.04f), 4, 8);
                        Ellipsoid(gv, gt, path[8], Vector3.one * 0.09f, 5, 8);
                    }
            }
            MeshObject(tag + "MineralGrowth", SaveMesh(SmoothFinish(cv, ct), "Europa_" + tag + "Growth"), m.stone, parent, false);
            MeshObject(tag + "Kelp", SaveMesh(SmoothFinish(kv, kt), "Europa_" + tag + "Kelp"), m.stoneDark, parent, false);
            MeshObject(tag + "KelpLights", SaveMesh(SmoothFinish(gv, gt), "Europa_" + tag + "KelpLights"), m.glow, parent, false);
        }
        /// <summary>QF45 (4): the mouth of the old service tunnel: a heavy riveted ring, braces, lamps down both sides.</summary>
        static void EuropaTunnelMouth(Transform ind, EuMats m)
        {
            var c = E.Approach[2]; var d = (E.Approach[3] - c).normalized; var side = Vector3.Cross(Vector3.up, d).normalized; var up = Vector3.Cross(d, side);
            var v = new List<Vector3>(); var t = new List<int>(); var rv = new List<Vector3>(); var rt = new List<int>();
            foreach (var (off, rad) in new[] { (-0.6f, 0.75f), (1.4f, 0.5f) })
                Sweep(v, t, Enumerable.Range(0, 32).Select(i => { float a = i / 32f * Mathf.PI * 2f; return c + d * off + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * 10.4f; }).ToList(), rad, true, 10);
            for (int i = 0; i < 24; i++) { float a = i / 24f * Mathf.PI * 2f; Ellipsoid(rv, rt, c - d * 1.25f + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * 10.4f, Vector3.one * 0.22f, 5, 8); }
            foreach (var s in new[] { -1f, 1f }) Sweep(v, t, new[] { c + side * 10.6f * s + up * 2f - d * 0.5f, c + side * 13.5f * s - up * 5f - d * 0.5f, c + side * 12f * s - up * 14f - d * 0.5f }, 0.7f, false, 8);
            MeshObject("OldServiceTunnelMouth", SaveMesh(SmoothFinish(v, t), "Europa_TunnelMouth"), m.metal, ind, false);
            MeshObject("OldServiceTunnelRivets", SaveMesh(SmoothFinish(rv, rt), "Europa_TunnelMouthRivets"), m.metalDark, ind, false);
            foreach (var s in new[] { -1f, 1f }) Lamp($"TunnelMouthLamp{(s > 0f ? 1 : 0)}", c + side * 8.6f * s + up * 3.5f - d * 0.8f, 20f, 1.8f, m.glow, ind, new Vector3(0.5f, 0.5f, 0.5f));
        }

        // ------------------------------------------------------------------------------------ (8 / 9) the rune's dais in the temple
        static Transform EuropaRuneDais(Transform tem, EuMats m)
        {
            // a broad stone drum she can stand on, its column down to the temple floor, and a slim pedestal with a pronged socket
            var c = E.DaisCentre; float y = E.DaisY, floor = E.TempleCentre.y - 19.6f;
            var v = new List<Vector3>(); var t = new List<int>();
            Append(v, t, Lathe(new[] { new Vector2(0f, floor - y), new Vector2(2.6f, floor - y), new Vector2(1.9f, floor - y + 3f), new Vector2(1.6f, -5f), new Vector2(2.4f, -1.6f), new Vector2(E.DaisR, -0.7f), new Vector2(E.DaisR, -0.12f), new Vector2(E.DaisR - 0.12f, 0f), new Vector2(0f, 0f) }, 0f, 360f, 40, null, new Vector3(c.x, y, c.z)));
            MeshObject("RuneDais", SaveMesh(Finish(v, t), "Europa_RuneDais"), m.stone, tem);
            var rings = new List<Vector3>(); var rtr = new List<int>();
            foreach (var r in new[] { 1.2f, 2.5f }) Sweep(rings, rtr, Enumerable.Range(0, 48).Select(i => new Vector3(c.x, y + 0.01f, c.z) + Polar(r, i * 7.5f, 0f)).ToList(), 0.02f, true, 5);
            MeshObject("RuneDaisInlay", SaveMesh(SmoothFinish(rings, rtr), "Europa_RuneDaisInlay"), m.stoneDark, tem, false);
            var ped = new GameObject("RunePedestal").transform; ped.SetParent(tem, false);
            var pv = new List<Vector3>(); var pt = new List<int>(); float py = E.RuneAt.y - y, rr = Seven.RuneSizes.IcoR;
            Append(pv, pt, Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.36f, 0f), new Vector2(0.3f, 0.08f), new Vector2(0.12f, 0.3f), new Vector2(0.11f, py - rr - 0.2f), new Vector2(0.2f, py - rr - 0.06f), new Vector2(0.14f, py - rr - 0.045f), new Vector2(0f, py - rr - 0.06f) }, 0f, 360f, 28, null, new Vector3(E.RuneAt.x, y, E.RuneAt.z)));
            MeshObject("RunePedestal_Stem", SaveMesh(Finish(pv, pt), "Europa_RunePedestal"), m.stone, ped);
            var sv = new List<Vector3>(); var st = new List<int>();
            for (int k = 0; k < 3; k++)
            {
                var d = Quaternion.Euler(0f, k * 120f + 60f, 0f) * Vector3.forward;                                       // three low prongs, open above: it lifts straight out
                Sweep(sv, st, new[] { E.RuneAt + d * 0.16f + Vector3.down * (rr + 0.05f), E.RuneAt + d * (rr + 0.05f) + Vector3.down * (rr * 0.75f), E.RuneAt + d * (rr + 0.075f) + Vector3.down * (rr * 0.35f) }, 0.012f, false, 6);
            }
            MeshObject("RunePedestal_Prongs", SaveMesh(SmoothFinish(sv, st), "Europa_RuneProngs"), m.stoneDark, ped, false);
            return ped;
        }

        // ------------------------------------------------------------------------------------ (7) his sealed dock
        static void EuropaDockBulkhead(Transform bs, EuMats m)
        {
            // the window's own opening (x -183..-179, up to 3.4 m) is the only way to see in; every other side is a solid bulkhead.
            // These are never cut away for the camera (EuropaDirector.CollectBaseWalls leaves "DockBulkhead" out).
            var k = E.TunnelerDock; float y0 = k.y - 0.4f, y1 = k.y + 7.4f, by = E.BaseY, zs = 504.6f, zn = k.z + 8f;
            void W(string n, float xa, float ya, float za, float xb, float yb, float zb) => Block("DockBulkhead_" + n, new Vector3(xa, ya, za), new Vector3(xb, yb, zb), m.metalDark, bs, false);
            W("SouthW", -190f, y0, zs, -183f, y1, zs + 0.7f); W("SouthE", -179f, y0, zs, -172f, y1, zs + 0.7f);
            W("SouthAbove", -183f, by + 3.4f, zs, -179f, y1, zs + 0.7f); W("SouthBelow", -183f, y0, zs, -179f, by, zs + 0.7f);
            W("West", -190f, y0, zs, -189.4f, y1, zn + 0.6f); W("East", -172.4f, y0, zs, -171.8f, y1, zn + 0.6f);
            W("NorthW", -190f, y0, zn, k.x - 4.6f, y1, zn + 0.6f); W("Ceiling", -190f, k.y + 7f, zs, -171.8f, y1, zn + 0.6f);
            W("FloorS", -189.4f, y0, zs, -172.4f, k.y, k.z - 6f); W("FloorW", -189.4f, y0, k.z - 6f, k.x - 8f, k.y, zn); W("FloorE", k.x + 8f, y0, k.z - 6f, -172.4f, k.y, zn);
            // dressed inside: ribs, a gantry rail, tool racks and lit strips (what the reveal shows)
            var rv = new List<Vector3>(); var rt = new List<int>(); var gv = new List<Vector3>(); var gt = new List<int>();
            for (float z = zs + 2f; z < zn; z += 2.2f) foreach (var x in new[] { -189.25f, -172.55f }) MBox(rv, rt, new Vector3(x, k.y + 3.4f, z), new Vector3(0.3f, 7f, 0.3f), 0f, 0f);
            Sweep(rv, rt, new[] { new Vector3(-188.6f, k.y + 5.6f, zs + 1.2f), new Vector3(-188.6f, k.y + 5.6f, zn) }, 0.16f, false, 8); Sweep(rv, rt, new[] { new Vector3(-173.2f, k.y + 5.6f, zs + 1.2f), new Vector3(-173.2f, k.y + 5.6f, zn) }, 0.16f, false, 8);
            for (int i = 0; i < 4; i++) { MBox(rv, rt, new Vector3(-188.7f, k.y + 0.7f, zs + 3f + i * 2f), new Vector3(0.7f, 1.4f, 1.5f), 0f, 0.03f); for (int j = 0; j < 3; j++) AddBox(gv, gt, new Vector3(-188.32f, k.y + 1.1f, zs + 2.6f + i * 2f + j * 0.3f), new Vector3(0.03f, 0.07f, 0.12f)); }
            foreach (var x in new[] { -188.9f, -172.9f }) AddBox(gv, gt, new Vector3(x, k.y + 6.6f, (zs + zn) * 0.5f), new Vector3(0.12f, 0.08f, zn - zs - 3f));
            MeshObject("DockBulkhead_Dressing", SaveMesh(Finish(rv, rt), "Europa_DockDressing"), m.metal, bs, false);
            MeshObject("DockBulkhead_Lights", SaveMesh(Finish(gv, gt), "Europa_DockStrips"), m.glow, bs, false);
        }

        // ------------------------------------------------------------------------------------ the pictures on the screens
        static Material ScreenMat(string name, Texture tex, float bright = 0.75f, float haze = 0f, float scan = 110f)
        {
            var path = MatDir + "/" + name + ".mat"; var sh = Shader.Find("Seven/ScreenFeed");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path); if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh; mat.SetTexture("_BaseMap", tex); mat.SetFloat("_Bright", bright); mat.SetFloat("_Haze", haze); mat.SetFloat("_Scan", scan); EditorUtility.SetDirty(mat);
            return mat;
        }
        /// <summary>A drawn instrument picture: 0 = the drill rig's schematic, 1 = flow readouts, 2 = a waveform, 3 = the mine's map.</summary>
        static Texture2D ScreenPicture(int kind)
        {
            const int W = 384, H = 256; var px = new float[W * H]; var r = new System.Random(900 + kind);
            void Dot(float x, float y, float b) { int ix = Mathf.RoundToInt(x), iy = Mathf.RoundToInt(y); if (ix >= 0 && iy >= 0 && ix < W && iy < H) px[iy * W + ix] = Mathf.Max(px[iy * W + ix], b); }
            void Ln(float x0, float y0, float x1, float y1, float b, int w = 1) { int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1; for (int i = 0; i <= n; i++) for (int q = 0; q < w; q++) { float u = i / (float)n; Dot(Mathf.Lerp(x0, x1, u) + q, Mathf.Lerp(y0, y1, u), b); Dot(Mathf.Lerp(x0, x1, u), Mathf.Lerp(y0, y1, u) + q, b); } }
            void Box(float x0, float y0, float x1, float y1, float b, int w = 1) { Ln(x0, y0, x1, y0, b, w); Ln(x1, y0, x1, y1, b, w); Ln(x1, y1, x0, y1, b, w); Ln(x0, y1, x0, y0, b, w); }
            void Fill(float x0, float y0, float x1, float y1, float b) { for (int y = (int)y0; y < y1; y++) for (int x = (int)x0; x < x1; x++) Dot(x, y, b); }
            void Circ(float cx, float cy, float rad, float b, int w = 1) { for (int i = 0; i < 360; i++) { float a = i * Mathf.Deg2Rad; for (int q = 0; q < w; q++) Dot(cx + Mathf.Cos(a) * (rad + q), cy + Mathf.Sin(a) * (rad + q), b); } }
            for (int i = 0; i < W * H; i++) px[i] = 0.05f;
            for (int x = 0; x < W; x += 24) Ln(x, 0, x, H, 0.11f); for (int y = 0; y < H; y += 24) Ln(0, y, W, y, 0.11f);
            void Rows(float x, float y, int n) { for (int k = 0; k < n; k++) { float x1 = x; for (int w = 0; w < 4; w++) { float l = 6 + r.Next(18); Fill(x1, y - k * 10, x1 + l, y - k * 10 + 3, 0.45f); x1 += l + 5; } } }   // lines of "readout"
            if (kind == 0)
            {
                Ln(60, 128, 130, 160, 0.95f, 2); Ln(60, 128, 130, 96, 0.95f, 2); for (int k = 0; k < 6; k++) { float u = (k + 1) / 7f; Ln(60 + 70 * u, 128 - 32 * u, 66 + 70 * u, 128 + 32 * u, 0.6f); }   // the drill's cone
                Box(130, 92, 250, 164, 0.85f, 2); Circ(165, 128, 22, 0.8f, 2); Circ(215, 128, 22, 0.8f, 2); Circ(165, 128, 8, 0.6f); Circ(215, 128, 8, 0.6f);
                Box(250, 104, 300, 152, 0.8f, 2); Ln(300, 128, 352, 128, 0.7f, 2); Ln(190, 164, 190, 214, 0.7f); Ln(190, 214, 330, 214, 0.7f); Box(318, 200, 352, 228, 0.7f);
                Rows(24, 60, 4); Rows(230, 62, 4);
            }
            else if (kind == 1)
            {
                for (int k = 0; k < 8; k++) { float x = 30 + k * 26, h = 40 + r.Next(120); Box(x, 60, x + 16, 220, 0.4f); Fill(x + 2, 62, x + 14, 62 + h, 0.75f); }
                for (int k = 0; k < 3; k++) { float cy = 200 - k * 62; Circ(300, cy, 25, 0.8f, 2); float a = 0.6f + k * 1.1f; Ln(300, cy, 300 + Mathf.Cos(a) * 20, cy + Mathf.Sin(a) * 20, 0.95f, 2); }
                Rows(30, 42, 3);
            }
            else if (kind == 2)
            {
                for (int k = 0; k < 2; k++) { float cy = 180 - k * 88, py = cy; for (int x = 16; x < W - 16; x++) { float e = Mathf.Exp(-Mathf.Pow((x - 130 - k * 110) / 60f, 2)); float y = cy + Mathf.Sin(x * (0.22f + k * 0.1f)) * 34f * e + Mathf.Sin(x * 0.05f) * 5f; Ln(x - 1, py, x, y, 0.95f, 2); py = y; } Ln(16, cy, W - 16, cy, 0.25f); }
                Rows(24, 34, 2);
            }
            else
            {
                float px0 = 30, py0 = 200; for (int k = 0; k < 10; k++) { float nx = px0 + 24 + r.Next(16), ny = Mathf.Clamp(py0 + r.Next(80) - 46, 40, 230); Ln(px0, py0, nx, ny, 0.9f, 3); if (k % 2 == 0) { Ln(nx, ny, nx + 14, ny - 40, 0.5f, 2); Circ(nx + 14, ny - 40, 6, 0.8f, 2); } Circ(nx, ny, 4, 0.95f, 2); px0 = nx; py0 = ny; }
                Box(250, 36, 360, 92, 0.6f); Rows(258, 80, 4);
            }
            Box(6, 6, W - 7, H - 7, 0.35f, 2);
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.SetPixels(px.Select(b => new Color(b, b, b)).ToArray()); tex.Apply();
            var path = GenDir + $"/Tunneler_screen_{kind}.png"; Directory.CreateDirectory(Path.Combine(ProjectRoot, GenDir));
            File.WriteAllBytes(Path.Combine(ProjectRoot, path), tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        /// <summary>A CRT picture: a slightly bulging surface in the xy plane facing +z (texture upright seen from +z).</summary>
        /// <summary>The way a flat screen mesh faces, in its own axes (its first normal).</summary>
        static Vector3 ScreenFront(GameObject g)
        {
            var mf = g.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || mf.sharedMesh.normals.Length == 0) return Vector3.forward;
            var n = mf.sharedMesh.normals[0]; return Mathf.Abs(n.z) >= Mathf.Abs(n.x) ? new Vector3(0f, 0f, Mathf.Sign(n.z)) : new Vector3(Mathf.Sign(n.x), 0f, 0f);
        }
        static Mesh CrtMesh(float w, float h, float bulge, string name)
        {
            const int N = 10; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++)
                { float u = x / (float)N, q = y / (float)N, a = u * 2f - 1f, b = q * 2f - 1f; v.Add(new Vector3(a * w * 0.5f, b * h * 0.5f, bulge * (1f - a * a) * (1f - b * b))); uv.Add(new Vector2(1f - u, q)); }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { int a = y * (N + 1) + x, b = a + 1, c = a + N + 1, d = c + 1; t.AddRange(new[] { a, b, c, b, d, c }); }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); return SaveMesh(m, name);
        }

        // ------------------------------------------------------------------------------------ (6) Tunneler's terminals
        public enum ConsoleKind { Desk, Wall, Cabinet }
        static int _consoleN;
        /// <summary>One of Tunneler's terminals in his 1960s lair style. at = its foot on the floor (Wall: the floor below its mount, on the wall's
        /// face); yaw = the way its front faces. Built round the origin facing +z, then placed. Returns its ConsoleGlow (screen + lamp
        /// states).</summary>
        static Seven.ConsoleGlow BaseConsole(string name, ConsoleKind kind, Vector3 at, float yaw, int picture, Transform parent, Material body, Material trim, Material dark, Material glow)
        {
            int id = _consoleN++; var r = new System.Random(4600 + id); float R() => (float)r.NextDouble();
            var root = new GameObject(name).transform; root.SetParent(parent, false); root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var bv = new List<Vector3>(); var bt = new List<int>(); var tv = new List<Vector3>(); var tt = new List<int>(); var dv = new List<Vector3>(); var dt = new List<int>(); var gv = new List<Vector3>(); var gt = new List<int>();
            // a convex block from its side profile (z, y), extruded across x
            void Prism(List<Vector3> v, List<int> t, float x0, float x1, params Vector2[] p)
            {
                var mid = new Vector3((x0 + x1) * 0.5f, p.Average(q => q.y), p.Average(q => q.x));
                for (int i = 0; i < p.Length; i++) { var a = p[i]; var b = p[(i + 1) % p.Length]; FaceOut(v, t, mid, new Vector3(x0, a.y, a.x), new Vector3(x1, a.y, a.x), new Vector3(x1, b.y, b.x), new Vector3(x0, b.y, b.x)); }
                FaceOut(v, t, mid, p.Select(q => new Vector3(x0, q.y, q.x)).ToArray()); FaceOut(v, t, mid, p.Select(q => new Vector3(x1, q.y, q.x)).ToArray());
            }
            void Rivet(Vector3 p) => Ellipsoid(tv, tt, p, Vector3.one * 0.011f, 3, 6);
            void Cyl(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, float rad, int s = 12) { var d = (b - a).normalized; Sweep(v, t, new[] { a - d * 0.0005f, a, b, b + d * 0.0005f }, rad, false, s); FanCap(v, t, b, d, rad, s); }
            Vector3 scr; float scrW, scrH, tilt, hw;                                             // the screen's centre, size and tilt back
            Vector2 pa, pb;                                                                       // the control panel: its near edge and its far edge (z, y)
            if (kind == ConsoleKind.Desk)
            {
                hw = 0.62f; scrW = 0.62f; scrH = 0.44f; tilt = 12f;
                Cyl(bv, bt, new Vector3(0f, 0f, -0.02f), new Vector3(0f, 0.09f, -0.02f), 0.34f, 20); Cyl(bv, bt, new Vector3(0f, 0.09f, -0.02f), new Vector3(0f, 0.62f, -0.02f), 0.17f, 16);       // a bolted foot, a pedestal
                for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 0.29f; Ellipsoid(tv, tt, new Vector3(q.x, 0.1f, q.z - 0.02f), new Vector3(0.022f, 0.016f, 0.022f), 4, 6); }
                Prism(bv, bt, -hw, hw, new Vector2(0.42f, 0.72f), new Vector2(0.42f, 0.79f), new Vector2(0.02f, 0.95f), new Vector2(-0.36f, 0.98f), new Vector2(-0.36f, 0.66f), new Vector2(0.1f, 0.6f));
                Prism(bv, bt, -0.42f, 0.42f, new Vector2(0.06f, 0.94f), new Vector2(-0.06f, 1.5f), new Vector2(-0.14f, 1.54f), new Vector2(-0.4f, 1.42f), new Vector2(-0.36f, 0.94f));                // the CRT's housing
                pa = new Vector2(0.42f, 0.79f); pb = new Vector2(0.06f, 0.934f); scr = new Vector3(0f, 1.22f, 0.02f);
            }
            else if (kind == ConsoleKind.Wall)
            {
                hw = 0.46f; scrW = 0.56f; scrH = 0.4f; tilt = 6f;
                Prism(bv, bt, -hw - 0.06f, hw + 0.06f, new Vector2(0f, 0.92f), new Vector2(0.07f, 0.96f), new Vector2(0.07f, 2.02f), new Vector2(0f, 2.06f));                                          // the back plate on the wall
                Prism(bv, bt, -hw, hw, new Vector2(0.06f, 1.0f), new Vector2(0.34f, 1.02f), new Vector2(0.34f, 1.08f), new Vector2(0.16f, 1.28f), new Vector2(0.06f, 1.3f));                           // the sloped shelf
                Prism(bv, bt, -hw + 0.06f, hw - 0.06f, new Vector2(0.06f, 1.34f), new Vector2(0.2f, 1.36f), new Vector2(0.155f, 1.94f), new Vector2(0.06f, 1.96f));
                foreach (var x in new[] { -0.3f, 0.3f }) Sweep(dv, dt, new[] { new Vector3(x, 1.0f, 0.1f), new Vector3(x, 0.5f, 0.1f), new Vector3(x * 1.1f, 0.12f, 0.06f), new Vector3(x * 1.1f, 0f, 0.06f) }, 0.022f, false, 8);       // cables to the floor
                pa = new Vector2(0.34f, 1.08f); pb = new Vector2(0.165f, 1.275f); scr = new Vector3(0f, 1.66f, 0.178f);
                for (float y = 1.0f; y < 2.0f; y += 0.16f) foreach (var x in new[] { -hw - 0.035f, hw + 0.035f }) Rivet(new Vector3(x, y, 0.072f));
            }
            else
            {
                hw = 0.44f; scrW = 0.5f; scrH = 0.38f; tilt = 10f;
                Prism(bv, bt, -hw, hw, new Vector2(0.32f, 0f), new Vector2(0.32f, 0.1f), new Vector2(0.26f, 0.12f), new Vector2(0.26f, 0.86f), new Vector2(-0.3f, 0.86f), new Vector2(-0.3f, 0f));
                Prism(bv, bt, -hw, hw, new Vector2(0.4f, 0.84f), new Vector2(0.4f, 0.9f), new Vector2(0.12f, 1.06f), new Vector2(-0.3f, 1.06f), new Vector2(-0.3f, 0.84f));
                Prism(bv, bt, -hw, hw, new Vector2(0.11f, 1.05f), new Vector2(0.02f, 1.6f), new Vector2(0.1f, 1.64f), new Vector2(0.1f, 1.7f), new Vector2(-0.3f, 1.95f), new Vector2(-0.3f, 1.05f));
                pa = new Vector2(0.4f, 0.9f); pb = new Vector2(0.125f, 1.057f); scr = new Vector3(0f, 1.33f, 0.07f);
                for (int i = 0; i < 6; i++) MBox(dv, dt, new Vector3(0f, 0.24f + i * 0.09f, 0.262f), new Vector3(0.6f, 0.03f, 0.02f), 0f, 0f);        // louvres
                for (int i = 0; i < 2; i++) Cyl(dv, dt, new Vector3(-0.2f + i * 0.4f, 1.84f, -0.12f), new Vector3(-0.2f + i * 0.4f, 2.6f, -0.2f), 0.035f, 8);       // conduits up
                for (float y = 0.18f; y < 0.86f; y += 0.13f) foreach (var x in new[] { -hw + 0.03f, hw - 0.03f }) Rivet(new Vector3(x, y, 0.264f));
            }
            // the bezel: a rounded frame round the CRT
            var qt = Quaternion.Euler(-tilt, 0f, 0f);
            { var ring = new List<Vector3>(); for (int i = 0; i < 24; i++) { float a = i / 24f * Mathf.PI * 2f, cx = Mathf.Cos(a), cy = Mathf.Sin(a); float px = Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), 0.45f), py = Mathf.Sign(cy) * Mathf.Pow(Mathf.Abs(cy), 0.45f); ring.Add(scr + qt * new Vector3(px * (scrW * 0.5f + 0.02f), py * (scrH * 0.5f + 0.02f), 0.02f)); } Sweep(tv, tt, ring, 0.026f, true, 8); }
            // the panel's face: z / y along the slope (0 = near her), standing off along its normal
            var alongP = new Vector3(0f, pb.y - pa.y, pb.x - pa.x); var pn = Vector3.Cross(alongP, Vector3.right).normalized; if (pn.y < 0f) pn = -pn;
            Vector3 OnP(float x, float u, float outw) => new Vector3(x, pa.y, pa.x) + alongP * u + pn * outw;
            var pq = Quaternion.LookRotation(alongP.normalized, pn);
            void Key(List<Vector3> v, List<int> t, float x, float u, Vector3 size) { int b = v.Count; AddBox(v, t, Vector3.zero, size); for (int i = b; i < v.Count; i++) v[i] = OnP(x, u, size.y * 0.5f) + pq * v[i]; }
            for (int i = 0; i < 9; i++)                                                              // a row of toggle switches, some thrown
            {
                float x = -hw + 0.1f + i * 0.055f; var b = OnP(x, 0.78f, 0f); Cyl(tv, tt, b, b + pn * 0.008f, 0.014f, 8);
                Cyl(tv, tt, b, b + (pn + alongP.normalized * (R() > 0.5f ? 0.7f : -0.7f)).normalized * 0.042f, 0.005f, 6);
            }
            for (int row = 0; row < 2; row++) for (int i = 0; i < 8; i++) Key(i % 5 == row ? gv : dv, i % 5 == row ? gt : dt, -hw + 0.1f + i * 0.058f, 0.2f + row * 0.26f, new Vector3(0.042f, 0.018f, 0.03f));       // chunky keys
            for (int i = 0; i < 3; i++)                                                              // knurled knobs
            {
                var b = OnP(hw - 0.1f - i * 0.1f, 0.68f, 0f); Cyl(dv, dt, b, b + pn * 0.03f, 0.03f, 14); Cyl(tv, tt, b + pn * 0.03f, b + pn * 0.034f, 0.022f, 12);
                for (int q = 0; q < 12; q++) { var e = pq * (Quaternion.Euler(0f, q * 30f, 0f) * Vector3.forward); Sweep(tv, tt, new[] { b + e * 0.031f + pn * 0.004f, b + e * 0.031f + pn * 0.027f }, 0.003f, false, 4); }
            }
            for (int i = 0; i < 2; i++)                                                              // round dials with a needle
            {
                var b = OnP(hw - 0.12f - i * 0.15f, 0.25f, 0.004f); Sweep(tv, tt, Enumerable.Range(0, 20).Select(q => b + pq * (Quaternion.Euler(0f, q * 18f, 0f) * Vector3.forward) * 0.05f).ToList(), 0.007f, true, 6);
                FanCap(gv, gt, b, pn, 0.045f, 16); Sweep(dv, dt, new[] { b + pn * 0.004f, b + pn * 0.004f + pq * (Quaternion.Euler(0f, -60f + R() * 120f, 0f) * Vector3.forward) * 0.04f }, 0.003f, false, 4);
            }
            // the grab bar along the near edge, and worn corners
            var h0 = OnP(-hw + 0.08f, 0f, 0f) + new Vector3(0f, -0.02f, 0f); var h1 = OnP(hw - 0.08f, 0f, 0f) + new Vector3(0f, -0.02f, 0f); var hz = Vector3.forward * 0.055f;
            Sweep(tv, tt, new[] { h0, h0 + hz, h1 + hz, h1 }, 0.011f, false, 8);
            for (float x = -hw + 0.06f; x <= hw - 0.05f; x += 0.14f) Rivet(OnP(x, 0.95f, 0.002f));
            // cable runs into the floor, and the gooseneck lamp
            if (kind != ConsoleKind.Wall) foreach (var x in new[] { -0.22f, -0.14f, 0.2f }) Sweep(dv, dt, new[] { new Vector3(x, 0.62f, -0.26f), new Vector3(x - 0.03f, 0.3f, -0.36f), new Vector3(x - 0.05f, 0.03f, -0.33f), new Vector3(x - 0.15f, 0.015f, -0.2f) }, 0.018f, false, 6);
            var lampB = OnP(hw - 0.05f, 0.97f, 0f); var lampTop = lampB + new Vector3(0.02f, 0.4f, 0.1f);
            Sweep(tv, tt, new[] { lampB, lampB + new Vector3(0.03f, 0.2f, -0.01f), lampB + new Vector3(0.03f, 0.36f, 0.03f), lampTop }, 0.008f, false, 6);
            { int b = dv.Count; Append(dv, dt, Lathe(new[] { new Vector2(0.018f, 0.05f), new Vector2(0.03f, 0.03f), new Vector2(0.065f, 0f) }, 0f, 360f, 16, null, lampTop + Vector3.down * 0.035f)); }
            MeshObject(name + "_Body", SaveMesh(Finish(bv, bt), name + "_Body"), body, root);
            MeshObject(name + "_Trim", SaveMesh(SmoothFinish(tv, tt), name + "_Trim"), trim, root, false);
            MeshObject(name + "_Dark", SaveMesh(Finish(dv, dt), name + "_Dark"), dark, root, false);
            MeshObject(name + "_Lit", SaveMesh(Finish(gv, gt), name + "_Lit"), glow, root, false);
            var bulbV = new List<Vector3>(); var bulbT = new List<int>(); Ellipsoid(bulbV, bulbT, lampTop + Vector3.down * 0.02f, Vector3.one * 0.026f, 6, 10);
            var bulb = MeshObject(name + "_LampBulb", SaveMesh(SmoothFinish(bulbV, bulbT), name + "_Bulb"), Dissolve("Console_lamp", Color.white, 0.4f, false), root, false);
            foreach (Transform c in root) { c.localPosition = Vector3.zero; c.localRotation = Quaternion.identity; }
            var s = MeshObject(name + "_Screen", CrtMesh(scrW, scrH, 0.03f, name + "_Crt"), ScreenMat($"Console_screen_{picture}", ScreenPicture(picture), 0.5f), root, false).transform;
            s.localPosition = scr + qt * new Vector3(0f, 0f, 0.012f); s.localRotation = qt;
            var li = PointLight(name + "_ScreenLight", Vector3.zero, 2.2f, 0.5f, root); li.transform.localPosition = scr + new Vector3(0f, -0.05f, 0.5f);
            var cg = root.gameObject.AddComponent<Seven.ConsoleGlow>(); cg.Screen = s.GetComponent<Renderer>(); cg.Lamp = bulb.GetComponent<Renderer>(); cg.Light = li;
            return cg;
        }
        static void FanCap(List<Vector3> v, List<int> t, Vector3 c, Vector3 n, float r, int s)
        {
            var q = Quaternion.FromToRotation(Vector3.up, n);
            var p = Enumerable.Range(0, s).Select(i => c + q * Polar(r, i * 360f / s, 0f)).ToArray(); FaceOut(v, t, c - n, p);
        }
        /// <summary>The demolition device: a squat charge on magnetic feet, a strap, a lit ring and a timer window (facing +z).</summary>
        static GameObject DemolitionDevice(string name, Vector3 at, float yaw, Transform parent, Material body, Material trim, Material glow)
        {
            var root = new GameObject(name).transform; root.SetParent(parent, false); root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var v = new List<Vector3>(); var t = new List<int>(); var gv = new List<Vector3>(); var gt = new List<int>(); var dv = new List<Vector3>(); var dt = new List<int>();
            Sweep(v, t, new[] { new Vector3(0f, 0f, -0.07f), new Vector3(0f, 0f, 0.05f) }, 0.15f, false, 24); FanCap(v, t, new Vector3(0f, 0f, 0.05f), Vector3.forward, 0.15f, 24);
            Sweep(dv, dt, Enumerable.Range(0, 28).Select(i => { var p = Polar(0.158f, i * 360f / 28f, 0f); return new Vector3(p.x, p.z, -0.01f); }).ToList(), 0.016f, true, 6);
            for (int i = 0; i < 4; i++) { var p = Polar(0.15f, 45f + i * 90f, 0f); Ellipsoid(dv, dt, new Vector3(p.x, p.z, -0.06f), new Vector3(0.035f, 0.035f, 0.03f), 5, 8); }
            Sweep(gv, gt, Enumerable.Range(0, 28).Select(i => { var p = Polar(0.11f, i * 360f / 28f, 0f); return new Vector3(p.x, p.z, 0.056f); }).ToList(), 0.007f, true, 6);
            AddBox(gv, gt, new Vector3(0f, 0f, 0.055f), new Vector3(0.09f, 0.035f, 0.01f));
            foreach (var (mv, mt, mat, n) in new[] { (v, t, body, "Body"), (dv, dt, trim, "Strap"), (gv, gt, glow, "Lit") }) { var g = MeshObject(name + "_" + n, SaveMesh(Finish(mv, mt), name + "_" + n), mat, root, false); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; }
            return root.gameObject;
        }

        // ------------------------------------------------------------------------------------ (5) the screen bank and the room behind him
        /// <summary>The wall-mounted bank round a picture w x h centred at c on a wall; front = the way it faces (the wall is behind it).
        /// Returns the picture's renderer (off until he appears).</summary>
        static Renderer ScreenBank(string name, Vector3 c, Vector3 front, float w, float h, Material picture, Transform parent, Material frame, Material dark, Material glow, float ceilingY)
        {
            var root = new GameObject(name).transform; root.SetParent(parent, false); root.SetPositionAndRotation(c, Quaternion.LookRotation(front));
            var v = new List<Vector3>(); var t = new List<int>(); var dv = new List<Vector3>(); var dt = new List<int>();
            void B(List<Vector3> bv, List<int> bt, float x0, float y0, float z0, float x1, float y1, float z1) => AddBox(bv, bt, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0));
            float hw = w * 0.5f, hh = h * 0.5f, d = 0.26f;
            B(dv, dt, -hw - 0.1f, -hh - 0.1f, -d, hw + 0.1f, hh + 0.1f, -0.03f);                                                // the housing, back against the wall
            foreach (var s in new[] { -1f, 1f }) { B(v, t, s > 0 ? hw : -hw - 0.14f, -hh - 0.14f, -0.1f, s > 0 ? hw + 0.14f : -hw, hh + 0.14f, 0.05f); B(v, t, -hw - 0.14f, s > 0 ? hh : -hh - 0.14f, -0.1f, hw + 0.14f, s > 0 ? hh + 0.14f : -hh, 0.05f); }
            for (float x = -hw; x <= hw + 0.01f; x += 0.3f) foreach (var y in new[] { -hh - 0.07f, hh + 0.07f }) Ellipsoid(v, t, new Vector3(x, y, 0.052f), Vector3.one * 0.014f, 3, 6);
            foreach (var s in new[] { -1f, 1f })                                                                                // brackets, conduits up the wall, the side monitors
            {
                float x = s * (hw + 0.1f); Sweep(v, t, new[] { new Vector3(x, hh + 0.1f, -0.12f), new Vector3(x, ceilingY - c.y, -0.12f) }, 0.035f, false, 8);
                float mx = s * (hw + 0.5f); B(dv, dt, mx - 0.28f, -0.28f, -d, mx + 0.28f, 0.28f, 0f); B(v, t, mx - 0.31f, 0.2f, -0.05f, mx + 0.31f, 0.28f, 0.04f);
                var sm = MeshObject($"{name}_Side{(s > 0 ? "R" : "L")}", CrtMesh(0.46f, 0.38f, 0.015f, $"{name}_Side{(s > 0 ? "R" : "L")}"), ScreenMat($"Console_screen_{(s > 0 ? 1 : 2)}", ScreenPicture(s > 0 ? 1 : 2), 0.5f), root, false).transform;
                sm.localPosition = new Vector3(mx, -0.03f, 0.005f); sm.localRotation = Quaternion.identity;
                for (int i = 0; i < 3; i++) Sweep(dv, dt, new[] { new Vector3(mx - 0.1f + i * 0.1f, -0.28f, -0.15f), new Vector3(s * (hw - 0.1f) - 0.1f + i * 0.05f, -hh - 0.16f, -0.15f) }, 0.012f, false, 5);
            }
            foreach (var (bv, bt, mat, n) in new[] { (v, t, frame, "Frame"), (dv, dt, dark, "Housing") }) { var g = MeshObject($"{name}_{n}", SaveMesh(Finish(bv, bt), $"{name}_{n}"), mat, root, false); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; }
            var pic = MeshObject("TunnelerScreen", CrtMesh(w, h, 0.03f, name + "_Picture"), picture, root, false); pic.transform.localPosition = new Vector3(0f, 0f, -0.01f); pic.transform.localRotation = Quaternion.identity;
            var ms = pic.AddComponent<Seven.MountedScreen>(); ms.What = name;
            var rd = pic.GetComponent<Renderer>(); rd.enabled = false;
            return rd;
        }

        /// <summary>QF45 (5): Tunneler's command centre (after Kyle's kyle_command_center.jpg: a dark curved room, a run of bright recessed
        /// bays, high-backed chairs in silhouette before lit consoles, a tall screen at one side) behind him in his "studio". It stands
        /// z 1.6-9 m behind him and is lit low like him. hangs = the camera is rolled over and the room with it: he is upside
        /// down, the room upright. Returns nothing; the Scree worker crosses the back of the room while the camera runs.</summary>
        static void TunnelerCommandCentre(Transform studio, Camera cam, bool hangs, string tag)
        {
            var room = new GameObject("CommandCentre").transform; room.SetParent(studio, false);
            room.localPosition = Vector3.zero; room.localRotation = Quaternion.identity;
            Material wall = Dissolve("Studio_wall", Gray(0.16f), 0.35f, false), metal = Dissolve("Studio_metal", Gray(0.3f), 0.55f, false, 0.4f), black = Dissolve("Studio_black", Gray(0.05f), 0.3f, false), lit = Dissolve("Studio_lit", Color.white, 0.4f, false);
            lit.EnableKeyword("_EMISSION"); lit.SetColor("_EmissionColor", Color.white * 0.85f); EditorUtility.SetDirty(lit);
            foreach (var x in new[] { wall, metal, black }) { x.SetFloat("_Cull", 0f); EditorUtility.SetDirty(x); }
            var wv = new List<Vector3>(); var wt = new List<int>(); var mv = new List<Vector3>(); var mt = new List<int>(); var bv = new List<Vector3>(); var bt = new List<int>(); var lv = new List<Vector3>(); var lt = new List<int>();
            Vector3 P(float a, float y, float r) => new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * r, y, Mathf.Cos(a * Mathf.Deg2Rad) * r - 0.8f);       // the curved wall (its centre near him)
            const float Rw = 8.2f;
            for (int i = 0; i < 18; i++)
            {
                float a0 = -54f + i * 6f, a1 = a0 + 6f; bool bay = i % 4 == 1 || i % 4 == 2;
                Quad(wv, wt, P(a0, 2.75f, Rw), P(a1, 2.75f, Rw), P(a1, 5.2f, Rw - 0.8f), P(a0, 5.2f, Rw - 0.8f)); Quad(wv, wt, P(a0, -0.5f, Rw), P(a1, -0.5f, Rw), P(a1, 0.95f, Rw), P(a0, 0.95f, Rw));
                if (!bay) Quad(wv, wt, P(a0, 0.95f, Rw), P(a1, 0.95f, Rw), P(a1, 2.75f, Rw), P(a0, 2.75f, Rw));
                else { Quad(lv, lt, P(a0, 1.0f, Rw + 0.9f), P(a1, 1.0f, Rw + 0.9f), P(a1, 2.2f, Rw + 0.9f), P(a0, 2.2f, Rw + 0.9f)); Quad(wv, wt, P(a0, 2.2f, Rw + 0.92f), P(a1, 2.2f, Rw + 0.92f), P(a1, 2.75f, Rw), P(a0, 2.75f, Rw)); }
                Sweep(mv, mt, new[] { P(a0, 2.75f, Rw - 0.05f), P(a1, 2.75f, Rw - 0.05f) }, 0.07f, false, 6); Sweep(mv, mt, new[] { P(a0, 0.95f, Rw - 0.05f), P(a1, 0.95f, Rw - 0.05f) }, 0.07f, false, 6);
                if (i % 3 == 0) Sweep(lv, lt, new[] { P(a0 + 1f, 3.2f, Rw - 0.45f), P(a1 - 1f, 3.2f, Rw - 0.45f) }, 0.025f, false, 5);
            }
            Quad(wv, wt, new Vector3(-8f, -0.02f, -1f), new Vector3(8f, -0.02f, -1f), new Vector3(8f, -0.02f, 9f), new Vector3(-8f, -0.02f, 9f));
            // machinery in the bays: drill strings and valve wheels in silhouette against the light
            for (int i = 0; i < 5; i++) { float a = -42f + i * 24f + 3f; var f = P(a, 1.0f, Rw + 0.4f); Sweep(bv, bt, new[] { f, f + Vector3.up * 1.2f }, 0.09f, false, 8); Sweep(bv, bt, new[] { f + Vector3.up * 0.55f + Vector3.left * 0.4f, f + Vector3.up * 0.55f + Vector3.right * 0.4f }, 0.05f, false, 6); for (int k = 0; k < 3; k++) Sweep(bv, bt, new[] { f + Vector3.up * (0.2f + k * 0.35f), f + Vector3.up * (0.27f + k * 0.35f) }, 0.17f, false, 8); }
            // the run of consoles with their chairs
            for (int i = 0; i < 5; i++)
            {
                float a = -44f + i * 22f; var f = P(a, 0f, 5.6f); float yaw = a;
                MBox(mv, mt, f + Vector3.up * 0.45f, new Vector3(1.5f, 0.9f, 0.7f), yaw, 0.12f);
                var q = Quaternion.Euler(0f, yaw, 0f); var top = f + Vector3.up * 1.18f;
                Quad(bv, bt, top + q * new Vector3(-0.5f, -0.32f, 0.02f), top + q * new Vector3(0.5f, -0.32f, 0.02f), top + q * new Vector3(0.5f, 0.32f, 0.06f), top + q * new Vector3(-0.5f, 0.32f, 0.06f));
                if (i != 2)
                {
                    var c = f - q * Vector3.forward * 1.0f; Sweep(bv, bt, new[] { c, c + Vector3.up * 0.45f }, 0.06f, false, 8);
                    Ellipsoid(bv, bt, c + Vector3.up * 0.5f, new Vector3(0.36f, 0.1f, 0.34f), 6, 12); Ellipsoid(bv, bt, c + Vector3.up * 1.05f - q * Vector3.forward * 0.26f, new Vector3(0.3f, 0.6f, 0.08f), 8, 12);
                }
            }
            for (int k = 0; k < 5; k++) Sweep(mv, mt, new[] { new Vector3(-6f, 4.1f + k * 0.16f, 5.8f), new Vector3(0f, 4.25f + k * 0.16f, 7.0f), new Vector3(6f, 4.1f + k * 0.16f, 5.8f) }, 0.05f, false, 6);       // pipes overhead
            GameObject Part(string n, List<Vector3> v, List<int> t, Material mat) { var g = MeshObject(tag + n, SaveMesh(Finish(v, t), tag + n), mat, room, false); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; return g; }
            Part("StudioWall", wv, wt, wall); Part("StudioMetal", mv, mt, metal); Part("StudioDark", bv, bt, black); Part("StudioLit", lv, lt, lit);
            // the lit monitors on the consoles and the tall schematic at his side
            for (int i = 0; i < 5; i++)
            {
                float a = -44f + i * 22f; var f = P(a, 1.18f, 5.6f); var q = Quaternion.Euler(0f, a + 180f, 0f);
                var g = MeshObject($"{tag}Studio_Monitor{i}", CrtMesh(0.9f, 0.58f, 0.02f, $"{tag}StudioMon{i}"), ScreenMat($"Studio_screen_{i % 4}", ScreenPicture(i % 4), 0.9f), room, false).transform;
                g.localPosition = f + q * new Vector3(0f, 0f, 0.04f); g.localRotation = q;
            }
            { var q = Quaternion.Euler(0f, 148f, 0f); var g = MeshObject($"{tag}Studio_Schematic", CrtMesh(2.5f, 1.8f, 0f, $"{tag}StudioSchem"), ScreenMat("Studio_screen_0", ScreenPicture(0), 0.9f), room, false).transform; g.localPosition = new Vector3(-2.35f, 2.05f, 3.6f); g.localRotation = q; }
            { var q = Quaternion.Euler(0f, 212f, 0f); var g = MeshObject($"{tag}Studio_Map", CrtMesh(1.9f, 1.4f, 0f, $"{tag}StudioMap"), ScreenMat("Studio_screen_3", ScreenPicture(3), 0.9f), room, false).transform; g.localPosition = new Vector3(2.5f, 1.8f, 3.9f); g.localRotation = q; }
            // haze between the layers of the room
            foreach (var z in new[] { 2.6f, 4.8f })
            {
                var hv = new List<Vector3>(); var ht = new List<int>(); Quad(hv, ht, new Vector3(-7f, -1f, z), new Vector3(7f, -1f, z), new Vector3(7f, 5f, z), new Vector3(-7f, 5f, z));
                var hm = Finish(hv, ht); hm.colors = hm.vertices.Select(p => new Color(1f, 1f, 1f, p.y < 0f ? 0.9f : 0.35f)).ToArray();
                var g = MeshObject($"{tag}StudioHaze{z:0}", SaveMesh(hm, $"{tag}StudioHaze{z:0}"), AdditiveMat("Studio_haze", 0.05f), room, false); g.transform.localPosition = Vector3.zero;
            }
            var l1 = PointLight(tag + "StudioRoomLight", Vector3.zero, 9f, 1.6f, room); l1.transform.localPosition = new Vector3(0f, 0.5f, 5.2f);
            var l2 = PointLight(tag + "StudioBayLight", Vector3.zero, 8f, 1.8f, room); l2.transform.localPosition = new Vector3(0f, 2.0f, 7.6f);
            // a Scree worker crossing behind him
            var ctl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AnimDir + "/Scree.controller"); var smat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Scree_shell.mat");
            if (File.Exists(Path.Combine(ProjectRoot, ScreeFbx)) && ctl != null)
            {
                var w = Spawn(ScreeFbx, tag + "StudioScree", Vector3.zero, Vector3.right, ctl); w.GetComponent<Animator>().applyRootMotion = false;
                if (smat != null) foreach (var r in w.GetComponentsInChildren<Renderer>()) r.sharedMaterial = smat;
                w.transform.SetParent(room, false); w.transform.localPosition = new Vector3(-4.6f, 0f, 4.3f); w.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                var sw = w.AddComponent<Seven.StudioWorker>(); sw.Cam = cam;
            }
            // dark-adapted: nothing here lights anything else, and the camera sees the whole depth of the room
            cam.farClipPlane = 24f; cam.backgroundColor = Gray(0.02f);
            if (hangs)
            {
                var pivot = studio.position + Vector3.up * 1.55f;
                room.RotateAround(pivot, Vector3.forward, 180f);
                cam.transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, 180f);
            }
        }

        // ------------------------------------------------------------------------------------ (12) the climb to the archive diverter
        /// <summary>The west wall's service block: landing 1 with its rungs, the tall part with the pipe and the carrier's guides, landing 2,
        /// the gap, the terrace with the diverter - in riveted plate like the rest of the works. Returns the panel carrier.</summary>
        static Transform DiverterClimb(Transform w, AsMats m)
        {
            float fx = Seven.AsteroidLayout.DivFace, y1 = Seven.AsteroidLayout.DivY1, y2 = Seven.AsteroidLayout.DivY2, tx = Seven.AsteroidLayout.DivTerraceX, tz = Seven.AsteroidLayout.DivTerraceZ, cz = Seven.AsteroidLayout.DivCarrierZ;
            var k = new AK();
            void Slab(Material mat, float x0, float y0, float z0, float x1, float yy1, float z1) { var (v, t) = k.Of(mat); AddBox(v, t, new Vector3((x0 + x1) / 2f, (y0 + yy1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, yy1 - y0, z1 - z0)); }
            // the block's parts (flat faces: she climbs them), each face dressed with seams and rivets a few millimetres proud
            Slab(m.metalDark, -412.3f, 0f, 5.2f, fx, y1, 9.8f); Slab(m.metalDark, -412.3f, 0f, 9.8f, fx, y1 - 0.14f, 16.6f); Slab(m.metalDark, -412.3f, y1 - 0.14f, 9.8f, fx - 0.4f, 8.6f, 16.6f); Slab(m.metalDark, -412.3f, 0f, 16.6f, fx, y1, 19.4f);
            Slab(m.metalDark, -412.3f, 0f, tz, tx, y2, 30.5f); Slab(m.metalDark, -412.3f, 0f, 19.4f, -411.95f, y2, tz);
            var (sv, st) = k.Of(m.metal);
            for (float z = 5.2f; z < 19.5f; z += 1.6f) AddBox(sv, st, new Vector3(fx + 0.004f, y1 * 0.5f - 0.1f, z), new Vector3(0.008f, y1 - 0.5f, 0.05f));
            for (float x = -411.6f; x < tx; x += 1.7f) AddBox(sv, st, new Vector3(x, y2 * 0.5f, tz - 0.004f), new Vector3(0.05f, y2 - 0.6f, 0.008f));
            for (float z = tz + 0.8f; z < 30f; z += 1.8f) AddBox(sv, st, new Vector3(tx + 0.004f, y2 * 0.5f, z), new Vector3(0.008f, y2 - 0.6f, 0.05f));
            var (rv, rt) = k.Of(m.steel);
            for (float z = 5.5f; z < 19.4f; z += 0.8f) for (float y = 0.6f; y < y1 - 0.4f; y += 1.2f) Ellipsoid(rv, rt, new Vector3(fx + 0.004f, y, z), new Vector3(0.012f, 0.028f, 0.028f), 3, 6);
            // the rungs up to landing 1, and the pipe she hangs from along the tall part
            for (float y = 0.55f; y < y1 - 0.25f; y += 0.42f) Sweep(rv, rt, new[] { new Vector3(fx - 0.02f, y, 6.5f), new Vector3(fx + 0.03f, y, 6.5f), new Vector3(fx + 0.03f, y, 7.3f), new Vector3(fx - 0.02f, y, 7.3f) }, 0.018f, false, 8);
            Sweep(rv, rt, new[] { new Vector3(fx - 0.07f, y1 - 0.075f, 5.2f), new Vector3(fx - 0.07f, y1 - 0.075f, 19.4f) }, 0.075f, false, 12);
            for (float z = 9.9f; z < 16.7f; z += 1.1f) Sweep(rv, rt, new[] { new Vector3(fx - 0.07f, y1 - 0.16f, z), new Vector3(fx - 0.4f, y1 - 0.5f, z) }, 0.03f, false, 6);
            // the carrier's guides: two rails down past the pipe, standing off the wall, with stops
            foreach (var dz in new[] { -0.62f, 0.62f }) { Sweep(rv, rt, new[] { new Vector3(fx + 1.05f, 0.4f, cz + dz), new Vector3(fx + 1.05f, 9.2f, cz + dz) }, 0.05f, false, 8); foreach (var y in new[] { 0.8f, 8.8f }) Sweep(rv, rt, new[] { new Vector3(fx - 0.3f, y, cz + dz), new Vector3(fx + 1.05f, y, cz + dz) }, 0.04f, false, 6); }
            // the floor in front of the terrace: the panel lift's pit frame and the storage loop's end (why the floor is no way up)
            for (int i = 0; i < 3; i++) { MBox(sv, st, new Vector3(-405.2f, 0.25f, 21.9f + i * 2.4f), new Vector3(1.3f, 0.5f, 1.9f), 0f, 0.05f); var (pv, pt) = k.Of(m.stone); MBox(pv, pt, new Vector3(-405.2f, 1.35f, 21.9f + i * 2.4f), new Vector3(0.22f, 1.7f, 1.3f), 0f, 0f); }
            // a rail along the terrace's open north part only (the edges she uses stay open)
            // the lit strips under every lip she can use
            var (gv, gt) = k.Of(m.glowSoft);
            AddBox(gv, gt, new Vector3(fx + 0.012f, y1 - 0.2f, 6.9f), new Vector3(0.02f, 0.035f, 2.4f)); AddBox(gv, gt, new Vector3(fx + 0.012f, y1 - 0.2f, 13.2f), new Vector3(0.02f, 0.03f, 6.4f)); AddBox(gv, gt, new Vector3(fx + 0.012f, y1 - 0.2f, 18f), new Vector3(0.02f, 0.035f, 2.4f));
            AddBox(gv, gt, new Vector3(-409.5f, y2 - 0.12f, tz - 0.012f), new Vector3(4.4f, 0.035f, 0.02f)); AddBox(gv, gt, new Vector3(tx + 0.012f, y2 - 0.12f, 26f), new Vector3(0.02f, 0.035f, 6.6f));
            foreach (var y in new[] { 1.0f, 2.2f, 3.4f }) AddBox(gv, gt, new Vector3(fx + 0.052f, y, 6.9f), new Vector3(0.01f, 0.02f, 0.5f));
            foreach (var g in k.Save("DiverterClimb", w)) { var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; }
            AstLamp("DiverterClimbLamp1", new Vector3(-408.4f, 6.4f, 9f), 12f, 1.1f, m.glow, m.metalDark, w, 0.14f); AstLamp("DiverterClimbLamp2", new Vector3(-408.6f, 9.4f, 19.6f), 14f, 1.2f, m.glow, m.metalDark, w, 0.14f);
            // the panel carrier: a frame with an archive panel in its grip
            var c = new GameObject("DiverterCarrier").transform; c.SetParent(w, false); c.position = new Vector3(fx + 0.62f, 7.4f, cz);
            var ck = new AK(); { var (v, t) = ck.Of(m.metal); foreach (var dz in new[] { -0.5f, 0.5f }) Sweep(v, t, new[] { new Vector3(0.1f, -1.2f, dz), new Vector3(0.1f, 1.2f, dz), new Vector3(0.43f, 1.2f, dz) }, 0.06f, false, 8); foreach (var y in new[] { -1.2f, 1.2f }) Sweep(v, t, new[] { new Vector3(0.1f, y, -0.5f), new Vector3(0.1f, y, 0.5f) }, 0.06f, false, 8);
              var (pv, pt) = ck.Of(m.stone); MBox(pv, pt, Vector3.zero, new Vector3(0.18f, 2.0f, 0.86f), 0f, 0f); var (lv, lt) = ck.Of(m.glowSoft); AddBox(lv, lt, new Vector3(0.1f, -1.28f, 0f), new Vector3(0.05f, 0.05f, 0.9f)); }
            foreach (var g in ck.Save("DiverterCarrier", c, false, false)) g.transform.localPosition = Vector3.zero;
            return c;
        }

        // ------------------------------------------------------------------------------------ the build checks
        /// <summary>QF45 (3): Europa is built without Lump() (the blob generator), and every other builder that still calls it is listed by
        /// name with how often - rocks lying on the ground, blossoms, the Grand Circuit's boulders (the prop kinds QF40 8 approved).</summary>
        static void BlobCheck()
        {
            var dir = Path.Combine(Application.dataPath, "Scripts", "Editor"); var l = new List<string>(); bool bad = false;
            foreach (var f in Directory.GetFiles(dir, "FightDemoBuilder*.cs"))
            {
                int n = File.ReadAllLines(f).Count(x => x.Contains("Lump(") && !x.Contains("static void Lump") && !x.TrimStart().StartsWith("//") && !x.Contains("Lump()"));
                if (n == 0) continue;
                l.Add($"{Path.GetFileNameWithoutExtension(f).Replace("FightDemoBuilder", "")} {n}"); if (f.Contains("Europa")) bad = true;
            }
            var line = $"BLOB PROPS (QF45 3): Lump() callers: {string.Join(", ", l)}; Europa {(bad ? "STILL USES IT - FAIL" : "0 - OK")}";
            Log(line); if (bad) BuildFailures.Add(line);
        }
        /// <summary>QF45 (9 / 11 / 15): every chapter with a rune checks it at its exit; no interaction requires the bike for telekinesis.</summary>
        static void QF45SourceChecks()
        {
            BlobCheck();
            var rt = Path.Combine(Application.dataPath, "Scripts", "Runtime"); var miss = new List<string>();
            string All(string prefix) => string.Join("\n", Directory.GetFiles(rt, prefix + "*.cs").Select(File.ReadAllText));
            foreach (var (files, name) in new[] { ("VenusDirector", "Venus"), ("EuropaDirector", "Europa"), ("MarsDirector", "Mars"), ("AsteroidDirector", "the asteroid"), ("BiavehDirector", "the mothership"), ("CattalusDirector", "Cattalus") })
            { var s = All(files); if (!s.Contains("RuneTake.Exit(")) miss.Add(name + " (no RuneTake.Exit)"); if (!s.Contains("RuneTake.Take(") && !s.Contains("RuneTake.Note(")) miss.Add(name + " (no lift)"); }
            var l1 = $"RUNE COLLECTED (QF45 9/15) build: {(miss.Count == 0 ? "every chapter lifts its rune and checks it before the way home" : "MISSING: " + string.Join(", ", miss) + " - FAIL")}";
            Log(l1); if (miss.Count > 0) BuildFailures.Add(l1);
            var tk = new List<string>();
            foreach (var f in Directory.GetFiles(rt, "*.cs"))
            {
                var lines = File.ReadAllLines(f);
                for (int i = 0; i < lines.Length; i++) if (lines[i].Contains("Telekinesis(") && lines[i].Contains("bikeOnly: true")) tk.Add($"{Path.GetFileName(f)}:{i + 1}");
            }
            var l2 = $"TK ON FOOT (QF45 11) build: telekinesis interactions that require the bike: {tk.Count}{(tk.Count > 0 ? " - FAIL: " + string.Join(", ", tk) : " - OK")}";
            Log(l2); if (tk.Count > 0) BuildFailures.Add(l2);
        }
    }
}
