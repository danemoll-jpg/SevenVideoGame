using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using E = Seven.EuropaLayout;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF69 (9 + 10), Europa:
    ///  - <see cref="EuropaDockWall"/>: the dock's outer wall his drill rig bores through - one surface of blue-grey ice over rock with
    ///    frost (<see cref="Seven.EuropaBore.Faces"/>, the same function the game re-cuts round the rig), held in the base's riveted steel
    ///    frame. Replaces QF40's <c>Strata</c> courses (they read as brick) and QF65's fixed 2.9 m bore.
    ///  - <see cref="EuropaBaseExterior"/>: the base seen from outside (the core stack, two habitat blocks, two masts anchoring it to
    ///    the ice ceiling) and the blast's pieces (the flash, the secondary flashes, the shockwave ring, the ceiling cracks).
    /// </summary>
    public static partial class FightDemoBuilder
    {
        static Seven.EuropaBore _qf69DockBore;

        static Seven.EuropaBore EuropaDockWall(Transform parent, EuMats m)
        {
            var dk = E.TunnelerDock; float wallZ = dk.z + E.TunnelerIceZ;
            var root = new GameObject("DockOuterWall").transform; root.SetParent(parent, false); root.position = new Vector3(dk.x, dk.y, wallZ); root.rotation = Quaternion.identity;
            var b = root.gameObject.AddComponent<Seven.EuropaBore>();
            b.X0 = -5.6f; b.X1 = 9.6f; b.Y0 = -0.6f; b.Y1 = 7.4f; b.Centre = new Vector2(0f, 1.9f); b.Seed = 69;
            var faces = Seven.EuropaBore.Faces(b.X0, b.X1, b.Y0, b.Y1, b.Centre, 0f, b.Seed);
            string[] names = { "WallIce", "WallRock", "WallFrost" }; Material[] mats = { m.iceDark, m.rock, m.ice };
            var mfs = new MeshFilter[3];
            for (int i = 0; i < 3; i++) { var g = MeshObject(names[i], SaveMesh(faces[i], "Europa_DockWall_" + names[i]), mats[i], root, false); mfs[i] = g.GetComponent<MeshFilter>(); }
            b.Ice = mfs[0]; b.Rock = mfs[1]; b.Frost = mfs[2];
            var tube = Dissolve("Europa_bore_tube", Gray(0.09f), 0.1f, false); tube.SetFloat("_Cull", 0f);
            b.TubeMat = tube; b.DarkMat = Dissolve("Europa_bore_dark", Gray(0.01f), 0.1f, false); b.FrostMat = m.ice;
            // the base's riveted steel frame round the wall (posts, lintel, corner brackets, rows of rivets) - nothing across the bore's way
            var fv = new List<Vector3>(); var ft = new List<int>();
            float zf = -0.35f;
            foreach (var x in new[] { b.X0 + 0.05f, b.X1 - 0.05f })
            {
                AddBox(fv, ft, new Vector3(x, (b.Y0 + b.Y1) * 0.5f, zf), new Vector3(0.7f, b.Y1 - b.Y0, 0.5f));
                AddBox(fv, ft, new Vector3(x, (b.Y0 + b.Y1) * 0.5f, zf - 0.3f), new Vector3(0.36f, b.Y1 - b.Y0, 0.12f));   // the flange
                for (float y = 0.3f; y < b.Y1 - 0.5f; y += 0.45f) foreach (var dx in new[] { -0.24f, 0.24f }) AddBox(fv, ft, new Vector3(x + dx, y, zf - 0.27f), new Vector3(0.09f, 0.09f, 0.06f));
            }
            AddBox(fv, ft, new Vector3((b.X0 + b.X1) * 0.5f, b.Y1 - 0.3f, zf), new Vector3(b.X1 - b.X0 + 0.7f, 0.6f, 0.5f));
            AddBox(fv, ft, new Vector3((b.X0 + b.X1) * 0.5f, b.Y1 - 0.3f, zf - 0.3f), new Vector3(b.X1 - b.X0 + 0.7f, 0.3f, 0.12f));
            for (float x = b.X0 + 0.6f; x < b.X1 - 0.5f; x += 0.45f) AddBox(fv, ft, new Vector3(x, b.Y1 - 0.3f, zf - 0.39f), new Vector3(0.09f, 0.09f, 0.06f));
            foreach (var (x, s) in new[] { (b.X0 + 0.4f, 1f), (b.X1 - 0.4f, -1f) })                     // the corner brackets under the lintel
                for (int k = 0; k < 5; k++) AddBox(fv, ft, new Vector3(x + s * (0.25f + k * 0.22f), b.Y1 - 0.75f - k * 0.22f, zf), new Vector3(0.3f, 0.3f, 0.4f));
            MeshObject("DockWallFrame", SaveMesh(Finish(fv, ft), "Europa_DockWallFrame"), m.metal, root);
            _qf69DockBore = b;
            Debug.Log($"[Seven] DOCK WALL (QF69 9): the dock's outer wall = ice over rock with frost ({faces[0].vertexCount / 3} + {faces[1].vertexCount / 3} + {faces[2].vertexCount / 3} triangles), in a riveted steel frame, {b.X1 - b.X0:0.0} x {b.Y1 - b.Y0:0.0} m at z {wallZ:0.0}; the bore is cut round the rig at runtime (no Strata courses, no fixed ring)");
            return b;
        }

        static Mesh HaloDisc(float r, int seg, float alphaPow)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int k = 0; k < seg; k++) { var a0 = Polar(r, k * 360f / seg, 0f); var a1 = Polar(r, (k + 1) * 360f / seg, 0f); Quad(v, t, Vector3.zero, new Vector3(a1.x, a1.z, 0f), new Vector3(a0.x, a0.z, 0f), Vector3.zero); }
            var mesh = Finish(v, t); mesh.colors = mesh.vertices.Select(p => new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - p.magnitude / r), alphaPow))).ToArray();
            return mesh;
        }

        static Seven.EuropaBaseBlast EuropaBaseExterior(EuMats m)
        {
            var root = new GameObject("EuropaBaseExterior").transform;
            var bb = root.gameObject.AddComponent<Seven.EuropaBaseBlast>();
            var core = E.BlastCore; float roof = E.BaseY + 4.0f;               // on the base's roof slab
            var pieces = new List<Transform>(); var lights = new List<Renderer>();
            var coreT = new GameObject("BaseCore").transform; coreT.SetParent(root, false); coreT.position = core; bb.Core = coreT;
            // the core stack: a stepped tower of drums on the roof, lit bands round it
            {
                var g = new GameObject("BaseExt_CoreStack").transform; g.SetParent(root, false); g.position = new Vector3(core.x, roof, core.z);
                var prof = new[] { new Vector2(0f, 0f), new Vector2(8f, 0f), new Vector2(8f, 9f), new Vector2(6.5f, 10f), new Vector2(6.5f, 22f), new Vector2(5f, 23f), new Vector2(5f, 36f), new Vector2(3.2f, 37f), new Vector2(3.2f, 46f), new Vector2(1.2f, 49f), new Vector2(0f, 49f) };
                MeshObject("Stack", SaveMesh(Lathe(prof, 0f, 360f, 32), "Europa_BaseExt_Stack"), m.metalDark, g);
                foreach (var (y, r) in new[] { (9.5f, 8.1f), (22.5f, 6.6f), (36.5f, 5.1f) })
                {
                    var band = MeshObject($"Band{y:0}", SaveMesh(Lathe(new[] { new Vector2(r, y - 0.35f), new Vector2(r + 0.15f, y), new Vector2(r, y + 0.35f) }, 0f, 360f, 32), $"Europa_BaseExt_Band{y:0}"), m.glow, g, false);
                    lights.Add(band.GetComponent<Renderer>());
                }
                pieces.Add(g);
            }
            // two habitat blocks either side (long, ribbed), and two lattice masts up to the ice ceiling
            foreach (var (z, x0, x1, n) in new[] { (492f, -222f, -176f, "A"), (456f, -222f, -198f, "B") })
            {
                var g = new GameObject("BaseExt_Habitat" + n).transform; g.SetParent(root, false); g.position = new Vector3((x0 + x1) * 0.5f, roof, z);
                var v = new List<Vector3>(); var t = new List<int>(); float L = x1 - x0;
                AddBox(v, t, new Vector3(0f, 3.5f, 0f), new Vector3(L, 7f, 9f));
                AddBox(v, t, new Vector3(-L * 0.15f, 8.5f, 0f), new Vector3(L * 0.5f, 3f, 6f));
                for (float x = -L * 0.5f + 2f; x < L * 0.5f - 1f; x += 4f) AddBox(v, t, new Vector3(x, 3.6f, 0f), new Vector3(0.6f, 7.4f, 9.6f));   // ribs
                MeshObject("Block", SaveMesh(Finish(v, t), "Europa_BaseExt_Habitat" + n), m.metalDark, g);
                var wv = new List<Vector3>(); var wt = new List<int>();
                for (float x = -L * 0.5f + 3f; x < L * 0.5f - 2f; x += 4f) foreach (var side in new[] { -1f, 1f }) AddBox(wv, wt, new Vector3(x, 4.5f, side * 4.55f), new Vector3(1.6f, 0.5f, 0.12f));
                lights.Add(MeshObject("Windows", SaveMesh(Finish(wv, wt), "Europa_BaseExt_Windows" + n), m.glow, g, false).GetComponent<Renderer>());
                pieces.Add(g);
            }
            float ceilY = -24f;
            foreach (var (x, z, n) in new[] { (-214f, 452f, "A"), (-168f, 466f, "B") })
            {
                var g = new GameObject("BaseExt_Mast" + n).transform; g.SetParent(root, false); g.position = new Vector3(x, roof, z);
                var v = new List<Vector3>(); var t = new List<int>(); float H = ceilY - roof + 1f;
                for (int k = 0; k < 3; k++) { var o = Polar(1.4f, k * 120f, 0f); Sweep(v, t, new[] { o, o + Vector3.up * H }, 0.28f, false, 6); }
                for (float y = 2f; y < H - 1f; y += 4f) for (int k = 0; k < 3; k++) { var a = Polar(1.4f, k * 120f, y); var c = Polar(1.4f, (k + 1) * 120f, y + 4f); Sweep(v, t, new[] { a, c }, 0.12f, false, 5); }
                MeshObject("Lattice", SaveMesh(Finish(v, t), "Europa_BaseExt_Mast" + n), m.metalDark, g);
                pieces.Add(g);
            }
            bb.Pieces = pieces.ToArray(); bb.CoreLights = lights.ToArray();
            // the flash, the secondary flashes
            {
                var f = new GameObject("BlastFlash").transform; f.SetParent(root, false); f.position = core;
                MeshObject("Halo", SaveMesh(HaloDisc(1f, 40, 1.6f), "Europa_BaseFlashHalo"), AdditiveMat("Europa_base_flash", 2.2f), f, false);
                bb.Flash = f;
                var fl = new GameObject("BlastFlashLight").AddComponent<Light>(); fl.transform.SetParent(root, false); fl.transform.position = core + Vector3.up * 10f;
                fl.type = LightType.Point; fl.range = 420f; fl.intensity = 0f; fl.color = Color.white; fl.shadows = LightShadows.None; bb.FlashLight = fl;
                var bursts = new List<Transform>(); var bm = AdditiveMat("Europa_base_burst", 1.6f); var bmesh = SaveMesh(HaloDisc(1f, 28, 1.3f), "Europa_BaseBurstHalo");
                for (int i = 0; i < 4; i++) { var b = new GameObject("Burst" + i).transform; b.SetParent(root, false); MeshObject("Halo", bmesh, bm, b, false); bursts.Add(b); }
                bb.Bursts = bursts.ToArray();
            }
            // the shockwave ring: a flat ring of churned water and light (0.86..1 of its radius) + a band of light round its edge; scale = (r, height, r)
            {
                var r = new GameObject("BlastRing").transform; r.SetParent(root, false); r.position = core;
                var v = new List<Vector3>(); var t = new List<int>(); var cols = new List<Color>(); const int S = 128;
                for (int k = 0; k < S; k++)
                {
                    float a0 = k * 360f / S, a1 = (k + 1) * 360f / S;
                    float churn0 = 0.55f + 0.45f * Mathf.PerlinNoise(k * 0.21f, 1.3f), churn1 = 0.55f + 0.45f * Mathf.PerlinNoise((k + 1) * 0.21f, 1.3f);
                    // the flat ring (inner edge fades out)
                    int n = v.Count; v.Add(Polar(0.82f, a0, 0f)); v.Add(Polar(1f, a0, 0f)); v.Add(Polar(1f, a1, 0f)); v.Add(Polar(0.82f, a1, 0f));
                    cols.Add(new Color(1f, 1f, 1f, 0f)); cols.Add(new Color(1f, 1f, 1f, churn0)); cols.Add(new Color(1f, 1f, 1f, churn1)); cols.Add(new Color(1f, 1f, 1f, 0f));
                    t.Add(n); t.Add(n + 1); t.Add(n + 2); t.Add(n); t.Add(n + 2); t.Add(n + 3);
                    // the band round its edge (bright in the middle, fading up and down)
                    foreach (var (y0, y1, al0, al1) in new[] { (-0.5f, 0f, 0f, 1f), (0f, 0.5f, 1f, 0f) })
                    {
                        n = v.Count; v.Add(Polar(1f, a0, y0)); v.Add(Polar(1f, a0, y1)); v.Add(Polar(1f, a1, y1)); v.Add(Polar(1f, a1, y0));
                        cols.Add(new Color(1f, 1f, 1f, al0 * churn0 * 0.8f)); cols.Add(new Color(1f, 1f, 1f, al1 * churn0 * 0.8f)); cols.Add(new Color(1f, 1f, 1f, al1 * churn1 * 0.8f)); cols.Add(new Color(1f, 1f, 1f, al0 * churn1 * 0.8f));
                        t.Add(n); t.Add(n + 1); t.Add(n + 2); t.Add(n); t.Add(n + 2); t.Add(n + 3);
                    }
                }
                var mesh = Finish(v, t); mesh.colors = cols.ToArray();
                MeshObject("Ring", SaveMesh(mesh, "Europa_BlastRing"), AdditiveMat("Europa_blast_ring", 1.8f), r, false);
                bb.Ring = r;
                var rl = new GameObject("RingLight").AddComponent<Light>(); rl.transform.SetParent(root, false); rl.type = LightType.Point; rl.range = 70f; rl.intensity = 0f; rl.color = Color.white; rl.shadows = LightShadows.None; bb.RingLight = rl;
            }
            // the cracks across the ice ceiling over the base (they run out toward the open water); unfogged light so they read from afar
            {
                var rnd = new System.Random(6910); var cm = AdditiveMat("Europa_ceiling_crack", 1.3f); var cracks = new List<GameObject>();
                var from = new Vector3(core.x, ceilY - 0.15f, core.z - 12f);
                for (int i = 0; i < 9; i++)
                {
                    float yaw = 180f + (i - 4) * 19f + (float)rnd.NextDouble() * 10f;
                    var pts = new List<Vector3> { from }; var p = from; float len = 55f + (float)rnd.NextDouble() * 90f;
                    for (float s = 0f; s < len; s += 6f) { yaw += (float)rnd.NextDouble() * 24f - 12f; p += Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 6f; pts.Add(new Vector3(p.x, ceilY - 0.15f, p.z)); }
                    var v = new List<Vector3>(); var t = new List<int>(); Sweep(v, t, pts, 0.45f + (float)rnd.NextDouble() * 0.3f, false, 5);
                    var mesh = Finish(v, t); mesh.colors = mesh.vertices.Select(q => new Color(1f, 1f, 1f, 0.9f)).ToArray();
                    cracks.Add(MeshObject("CeilingCrack" + i, SaveMesh(mesh, "Europa_BlastCeilingCrack" + i), cm, root, false));
                }
                bb.Cracks = cracks.ToArray();
            }
            // nothing of it in her swim space (sampled over each piece's bounds)
            int inSwim = 0, samples = 0;
            foreach (var pc in pieces)
                foreach (var rd in pc.GetComponentsInChildren<Renderer>())
                {
                    var bnd = rd.bounds;
                    for (int ix = 0; ix <= 4; ix++) for (int iy = 0; iy <= 4; iy++) for (int iz = 0; iz <= 4; iz++)
                    { samples++; var q = bnd.min + Vector3.Scale(bnd.size, new Vector3(ix / 4f, iy / 4f, iz / 4f)); if (E.InSwim(q, 0f)) inSwim++; }
                }
            Debug.Log($"[Seven] BASE EXTERIOR (QF69 10): the base's superstructure seen from outside - {pieces.Count} pieces (the core stack to y {roof + 49f:0}, two habitat blocks, two masts to the ice ceiling) round the core {core}; the flash, 4 secondary flashes, the shockwave ring, 9 ceiling cracks; {(inSwim == 0 ? "none" : inSwim.ToString())} of {samples} sample points in her swim space; she watches from {E.BlastWatchAt} ({Vector3.Distance(E.BlastWatchAt, core):0} m from the core)");
            return bb;
        }
    }
}
