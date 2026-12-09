using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF64 (Dan approved the Meshy models, 2026-12-08): every racer's own vehicle from Dan's art (Art/Reference/vehicles -> Meshy
    /// image-to-3D -> Tools/Blender/qf64_export.py -> Art/Export/qf64/<name>/<name>.fbx, nose to +z, underside at y 0, the base colour as
    /// grey + a glow mask of the bright accent strips). Here each becomes a template like the ShiftStorm jets: the grey body, the glowing
    /// strips split onto the white emissive material ("glow = white emission"), and the rider's points from Tools/Model/qf64_points.json
    /// (seat / grips / feet read off the measured grids; the seat and feet dropped onto the mesh itself). Special parts: the Tunneler's
    /// drill cone is its own mesh about its own axis (it spins with speed: GcDrillSpin); the aquarium's tank walls are real glass (the
    /// young Cetacean swims inside, GcTankSwimmer) - Meshy painted the glass opaque.
    /// Duchess keeps her racer #8 and 7 her bike (Dan).
    /// </summary>
    public static partial class FightDemoBuilder
    {
        /// <summary>The racer index -> its model's name (GcStats.All order).</summary>
        static readonly string[] GcOwnNames = { null, null, "tunneler_rig", "nela_skimmer", "viper_bike", "scree_bike", "ratwing_jet", "panther_pod", "wormmaster_sled", "mars_tandem", "elarim_glider", "cetacean_aquarium", "machinist_rig" };

        [System.Serializable] class QfPoint { public string vehicle, point; public float[] at; public bool ray; }
        [System.Serializable] class QfPoints { public QfPoint[] items; }

        static void BuildGcOwnVehicles(Transform tpl, Seven.GcGame g)
        {
            g.OwnTpl = new GameObject[Seven.GcStats.All.Length];
            var path = Path.Combine(RepoRoot, "Tools", "Model", "qf64_points.json");
            var pts = File.Exists(path) ? JsonUtility.FromJson<QfPoints>(File.ReadAllText(path)) : null;
            int made = 0;
            for (int i = 0; i < GcOwnNames.Length; i++)
            {
                if (GcOwnNames[i] == null) continue;
                g.OwnTpl[i] = GcOwnVehicle(tpl, GcOwnNames[i], pts != null ? pts.items.Where(p => p.vehicle == GcOwnNames[i]).ToArray() : new QfPoint[0]);
                if (g.OwnTpl[i] != null) made++;
            }
            Log($"GC OWN VEHICLES (QF64): {made} / {GcOwnNames.Count(n => n != null)} built from Dan's approved Meshy models");
        }

        static GameObject GcOwnVehicle(Transform parent, string name, QfPoint[] points)
        {
            var src = Path.Combine(RepoRoot, "Art", "Export", "qf64", name);
            if (!File.Exists(Path.Combine(src, name + ".fbx"))) { Log($"GC OWN VEHICLE (QF64): {name}.fbx missing (run Tools/Blender/qf64_export.py) - the stand-in stays"); return null; }
            var dir = GenDir + "/QF64"; Directory.CreateDirectory(Path.Combine(ProjectRoot, dir));
            var fbx = dir + "/" + name + ".fbx"; var grayPath = dir + "/" + name + "_gray.png";
            File.Copy(Path.Combine(src, name + ".fbx"), Path.Combine(ProjectRoot, fbx), true);
            File.Copy(Path.Combine(src, "Textures", name + "_gray.png"), Path.Combine(ProjectRoot, grayPath), true);
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceSynchronousImport); AssetDatabase.ImportAsset(grayPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            imp.animationType = ModelImporterAnimationType.None; imp.importAnimation = false; imp.isReadable = true; imp.globalScale = 1f;
            imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.importNormals = ModelImporterNormals.Import; imp.SaveAndReimport();

            var body = TexturedMat("Gc_" + name, grayPath, 0.5f, 0.35f);
            var glow = Dissolve("Gc_" + name + "_glow", Gray(0.92f), 0.5f, false); glow.SetColor("_EmissionColor", Color.white * 1.35f); EditorUtility.SetDirty(glow);
            var mask = new Texture2D(2, 2, TextureFormat.RGBA32, false); bool haveMask = mask.LoadImage(File.ReadAllBytes(Path.Combine(src, "Textures", name + "_glow.png")));

            var r = new GameObject(name + "Tpl").transform; r.SetParent(parent, false);
            var visual = new GameObject("Visual").transform; visual.SetParent(r, false);
            var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); model.name = name + "Model"; model.transform.SetParent(visual, false);
            var mf = model.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault();
            if (mf == null || mf.sharedMesh == null) { Log($"GC OWN VEHICLE (QF64): {name} has no mesh"); return null; }
            var mt = mf.transform;
            // the mesh in the vehicle's own space (the visual's), so every test below is in the measured grid's metres
            var src0 = mf.sharedMesh; var lv = src0.vertices.Select(v => visual.InverseTransformPoint(mt.TransformPoint(v))).ToArray();
            var uv = src0.uv; var tris = src0.triangles;
            bool Glowing(int a, int b, int c)
            {
                if (!haveMask || uv == null || uv.Length != lv.Length) return false;
                // the Elarim glider: its white petals' veins would speckle - only the lantern flowers hanging under it glow
                if (name == "elarim_glider" && Mathf.Max(lv[a].y, Mathf.Max(lv[b].y, lv[c].y)) > 0.7f) return false;
                float S(Vector2 u) => mask.GetPixelBilinear(u.x, u.y).r;
                return S((uv[a] + uv[b] + uv[c]) / 3f) * 2f + S(uv[a]) + S(uv[b]) + S(uv[c]) >= 2.6f;
            }
            // the aquarium's glass: the tank's walls (inside its box, outside the metal bands, below the top rail)
            bool IsAquarium = name == "cetacean_aquarium";
            bool Glass(Vector3 c) => IsAquarium && Mathf.Abs(c.x) < AqHalfW && c.y > AqY0 && c.y < AqY1 && c.z > AqZ0 && c.z < AqZ1 && !AqBands.Any(bz => Mathf.Abs(c.z - bz) < 0.09f);
            // the Tunneler's drill cone: everything ahead of the body's front plate
            bool IsDrill = name == "tunneler_rig";
            var bodyT = new List<int>(); var glowT = new List<int>(); var glassT = new List<int>(); var drillT = new List<int>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2]; var cen = (lv[a] + lv[b] + lv[c]) / 3f;
                if (IsDrill && Mathf.Min(lv[a].z, Mathf.Min(lv[b].z, lv[c].z)) > DrillFrontZ) drillT.AddRange(new[] { a, b, c });
                else if (Glass(cen)) glassT.AddRange(new[] { a, b, c });
                else (Glowing(a, b, c) ? glowT : bodyT).AddRange(new[] { a, b, c });
            }
            Object.DestroyImmediate(mask);
            Mesh Part(List<int> body0, List<int> glow0, string meshName)
            {
                var m = new Mesh { indexFormat = lv.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.vertices = src0.vertices; m.normals = src0.normals; m.uv = uv; if (src0.tangents != null && src0.tangents.Length == lv.Length) m.tangents = src0.tangents;
                m.subMeshCount = 2; m.SetTriangles(body0, 0); m.SetTriangles(glow0, 1); m.RecalculateBounds();
                return SaveMesh(m, meshName);
            }
            mf.sharedMesh = Part(bodyT, glowT, "Gc_own_" + name);
            mf.GetComponent<MeshRenderer>().sharedMaterials = new[] { body, glow };
            string extra = "";
            if (glassT.Count > 0)
            {
                // the glass walls as their own renderer (the bubble glass: see-through, a soft white rim)
                var gm = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; gm.vertices = src0.vertices; gm.normals = src0.normals; gm.uv = uv; gm.SetTriangles(glassT, 0); gm.RecalculateBounds();
                var go = new GameObject(name + "_Glass"); go.transform.SetParent(mt, false);
                go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(gm, "Gc_own_" + name + "_glass"); var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = BubbleMat(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                extra += $", glass walls {glassT.Count / 3} triangles";
            }
            if (drillT.Count > 0)
            {
                // the cone's axis: from the middle of its base ring to its tip; its pivot there, the mesh re-centred on it
                var dv = drillT.Distinct().Select(k => lv[k]).ToList();
                var tip = dv.OrderByDescending(v => v.z).First(); var baseRing = dv.Where(v => v.z < DrillFrontZ + 0.12f).ToList();
                var baseC = baseRing.Count > 0 ? new Vector3(baseRing.Average(v => v.x), baseRing.Average(v => v.y), baseRing.Average(v => v.z)) : tip - Vector3.forward;
                var axis = (tip - baseC).normalized;
                var pivot = new GameObject("DrillCone").transform; pivot.SetParent(visual, false); pivot.localPosition = baseC; pivot.localRotation = Quaternion.LookRotation(axis, Vector3.up);
                var map = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nt = new List<int>();
                var norms = src0.normals;
                foreach (var k in drillT)
                {
                    if (!map.TryGetValue(k, out int j)) { j = nv.Count; map[k] = j; nv.Add(pivot.InverseTransformPoint(visual.TransformPoint(lv[k]))); nn.Add(pivot.InverseTransformDirection(mt.TransformDirection(norms[k])).normalized); nu.Add(uv[k]); }
                    nt.Add(j);
                }
                var cm = new Mesh(); cm.SetVertices(nv); cm.SetNormals(nn); cm.SetUVs(0, nu); cm.SetTriangles(nt, 0); cm.RecalculateBounds();
                var cg = new GameObject("DrillConeMesh"); cg.transform.SetParent(pivot, false);
                cg.AddComponent<MeshFilter>().sharedMesh = SaveMesh(cm, "Gc_own_" + name + "_drill"); cg.AddComponent<MeshRenderer>().sharedMaterial = body;
                pivot.gameObject.AddComponent<Seven.GcDrillSpin>();
                extra += $", drill cone {drillT.Count / 3} triangles about its own axis (base {baseC}, tip {tip})";
            }
            // the rider's points (dropped onto the mesh where asked)
            var placed = new List<string>();
            foreach (var p in points)
            {
                var at = new Vector3(p.at[0], p.at[1], p.at[2]); string how = "";
                if (p.ray)
                {
                    float best = float.MaxValue; var o = at + Vector3.up * 0.3f;
                    for (int i = 0; i < tris.Length; i += 3)
                        if (RayDown(o, lv[tris[i]], lv[tris[i + 1]], lv[tris[i + 2]], out float d) && d < best) best = d;
                    if (best < 0.9f + 0.3f) { at = o + Vector3.down * best; how = " (on the mesh)"; } else how = " (NO SURFACE below - as written)";
                }
                var t = new GameObject(p.point).transform; t.SetParent(visual, false); t.localPosition = at; t.localRotation = Quaternion.identity;
                if (p.point == "Water")
                {
                    // the water's surface inside the tank (bubble glass: a bright sheen), tilted by GcTankSwimmer's slosh
                    var sheet = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(sheet.GetComponent<Collider>()); sheet.name = name + "_WaterTop"; sheet.transform.SetParent(t, false);
                    sheet.transform.localPosition = new Vector3(0f, 0f, (AqZ0 + AqZ1) * 0.5f - at.z); sheet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    sheet.transform.localScale = new Vector3(AqHalfW * 1.8f, (AqZ1 - AqZ0) * 0.94f, 1f); sheet.GetComponent<Renderer>().sharedMaterial = BubbleMat();
                }
                placed.Add($"{p.point} {at.x:0.00},{at.y:0.00},{at.z:0.00}{how}");
            }
            GcGround(visual, name + " (QF64 own vehicle)");
            var rs = visual.GetComponentsInChildren<Renderer>(true); var bb = rs[0].bounds; foreach (var rr in rs) bb.Encapsulate(rr.bounds);
            Log($"GC OWN VEHICLE (QF64): {name} - {bb.size.x:0.00} x {bb.size.y:0.00} x {bb.size.z:0.00} m, {tris.Length / 3} triangles, glowing strips {glowT.Count / 3}{extra}; points: {string.Join("; ", placed)}");
            return r.gameObject;
        }
        /// <summary>The aquarium's tank box (read off the measured grids) and the metal bands round it that stay metal.</summary>
        const float AqHalfW = 0.64f, AqY0 = 0.56f, AqY1 = 1.53f, AqZ0 = -1.42f, AqZ1 = 2.6f;
        static readonly float[] AqBands = { -1.12f };   // QF64: the band at the dome (z 1.76) stays glass - cut there, the dome was a separate round piece (BLOB PROPS)
        /// <summary>The Tunneler rig's body ends here: the drill cone is everything wholly ahead of it.</summary>
        const float DrillFrontZ = 1.0f;

        /// <summary>A ray straight down from o: the distance to the triangle (both faces), if it hits.</summary>
        static bool RayDown(Vector3 o, Vector3 a, Vector3 b, Vector3 c, out float d)
        {
            d = 0f;
            // barycentric in the xz plane, then the height
            var v0 = new Vector2(c.x - a.x, c.z - a.z); var v1 = new Vector2(b.x - a.x, b.z - a.z); var v2 = new Vector2(o.x - a.x, o.z - a.z);
            float d00 = Vector2.Dot(v0, v0), d01 = Vector2.Dot(v0, v1), d02 = Vector2.Dot(v0, v2), d11 = Vector2.Dot(v1, v1), d12 = Vector2.Dot(v1, v2);
            float den = d00 * d11 - d01 * d01; if (Mathf.Abs(den) < 1e-12f) return false;
            float u = (d11 * d02 - d01 * d12) / den, v = (d00 * d12 - d01 * d02) / den;
            if (u < 0f || v < 0f || u + v > 1f) return false;
            float y = a.y + u * (c.y - a.y) + v * (b.y - a.y);
            d = o.y - y; return d >= 0f;
        }
    }
}
