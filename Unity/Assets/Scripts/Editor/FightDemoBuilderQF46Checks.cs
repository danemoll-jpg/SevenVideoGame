using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>QF46 build checks. ORBIT CLEAN (16): no gameplay marker (guide light, pad ring, beacon, glowing column) in any asset a
    /// world is seen with from space: the Outside_* prefabs and the Saucer scene's world groups. Fails the build.</summary>
    public static partial class FightDemoBuilder
    {
        static int _orbitLeftOut;
        /// <summary>The window views (BuildWorldViews) leave these out.</summary>
        static bool OrbitMarker(Renderer r)
        {
            if (!Seven.OrbitClean.IsMarker(r, out _)) return false;
            _orbitLeftOut++; return true;
        }
        static void CheckOrbitClean()
        {
            var bad = new List<string>(); int views = 0, seen = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab Outside_", new[] { "Assets/Resources/Outside" }))
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)); if (pf == null) continue;
                views++;
                foreach (var r in pf.GetComponentsInChildren<Renderer>(true)) { seen++; if (Seven.OrbitClean.IsMarker(r, out var why)) bad.Add($"{pf.name}/{r.name} ({why})"); }
            }
            if (System.IO.File.Exists(System.IO.Path.Combine(ProjectRoot, SaucerScenePath)))
            {
                EditorSceneManager.OpenScene(SaucerScenePath, OpenSceneMode.Single);
                var so = Object.FindFirstObjectByType<Seven.SaucerOutside>(FindObjectsInactive.Include);
                if (so != null)
                    foreach (var g in new[] { so.Moon, so.Venus, so.Europa, so.Mars, so.Space, so.Asteroid, so.DiscMoon, so.DiscVenus, so.DiscEuropa, so.DiscMars })
                    {
                        if (g == null) continue;
                        views++;
                        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { seen++; if (Seven.OrbitClean.IsMarker(r, out var why)) bad.Add($"Saucer {g.name}/{r.name} ({why})"); }
                    }
            }
            Log($"ORBIT CLEAN (QF46 16) build: {views} views of worlds from space, {seen} renderers, {_orbitLeftOut} gameplay markers left out of the window views; still in them {bad.Count} (must be 0){(bad.Count > 0 ? ": " + string.Join("; ", bad.Take(20)) : "")} - {(bad.Count == 0 ? "PASS" : "FAIL")}");
            if (bad.Count > 0) BuildFailures.Add($"ORBIT CLEAN (QF46 16): {bad.Count} gameplay markers in the views from space ({string.Join("; ", bad.Take(4))})");
        }
    }
}
