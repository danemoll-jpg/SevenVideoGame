using System.Collections.Generic;
using UnityEngine;
using V = Seven.VenusLayout;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF71 (2, Dan): the great tree - the one great ancient tree right outside the temple entrance, beside the walk in: clearly the oldest
    /// thing in the gardens. A massive flared trunk of twisted strands, buttress roots spreading out and running under the walk's paving,
    /// the garden's grown arches curving out from it (one high over the walk), broad limbs and a broadleaf canopy over the walk. It is the
    /// sapling of the second vision (vision_02_venus.mp4: the young broadleaf tree in the fresh earth), grown.
    /// </summary>
    public static partial class FightDemoBuilder
    {
        /// <summary>True when a court tree at this spot would stand inside the great tree, its roots or an arch's foot (left out).</summary>
        static bool NearGreatTree(Vector3 p)
        {
            var c = V.GreatTreeAt;
            if (new Vector2(p.x - c.x, p.z - c.z).magnitude < 8.5f) return true;
            foreach (var f in V.GreatTreeArchFeet) if (new Vector2(p.x - f.x, p.z - f.z).magnitude < 3.2f) return true;
            return false;
        }

        static void GreatTreePads(List<Vector3> pads)
        {
            pads.Add(new Vector3(V.GreatTreeAt.x, V.GreatTreeAt.z, 3.3f));
            foreach (var f in V.GreatTreeArchFeet) pads.Add(new Vector3(f.x, f.z, 0.9f));
        }

        static Transform BuildGreatTree(Transform world, VenusMats m)
        {
            var root = new GameObject("GreatTree").transform; root.SetParent(world, false);
            var bark = Dissolve("Venus_great_bark", Gray(0.2f), 0.12f, false);
            var barkLight = Dissolve("Venus_great_bark_light", Gray(0.3f), 0.12f, false);
            var q = new System.Random(71); float R() => (float)q.NextDouble();
            var C = V.GreatTreeAt; float H = V.GreatTreeTrunkTop;

            // ---- the trunk: a core and five strands twisting round it (old growth), flaring at the foot
            var tv = new List<Vector3>(); var tt = new List<int>();
            Vector3 Axis(float u) => C + Vector3.up * (H * u - 1.6f * (1f - u)) + new Vector3(0.6f, 0f, -0.4f) * Mathf.Sin(u * Mathf.PI * 0.9f);
            Stem(tv, tt, new[] { Axis(0f), Axis(0.25f), Axis(0.55f), Axis(0.8f), Axis(1f) }, 2.15f, 1.2f, 18, 5);
            for (int s = 0; s < 5; s++)
            {
                float a0 = s * 72f + 12f; var pts = new List<Vector3>();
                for (int k = 0; k <= 8; k++)
                {
                    float u = k / 8f, a = (a0 + u * 150f) * Mathf.Deg2Rad, rr = Mathf.Lerp(2.15f, 1.15f, Mathf.Pow(u, 0.6f));
                    pts.Add(Axis(u * 0.97f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rr * 0.78f);
                }
                Stem(tv, tt, pts, 1.1f, 0.55f, 10, 4);
            }
            // buttress roots: flaring out of the trunk and down into the ground; the ones toward the walk (+x) run on under its paving
            for (int i = 0; i < 9; i++)
            {
                float a = (i * 40f + 8f + (R() - 0.5f) * 14f) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float len = 5.5f + R() * 3.5f; if (d.z > 0.6f) len = 3.6f;          // short toward the temple front
                if (d.x > 0.5f) len = Mathf.Max(len, (V.TempleWalkX0 + 2.5f - C.x) / Mathf.Max(0.5f, d.x));   // on under the walk
                var pts = new[] { Axis(0.12f) + d * 1.2f, C + d * 2.4f + Vector3.up * 1.0f, C + d * (len * 0.55f) + Vector3.up * 0.28f, C + d * len + Vector3.down * 0.4f };
                // under the walk: never above its paving (the walk is flat at y 0 from TempleWalkX0)
                for (int k = 2; k < 4; k++) if (pts[k].x > V.TempleWalkX0 - 0.6f) pts[k].y = Mathf.Min(pts[k].y, -0.32f);
                Stem(tv, tt, pts, 0.85f, 0.14f, 9, 5);
            }
            // the limbs: broad, rising and spreading (never into the temple front, north), each forking twice
            var limbEnds = new List<(Vector3 at, Vector3 dir, float size)>();
            float[] limbDeg = { -150f, -105f, -60f, -15f, 25f, 160f, 200f };
            for (int i = 0; i < limbDeg.Length; i++)
            {
                float a = (limbDeg[i] + (R() - 0.5f) * 12f) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float u0 = 0.62f + R() * 0.3f, reach = 6.5f + R() * 3f, rise = 4.5f + R() * 3f;
                var a0p = Axis(u0); var mid = a0p + d * reach * 0.5f + Vector3.up * rise * 0.7f; var end = a0p + d * reach + Vector3.up * rise;
                Stem(tv, tt, new[] { a0p - d * 0.6f, a0p + d * 1.2f + Vector3.up * 0.6f, mid, end }, 0.85f, 0.32f, 10, 4);
                for (int f = 0; f < 3; f++)
                {
                    var side = Vector3.Cross(Vector3.up, d) * (f - 1) * 0.9f;
                    var fd = (d + side + Vector3.up * (0.25f + R() * 0.3f)).normalized; var fe = end + fd * (2.4f + R() * 1.8f);
                    Stem(tv, tt, new[] { end, Vector3.Lerp(end, fe, 0.5f) + Vector3.up * 0.4f, fe }, 0.3f, 0.1f, 7, 3);
                    limbEnds.Add((fe, fd, 1f + R() * 0.4f));
                }
                limbEnds.Add((end, d, 1.2f));
            }
            // the crown's top: two leaders
            for (int i = 0; i < 2; i++) { var d = Quaternion.Euler(0f, i * 170f + 40f, 0f) * Vector3.forward; var e = Axis(1f) + d * 2.5f + Vector3.up * 5f; Stem(tv, tt, new[] { Axis(0.93f), Axis(1f) + Vector3.up * 1.5f, e }, 0.7f, 0.22f, 9, 4); limbEnds.Add((e, (d + Vector3.up).normalized, 1.3f)); }
            MeshObject("Trunk", SaveMesh(SmoothFinish(tv, tt), "Venus_GreatTreeTrunk"), bark, root);

            // ---- the canopy: broad leaves (the vision sapling's paired leaves, grown) in clusters round every branch end
            var lv = new List<Vector3>(); var lt = new List<int>();
            foreach (var (at, dir, size) in limbEnds)
            {
                int n = 26 + q.Next(10);
                for (int k = 0; k < n; k++)
                {
                    var off = new Vector3(R() - 0.5f, (R() - 0.35f) * 0.8f, R() - 0.5f) * 3.4f * size;
                    var ld = (new Vector3(R() - 0.5f, 0.15f + R() * 0.5f, R() - 0.5f) + dir * 0.4f).normalized;
                    Leaf(lv, lt, at + off, ld, 0.95f * size, 0.5f * size, 0.45f, 4);
                }
            }
            MeshObject("Canopy", SaveMesh(SmoothFinish(lv, lt), "Venus_GreatTreeCanopy"), m.leafDark, root, false);

            // ---- the garden's grown arches, curving out of the trunk (the walk's arch is high: >= 7.4 m over the paving)
            var av = new List<Vector3>(); var at2 = new List<int>();
            var f0 = V.GreatTreeArchFeet;
            Tube(av, at2, new[] { Axis(0.3f) + Vector3.right * 1.2f, C + new Vector3(4.6f, 7.4f, 0.3f), new Vector3(30f, 8.9f, C.z + 1.0f), new Vector3(36.0f, 7.4f, C.z + 1.7f), f0[0] + Vector3.up * 3.2f, f0[0] + Vector3.down * 0.5f }, 0.7f, 0.42f, 12, 8);
            Tube(av, at2, new[] { Axis(0.28f) + Vector3.left * 1.2f, C + new Vector3(-4f, 6.2f, -0.6f), Vector3.Lerp(C, f0[1], 0.7f) + Vector3.up * 5.2f, f0[1] + Vector3.up * 2.4f, f0[1] + Vector3.down * 0.5f }, 0.62f, 0.38f, 12, 7);
            Tube(av, at2, new[] { Axis(0.32f) + Vector3.back * 1.1f, C + new Vector3(-0.8f, 6.8f, -4.2f), Vector3.Lerp(C, f0[2], 0.7f) + Vector3.up * 5.4f, f0[2] + Vector3.up * 2.4f, f0[2] + Vector3.down * 0.5f }, 0.62f, 0.38f, 12, 7);
            MeshObject("GrownArches", SaveMesh(SmoothFinish(av, at2), "Venus_GreatTreeArches"), barkLight, root);

            Debug.Log($"FIRST TREE (QF71 2) built: the great tree at ({C.x:0.0}, {C.z:0.0}), trunk to {H:0} m, {limbEnds.Count} branch ends, three grown arches (feet {f0[0]}, {f0[1]}, {f0[2]}), the walk's arch >= 7.4 m over the paving");
            return root;
        }
    }
}
