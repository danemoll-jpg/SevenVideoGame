using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>
    /// BLOB PROPS (QF46 6): Dan's dark lumps, for the fourth time - each time the check searched for one generator's name in some of the
    /// files. Now it looks at the geometry:
    ///  - every scene, as it is saved (the scene-saving event, so no builder can forget to call it; Grand Circuit, the demos and the
    ///    cave too), and the prefabs of the views, the holograms and the saucer: every mesh in it, switched off or not (the Grand
    ///    Circuit's seven worlds), goes through <see cref="Seven.BlobShape"/>. Noisy lumps, smooth balls of 0.8 m and more (0.5 m in
    ///    natural materials), bare gumdrops and heaps of small balls fail in ANY material, unless the object is on the list
    ///    (<see cref="Seven.BlobShape.Allowed"/>, shared with the check while playing). Merged meshes are taken apart into their pieces.
    ///  - the same scene: loose-looking solid pieces of those materials that touch nothing at all (within 8 cm) fail as floating;
    ///  - once per build, the source (Editor AND Runtime): no caller or copy of the old generators, and no other "ball of points
    ///    pushed about at random".
    /// What code makes while playing is checked by the same shape test in every check run (<see cref="Seven.BlobWatch"/>).
    /// Reports: Docs/Previews/qf46/blob_props_&lt;scene&gt;.txt.
    /// </summary>
    public static partial class FightDemoBuilder
    {
        [InitializeOnLoadMethod]
        static void HookBlobScene() { EditorSceneManager.sceneSaving -= BlobSceneCheck; EditorSceneManager.sceneSaving += BlobSceneCheck; }

        static void BlobSceneCheck(UnityEngine.SceneManagement.Scene scene, string path)
        {
            if (!Application.isBatchMode || !AllScenes.Contains(path)) return;
            var name = Path.GetFileNameWithoutExtension(path);
            try { BlobScene(scene, name); } catch (System.Exception e) { var l = $"BLOB PROPS (QF46 6) {name}: threw {e}"; Log(l); BuildFailures.Add(l); }
        }

        static void BlobScene(UnityEngine.SceneManagement.Scene scene, string name) { BlobRoots(scene.GetRootGameObjects(), name, name, true); BlobSourceOnce(); }

        /// <summary>The prefabs shown away from their scenes: the window / exterior views, the holograms, the saucer (inside: the cutaway
        /// set). Once per full build.</summary>
        static void BlobPrefabs()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources", "Assets/Saucer" }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)); if (go == null) continue;
                // (a view is made of its level's own objects: that level's list applies; the saucer's for the saucer)
                int cut = go.name.IndexOf('_'); string level = cut > 0 ? go.name.Substring(cut + 1) : "saucer";
                string scene = level == "moon" ? "Chapter1" : char.ToUpperInvariant(level[0]) + level.Substring(1);
                try { BlobRoots(new[] { go }, go.name, scene, false); } catch (System.Exception e) { var l = $"BLOB PROPS (QF46 6) {go.name}: threw {e}"; Log(l); BuildFailures.Add(l); }
            }
        }

        static void BlobRoots(GameObject[] roots, string name, string listFor, bool floats)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var bad = new Dictionary<string, (int n, string first)>(); var allowed = new Dictionary<string, int>(); var cache = new Dictionary<string, List<Seven.BlobShape.Piece>>();
            var bodies = new List<Seven.BlobShape.Body>(); var balls = new List<Seven.BlobShape.Ball>(); int meshes = 0;
            void Bad(string key, string detail) { bad.TryGetValue(key, out var b); bad[key] = (b.n + 1, b.n == 0 ? detail : b.first); }
            foreach (var r in roots.SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)))
            {
                var mf = r.GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null; if (m == null || !m.isReadable || r.sharedMaterial == null) continue;
                // generated meshes and Unity's own sphere / capsule; imported models (the cats, the bike) are sculpted, not generated
                var asset = AssetDatabase.GetAssetPath(m); bool model = asset.StartsWith("Assets/") && !asset.EndsWith(".asset");
                var mat = r.sharedMaterial; var s = r.transform.lossyScale; string path = r.transform.parent != null ? r.transform.parent.name + "/" + r.name : r.name;
                if (path.StartsWith("JetstreamModel/") || path.StartsWith("ScramblerModel/")) model = true;      // the ShiftStorm jets: sculpted models, kept as mesh assets
                if (!model)
                {
                    meshes++; string key = $"{m.GetHashCode()}|{s.x:0.000}|{s.y:0.000}|{s.z:0.000}";
                    if (!cache.TryGetValue(key, out var found)) cache[key] = found = Seven.BlobShape.Blobs(m, s);
                    var ok = found.Count == 0 ? default : Seven.BlobShape.Allowed.FirstOrDefault(a => (a.scene == "*" || a.scene == listFor) && (r.name.Contains(a.name) || a.name.StartsWith("GcToy_") && path.Contains(a.name)));
                    foreach (var p in found)
                    {
                        var at = r.transform.TransformPoint(new Vector3(p.Centre.x / Mathf.Max(1e-4f, s.x), p.Centre.y / Mathf.Max(1e-4f, s.y), p.Centre.z / Mathf.Max(1e-4f, s.z)));
                        if (ok.why == null && p.Smooth) balls.Add(new Seven.BlobShape.Ball { Name = path, Mat = mat.name, Centre = at, Half = (p.Max - p.Min) * 0.5f });
                        if (!Seven.BlobShape.Fails(p, mat.name)) continue;
                        if (!p.Noisy && ok.why != null) { allowed.TryGetValue(ok.why, out int c); allowed[ok.why] = c + 1; continue; }
                        Bad($"{(p.Noisy ? "noisy lump" : p.Smooth ? "smooth ball" : "bare gumdrop")} '{path}' ({mat.name})", $"at {at}: {p}");
                    }
                }
                if (!floats) continue;
                // the floating check sees what is there when the scene opens (grass blades hold nothing up)
                if (!r.enabled || !r.gameObject.activeInHierarchy || mat.shader == null || mat.shader.name.Contains("Grass") || mat.shader.name.Contains("Additive")) continue;
                var to = r.transform.localToWorldMatrix; var v = m.vertices; var lo = Vector3.positiveInfinity; var hi = Vector3.negativeInfinity;
                for (int i = 0; i < v.Length; i++) { v[i] = to.MultiplyPoint3x4(v[i]); lo = Vector3.Min(lo, v[i]); hi = Vector3.Max(hi, v[i]); }
                if (v.Length > 0 && Enumerable.Range(0, m.subMeshCount).All(q => m.GetTopology(q) == MeshTopology.Triangles))
                    bodies.Add(new Seven.BlobShape.Body { Name = path, Mat = mat.name, V = v, T = m.triangles, Min = lo, Max = hi, Loose = asset.EndsWith(".asset") && Seven.BlobShape.NaturalMaterial(mat.name) });
            }
            foreach (var h in Seven.BlobShape.Heaps(balls)) Bad($"heap of balls '{h[0].Name}' ({h[0].Mat})", $"{h.Count} balls at {h[0].Centre}");
            int lumps = bad.Values.Sum(b => b.n); long shapeMs = clock.ElapsedMilliseconds;
            var floating = Seven.BlobShape.Floating(bodies, 0.08f, out int loose);
            foreach (var (b, p) in floating) Bad($"floating '{b.Name}' ({b.Mat})", $"{p.Size:0.00} m at {p.Centre}: touches nothing");
            bool fail = bad.Count > 0;
            var head = $"BLOB PROPS (QF46 6) {name}: {meshes} meshes, lumps / balls / gumdrops / heaps in any material {lumps}, floating {floating.Count} of {loose} loose pieces (both must be 0)" +
                       $"{(allowed.Count > 0 ? ", allowed: " + string.Join(", ", allowed.Select(a => $"{a.Value} ({a.Key})")) : "")} [{shapeMs} + {clock.ElapsedMilliseconds - shapeMs} ms] - {(fail ? "FAIL: " + string.Join("; ", bad.Take(6).Select(b => $"{b.Value.n} x {b.Key} {b.Value.first}")) : "PASS")}";
            var sb = new StringBuilder(head + "\n"); foreach (var b in bad.OrderByDescending(b => b.Value.n)) sb.AppendLine($"  {b.Value.n} x {b.Key} - first {b.Value.first}");
            var dir = Path.Combine(RepoRoot, "Docs", "Previews", "qf46"); Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, $"blob_props_{name}.txt"), sb.ToString());
            Log(head); if (fail) BuildFailures.Add(head);
        }

        static bool _blobSource;
        /// <summary>Every build, a partial one too (it runs with the first scene saved).</summary>
        static void BlobSourceOnce() { if (_blobSource) return; _blobSource = true; BlobCheck(); }

        /// <summary>The source, Editor and Runtime: what would bring a lump back, "file:line what".</summary>
        static List<string> BlobSources(out int files)
        {
            var bad = new List<string>(); files = 0;
            // (written in two halves so that this file does not find itself)
            var old = new Regex(@"\bLum" + @"p\s*\(|\bMarkers\s*\.\s*Roc" + @"k\b|\bMesh\s+Roc" + @"k\s*\(");
            var ball = new Regex(@"Sin\(\s*th\s*\)\s*\*\s*(Mathf\.)?Cos\(\s*ph\s*\)"); var random = new Regex(@"Noise3\(|PerlinNoise|NextDouble|Random\.Range|Random\.value|\bR\(\)");
            // the two rooms that are the inside of a rough ball (never props)
            var rooms = new Dictionary<string, int> { { "FightDemoBuilderRatwing.cs", 2 }, { "FightDemoBuilderAsteroidCavern.cs", 1 } };
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                files++; var file = Path.GetFileName(f); int balls = 0; rooms.TryGetValue(file, out int may);
                var l = File.ReadAllLines(f).Select(x => { int c = x.IndexOf("//"); return c >= 0 ? x.Substring(0, c) : x; }).ToArray();
                for (int i = 0; i < l.Length; i++)
                {
                    if (old.IsMatch(l[i])) bad.Add($"{file}:{i + 1} the old generator");
                    if (!ball.IsMatch(l[i])) continue;
                    bool rough = false; for (int k = Mathf.Max(0, i - 8); k <= Mathf.Min(l.Length - 1, i + 8) && !rough; k++) rough = random.IsMatch(l[k]);
                    if (rough && ++balls > may) bad.Add($"{file}:{i + 1} a ball of points pushed about at random");
                }
            }
            return bad;
        }
    }
}
