using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using F = Seven.FinaleLayout;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF46 - the finale's new pieces: the one side bay (20: the barrier's two portals with their shutters, the masonry back wall he
    /// drills through, the curtain of ancient chimes), the seven twin pedestals (19), the working mining cranes (17), the covers and
    /// the surveillance light of the way in (18), and the power couplings on Tunneler's rig (21).
    /// </summary>
    public static partial class FightDemoBuilder
    {
        class BayRefs { public Transform[] back; public Transform front, rear, fieldFront, lockT; public Renderer frameLines; public Seven.ChimeCurtain chimes; }

        // ------------------------------------------------------------------------------------ (20) the side bay
        static BayRefs FinaleBay(Transform chamber, MoonMats m, Material stone, Material soft)
        {
            var o = new BayRefs(); float x = F.BayX, hw = F.BayHalf, y = F.Y, zf = F.BayFrontZ, zr = F.BayRearZ, cl = F.BayClear, H = F.ChamberH;
            var k = new AK();
            { // the old masonry round the frame: jambs, the wall over it, the bay's side walls and roof
                var (v, t) = k.Of(stone);
                foreach (var s in new[] { -1f, 1f })
                {
                    MBox(v, t, new Vector3(x + s * (hw + 1.25f), y + H * 0.5f, zf - 0.25f), new Vector3(1.25f, H, 1.5f), 0f, 0.01f);
                    MBox(v, t, new Vector3(x + s * (hw + 1.12f), y + 3.25f, (zf + zr) * 0.5f - 0.6f), new Vector3(0.96f, 6.5f, zf - zr - 0.5f), 0f, 0.01f);
                }
                MBox(v, t, new Vector3(x, y + (cl + 0.95f + H) * 0.5f, zf - 0.25f), new Vector3(hw * 2f + 1.3f, H - cl - 0.95f, 1.46f), 0f, 0.0f);
                MBox(v, t, new Vector3(x, y + 6.95f, (zf + zr) * 0.5f - 0.6f), new Vector3(hw * 2f + 3.2f, 0.8f, zf - zr - 0.45f), 0f, 0.0f);
                // the wall over the rear portal, on the cavern's side
                MBox(v, t, new Vector3(x, y + 8.4f, zr - 0.35f), new Vector3(hw * 2f + 3.6f, 3.6f, 1.3f), 0f, 0.0f);
            }
            { // the two portals: heavy posts, a deep beam, worn rails along the floor and under the beam; the rune-worn faces
                var (v, t) = k.Of(m.metalDark);
                foreach (var z in new[] { zf, zr })
                {
                    float dz = z == zf ? 0f : -0.1f;
                    foreach (var s in new[] { -1f, 1f }) { MBox(v, t, new Vector3(x + s * (hw + 0.31f), y + cl * 0.5f - 0.02f, z + dz), new Vector3(0.6f, cl + 0.04f, 1.15f), 0f, 0.0f); MBox(v, t, new Vector3(x + s * (hw + 0.28f), y + 0.14f, z + dz), new Vector3(0.78f, 0.32f, 1.34f), 0f, 0.02f); }
                    MBox(v, t, new Vector3(x, y + cl + 0.46f, z - 0.2f + dz), new Vector3(hw * 2f + 1.5f, 0.92f, 1.7f), 0f, 0.0f);
                }
                var (rv, rt) = k.Of(m.metal);
                foreach (var z in new[] { zf, zr }) { AddBox(rv, rt, new Vector3(x, y + 0.012f, z + 0.16f), new Vector3(hw * 2f, 0.02f, 0.07f)); AddBox(rv, rt, new Vector3(x, y + 0.012f, z - 0.16f), new Vector3(hw * 2f, 0.02f, 0.07f)); foreach (var s in new[] { -1f, 1f }) foreach (var q in new[] { 0.16f, -0.16f }) AddBox(rv, rt, new Vector3(x + s * (hw - 0.012f), y + cl * 0.5f, z + q), new Vector3(0.05f, cl - 0.08f, 0.06f)); }
                for (int i = 0; i < 9; i++) foreach (var s in new[] { -1f, 1f }) Append(rv, rt, Lathe(new[] { new Vector2(0f, 0.05f), new Vector2(0.05f, 0.04f), new Vector2(0.065f, 0f) }, 0f, 360f, 8, null, Vector3.zero), new Vector3(x + s * (hw + 0.45f), y + 0.6f + i * 0.55f, zf + 0.575f), Quaternion.Euler(90f, 0f, 0f));
                // worn glyphs cut into the posts' faces (dull), as on the archive's consoles
                var (iv, it) = k.Of(m.ancientDark);
                var rnd = new System.Random(46);
                foreach (var s in new[] { -1f, 1f }) for (int i = 0; i < 6; i++) { var c = new Vector3(x + s * (hw + 0.2f), y + 0.95f + i * 0.72f, zf + 0.585f); int n = 3 + rnd.Next(4); var ring = Enumerable.Range(0, n).Select(j => c + new Vector3(Mathf.Sin(j * Mathf.PI * 2f / n) * 0.1f, Mathf.Cos(j * Mathf.PI * 2f / n) * 0.1f, 0f)).ToList(); Sweep(iv, it, ring, 0.012f, true, 4); }
            }
            foreach (var g in k.Save("BayFrame", chamber, false)) { var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; }
            // the frame's light strips (they wake when Panther speaks of it, burn while it is the place to go)
            { var v = new List<Vector3>(); var t = new List<int>();
              foreach (var s in new[] { -1f, 1f }) Sweep(v, t, new[] { new Vector3(x + s * (hw + 0.03f), y + 0.1f, zf + 0.6f), new Vector3(x + s * (hw + 0.03f), y + cl - 0.1f, zf + 0.6f) }, 0.03f, false, 5);
              Sweep(v, t, new[] { new Vector3(x - hw, y + cl + 0.1f, zf + 0.68f), new Vector3(x + hw, y + cl + 0.1f, zf + 0.68f) }, 0.03f, false, 5);
              o.frameLines = MeshObject("BarrierFrameLines", SaveMesh(SmoothFinish(v, t), "Fin_BarrierFrameLines"), new Material(soft) { name = "Fin_barrier_frame" }, chamber, false).GetComponent<Renderer>(); }
            // the shutters: a heavy open grille each, drawn up behind the beam until the barrier closes
            Transform Shutter(string name, float z)
            {
                var s = new GameObject(name).transform; s.SetParent(chamber, false); s.position = new Vector3(x, y + cl + 0.2f, z);
                var sk = new AK(); var (v, t) = sk.Of(m.metalDark); var (gv, gt) = sk.Of(m.metal);
                for (int i = 0; i < 11; i++) { float bx = -hw + 0.1f + i * (hw * 2f - 0.2f) / 10f; MBox(v, t, new Vector3(bx, cl * 0.5f, 0f), new Vector3(0.12f, cl - 0.1f, 0.12f), 0f, 0f); }
                for (int i = 0; i < 5; i++) MBox(gv, gt, new Vector3(0f, 0.16f + i * (cl - 0.4f) / 4f, 0f), new Vector3(hw * 2f - 0.06f, i == 0 ? 0.3f : 0.16f, 0.2f), 0f, 0f);
                foreach (var g in sk.Save(name, s, false)) g.transform.localPosition = Vector3.zero;
                return s;
            }
            o.front = Shutter("BarrierShutterFront", zf); o.rear = Shutter("BarrierShutterRear", zr - 0.1f);
            // the pale field between the front shutter's bars
            var field = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(field.GetComponent<Collider>()); field.name = "BarrierField"; field.transform.SetParent(chamber, false);
            field.transform.position = new Vector3(x, y + cl * 0.5f, zf - 0.02f); field.transform.rotation = Quaternion.LookRotation(Vector3.back); field.transform.localScale = new Vector3(hw * 2f - 0.1f, cl - 0.1f, 1f);
            field.GetComponent<Renderer>().sharedMaterial = Markers_Field(0.05f); field.SetActive(false); o.fieldFront = field.transform;
            // the external lock on the frame's east post
            o.lockT = new GameObject("ExternalLock").transform; o.lockT.SetParent(chamber, false); o.lockT.position = new Vector3(x + hw + 0.3f, y + 3.1f, zf + 0.8f);
            { var lk = new AK(); var (v, t) = lk.Of(m.metalDark); MBox(v, t, Vector3.zero, new Vector3(0.46f, 0.62f, 0.4f), 0f, 0.02f); Append(v, t, Lathe(new[] { new Vector2(0f, 0.1f), new Vector2(0.12f, 0.1f), new Vector2(0.16f, 0f) }, 0f, 360f, 16), new Vector3(0f, 0f, 0.2f), Quaternion.Euler(90f, 0f, 0f)); foreach (var g in lk.Save("Lock", o.lockT, false)) g.transform.localPosition = Vector3.zero; }
            // the bay's old back wall: dressed courses, one object per stone (he drills through it)
            var back = new List<Transform>(); int n2 = 0;
            for (int row = 0; row < 3; row++)
            {
                float rh = cl / 3f; int cols = row % 2 == 0 ? 3 : 4; float cw = hw * 2f / cols;
                for (int c = 0; c < cols; c++)
                {
                    var g = new GameObject("BreachStone" + n2).transform; g.SetParent(chamber, false); g.position = new Vector3(x - hw + cw * (c + 0.5f), y + rh * (row + 0.5f), zr - 1.1f);
                    var bk = new AK(); var (v, t) = bk.Of(stone); MBox(v, t, Vector3.zero, new Vector3(cw - 0.03f, rh - 0.02f, 0.8f), 0f, 0.01f);
                    foreach (var q in bk.Save("BreachStone" + n2, g, false)) q.transform.localPosition = Vector3.zero;
                    back.Add(g); n2++;
                }
            }
            { var fk = new AK(); var (v, t) = fk.Of(stone); foreach (var s in new[] { -1f, 1f }) MBox(v, t, new Vector3(x + s * (hw + 0.55f), y + 3f, zr - 1.1f), new Vector3(1.1f, 6f, 0.9f), 0f, 0.01f); MBox(v, t, new Vector3(x, y + cl + 0.6f, zr - 1.1f), new Vector3(hw * 2f + 0.2f, 1.2f, 0.9f), 0f, 0f); fk.Save("BayBackJambs", chamber, false); }
            o.back = back.ToArray();
            o.chimes = FinaleChimes(chamber, m, soft);
            PointLight("BayFill", new Vector3(x, y + 3.6f, (zf + zr) * 0.5f), 9f, 1.3f, chamber);
            Log($"QF46 (20): one side bay - the barrier's two portals ({hw * 2f:0.0} x {cl:0.0} m clear), shutters, {back.Count} back-wall stones he drills through, {o.chimes.Rods.Length} chimes across its mouth");
            return o;
        }
        static void Append(List<Vector3> v, List<int> t, Mesh mesh, Vector3 at, Quaternion rot) { int b = v.Count; foreach (var p in mesh.vertices) v.Add(at + rot * p); foreach (var i in mesh.triangles) t.Add(i + b); }

        /// <summary>Long thin rune-etched rods on fine bead chains, in two staggered rows under the bay's front beam.</summary>
        static Seven.ChimeCurtain FinaleChimes(Transform chamber, MoonMats m, Material soft)
        {
            var root = new GameObject("ChimeCurtain").transform; root.SetParent(chamber, false); root.position = new Vector3(F.BayX, F.Y, F.BayFrontZ - 0.5f);
            var cc = root.gameObject.AddComponent<Seven.ChimeCurtain>(); cc.Floor = F.Y;
            var metal = Dissolve("Fin_chime_rod", Gray(0.82f), 0.9f, false, 0.55f);
            var crystal = Dissolve("Fin_chime_crystal", Gray(0.66f), 0.95f, false, 0.1f);
            // shared meshes: four rod lengths (tapered, a collar at the top, a cut foot), their etched lines, one bead chain of 1 m
            var lens = new[] { 2.3f, 2.75f, 3.2f, 3.6f }; var rodMesh = new Mesh[4]; var etchMesh = new Mesh[4];
            for (int i = 0; i < 4; i++)
            {
                float L = lens[i], r = 0.034f + i * 0.003f;
                rodMesh[i] = SaveMesh(Finish(new List<Vector3>(Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.012f, 0f), new Vector2(0.05f, -0.05f), new Vector2(0.05f, -0.1f), new Vector2(r, -0.14f), new Vector2(r, -L + 0.12f), new Vector2(r * 0.8f, -L + 0.03f), new Vector2(0f, -L) }, 0f, 360f, 8).vertices), new List<int>(Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.012f, 0f), new Vector2(0.05f, -0.05f), new Vector2(0.05f, -0.1f), new Vector2(r, -0.14f), new Vector2(r, -L + 0.12f), new Vector2(r * 0.8f, -L + 0.03f), new Vector2(0f, -L) }, 0f, 360f, 8).triangles)), "Fin_ChimeRod" + i);
                var ev = new List<Vector3>(); var et = new List<int>();
                // the etching: rings and a thin spiral line cut round the rod
                foreach (var u in new[] { 0.18f, 0.2f, 0.52f, 0.54f, 0.8f }) Append(ev, et, Lathe(new[] { new Vector2(r + 0.0015f, -L * u), new Vector2(r + 0.0015f, -L * u - 0.014f) }, 0f, 360f, 10));
                var sp = new List<Vector3>(); for (int q = 0; q <= 22; q++) { float u = q / 22f, a = u * Mathf.PI * 5f + i; sp.Add(new Vector3(Mathf.Sin(a) * (r + 0.001f), -L * Mathf.Lerp(0.24f, 0.48f, u), Mathf.Cos(a) * (r + 0.001f))); }
                Sweep(ev, et, sp, 0.0035f, false, 3);
                etchMesh[i] = SaveMesh(SmoothFinish(ev, et), "Fin_ChimeEtch" + i);
            }
            var bead = new List<Vector2> { new Vector2(0f, 0f) }; for (int i = 0; i < 20; i++) { bead.Add(new Vector2(0.004f, -i * 0.05f - 0.004f)); bead.Add(new Vector2(0.013f, -i * 0.05f - 0.022f)); bead.Add(new Vector2(0.004f, -i * 0.05f - 0.046f)); } bead.Add(new Vector2(0f, -1f));
            var chainMesh = SaveMesh(Lathe(bead, 0f, 360f, 6), "Fin_ChimeChain");
            var etch = new Material(soft) { name = "Fin_chime_etch" };
            var piv = new List<Transform>(); var chains = new List<Transform>(); var rods = new List<Transform>(); var ers = new List<Renderer>(); var rnd = new System.Random(7);
            int per = 25; float step = (F.BayHalf * 2f - 0.5f) / (per - 1);
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < per - row; i++)
                {
                    float px = -F.BayHalf + 0.25f + step * (i + row * 0.5f); int li = (i * 7 + row * 3 + rnd.Next(2)) % 4;
                    var p = new GameObject($"Chime{row}_{i}").transform; p.SetParent(root, false); p.localPosition = new Vector3(px, F.BayClear + 0.02f, -row * 0.42f);
                    // the feet follow a shallow arch (higher in the middle), a little uneven
                    float foot = 0.55f + 0.75f * Mathf.Cos(px / F.BayHalf * Mathf.PI * 0.5f) + (float)rnd.NextDouble() * 0.35f;
                    float chain = Mathf.Max(0.35f, F.BayClear - foot - lens[li]);
                    var ch = MeshObject("ChimeChain", chainMesh, m.metal, p, false).transform; ch.localPosition = Vector3.zero; ch.localScale = new Vector3(1f, chain, 1f);
                    var rod = new GameObject("ChimeRod").transform; rod.SetParent(p, false); rod.localPosition = Vector3.down * chain;
                    MeshObject("ChimeRodBody", rodMesh[li], (i + row) % 3 == 0 ? crystal : metal, rod, true).transform.localPosition = Vector3.zero;
                    var er = MeshObject("ChimeRodEtching", etchMesh[li], etch, rod, false); er.transform.localPosition = Vector3.zero; ers.Add(er.GetComponent<Renderer>());
                    piv.Add(p); chains.Add(ch); rods.Add(rod);
                }
            cc.Pivots = piv.ToArray(); cc.Chains = chains.ToArray(); cc.Rods = rods.ToArray(); cc.Etchings = ers.ToArray();
            return cc;
        }

        // ------------------------------------------------------------------------------------ (19) the seven twin pedestals
        /// <summary>What stands round pedestal <paramref name="i"/>'s cup: a small twin of the holder its rune was found in. It slides down
        /// round the rune when the pedestals sink (so the floor is flat for the fight). Open toward the room (local -z), where she sets
        /// the rune in.</summary>
        static Transform TwinHolder(int i, Transform socket, Vector3 outward, Material stone, Material dark)
        {
            var h = new GameObject("TwinHolder" + i).transform; h.SetParent(socket, false); h.localPosition = Vector3.zero; h.localRotation = Quaternion.LookRotation(outward);
            var k = new AK(); var (v, t) = k.Of(stone); var (dv, dt) = k.Of(dark);
            Vector3 P(float deg, float r, float y) { float a = deg * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }   // 0 = outward (the back), 180 = the room
            switch (i)
            {
                case 0: // the Moon: a five-sided stone collar, its front side open
                    for (int s = 0; s < 5; s++) Sweep(dv, dt, new[] { P(s * 72f, 0.4f, 1.08f), P(s * 72f, 0.4f, s == 2 || s == 3 ? 1.2f : 1.36f) }, 0.024f, false, 6);
                    Sweep(v, t, new[] { P(216f, 0.4f, 1.17f), P(288f, 0.4f, 1.17f), P(0f, 0.4f, 1.17f), P(72f, 0.4f, 1.17f), P(144f, 0.4f, 1.17f) }, 0.018f, false, 6);
                    Sweep(v, t, new[] { P(288f, 0.4f, 1.32f), P(0f, 0.4f, 1.32f), P(72f, 0.4f, 1.32f) }, 0.018f, false, 6);
                    break;
                case 1: // Venus: the cage of grown stems, meeting above; the front stems left out
                    for (int s = 0; s < 7; s++) { float a = -120f + s * 40f; Sweep(v, t, new[] { P(a, 0.38f, 1.02f), P(a + 6f, 0.42f, 1.24f), P(a + 12f, 0.36f, 1.46f), P(a + 24f, 0.2f, 1.62f), P(a + 40f, 0.04f, 1.69f) }, 0.016f, false, 6); }
                    Sweep(v, t, Enumerable.Range(0, 13).Select(q => P(-114f + q * 20f, 0.422f, 1.25f)).ToList(), 0.011f, false, 5);
                    break;
                case 2: // Europa: three prongs
                    for (int s = 0; s < 3; s++) { float a = s * 120f; Sweep(v, t, new[] { P(a, 0.1f, 1.06f), P(a, 0.2f, 1.1f), P(a, 0.27f, 1.24f), P(a, 0.27f, 1.46f), P(a, 0.23f, 1.56f) }, 0.022f, false, 6); }
                    break;
                case 3: // Mars: the temple's square stepped mount with corner stones (the front ones low)
                    for (int s = 0; s < 4; s++) { float a = 45f + s * 90f; bool front = s == 1 || s == 2; MBox(v, t, P(a, 0.42f, 1.05f + (front ? 0.06f : 0.2f)), new Vector3(0.16f, front ? 0.14f : 0.42f, 0.16f), 0f, 0.06f); }
                    MBox(dv, dt, P(0f, 0.31f, 1.16f), new Vector3(0.5f, 0.12f, 0.08f), 0f, 0.02f);
                    break;
                case 4: // the asteroid: the archive mechanism's toothed ring (open at the front) and its two guide arms
                    Sweep(v, t, Enumerable.Range(0, 22).Select(q => P(-126f + q * 12f, 0.42f, 1.2f)).ToList(), 0.026f, false, 6);
                    for (int q = 0; q < 16; q++) { float a = -120f + q * 16f; MBox(dv, dt, P(a, 0.47f, 1.2f), new Vector3(0.05f, 0.07f, 0.07f), a, 0f); }
                    foreach (var s in new[] { -1f, 1f }) Sweep(v, t, new[] { P(s * 70f, 0.4f, 1.2f), P(s * 70f, 0.42f, 1.46f), P(s * 78f, 0.26f, 1.6f) }, 0.018f, false, 5);
                    break;
                case 5: // the mothership: the cradle's two sweeping crescents
                    foreach (var s in new[] { -1f, 1f }) Sweep(v, t, Enumerable.Range(0, 11).Select(q => { float u = q / 10f; return P(s * Mathf.Lerp(150f, 12f, u), Mathf.Lerp(0.44f, 0.3f, u), 1.04f + Mathf.Sin(u * Mathf.PI * 0.5f) * 0.72f); }).ToList(), 0.024f, false, 6);
                    break;
                default: // Cattalus: the trophy's open cradle - a ring on four curled stems, two small ears at the back
                    Sweep(v, t, Enumerable.Range(0, 24).Select(q => P(q * 15f, 0.25f, 1.2f)).ToList(), 0.018f, true, 6);
                    for (int s = 0; s < 4; s++) { float a = 45f + s * 90f; Sweep(v, t, new[] { P(a, 0.4f, 1.03f), P(a, 0.44f, 1.12f), P(a, 0.36f, 1.22f), P(a, 0.25f, 1.2f) }, 0.015f, false, 5); }
                    foreach (var s in new[] { -1f, 1f }) { var a = P(s * 22f, 0.3f, 1.22f); var b = P(s * 58f, 0.3f, 1.22f); var tip = P(s * 40f, 0.36f, 1.52f); var d4 = P(s * 40f, 0.4f, 1.24f); var mid = (a + b + tip + d4) * 0.25f; FaceOut(v, t, mid, a, b, tip); FaceOut(v, t, mid, a, d4, tip); FaceOut(v, t, mid, b, d4, tip); FaceOut(v, t, mid, a, b, d4); }
                    break;
            }
            foreach (var g in k.Save("TwinHolder" + i, h, false)) g.transform.localPosition = Vector3.zero;
            return h;
        }
        /// <summary>The engravings on a pedestal: its world's mark (the rune's outline) on the shaft facing the room, and its order: one to
        /// seven short strokes round the base's front.</summary>
        static Renderer PedestalMarks(int i, Transform socket, Vector3 inward, Material soft)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            // a point on the shaft: x across, y up (its cone: r 0.40 at 0.30 to 0.28 at 0.95), a hair proud - the lines lie on the stone
            Vector3 On(Vector2 m) { float r = Mathf.Lerp(0.4f, 0.28f, (m.y - 0.3f) / 0.65f) + 0.004f; return Quaternion.AngleAxis(m.x / r * Mathf.Rad2Deg, Vector3.up) * inward * r + Vector3.up * m.y; }
            void Cut(float w, params Vector2[] pts)
            {
                var l = new List<Vector3>();
                for (int a = 0; a + 1 < pts.Length; a++) for (int h = 0; h < 5; h++) l.Add(On(Vector2.Lerp(pts[a], pts[a + 1], h / 5f)));
                l.Add(On(pts[pts.Length - 1])); Sweep(v, t, l, w, false, 4);
            }
            int[] sides = { 5, 4, 3, 3, 8, 4, 24 }; float[] turn = { 0f, 45f, 180f, 0f, 22.5f, 0f, 0f }; int n = sides[i];
            var c = new Vector2(0f, 0.74f);
            var o = Enumerable.Range(0, n).Select(s => { float a = (turn[i] + s * 360f / n) * Mathf.Deg2Rad; return c + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.1f; }).ToList();
            Cut(0.007f, o.Concat(new[] { o[0] }).ToArray());
            // the inner lines that tell the solids apart (their front edges)
            if (i == 0) { for (int s = 0; s < 5; s++) Cut(0.005f, Vector2.Lerp(c, o[s], 0.5f), o[s]); Cut(0.005f, Enumerable.Range(0, 6).Select(s => Vector2.Lerp(c, o[s % 5], 0.5f)).ToArray()); }
            if (i == 1) Cut(0.005f, Enumerable.Range(0, 5).Select(s => Vector2.Lerp(c, o[s % 4], 0.55f)).ToArray());
            if (i == 2) Cut(0.005f, Enumerable.Range(0, 4).Select(s => Vector2.Lerp(o[s % 3], o[(s + 1) % 3], 0.5f)).ToArray());
            if (i == 3) for (int s = 0; s < 3; s++) Cut(0.005f, c, o[s]);
            if (i == 4) Cut(0.005f, Enumerable.Range(0, 5).Select(s => o[s * 2 % 8]).ToArray());
            if (i == 5) Cut(0.005f, o[1], o[3]);
            // its place in the order: one to seven strokes in a row under the mark (above the light channel that runs to the archive)
            for (int s = 0; s <= i; s++) { float x = (s - i * 0.5f) * 0.048f; Cut(0.009f, new Vector2(x, 0.46f), new Vector2(x, 0.56f)); }
            return MeshObject("SocketMarks" + i, SaveMesh(SmoothFinish(v, t), "Fin_SocketMarks" + i), new Material(soft) { name = "Fin_socket_marks_" + i }, socket, false).GetComponent<Renderer>();
        }
        /// <summary>The dust that hides the twin: a soft drift over the cup's rim and a cloth-thin skin over the holder (it goes when brushed
        /// off / when the rune goes in).</summary>
        static Transform PedestalDust(int i, Transform socket, Material dust)
        {
            var d = new GameObject("SocketDust" + i).transform; d.SetParent(socket, false);
            var v = new List<Vector3>(); var t = new List<int>();
            // a low sloping drift filling the cup and lying over its rim, with an uneven edge
            int seg = 28; float[] rr = { 0f, 0.16f, 0.3f, 0.41f, 0.47f }; float[] yy = { 1.15f, 1.145f, 1.13f, 1.125f, 1.105f };
            for (int a = 0; a <= seg; a++) for (int q = 0; q < 5; q++) { float an = a % seg * Mathf.PI * 2f / seg; float w = 1f + (q == 4 ? 0.06f : 0.02f) * Mathf.Sin(an * 5f + i) + (q == 4 ? 0.04f * Mathf.Sin(an * 11f) : 0f); v.Add(new Vector3(Mathf.Sin(an) * rr[q] * w, yy[q] + (q > 0 && q < 4 ? 0.012f * Mathf.Sin(an * 3f + q * 2f + i) : 0f), Mathf.Cos(an) * rr[q] * w)); }
            for (int a = 0; a < seg; a++) for (int q = 0; q < 4; q++) { int b0 = a * 5 + q; if (q > 0) { t.Add(b0); t.Add(b0 + 1); t.Add(b0 + 5); } t.Add(b0 + 1); t.Add(b0 + 6); t.Add(b0 + 5); }
            MeshObject("SocketDustMesh" + i, SaveMesh(SmoothFinish(v, t), "Fin_SocketDust" + i), dust, d, false).transform.localPosition = Vector3.zero;
            return d;
        }

        // ------------------------------------------------------------------------------------ (17) the working cranes
        static Transform WorkingCrane(int n, Vector3 p, float h, MoonMats m, Transform world, out Seven.MiningCrane crane)
        {
            float dump = p.x < F.SaucerAt.x ? -56f : 56f;                       // the hopper stands away from the berth and the walkway
            var dr = new GameObject("MiningCrane" + n).transform; dr.SetParent(world, false); dr.position = p;
            var mk = new AK(); var (v, t) = mk.Of(m.metalDark);
            foreach (var cx in new[] { -1.2f, 1.2f }) foreach (var cz in new[] { -1.2f, 1.2f }) Sweep(v, t, new[] { new Vector3(cx, 0f, cz), new Vector3(cx, h, cz) }, 0.22f, false, 6);
            for (float y = 0f; y < h - 5f; y += 5f) { Sweep(v, t, new[] { new Vector3(-1.2f, y, -1.2f), new Vector3(1.2f, y + 5f, -1.2f) }, 0.09f, false, 4); Sweep(v, t, new[] { new Vector3(1.2f, y, 1.2f), new Vector3(-1.2f, y + 5f, 1.2f) }, 0.09f, false, 4); Sweep(v, t, new[] { new Vector3(-1.2f, y, 1.2f), new Vector3(-1.2f, y + 5f, -1.2f) }, 0.09f, false, 4); Sweep(v, t, new[] { new Vector3(1.2f, y, -1.2f), new Vector3(1.2f, y + 5f, 1.2f) }, 0.09f, false, 4); }
            const float R = 14.5f; float up = 8.5f, down = 14.5f, bucketH = 2.9f;
            float digTop = h - 0.0f - down - bucketH + 0.4f;                    // the bucket's lip ends just in the broken rock
            var rnd = new System.Random(460 + n); float Rn() => (float)rnd.NextDouble();
            // the rock it digs: a faceted pillar up out of the workings, its top broken open, angular ore lying in the cut
            { var (rv, rt) = mk.Of(m.rock); var c = new Vector3(0f, 0f, R); int sides = 9; float[] hs = { 0f, digTop * 0.4f, digTop * 0.72f, digTop - 3.2f, digTop - 0.9f, digTop }; float[] rs = { 8.5f, 7.4f, 6.6f, 5.8f, 5.1f, 4.3f };
              var wob = Enumerable.Range(0, sides).Select(_ => 0.84f + Rn() * 0.32f).ToArray(); Vector3 Q(int l, int s) { s %= sides; float a = s * Mathf.PI * 2f / sides + l * 0.09f; return c + new Vector3(Mathf.Sin(a) * rs[l] * wob[s] * (l % 2 == 0 ? 1f : 0.95f), hs[l], Mathf.Cos(a) * rs[l] * wob[s] * (l % 2 == 0 ? 1f : 0.95f)); }
              for (int l = 0; l < hs.Length - 1; l++) for (int s = 0; s < sides; s++) FaceOut(rv, rt, c + Vector3.up * (hs[l] + hs[l + 1]) * 0.5f, Q(l, s), Q(l, s + 1), Q(l + 1, s + 1), Q(l + 1, s));
              var top = Enumerable.Range(0, sides).Select(s => Q(hs.Length - 1, s)).ToArray(); FaceOut(rv, rt, c + Vector3.up * (digTop - 2f), top);
              var (ov, ot) = mk.Of(m.rockDark); for (int q = 0; q < 24; q++) { float a = Rn() * 360f, r = Mathf.Sqrt(Rn()) * 3.5f, s = 0.4f + Rn() * 0.7f; Shard(ov, ot, c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r + Vector3.up * (digTop - s * 0.2f), new Vector3(s * 1.3f, s * 0.8f, s), Quaternion.Euler(Rn() * 14f, Rn() * 360f, Rn() * 14f), 500 + n * 40 + q); } }
            // the hopper it fills: a riveted funnel on a braced stage off the mast, a chute down to the workings
            { var dir = Quaternion.Euler(0f, dump, 0f) * Vector3.forward; var sd = Vector3.Cross(Vector3.up, dir); float hy = h - up - bucketH - 3.6f; var c = dir * R + Vector3.up * hy; var (sv, st) = mk.Of(m.metal);
              Append(sv, st, Lathe(new[] { new Vector2(0.7f, -2.4f), new Vector2(0.75f, -2.4f), new Vector2(2.5f, 0.2f), new Vector2(2.6f, 0.9f), new Vector2(2.45f, 0.9f), new Vector2(2.35f, 0.2f), new Vector2(0.7f, -2.35f) }, 0f, 360f, 8, null, c));
              for (int q = 0; q < 8; q++) { var d = Quaternion.Euler(0f, q * 45f, 0f) * Vector3.forward; Sweep(v, t, new[] { c + d * 0.8f + Vector3.down * 2.3f, c + d * 2.62f + Vector3.up * 0.2f, c + d * 2.7f + Vector3.up * 0.9f }, 0.09f, false, 4); }
              Sweep(v, t, new[] { c + Vector3.down * 2.3f, c + Vector3.down * 9f - dir * 5f, c + Vector3.down * 22f - dir * 11f }, 0.62f, false, 8);                        // the chute back to the mast's foot
              foreach (var s in new[] { -1f, 1f }) { Sweep(v, t, new[] { dir * 1.2f + sd * s * 1.1f + Vector3.up * (hy - 0.2f), c - dir * 2.5f + sd * s * 1.1f + Vector3.down * 0.2f }, 0.16f, false, 6); Sweep(v, t, new[] { dir * 1.2f + sd * s * 1.1f + Vector3.up * (hy - 6.5f), c - dir * 3.2f + sd * s * 1.1f + Vector3.down * 0.3f }, 0.13f, false, 6); for (int q = 0; q < 5; q++) { float u = q / 4f; Sweep(v, t, new[] { Vector3.Lerp(dir * 1.4f, c - Vector3.up * hy - dir * 2.8f, u) + sd * s * 1.1f + Vector3.up * (hy - 0.2f), Vector3.Lerp(dir * 1.4f, c - Vector3.up * hy - dir * 3.4f, u * 0.92f) + sd * s * 1.1f + Vector3.up * Mathf.Lerp(hy - 6.4f, hy - 0.6f, u) }, 0.06f, false, 4); } }
              var (lv, lt) = mk.Of(m.glow); foreach (var s in new[] { -1f, 1f }) MBox(lv, lt, c + sd * s * 2.75f + Vector3.up * 1.0f, new Vector3(0.3f, 0.18f, 0.3f), 0f, 0f); }
            foreach (var g in mk.Save("CraneMast" + n, dr, false)) g.transform.localPosition = Vector3.zero;
            // the head: the slewing house, the jib and counter-jib, the stays; the trolley, the cable, the bucket are its own parts
            var head = new GameObject("CraneHead").transform; head.SetParent(dr, false); head.localPosition = Vector3.up * h;
            var hk = new AK(); var (hv, ht) = hk.Of(m.metalDark); var (mv, mt) = hk.Of(m.metal); var (gv0, gt0) = hk.Of(m.glow);
            MBox(hv, ht, new Vector3(0f, 0.6f, 0f), new Vector3(3.2f, 1.2f, 3.2f), 0f, 0.02f);
            foreach (var sx in new[] { -0.42f, 0.42f }) { Sweep(mv, mt, new[] { new Vector3(sx, 1.1f, -6.8f), new Vector3(sx, 1.1f, 16.2f) }, 0.09f, false, 5); }
            Sweep(mv, mt, new[] { new Vector3(0f, 1.9f, -6.6f), new Vector3(0f, 1.9f, 16f) }, 0.08f, false, 5);
            for (float z = -6.5f; z < 15.6f; z += 1.5f) foreach (var sx in new[] { -0.42f, 0.42f }) { Sweep(mv, mt, new[] { new Vector3(sx, 1.1f, z), new Vector3(0f, 1.9f, z + 0.75f), new Vector3(sx, 1.1f, z + 1.5f) }, 0.035f, false, 4); }
            MBox(hv, ht, new Vector3(0f, 0.7f, -6.2f), new Vector3(2.2f, 1.8f, 1.6f), 0f, 0.02f);
            Sweep(mv, mt, new[] { new Vector3(0f, 1.9f, 15.5f), new Vector3(0f, 5.2f, 0f), new Vector3(0f, 1.9f, -6.6f) }, 0.06f, false, 4);
            foreach (var sx in new[] { -0.8f, 0.8f }) Sweep(mv, mt, new[] { new Vector3(sx, 1.2f, 0f), new Vector3(0f, 5.2f, 0f) }, 0.1f, false, 5);
            MBox(hv, ht, new Vector3(1.3f, 1.9f, 1.5f), new Vector3(1.0f, 1.5f, 1.2f), 0f, 0.02f);                               // the operator's cab
            MBox(gv0, gt0, new Vector3(1.3f, 2.1f, 2.12f), new Vector3(0.7f, 0.5f, 0.03f), 0f, 0f);
            MBox(hv, ht, new Vector3(0f, 0.8f, R), new Vector3(1.3f, 0.4f, 1.1f), 0f, 0f);                                        // the trolley
            foreach (var sx in new[] { -0.42f, 0.42f }) foreach (var dz in new[] { -0.35f, 0.35f }) Append(hv, ht, Lathe(new[] { new Vector2(0f, -0.04f), new Vector2(0.14f, -0.04f), new Vector2(0.14f, 0.04f), new Vector2(0f, 0.04f) }, 0f, 360f, 10), new Vector3(sx, 1.05f, R + dz), Quaternion.Euler(0f, 0f, 90f));
            foreach (var g in hk.Save("CraneHead" + n, head, false)) g.transform.localPosition = Vector3.zero;
            var trolley = new GameObject("CraneTrolley").transform; trolley.SetParent(head, false); trolley.localPosition = new Vector3(0f, 0.62f, R);
            var cv = new List<Vector3>(); var ct = new List<int>(); foreach (var sx in new[] { -0.16f, 0.16f }) Sweep(cv, ct, new[] { new Vector3(sx, 0f, 0f), new Vector3(sx, -1f, 0f) }, 0.04f, false, 5);
            var cable = MeshObject("CraneCable", SaveMesh(SmoothFinish(cv, ct), "Fin_CraneCable" + n), m.metal, dr, false).transform;
            // the bucket: a bail, a lipped tub with teeth; its pivot is the bail's eye
            var bucket = new GameObject("CraneBucket").transform; bucket.SetParent(dr, false);
            { var bk = new AK(); var (bv, bt) = bk.Of(m.metalDark); var (ev, et) = bk.Of(m.metal);
              Append(bv, bt, Lathe(new[] { new Vector2(0f, -bucketH), new Vector2(1.2f, -bucketH), new Vector2(1.62f, -0.75f), new Vector2(1.72f, -0.7f), new Vector2(1.72f, -0.5f), new Vector2(1.5f, -0.5f), new Vector2(1.46f, -0.75f), new Vector2(1.08f, -bucketH + 0.16f), new Vector2(0f, -bucketH + 0.16f) }, 0f, 360f, 14));
              foreach (var y in new[] { -1.2f, -2.1f }) Append(ev, et, Lathe(new[] { new Vector2(1.2f + (y + bucketH) * 0.19f, y - 0.08f), new Vector2(1.3f + (y + bucketH) * 0.19f, y), new Vector2(1.2f + (y + bucketH) * 0.19f, y + 0.08f) }, 0f, 360f, 14));
              Sweep(ev, et, new[] { new Vector3(-1.7f, -0.6f, 0f), new Vector3(-1.2f, -0.1f, 0f), Vector3.zero, new Vector3(1.2f, -0.1f, 0f), new Vector3(1.7f, -0.6f, 0f) }, 0.08f, false, 6);
              for (int q = 0; q < 5; q++) { var d = Quaternion.Euler(0f, -40f + q * 20f, 0f) * Vector3.forward; MBox(ev, et, d * 1.78f + Vector3.up * -0.58f, new Vector3(0.22f, 0.3f, 0.26f), -40f + q * 20f, 0.1f); }
              foreach (var g in bk.Save("CraneBucket" + n, bucket, false)) g.transform.localPosition = Vector3.zero; }
            var ore = new GameObject("CraneOre").transform; ore.SetParent(bucket, false);
            { var ok = new AK(); var (ov, ot) = ok.Of(m.rock); for (int q = 0; q < 11; q++) { float a = Rn() * 360f, r = Rn() * 0.95f, s = 0.5f + Rn() * 0.4f; Shard(ov, ot, Quaternion.Euler(0f, a, 0f) * Vector3.forward * r + Vector3.up * (-0.95f + (1f - r) * 0.3f), new Vector3(s * 1.2f, s * 0.85f, s), Quaternion.Euler(Rn() * 30f, Rn() * 360f, Rn() * 30f), 700 + n * 20 + q); } foreach (var g in ok.Save("CraneOre" + n, ore, false)) g.transform.localPosition = Vector3.zero; }
            var pv = new List<Vector3>(); var pt = new List<int>(); Shard(pv, pt, Vector3.down * 0.5f, Vector3.one, Quaternion.identity, 3);
            // the work light at the jib's tip follows the bucket
            var wl = new GameObject("CraneWorkLight").AddComponent<Light>(); wl.transform.SetParent(head, false); wl.transform.localPosition = new Vector3(0f, 0.75f, 16.1f); wl.type = LightType.Spot; wl.range = 34f; wl.spotAngle = 42f; wl.intensity = 60f; wl.color = Color.white; wl.shadows = LightShadows.None;
            PointLight("DrillWork", p + Vector3.up * (h + 0.4f) + Vector3.forward * 15.8f, 22f, 1.4f, head);
            crane = dr.gameObject.AddComponent<Seven.MiningCrane>();
            crane.Head = head; crane.Trolley = trolley; crane.Cable = cable; crane.Bucket = bucket; crane.Ore = ore; crane.Work = wl; crane.OreMat = m.rock; crane.OrePiece = SaveMesh(Finish(pv, pt), "Fin_CraneOrePiece" + n);
            crane.DumpYaw = dump; crane.Up = up; crane.Down = down; crane.Offset = n * 8.3f;
            return head;
        }

        // ------------------------------------------------------------------------------------ (18) the way in: covers and the watching light
        static (Transform head, Light spot, Renderer cone, Renderer pool) FinaleSneak(MoonMats m, Material soft, Transform district)
        {
            var k = new AK();
            for (int i = 0; i < F.Covers.Length; i++)
            {
                var c = F.Covers[i]; var at = c.prop; var (v, t) = k.Of(m.crate); var (mv, mt) = k.Of(m.metal); var (dv, dt) = k.Of(m.metalDark);
                if (i % 3 == 0)
                { // stacked cargo crates: battened sides, corner plates
                    MBox(v, t, at + Vector3.up * 0.55f, new Vector3(1.9f, 1.1f, 1.1f), 0f, 0.01f); MBox(v, t, at + new Vector3(-0.25f, 1.42f, 0f), new Vector3(1.1f, 0.62f, 0.95f), 8f, 0.01f);
                    foreach (var sx in new[] { -0.9f, 0f, 0.9f }) foreach (var sz in new[] { -0.57f, 0.57f }) MBox(mv, mt, at + new Vector3(sx, 0.55f, sz), new Vector3(0.12f, 1.06f, 0.05f), 0f, 0f);
                }
                else if (i % 3 == 1)
                { // a parked pump: a drum on a skid with pipes and a flywheel
                    foreach (var sz in new[] { -0.4f, 0.4f }) MBox(dv, dt, at + new Vector3(0f, 0.1f, sz), new Vector3(2.0f, 0.2f, 0.16f), 0f, 0f);
                    Append(mv, mt, Lathe(new[] { new Vector2(0f, -0.85f), new Vector2(0.45f, -0.82f), new Vector2(0.55f, -0.68f), new Vector2(0.55f, 0.68f), new Vector2(0.45f, 0.82f), new Vector2(0f, 0.85f) }, 0f, 360f, 18), at + Vector3.up * 0.75f, Quaternion.Euler(0f, 0f, 90f));
                    Append(dv, dt, Lathe(new[] { new Vector2(0.36f, -0.05f), new Vector2(0.5f, -0.05f), new Vector2(0.5f, 0.05f), new Vector2(0.36f, 0.05f), new Vector2(0.36f, -0.05f) }, 0f, 360f, 20), at + new Vector3(0.98f, 0.85f, 0f), Quaternion.Euler(0f, 0f, 90f));
                    Sweep(dv, dt, new[] { at + new Vector3(-0.4f, 1.28f, 0f), at + new Vector3(-0.4f, 1.6f, 0f), at + new Vector3(0.3f, 1.6f, 0f), at + new Vector3(0.3f, 1.28f, 0f) }, 0.07f, false, 7);
                }
                else
                { // a stack of cut rail sections and pipe, chocked
                    foreach (var sx in new[] { -0.7f, 0.7f }) MBox(dv, dt, at + new Vector3(sx, 0.08f, 0f), new Vector3(0.14f, 0.16f, 1.2f), 0f, 0f);
                    for (int row = 0; row < 4; row++) for (int q = 0; q < 4 - row; q++) { float z = (q - (3 - row) * 0.5f) * 0.3f; Sweep(row % 2 == 0 ? mv : dv, row % 2 == 0 ? mt : dt, new[] { at + new Vector3(-1.0f, 0.31f + row * 0.26f, z), at + new Vector3(1.0f, 0.31f + row * 0.26f, z) }, 0.145f, false, 9); }
                    foreach (var sx in new[] { -0.7f, 0.7f }) foreach (var sz in new[] { -0.62f, 0.62f }) MBox(dv, dt, at + new Vector3(sx, 0.65f, sz), new Vector3(0.08f, 1.3f, 0.06f), 0f, 0f);
                }
            }
            foreach (var g in k.Save("SneakCover", district, false)) { var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; }
            // Tunneler's surveillance light: a braced arm on the junction's beam, a hooded head that sweeps
            var fx = new GameObject("SurveillanceLight").transform; fx.SetParent(district, false); fx.position = F.SweepAt;
            { var bk = new AK(); var (v, t) = bk.Of(m.metalDark); Sweep(v, t, new[] { new Vector3(0f, 0.15f, 0f), new Vector3(0f, 0.62f, 0f) }, 0.07f, false, 8); MBox(v, t, new Vector3(0f, 0.66f, 0f), new Vector3(0.6f, 0.1f, 0.4f), 0f, 0f); foreach (var g in bk.Save("SurveillanceMount", fx, false)) g.transform.localPosition = Vector3.zero; }
            var head = new GameObject("SurveillanceHead").transform; head.SetParent(fx, false);
            { var hk = new AK(); var (v, t) = hk.Of(m.metalDark); Append(v, t, Lathe(new[] { new Vector2(0f, -0.3f), new Vector2(0.16f, -0.28f), new Vector2(0.2f, -0.1f), new Vector2(0.2f, 0.12f), new Vector2(0.3f, 0.36f), new Vector2(0.27f, 0.36f), new Vector2(0.17f, 0.14f), new Vector2(0f, 0.1f) }, 0f, 360f, 20), Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
              Sweep(v, t, new[] { new Vector3(-0.24f, 0.2f, 0f), new Vector3(-0.24f, 0f, 0f), new Vector3(0.24f, 0f, 0f), new Vector3(0.24f, 0.2f, 0f) }, 0.03f, false, 5);
              var (gv, gt) = hk.Of(m.glow); Append(gv, gt, Lathe(new[] { new Vector2(0f, 0.13f), new Vector2(0.16f, 0.13f) }, 0f, 360f, 16), Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
              foreach (var g in hk.Save("SurveillanceHead", head, false)) g.transform.localPosition = Vector3.zero; }
            var spot = new GameObject("SurveillanceSpot").AddComponent<Light>(); spot.transform.SetParent(head, false); spot.transform.localPosition = Vector3.forward * 0.3f; spot.type = LightType.Spot; spot.range = 24f; spot.spotAngle = 24f; spot.innerSpotAngle = 14f; spot.intensity = 90f; spot.color = Color.white; spot.shadows = LightShadows.Soft;
            var add = Shader.Find("Seven/Additive") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material Beam(string name, float i) { var mat = new Material(add) { name = name }; if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", i); if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white * i); var path = "Assets/Art/Materials/" + name + ".mat"; UnityEditor.AssetDatabase.DeleteAsset(path); UnityEditor.AssetDatabase.CreateAsset(mat, path); return mat; }
            var cv = new List<Vector3>(); var ct = new List<int>(); Append(cv, ct, Lathe(new[] { new Vector2(0.18f, 0f), new Vector2(1f, 1f) }, 0f, 360f, 28), Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            var cone = MeshObject("SurveillanceCone", SaveMesh(SmoothFinish(cv, ct), "Fin_SweepCone"), Beam("Fin_sweep_cone", 0.035f), head, false).GetComponent<Renderer>();
            cone.transform.localPosition = Vector3.forward * 0.34f;
            var pv = new List<Vector3>(); var pt = new List<int>(); Append(pv, pt, Lathe(new[] { new Vector2(0.93f, 0f), new Vector2(1f, 0f) }, 0f, 360f, 40));
            var pool = MeshObject("SurveillancePool", SaveMesh(SmoothFinish(pv, pt), "Fin_SweepPool"), Beam("Fin_sweep_pool", 0.5f), district, false).GetComponent<Renderer>();
            Log($"QF46 (18): {F.Covers.Length} covers down the walkway and across the junction, the surveillance light over it at {F.SweepAt}");
            return (head, spot, cone, pool);
        }

        /// <summary>A worker's pry bar / wrench (its grip at the origin, its head along +z).</summary>
        static Mesh ScreeTool()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            Sweep(v, t, new[] { new Vector3(0f, 0f, -0.16f), new Vector3(0f, 0f, 0.46f), new Vector3(0f, 0.04f, 0.56f), new Vector3(0f, 0.13f, 0.6f) }, 0.017f, false, 8);
            foreach (var s in new[] { -1f, 1f }) Sweep(v, t, new[] { new Vector3(0f, 0.1f, 0.59f), new Vector3(s * 0.05f, 0.17f, 0.61f), new Vector3(s * 0.035f, 0.24f, 0.6f) }, 0.014f, false, 6);
            for (int i = 0; i < 4; i++) Append(v, t, Lathe(new[] { new Vector2(0.018f, -0.01f), new Vector2(0.024f, 0f), new Vector2(0.018f, 0.01f) }, 0f, 360f, 10), new Vector3(0f, 0f, -0.12f + i * 0.05f), Quaternion.Euler(90f, 0f, 0f));
            return SaveMesh(SmoothFinish(v, t), "Fin_ScreeTool");
        }
        /// <summary>The alarm lever on the damaged junction's west face: a bracket, a hinged handle; returns the grip.</summary>
        static Transform AlarmLever(MoonMats m, Transform district)
        {
            var r = new GameObject("AlarmLever").transform; r.SetParent(district, false); r.position = F.AlarmLever;
            var k = new AK(); var (v, t) = k.Of(m.metalDark); MBox(v, t, new Vector3(0.07f, -0.05f, 0f), new Vector3(0.1f, 0.44f, 0.24f), 0f, 0f);
            var (hv, ht) = k.Of(m.metal); Sweep(hv, ht, new[] { new Vector3(0.02f, -0.18f, 0f), new Vector3(-0.1f, -0.1f, 0f), new Vector3(-0.16f, 0.06f, 0f) }, 0.022f, false, 8);
            Sweep(hv, ht, new[] { new Vector3(-0.16f, 0.06f, -0.08f), new Vector3(-0.16f, 0.06f, 0.08f) }, 0.026f, false, 8);
            foreach (var g in k.Save("AlarmLever", r, false)) g.transform.localPosition = Vector3.zero;
            var grip = new GameObject("AlarmGrip").transform; grip.SetParent(r, false); grip.localPosition = new Vector3(-0.17f, 0.085f, 0f);
            return grip;
        }

        // ------------------------------------------------------------------------------------ (21) the couplings on his rig
        /// <summary>The power couplings the blades strike: two at the drill arms' shoulder joints, two on the hull's rim between them.</summary>
        static void TunnelerCouplings(Seven.TunnelerRig rig, Transform[] arms, MoonMats m, Material soft)
        {
            var list = new List<Renderer>(); int n = 0;
            void Make(Transform parent, Vector3 at, Vector3 outward)
            {
                var c = new GameObject("RigCoupling" + n).transform; c.SetParent(parent, false); c.localPosition = at; c.localRotation = Quaternion.LookRotation(outward);
                var k = new AK(); var (v, t) = k.Of(m.metal);
                Append(v, t, Lathe(new[] { new Vector2(0f, -0.06f), new Vector2(0.17f, -0.06f), new Vector2(0.19f, 0f), new Vector2(0.17f, 0.05f), new Vector2(0.12f, 0.06f), new Vector2(0.11f, 0.02f), new Vector2(0f, 0.02f) }, 0f, 360f, 18), Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
                for (int b = 0; b < 6; b++) Append(v, t, Lathe(new[] { new Vector2(0f, 0.03f), new Vector2(0.016f, 0.025f), new Vector2(0.022f, 0f) }, 0f, 360f, 6), Quaternion.Euler(0f, 0f, b * 60f) * new Vector3(0.148f, 0f, 0f) + Vector3.forward * 0.055f, Quaternion.Euler(90f, 0f, 0f));
                foreach (var g in k.Save("RigCoupling" + n, c, false)) g.transform.localPosition = Vector3.zero;
                var gv = new List<Vector3>(); var gt = new List<int>(); Append(gv, gt, Lathe(new[] { new Vector2(0f, 0.045f), new Vector2(0.07f, 0.04f), new Vector2(0.105f, 0.02f) }, 0f, 360f, 16), Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
                var core = MeshObject("RigCouplingCore" + n, SaveMesh(SmoothFinish(gv, gt), "Fin_RigCouplingCore" + n), new Material(soft) { name = "Fin_rig_coupling_" + n }, c, false); core.transform.localPosition = Vector3.zero;
                list.Add(core.GetComponent<Renderer>()); n++;
            }
            for (int i = 0; i < arms.Length; i++) { float s = arms[i].localPosition.x < 0f ? -1f : 1f; Make(arms[i], new Vector3(s * 0.3f, 0f, 0f), new Vector3(s, 0.1f, 0.25f)); Make(arms[i], new Vector3(0f, -0.02f, 0.31f), new Vector3(0f, 0.15f, 1f)); }
            foreach (var s in new[] { -1f, 1f }) Make(rig.Hull, new Vector3(s * 0.55f, rig.DeckTop + 0.16f, 1.45f), new Vector3(s * 0.2f, 0.5f, 1f));
            rig.Couplings = list.ToArray();
            Log($"QF46 (21): {list.Count} power couplings on Tunneler's rig (the drill arms' joints and the front of the deck)");
        }
    }
}
