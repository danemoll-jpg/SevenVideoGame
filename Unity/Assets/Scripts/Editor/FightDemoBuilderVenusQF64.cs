using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF64 (3) (Dan approved the model, 2026-12-08): the Venus flyers - Dan's small four-winged garden creature (Art/Reference/vehicles/
    /// venus_flyer.png -> Meshy -> Tools/Blender/qf64_export.py -> Art/Export/qf64/venus_flyer) replaces the flat kite birds over the
    /// gardens and the landing ground. The one mesh is split into its body and its two wing pairs (everything out past the slim body),
    /// each pair on a pivot at its root: VenusFlyer beats them (a flap, then a glide). Its eyes / wing veins stay the grey of its texture.
    /// </summary>
    public static partial class FightDemoBuilder
    {
        static Mesh _flyerBody, _flyerWingL, _flyerWingR; static Vector3 _flyerRootL, _flyerRootR; static Material _flyerMat; static float _flyerSpan;

        /// <summary>A Venus flyer at this wingspan (m), or null if the model isn't exported (the kites stay).</summary>
        static GameObject VenusFlyerModel(Transform parent, string name, float span)
        {
            if (_flyerBody == null && !LoadFlyer()) return null;
            var root = new GameObject(name); root.transform.SetParent(parent, false);
            var body = new GameObject("Body"); body.transform.SetParent(root.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = _flyerBody; var br = body.AddComponent<MeshRenderer>(); br.sharedMaterial = _flyerMat; br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var (n, m, at) in new[] { ("WingL", _flyerWingL, _flyerRootL), ("WingR", _flyerWingR, _flyerRootR) })
            {
                var p = new GameObject(n).transform; p.SetParent(root.transform, false); p.localPosition = at;
                var w = new GameObject(n + "Mesh"); w.transform.SetParent(p, false); w.transform.localPosition = -at;
                w.AddComponent<MeshFilter>().sharedMesh = m; var wr = w.AddComponent<MeshRenderer>(); wr.sharedMaterial = _flyerMat; wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            root.transform.localScale = Vector3.one * (span / Mathf.Max(0.05f, _flyerSpan));
            return root;
        }

        static bool LoadFlyer()
        {
            const string name = "venus_flyer";
            var src = Path.Combine(RepoRoot, "Art", "Export", "qf64", name);
            if (!File.Exists(Path.Combine(src, name + ".fbx"))) { Log("VENUS FLYER (QF64 3): venus_flyer.fbx missing - the kite birds stay"); return false; }
            var dir = GenDir + "/QF64"; Directory.CreateDirectory(Path.Combine(ProjectRoot, dir));
            var fbx = dir + "/" + name + ".fbx"; var grayPath = dir + "/" + name + "_gray.png";
            File.Copy(Path.Combine(src, name + ".fbx"), Path.Combine(ProjectRoot, fbx), true);
            File.Copy(Path.Combine(src, "Textures", name + "_gray.png"), Path.Combine(ProjectRoot, grayPath), true);
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceSynchronousImport); AssetDatabase.ImportAsset(grayPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            imp.animationType = ModelImporterAnimationType.None; imp.importAnimation = false; imp.isReadable = true; imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.SaveAndReimport();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
            if (mf == null) return false;
            var m = mf.sharedMesh; var v = m.vertices.Select(x => mf.transform.localToWorldMatrix.MultiplyPoint3x4(x)).ToArray(); var nr = m.normals; var uv = m.uv; var tr = m.triangles;
            // the slim body is the middle; a triangle wholly out past it belongs to that side's wing pair
            float half = FlyerBodyHalf * (v.Max(x => x.x) - v.Min(x => x.x));
            var body = new List<int>(); var wl = new List<int>(); var wr = new List<int>();
            for (int i = 0; i < tr.Length; i += 3)
            {
                float mn = Mathf.Min(v[tr[i]].x, Mathf.Min(v[tr[i + 1]].x, v[tr[i + 2]].x)), mx = Mathf.Max(v[tr[i]].x, Mathf.Max(v[tr[i + 1]].x, v[tr[i + 2]].x));
                (mx < -half ? wl : mn > half ? wr : body).AddRange(new[] { tr[i], tr[i + 1], tr[i + 2] });
            }
            Mesh Part(List<int> t, string n)
            {
                var map = new Dictionary<int, int>(); var pv = new List<Vector3>(); var pn = new List<Vector3>(); var pu = new List<Vector2>(); var pt = new List<int>();
                foreach (var k in t) { if (!map.TryGetValue(k, out int j)) { j = pv.Count; map[k] = j; pv.Add(v[k]); pn.Add(nr != null && nr.Length == v.Length ? nr[k] : Vector3.up); pu.Add(uv != null && uv.Length == v.Length ? uv[k] : Vector2.zero); } pt.Add(j); }
                var pm = new Mesh(); pm.SetVertices(pv); pm.SetNormals(pn); pm.SetUVs(0, pu); pm.SetTriangles(pt, 0); pm.RecalculateBounds();
                return SaveMesh(pm, n);
            }
            Vector3 Root(List<int> t, float sgn)
            {
                // where the wings meet the body: the wing vertices nearest the middle
                var near = t.Distinct().Select(k => v[k]).OrderBy(x => Mathf.Abs(x.x)).Take(24).ToList();
                return near.Count > 0 ? new Vector3(sgn * half, near.Average(x => x.y), near.Average(x => x.z)) : new Vector3(sgn * half, 0.2f, 0f);
            }
            _flyerBody = Part(body, "Venus_flyer_body"); _flyerWingL = Part(wl, "Venus_flyer_wingL"); _flyerWingR = Part(wr, "Venus_flyer_wingR");
            _flyerRootL = Root(wl, -1f); _flyerRootR = Root(wr, 1f); _flyerSpan = v.Max(x => x.x) - v.Min(x => x.x);
            _flyerMat = TexturedMat("Venus_flyer", grayPath, 0.45f, 0f);
            Log($"VENUS FLYER (QF64 3): Dan's flyer split - body {body.Count / 3}, left wings {wl.Count / 3}, right wings {wr.Count / 3} triangles (wing roots {_flyerRootL} / {_flyerRootR}), span {_flyerSpan:0.00} m as exported");
            return wl.Count > 0 && wr.Count > 0;
        }
        /// <summary>The body's half-width as a share of the span (the front view: the slim body is ~12 % of the wingspan).</summary>
        const float FlyerBodyHalf = 0.06f;
    }
}
