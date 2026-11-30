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
    ///    cave too): every mesh in it, switched off or not, goes through <see cref="Seven.BlobShape"/>. A noisy lump fails in any
    ///    material, a smooth ball fails in rock / stone / ice / soil / leaf materials. Merged meshes are taken apart into their pieces.
    ///  - the same scene: loose-looking solid pieces of those materials that touch nothing at all (within 8 cm) fail as floating;
    ///  - once per build, the source (Editor AND Runtime): no caller or copy of the old generators, and no other "ball of points
    ///    pushed about at random".
    /// What code makes while playing is checked by the same shape test in every check run (<see cref="Seven.BlobWatch"/>).
    /// Reports: Docs/Previews/qf46/blob_props_&lt;scene&gt;.txt.
    /// </summary>
    public static partial class FightDemoBuilder
    {
        /// <summary>Designed forms the shape test may meet: scene, part of the object's name, why it is right. Keep it short, smooth
        /// forms only: there is no way to allow a noisy lump.</summary>
        static readonly (string scene, string name, string why)[] BlobAllowed =
        {
            ("Mars", "_Roofs", "the Reptilian towers' and houses' masonry domes"),
            ("Venus", "Terrain/Ground_", "the sculpted ground itself (a 49 m patch of the valley floor), not a prop on it"),
            ("Cattalus", "LeaningTree_Cat_bark", "the knuckles inside the leaning tree's limbs, at their bends"),
        };

        [InitializeOnLoadMethod]
        static void HookBlobScene() { EditorSceneManager.sceneSaving -= BlobSceneCheck; EditorSceneManager.sceneSaving += BlobSceneCheck; }

        static void BlobSceneCheck(UnityEngine.SceneManagement.Scene scene, string path)
        {
            if (!Application.isBatchMode || !AllScenes.Contains(path)) return;
            var name = Path.GetFileNameWithoutExtension(path);
            try { BlobScene(scene, name); } catch (System.Exception e) { var l = $"BLOB PROPS (QF46 6) {name}: threw {e}"; Log(l); BuildFailures.Add(l); }
        }

        static void BlobScene(UnityEngine.SceneManagement.Scene scene, string name)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var bad = new Dictionary<string, (int n, string first)>(); var allowed = new Dictionary<string, int>(); var cache = new Dictionary<string, List<Seven.BlobShape.Piece>>();
            var bodies = new List<Seven.BlobShape.Body>(); int meshes = 0;
            void Bad(string key, string detail) { bad.TryGetValue(key, out var b); bad[key] = (b.n + 1, b.n == 0 ? detail : b.first); }
            foreach (var r in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)))
            {
                var mf = r.GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null; if (m == null || !m.isReadable || r.sharedMaterial == null) continue;
                // generated meshes and Unity's own sphere / capsule; imported models (the cats, the bike) are sculpted, not generated
                var asset = AssetDatabase.GetAssetPath(m); bool model = asset.StartsWith("Assets/") && !asset.EndsWith(".asset");
                var mat = r.sharedMaterial; var s = r.transform.lossyScale; string path = r.transform.parent != null ? r.transform.parent.name + "/" + r.name : r.name;
                // Dan's two ShiftStorm jets are imported models too: the Grand Circuit bakes them to a mesh asset (GcShiftStormJet)
                if (name == "GrandCircuit" && (path.StartsWith("JetstreamModel/LOD") || path.StartsWith("ScramblerModel/LOD"))) model = true;
                if (!model)
                {
                    meshes++; string key = $"{m.GetHashCode()}|{s.x:0.000}|{s.y:0.000}|{s.z:0.000}";
                    if (!cache.TryGetValue(key, out var found)) cache[key] = found = Seven.BlobShape.Blobs(m, s);
                    foreach (var p in found)
                    {
                        if (!p.Noisy && !Seven.BlobShape.NaturalMaterial(mat.name)) continue;
                        var ok = p.Noisy ? default : BlobAllowed.FirstOrDefault(a => a.scene == name && path.Contains(a.name));
                        if (ok.why != null) { allowed.TryGetValue(ok.why, out int c); allowed[ok.why] = c + 1; continue; }
                        var at = r.transform.TransformPoint(new Vector3(p.Centre.x / Mathf.Max(1e-4f, s.x), p.Centre.y / Mathf.Max(1e-4f, s.y), p.Centre.z / Mathf.Max(1e-4f, s.z)));
                        Bad($"{(p.Noisy ? "noisy lump" : "smooth ball")} '{path}' ({mat.name})", $"at {at}: {p}");
                    }
                }
                // the floating check sees what is there when the scene opens (grass blades hold nothing up)
                if (!r.enabled || !r.gameObject.activeInHierarchy || mat.shader == null || mat.shader.name.Contains("Grass") || mat.shader.name.Contains("Additive")) continue;
                var to = r.transform.localToWorldMatrix; var v = m.vertices; var lo = Vector3.positiveInfinity; var hi = Vector3.negativeInfinity;
                for (int i = 0; i < v.Length; i++) { v[i] = to.MultiplyPoint3x4(v[i]); lo = Vector3.Min(lo, v[i]); hi = Vector3.Max(hi, v[i]); }
                if (v.Length > 0 && Enumerable.Range(0, m.subMeshCount).All(q => m.GetTopology(q) == MeshTopology.Triangles))
                    bodies.Add(new Seven.BlobShape.Body { Name = path, Mat = mat.name, V = v, T = m.triangles, Min = lo, Max = hi, Loose = asset.EndsWith(".asset") && Seven.BlobShape.NaturalMaterial(mat.name) });
            }
            int lumps = bad.Values.Sum(b => b.n); long shapeMs = clock.ElapsedMilliseconds;
            var floating = Seven.BlobShape.Floating(bodies, 0.08f, out int loose);
            foreach (var (b, p) in floating) Bad($"floating '{b.Name}' ({b.Mat})", $"{p.Size:0.00} m at {p.Centre}: touches nothing");
            bool fail = bad.Count > 0;
            var head = $"BLOB PROPS (QF46 6) {name}: {meshes} meshes, shapeless lumps / balls {lumps}, floating {floating.Count} of {loose} loose pieces (both must be 0)" +
                       $"{(allowed.Count > 0 ? ", allowed: " + string.Join(", ", allowed.Select(a => $"{a.Value} ({a.Key})")) : "")} [{shapeMs} + {clock.ElapsedMilliseconds - shapeMs} ms] - {(fail ? "FAIL: " + string.Join("; ", bad.Take(6).Select(b => $"{b.Value.n} x {b.Key} {b.Value.first}")) : "PASS")}";
            var sb = new StringBuilder(head + "\n"); foreach (var b in bad.OrderByDescending(b => b.Value.n)) sb.AppendLine($"  {b.Value.n} x {b.Key} - first {b.Value.first}");
            var dir = Path.Combine(RepoRoot, "Docs", "Previews", "qf46"); Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, $"blob_props_{name}.txt"), sb.ToString());
            Log(head); if (fail) BuildFailures.Add(head);
            BlobSourceOnce();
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
