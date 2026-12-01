using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF23 (10, 15) - Panther's cutaways aboard show the REAL saucer interior, in every chapter scene that cuts to him.
    ///  - <see cref="SaveInteriorPrefab"/> (end of the Saucer scene build): the ship's interior (deck, walls, the window frame,
    ///    the console + its screens, the pilot's chair, the furniture, its lights) copied into Assets/Saucer/SaucerInterior.prefab,
    ///    geometry and lights only (no scripts, no colliders).
    ///  - <see cref="PlaceAboardCut"/>: an instance of it far from the level, Panther on the console desk in front of the
    ///    navigation display (the cat model + controller + CatPoseOverlay). The display is the runtime's sensor map (QF46 3).
    /// </summary>
    public static partial class FightDemoBuilder
    {
        const string InteriorPrefabPath = "Assets/Saucer/SaucerInterior.prefab";

        static void SaveInteriorPrefab()
        {
            var ship = GameObject.Find("Ship");
            if (ship == null) { Log("WARNING (QF23 10): no 'Ship' in the Saucer scene - no interior prefab"); return; }
            var copy = Object.Instantiate(ship); copy.name = "SaucerInterior";
            int stripped = 0;
            foreach (var c in copy.GetComponentsInChildren<Component>(true).Reverse())
            {
                if (c == null || c is Transform || c is MeshFilter || c is MeshRenderer || c is Light || c is LODGroup) continue;
                if (c is Canvas || c is UnityEngine.UI.Graphic || c is CanvasRenderer || c is UnityEngine.UI.CanvasScaler || c is RectTransform) { Object.DestroyImmediate(c.gameObject); stripped++; continue; }
                Object.DestroyImmediate(c); stripped++;
            }
            // nothing left that could fade it (the reveal keyword off): the cut shows the ship whole
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Directory.CreateDirectory(Path.Combine(ProjectRoot, "Assets/Saucer"));
            PrefabUtility.SaveAsPrefabAsset(copy, InteriorPrefabPath);
            Object.DestroyImmediate(copy);
            Log($"QF23 (10): the saucer interior saved for Panther's cutaways -> {InteriorPrefabPath} ({ship.GetComponentsInChildren<Renderer>(true).Length} renderers, {stripped} components stripped)");
        }

        /// <summary>The cutaway set in a chapter scene, at <paramref name="at"/> (far from the level).</summary>
        static Seven.AboardCut PlaceAboardCut(Transform parent, Vector3 at)
        {
            var pre = AssetDatabase.LoadAssetAtPath<GameObject>(InteriorPrefabPath);
            if (pre == null) { Log("WARNING (QF23 10): " + InteriorPrefabPath + " missing - no aboard cutaways"); return null; }
            var root = new GameObject("AboardCut"); root.transform.SetParent(parent, false); root.transform.position = at;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pre); inst.transform.SetParent(root.transform, false); inst.transform.localPosition = Vector3.zero;
            var all = inst.GetComponentsInChildren<Transform>(true);
            var seat = all.FirstOrDefault(t => t.name == "PilotSeat"); var disp = all.FirstOrDefault(t => t.name == "NavDisplayCentre");
            var ac = root.AddComponent<Seven.AboardCut>(); ac.Interior = inst.transform; ac.PilotSeat = seat; ac.Display = disp;
            // Panther on the console desk beside the chair, facing the display (where he sits in the route scenes)
            var catFbx = AssetDatabase.LoadAssetAtPath<GameObject>(CatFbx); var catCtl = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/Cat.controller");
            if (catFbx != null && seat != null && disp != null)
            {
                var fwd = Vector3.ProjectOnPlane(seat.forward, Vector3.up).normalized; var right = Vector3.Cross(Vector3.up, fwd);
                var deskAt = seat.position + fwd * 0.62f - right * 0.42f; deskAt.y = disp.position.y - 0.34f;
                var cr = new GameObject("CutPanther"); cr.transform.SetParent(root.transform, false); cr.transform.position = deskAt;
                var cm = (GameObject)PrefabUtility.InstantiatePrefab(catFbx); cm.transform.SetParent(cr.transform, false);
                var can = cm.GetComponent<Animator>() ?? cm.AddComponent<Animator>(); can.runtimeAnimatorController = catCtl; can.applyRootMotion = false; can.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var fur = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Cat_fur.mat"); var wh = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Cat_whisker.mat");
                foreach (var smr in cm.GetComponentsInChildren<SkinnedMeshRenderer>()) { smr.updateWhenOffscreen = true; smr.sharedMaterials = smr.sharedMaterials.Select(mm => mm != null && mm.name.Contains("whisker") ? wh : fur).ToArray(); }
                var toD = Vector3.ProjectOnPlane(disp.position - deskAt, Vector3.up); cr.transform.rotation = Quaternion.LookRotation(toD.sqrMagnitude > 0.01f ? toD : fwd);
                ac.Cat = cr.transform; ac.CatAnim = can; ac.Pose = cr.AddComponent<Seven.CatPoseOverlay>();
                // QF24 (8a): no dangling cable / toy any more (it never read as a toy and was never on the ship).
                // QF24 (8b): he was half hanging off the console. Two measured places (temporary colliders on the interior,
                // raycasts over his footprint - every sample must land on the same flat surface):
                //  - the PILOT'S CHAIR, in one of his larger forms (he changes size): sitting on the seat cushion facing the
                //    display, his head at the display's height (the default for watching / composed / talking);
                //  - fully ON the console top in front of the display (all four paws on it) - for batting at the screen.
                // straight ray-triangle tests on the interior's own meshes (edit-mode physics on a prefab instance is unreliable)
                var surf = new List<(Bounds b, Vector3[] v, int[] t)>();
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                {
                    var rr = mf.GetComponent<Renderer>(); if (mf.sharedMesh == null || rr == null || !mf.sharedMesh.isReadable) continue;
                    var mv = mf.sharedMesh.vertices; var wv = new Vector3[mv.Length]; for (int q = 0; q < mv.Length; q++) wv[q] = mf.transform.TransformPoint(mv[q]);
                    surf.Add((rr.bounds, wv, mf.sharedMesh.triangles));
                }
                bool RayDown(Vector3 o, out float hitY)
                {
                    hitY = float.NegativeInfinity; bool any = false;
                    foreach (var sf in surf)
                    {
                        if (o.x < sf.b.min.x || o.x > sf.b.max.x || o.z < sf.b.min.z || o.z > sf.b.max.z || sf.b.min.y > o.y) continue;
                        for (int q = 0; q + 2 < sf.t.Length; q += 3)
                        {
                            Vector3 a0 = sf.v[sf.t[q]], b0 = sf.v[sf.t[q + 1]], c0 = sf.v[sf.t[q + 2]];
                            var e1 = b0 - a0; var e2 = c0 - a0; var h = Vector3.Cross(Vector3.down, e2); float det = Vector3.Dot(e1, h); if (Mathf.Abs(det) < 1e-9f) continue;
                            float f = 1f / det; var sv = o - a0; float u = f * Vector3.Dot(sv, h); if (u < 0f || u > 1f) continue;
                            var qv = Vector3.Cross(sv, e1); float w = f * Vector3.Dot(Vector3.down, qv); if (w < 0f || u + w > 1f) continue;
                            float d = f * Vector3.Dot(e2, qv); if (d <= 0f || d > 1.2f) continue;
                            float y = o.y - d; if (y > hitY) { hitY = y; any = true; }
                        }
                    }
                    return any;
                }
                var fwdD = toD.normalized; var rightD = Vector3.Cross(Vector3.up, fwdD);
                // a footprint: half-length along his body, half-width; samples at the corners, the mid-sides and the centre
                bool Support(Vector3 c, float hl, float hw, float yRef, out float top, out float spread)
                {
                    top = -99f; spread = 99f; float lo = 99f, hi = -99f; int n = 0;
                    foreach (var a in new[] { -1f, 0f, 1f }) foreach (var b in new[] { -1f, 0f, 1f })
                    {
                        var o = c + fwdD * hl * a + rightD * hw * b + Vector3.up * 0.6f;
                        if (!RayDown(o, out float hy)) return false;
                        lo = Mathf.Min(lo, hy); hi = Mathf.Max(hi, hy); n++;
                        if (Mathf.Abs(hy - yRef) > 0.25f) return false;
                    }
                    top = hi; spread = hi - lo; return n == 9;
                }
                // the chair: the seat cushion's top (the cushion ellipsoid: centre 0.445 m, half-height 0.075 m in the chair's
                // frame; the PilotSeat marker sits at 0.60 m) - a big form sitting on it, facing the display
                float chairScale = 2.1f;
                var up2 = seat.up; var chairTop = seat.position - up2 * 0.08f + fwdD * 0.03f;
                float chairSpread = 0f; bool chairOk = RayDown(chairTop + Vector3.up * 0.5f, out float chY) && Mathf.Abs(chY - chairTop.y) < 0.12f;   // QF48 (7): 3 cm until now - QF46 (9) lowered the cushion 4.5 cm, the ray was refused, and he floated over it
                if (chairOk) { chairSpread = Mathf.Abs(chY - chairTop.y); chairTop.y = chY; }
                if (!chairOk) BuildFailures.Add("PANTHER PLACE (QF48 7): no cushion found under his place in the pilot's chair");
                ac.ChairSpot = new GameObject("CutPantherChairSpot").transform; ac.ChairSpot.SetParent(root.transform, false);
                ac.ChairSpot.position = chairTop; ac.ChairSpot.rotation = Quaternion.LookRotation(fwdD);
                ac.ChairScale = chairScale; ac.ChairHalf = new Vector2(0.29f, 0.28f);   // the cushion's own half-sizes
                // the navigation desk in front of the display: its top runs from r 2.01 to 2.34 m (0.77 -> 0.82 m high), the
                // display stands from r 2.30. QF46 (3): the spot was 0.15 m from the display - he is 0.12 m long in front of his root
                // sitting (0.21 m standing), and the display leans back, so at desk height it is 7 cm nearer: his head and paws were
                // inside it. Now the display's plane at desk height + his sitting length + 2.5 cm, on the desk's own slope
                // (his tail end over the desk's rounded front edge).
                const float SitLength = 0.12f, Clear = 0.025f;
                float lean = Mathf.Tan(Mathf.Asin(Mathf.Clamp(disp.forward.y, -0.9f, 0.9f))) * 0.459f;
                float back = lean + SitLength + Clear;
                // square to the glass (QF46 3): facing from a point beside the display he sat askew to it - his left paw was nearer the
                // glass than his right one, and sliding along the desk brought him closer to it
                var fwdG = -Vector3.ProjectOnPlane(disp.forward, Vector3.up).normalized; var rightG = Vector3.Cross(Vector3.up, fwdG);
                var best = disp.position - fwdG * back; best.y = disp.position.y - 0.459f;
                float deskSpread = 0f; bool deskOk = RayDown(best + Vector3.up * 0.5f, out float dkY) && Mathf.Abs(dkY - best.y) < 0.05f;
                if (deskOk) { deskSpread = Mathf.Abs(dkY - best.y); best.y = dkY; }
                float slope = 8.3f;
                if (RayDown(best + fwdG * 0.08f + Vector3.up * 0.5f, out float yF) && RayDown(best - fwdG * 0.05f + Vector3.up * 0.5f, out float yB) && Mathf.Abs(yF - yB) < 0.05f) slope = Mathf.Atan2(yF - yB, 0.13f) * Mathf.Rad2Deg;
                ac.DeskSpot = new GameObject("CutPantherDeskSpot").transform; ac.DeskSpot.SetParent(root.transform, false);
                ac.DeskSpot.position = best; ac.DeskSpot.rotation = Quaternion.LookRotation(Quaternion.AngleAxis(-slope, rightG) * fwdG); ac.DeskHalf = new Vector2(0.14f, 0.15f);
                Log($"PANTHER PLACE (QF24 8): the pilot's chair - cushion top {chairTop.y - root.transform.position.y:0.000} m above the deck ({(chairOk ? $"a ray down confirms it within {chairSpread * 100f:0.0} cm" : "from the cushion's built shape")}), his larger form x{chairScale:0.0}; the navigation desk top {best.y - root.transform.position.y:0.000} m ({(deskOk ? $"ray-confirmed within {deskSpread * 100f:0.0} cm" : "from the desk's built shape")}), sloping {slope:0.0} deg, {back:0.000} m in front of the display's plane at its middle (his sitting length {SitLength} + {Clear} clear at its foot), square to the glass (the old facing was {Vector3.Angle(fwdD, fwdG):0.0} deg off) - his paws vs these surfaces are measured in every cut (PANTHER PLACE lines in check runs)");
                cr.transform.position = ac.ChairSpot.position; cr.transform.rotation = ac.ChairSpot.rotation; cr.transform.localScale = Vector3.one * chairScale;
            }
            else Log("WARNING (QF23 10): no cat model / no console markers for the cutaway set");
            // the display: the sensor map is built on it at runtime (QF46 3), as large as the console's own map aboard
            float Chord(float a0, float a1, float r) => 2f * r * Mathf.Sin((a1 - a0) * 0.5f * Mathf.Deg2Rad);
            ac.DisplaySize = new Vector2(Chord(NavA0, NavA1, 2.30f) - 0.03f, Mathf.Sqrt(0.12f * 0.12f + 0.76f * 0.76f) - 0.03f);
            CheckAboardCameras(ac, inst.transform, at);
            // the ship's own light, so the cut is lit like the ship even far from the level's lights
            PointLight("CutFill", (seat != null ? seat.position : at) + Vector3.up * 2.2f, 7f, 1.6f, root.transform);
            Log($"QF23 (10) / QF24 (8): Panther's cutaway set in this scene - the real saucer interior at {at}, Panther in the pilot's chair (larger form) / on the console top to bat at the screen, the display = the sensor map ({ac.DisplaySize.x:0.00} x {ac.DisplaySize.y:0.00} m)");
            return ac;
        }

        /// <summary>QF48 (7): every framing an aboard cut can ask for (each mood's place, each kind), against the cabin's own drawn triangles:
        /// inside the open cabin, clear of every surface, a clear line to what it shows - or a clear framing near it. None = the build fails.</summary>
        static void CheckAboardCameras(Seven.AboardCut ac, Transform interior, Vector3 at)
        {
            if (ac == null || ac.Display == null || ac.ChairSpot == null || ac.DeskSpot == null) return;
            var set = Seven.TriSet.Of(interior, r => r.sharedMaterial == null || r.sharedMaterial.renderQueue <= 2900);
            int n = 0, asAsked = 0, moved = 0; var bad = new List<string>(); var notes = new List<string>(); var was = ac.Now;
            foreach (var mood in new[] { Seven.AboardCut.Mood.Watch, Seven.AboardCut.Mood.Composed, Seven.AboardCut.Mood.Purr, Seven.AboardCut.Mood.Hunt, Seven.AboardCut.Mood.Bat })
                foreach (var kind in new[] { "screen", "him", "wide" })
                {
                    ac.SetMood(mood); var (p, l) = ac.Frame(kind); n++; var want = p;
                    if (!Seven.AboardCutView.Clear(interior, set, ref p, l, out var first)) bad.Add($"{mood} '{kind}': {first}");
                    else if (first == null) asAsked++;
                    else { moved++; notes.Add($"{mood} '{kind}' was {first}, {(p - want).magnitude:0.00} m to a clear one"); }
                }
            ac.SetMood(was);
            Log($"ABOARD CAMERA (QF48 7) build, the set at {at}: {n} framings against {set.Triangles} triangles in {set.Parts} parts - clear as asked {asAsked}, moved to a clear one {moved}{(notes.Count > 0 ? " (" + string.Join("; ", notes) + ")" : "")}, none clear {bad.Count}{(bad.Count > 0 ? " (" + string.Join("; ", bad) + ")" : "")}");
            if (bad.Count > 0) BuildFailures.Add($"ABOARD CAMERA (QF48 7): {string.Join("; ", bad)}");
        }
    }
}
