using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using E = Seven.EuropaLayout;

namespace Seven.EditorTools
{
    /// <summary>QF76 (3): the fireball that chases her out of Europa's escape tunnel (<see cref="Seven.EscapeFireball"/>): its billows and
    /// tongues (Seven/Fireball), the sparks, the pieces it throws, its two lights, and the strip lamps along the tunnel's walls that
    /// burst as it comes.</summary>
    public static partial class FightDemoBuilder
    {
        static Seven.EscapeFireball _qf76Fire;
        static Mesh BillowMesh()
        {
            // an even ball (a cube's faces pushed out to the sphere), 24 cells a side: the shader pushes its points about
            var v = new List<Vector3>(); var t = new List<int>(); const int n = 24;
            foreach (var f in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                var a = Vector3.Cross(f, Mathf.Abs(f.y) > 0.5f ? Vector3.forward : Vector3.up); var b = Vector3.Cross(f, a); int s = v.Count;
                for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++) { float x = Mathf.Tan((i / (float)n * 2f - 1f) * Mathf.PI / 4f), y = Mathf.Tan((j / (float)n * 2f - 1f) * Mathf.PI / 4f); v.Add((f + a * x + b * y).normalized); }
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                {
                    int q = s + i * (n + 1) + j; var c = Vector3.Cross(v[q + n + 1] - v[q], v[q + 1] - v[q]);
                    if (Vector3.Dot(c, v[q]) > 0f) { t.AddRange(new[] { q, q + n + 1, q + 1, q + 1, q + n + 1, q + n + 2 }); } else { t.AddRange(new[] { q, q + 1, q + n + 1, q + 1, q + n + 2, q + n + 1 }); }
                }
            }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetTriangles(t, 0); m.SetNormals(v.ToArray()); return m;
        }

        static Seven.EscapeFireball EuropaFireball(Transform esc, EuMats m)
        {
            var root = new GameObject("EscapeFireball").transform; root.SetParent(esc, false);
            var path = MatDir + "/Europa_fireball.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Seven/Fireball")); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = Shader.Find("Seven/Fireball"); mat.SetFloat("_Swell", 0.42f); mat.SetFloat("_Hot", 1.5f); EditorUtility.SetDirty(mat);
            var f = root.gameObject.AddComponent<Seven.EscapeFireball>();
            var ball = SaveMesh(BillowMesh(), "Europa_FireBillow"); ball.bounds = new Bounds(Vector3.zero, Vector3.one * 2.8f);
            f.Billows = Enumerable.Range(0, 20).Select(i => (Renderer)MeshObject($"BlastCore_Billow{i:00}", ball, mat, root, false).GetComponent<MeshRenderer>()).ToArray();
            f.Tongues = Enumerable.Range(0, 11).Select(i => (Renderer)MeshObject($"BlastShell_Tongue{i}", ball, mat, root, false).GetComponent<MeshRenderer>()).ToArray();
            var sh = new List<Transform>(); var rnd = new System.Random(760);
            for (int i = 0; i < 12; i++) { var lv = new List<Vector3>(); var lt = new List<int>(); float ds = 0.28f + (float)rnd.NextDouble() * 0.4f; Shard(lv, lt, Vector3.down * ds * 0.8f, new Vector3(1.5f, 1.9f, 1.1f) * ds, Quaternion.identity, rnd.Next(1000)); var g = MeshObject($"FireDebris{i}", SaveMesh(Finish(lv, lt), $"Europa_FireDebris{i}"), i % 2 == 0 ? m.metalDark : m.rock, root, false); sh.Add(g.transform); }
            f.Shards = sh.ToArray();
            Light L(string n, float range) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(root, false); l.type = LightType.Point; l.range = range; l.intensity = 0f; l.shadows = LightShadows.None; l.color = Color.white; return l; }
            f.Glow = L("FireGlow", 34f); f.Bounce = L("FireBounce", 5f);
            var ps = new GameObject("FireSparks").AddComponent<ParticleSystem>(); ps.transform.SetParent(root, false);
            var mn = ps.main; mn.playOnAwake = false; mn.loop = false; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.maxParticles = 1500; mn.startSpeed = 0f; mn.gravityModifier = 0f;
            var em = ps.emission; em.rateOverTime = 0f; var shp = ps.shape; shp.enabled = false;
            var ns = ps.noise; ns.enabled = true; ns.strength = 1.4f; ns.frequency = 0.5f;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = 0.035f; pr.lengthScale = 1.5f; pr.sharedMaterial = AdditiveMatTex("Europa_fire_sparks", 2.6f);
            f.Sparks = ps;
            // the tunnel's wall lamps: a lit tube in a dark cradle every ~8 m, left and right in turn, above her line
            var strips = new List<Renderer>(); var cv = new List<Vector3>(); var ct = new List<int>(); float total = 0f; for (int i = 1; i < E.Escape.Length; i++) total += Vector3.Distance(E.Escape[i - 1], E.Escape[i]);
            Vector3 At(float s) { for (int i = 1; i < E.Escape.Length; i++) { float d = Vector3.Distance(E.Escape[i - 1], E.Escape[i]); if (s <= d) return Vector3.Lerp(E.Escape[i - 1], E.Escape[i], s / d); s -= d; } return E.Escape[E.Escape.Length - 1]; }
            int k = 0; var hv = new List<Vector3>(); var ht = new List<int>();
            for (float s = 6f; s < total - 4f; s += 8f, k++)
            {
                var p = At(s); var d = (At(s + 1f) - At(s - 1f)).normalized; var right = Vector3.Cross(Vector3.up, d).normalized; var up = Vector3.Cross(d, right).normalized;
                var o = (right * (k % 2 == 0 ? 0.83f : -0.83f) + up * 0.56f).normalized; var c = p + o * 6.35f; var side = Vector3.Cross(d, o);
                Sweep(cv, ct, new[] { c + o * 0.22f - d * 1.25f, c + o * 0.22f + d * 1.25f }, 0.2f, false, 6);          // the cradle
                var sv = new List<Vector3>(); var st = new List<int>(); Sweep(sv, st, new[] { c - d * 1.1f, c + d * 1.1f }, 0.1f, false, 8);
                var mesh = SaveMesh(SmoothFinish(sv, st), $"Europa_EscStrip{k:00}");
                strips.Add(MeshObject($"EscapeStripLamp{k:00}_Glow", mesh, m.glow, esc, false).GetComponent<MeshRenderer>());
            }
            // hoops and three conduits down the bore: the firelight runs along them, and they show how fast she is going
            for (float s = 2f; s < total - 1f; s += 8f)
            {
                var p = At(s); var d = (At(s + 1f) - At(s - 1f)).normalized; var right = Vector3.Cross(Vector3.up, d).normalized; var up = Vector3.Cross(d, right).normalized;
                Sweep(hv, ht, Enumerable.Range(0, 25).Select(i => p + (right * Mathf.Cos(i * Mathf.PI / 12f) + up * Mathf.Sin(i * Mathf.PI / 12f)) * 6.85f).ToArray(), 0.26f, false, 6);
            }
            foreach (float ca in new[] { 20f, 158f, 250f })
            {
                var run = new List<Vector3>(); for (float s = 1f; s < total - 1f; s += 4f) { var d = (At(s + 1f) - At(s - 1f)).normalized; var right = Vector3.Cross(Vector3.up, d).normalized; var up = Vector3.Cross(d, right).normalized; run.Add(At(s) + (right * Mathf.Cos(ca * Mathf.Deg2Rad) + up * Mathf.Sin(ca * Mathf.Deg2Rad)) * 6.55f); }
                Sweep(hv, ht, run.ToArray(), 0.16f, false, 6);
            }
            MeshObject("EscapeTunnel_Hoops", SaveMesh(SmoothFinish(hv, ht), "Europa_EscHoops"), m.metal, esc, false);
            MeshObject("EscapeStripLamp_Cradles", SaveMesh(SmoothFinish(cv, ct), "Europa_EscStripCradles"), m.metal, esc, false);
            f.Strips = strips.ToArray();
            root.gameObject.SetActive(false);
            Log($"QF76 (3): the escape's fireball - {f.Billows.Length} billows, {f.Tongues.Length} tongues, {f.Shards.Length} pieces; {f.Strips.Length} wall lamps along {total:0} m of tunnel");
            return f;
        }
    }
}
