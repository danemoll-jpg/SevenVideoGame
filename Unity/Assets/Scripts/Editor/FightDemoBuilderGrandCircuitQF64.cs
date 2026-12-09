using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF64 (Dan, 2026-12-08): the Grand Circuit's new racers - Panther, the Wormmaster, the Bridge Crew (the Worker + the Caretaker),
    /// an Elarim, a young Cetacean and the Machinist (13 racers, 8 at once). Their riders are the story's own models and materials.
    /// Their vehicles stand in until Dan approves the Meshy models (Docs/Previews/qf64): Panther in a smaller copy of Duchess's racer,
    /// the Bridge Crew on the Scrambler jet stretched to two saddles, the Wormmaster / an Elarim / the Machinist astride the Scrambler
    /// jet, and the young Cetacean in a code-built hover aquarium (a glass tank on a chassis, the water's surface sloshing).
    /// </summary>
    public static partial class FightDemoBuilder
    {
        static void BuildGcQF64Templates(Transform tpl, AnimatorController sevenCtl, AnimatorController riderCtl, Seven.GcGame g, float[] heights)
        {
            g.PantherTpl = GcPantherTemplate(tpl);
            g.WormmasterTpl = GcWormmasterRider(tpl, riderCtl, out heights[8]);
            g.WorkerTpl = GcHumanRider(tpl, "WorkerTpl", "reptilian", ReptDir, "Mars_reptilian_tone_light", 0.95f, riderCtl, out heights[9]);
            g.CaretakerTpl = GcHumanRider(tpl, "CaretakerTpl", "reptilian", ReptDir, "Mars_reptilian", 1.0f, riderCtl, out _);
            g.ElarimTpl = GcElarimRider(tpl, sevenCtl, riderCtl, out heights[10]);
            // the Machinist is a 4 m machine: brought down to 2.6 m (Round 22's size; the jet is built up for him)
            g.MachinistTpl = GcHumanRider(tpl, "MachinistTpl", "machinist", MachinistDir, "Ast_machinist", 0.65f, riderCtl, out heights[12]);
            g.CetaceanTpl = GcYoungCetacean(tpl);
            g.TankTpl = GcTankTemplate(tpl);
            heights[7] = 0.4f; heights[11] = 0f;
            Log($"GC ROSTER (QF64): templates Panther {(g.PantherTpl != null)}, the Wormmaster {(g.WormmasterTpl != null)} ({heights[8]:0.00} m), the Worker {(g.WorkerTpl != null)} ({heights[9]:0.00} m), the Caretaker {(g.CaretakerTpl != null)}, an Elarim {(g.ElarimTpl != null)} ({heights[10]:0.00} m), the Machinist {(g.MachinistTpl != null)} ({heights[12]:0.00} m), the young Cetacean {(g.CetaceanTpl != null)}, the hover aquarium {(g.TankTpl != null)}");
        }

        /// <summary>Panther (the story's cat model, fur and controller) for his pod: curled in like Duchess (GcCatRider's ride pose).</summary>
        static GameObject GcPantherTemplate(Transform parent)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CatFbx);
            var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/Cat.controller");
            CatMats mats = default; bool made = false;
            if (model == null || ctl == null) { ctl = SetupCat(out mats); made = true; model = AssetDatabase.LoadAssetAtPath<GameObject>(CatFbx); }
            if (model == null || ctl == null) { Log("GC RIDER (QF64): Panther's model missing - his pod races empty"); return null; }
            var fur = made ? mats.fur : AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Cat_fur.mat");
            var whisker = made ? mats.whisker : AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Cat_whisker.mat");
            var root = new GameObject("PantherTpl"); root.transform.SetParent(parent, false);
            var cm = (GameObject)PrefabUtility.InstantiatePrefab(model); cm.name = "PantherModel"; cm.transform.SetParent(root.transform, false);
            var head = cm.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "head"); var pelvis = cm.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "pelvis");
            if (head != null && pelvis != null) { var fw = root.transform.InverseTransformDirection(head.position - pelvis.position); fw.y = 0f; cm.transform.localRotation = Quaternion.Euler(0f, Vector3.SignedAngle(fw, Vector3.forward, Vector3.up), 0f) * cm.transform.localRotation; }
            var an = cm.GetComponent<Animator>() ?? cm.AddComponent<Animator>(); an.runtimeAnimatorController = ctl; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var smr in cm.GetComponentsInChildren<SkinnedMeshRenderer>()) { smr.updateWhenOffscreen = true; if (fur != null) smr.sharedMaterials = smr.sharedMaterials.Select(mm => mm != null && mm.name.Contains("whisker") && whisker != null ? whisker : fur).ToArray(); }
            root.AddComponent<Seven.CatPoseOverlay>();
            Log($"GC RIDER (QF64): PantherTpl from {CatFbx} (fur {(fur != null ? fur.name : "imported")})");
            return root;
        }

        /// <summary>The Wormmaster (Venus's model, its texture, turned to face forward as in QF55 14), brought to 2.3 m; the riders'
        /// animator if his avatar is human, else he stands on the saddle.</summary>
        static GameObject GcWormmasterRider(Transform parent, AnimatorController ctl, out float height)
        {
            height = 0f;
            var model = SetupWormmaster();
            if (model == null) { Log("GC RIDER (QF64): the Wormmaster's model missing - not built"); return null; }
            var root = new GameObject("WormmasterTpl"); root.transform.SetParent(parent, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model); inst.name = "wormmaster"; inst.transform.SetParent(root.transform, false);
            inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Venus_wormmaster.mat") ?? TexturedMat("Venus_wormmaster", CharRoot + "/wormmaster/Textures/wormmaster_v1_basecolor.jpg", 0.55f, 0.15f);
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>()) { smr.sharedMaterial = mat; smr.updateWhenOffscreen = true; }
            var an = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            bool human = an.avatar != null && an.avatar.isHuman; if (human) an.runtimeAnimatorController = ctl;
            var rs = inst.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float s = 2.3f / Mathf.Max(0.5f, b.size.y); root.transform.localScale = Vector3.one * s; height = b.size.y * s;
            Log($"GC RIDER (QF64): WormmasterTpl, {(human ? "humanoid - seated like the others" : "generic rig - stands on the saddle")}, scale {s:0.00}, height {height:0.00} m");
            return root;
        }

        /// <summary>An Elarim (Venus's model and armour material, the attendant's look) brought to 2.2 m, on the riders' animator.</summary>
        static GameObject GcElarimRider(Transform parent, AnimatorController sevenCtl, AnimatorController ctl, out float height)
        {
            height = 0f;
            var model = SetupElarim(sevenCtl, out _, out var mat);
            if (model == null) { Log("GC RIDER (QF64): the Elarim model missing - not built"); return null; }
            var root = new GameObject("ElarimTpl"); root.transform.SetParent(parent, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model); inst.name = "elarim"; inst.transform.SetParent(root.transform, false);
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (mat != null) smr.sharedMaterials = smr.sharedMaterials.Select(_ => mat).ToArray(); smr.updateWhenOffscreen = true; }
            var an = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>(); an.runtimeAnimatorController = ctl; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var rs = inst.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float s = 2.2f / Mathf.Max(0.5f, b.size.y); root.transform.localScale = Vector3.one * s; height = b.size.y * s;
            Log($"GC RIDER (QF64): ElarimTpl, scale {s:0.00}, height {height:0.00} m");
            return root;
        }

        /// <summary>A young Cetacean: Europa's whale (its own material) at 2.0 m long (its flippers span 0.7 of its length: they stay inside the 1.56 m tank), nose along +z (as the Cetaceans swim).</summary>
        static GameObject GcYoungCetacean(Transform parent)
        {
            var model = SetupCetacean("whale");
            if (model == null) { Log("GC RIDER (QF64): the whale model missing - the aquarium races empty"); return null; }
            var root = new GameObject("CetaceanTpl"); root.transform.SetParent(parent, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model); inst.name = "YoungCetaceanModel"; inst.transform.SetParent(root.transform, false);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Europa_whale.mat");
            foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (mat != null) r.sharedMaterial = mat; r.updateWhenOffscreen = true; }
            var rs = inst.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float len = Mathf.Max(b.size.x, b.size.z), s = 2.0f / Mathf.Max(0.5f, len); inst.transform.localScale *= s;
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); inst.transform.position -= b.center - root.transform.position;   // centred in the tank
            root.AddComponent<Seven.GcTankSwimmer>();
            Log($"GC RIDER (QF64): CetaceanTpl (Europa's whale, young: 2.0 m long, flippers {Mathf.Min(b.size.x, b.size.z):0.00} m across), scale {s:0.00}");
            return root;
        }

        /// <summary>The hover aquarium stand-in: a long glass tank (Seven/Bubble glass) on a dark chassis with four hover pads, three
        /// banded hoops and a pump at the back; "SwimSpace" = the tank's middle, "Water" = the water's surface (it sloshes).</summary>
        static GameObject GcTankTemplate(Transform parent)
        {
            var r = new GameObject("TankTpl").transform; r.SetParent(parent, false);
            var visual = new GameObject("Visual").transform; visual.SetParent(r, false);
            var metal = Dissolve("Gc_tank_metal", Gray(0.3f), 0.55f, false, 0.5f); var dark = Dissolve("Gc_tank_dark", Gray(0.12f), 0.4f, false, 0.4f);
            var glow = Dissolve("Gc_tank_glow", Gray(0.92f), 0.5f, false); glow.SetColor("_EmissionColor", Color.white * 1.3f); EditorUtility.SetDirty(glow);
            var glass = BubbleMat();
            const float L = 4.2f, R = 0.78f, Y = 1.25f;
            GameObject Prim(PrimitiveType p, string n, Vector3 at, Vector3 scale, Vector3 euler, Material m)
            {
                var go = GameObject.CreatePrimitive(p); Object.DestroyImmediate(go.GetComponent<Collider>()); go.name = n; go.transform.SetParent(visual, false);
                go.transform.localPosition = at; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler); go.GetComponent<Renderer>().sharedMaterial = m; return go;
            }
            // the chassis: a long low deck with a raised cradle each end, the pump housing at the back
            Prim(PrimitiveType.Cube, "HoverAquarium_Deck", new Vector3(0f, 0.32f, 0f), new Vector3(1.5f, 0.24f, L + 0.4f), Vector3.zero, dark);
            Prim(PrimitiveType.Cube, "HoverAquarium_CradleF", new Vector3(0f, 0.6f, L * 0.36f), new Vector3(1.3f, 0.36f, 0.3f), Vector3.zero, metal);
            Prim(PrimitiveType.Cube, "HoverAquarium_CradleB", new Vector3(0f, 0.6f, -L * 0.36f), new Vector3(1.3f, 0.36f, 0.3f), Vector3.zero, metal);
            Prim(PrimitiveType.Cylinder, "HoverAquarium_Pump", new Vector3(0f, Y, -L * 0.5f - 0.35f), new Vector3(0.9f, 0.3f, 0.9f), new Vector3(90f, 0f, 0f), metal);
            Prim(PrimitiveType.Cube, "HoverAquarium_FinL", new Vector3(-0.8f, 0.5f, -L * 0.5f), new Vector3(0.06f, 0.5f, 0.7f), new Vector3(0f, -12f, 0f), metal);
            Prim(PrimitiveType.Cube, "HoverAquarium_FinR", new Vector3(0.8f, 0.5f, -L * 0.5f), new Vector3(0.06f, 0.5f, 0.7f), new Vector3(0f, 12f, 0f), metal);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.62f : 0.62f, z = i < 2 ? L * 0.34f : -L * 0.34f;
                Prim(PrimitiveType.Cylinder, "HoverAquarium_Pad" + i, new Vector3(x, 0.14f, z), new Vector3(0.62f, 0.07f, 0.62f), Vector3.zero, dark);
                Prim(PrimitiveType.Cylinder, "HoverAquarium_PadGlow" + i, new Vector3(x, 0.06f, z), new Vector3(0.5f, 0.02f, 0.5f), Vector3.zero, glow);
            }
            // the tank: a glass cylinder along the length, closed ends, three hoops round it
            Prim(PrimitiveType.Cylinder, "HoverAquarium_Glass", new Vector3(0f, Y, 0f), new Vector3(R * 2f, L * 0.5f, R * 2f), new Vector3(90f, 0f, 0f), glass);
            var k = new AK(); var (hv, ht) = k.Of(metal);
            foreach (var z in new[] { -L * 0.42f, 0f, L * 0.42f })
            {
                var ring = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float a = i / 24f * Mathf.PI * 2f; ring.Add(new Vector3(Mathf.Cos(a) * (R + 0.03f), Y + Mathf.Sin(a) * (R + 0.03f), z)); }
                Tube(hv, ht, ring, 0.045f, 0.045f, 8, 3);
            }
            k.Save("HoverAquarium_Hoops", visual);
            // inside: the swim space and the water's surface (a sheet just under the glass top, tilting with the slosh)
            var swim = new GameObject("SwimSpace").transform; swim.SetParent(visual, false); swim.localPosition = new Vector3(0f, Y - 0.05f, 0f);
            var water = new GameObject("Water").transform; water.SetParent(visual, false); water.localPosition = new Vector3(0f, Y + R * 0.62f, 0f);
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(sheet.GetComponent<Collider>()); sheet.name = "HoverAquarium_WaterTop"; sheet.transform.SetParent(water, false);
            sheet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); sheet.transform.localScale = new Vector3(R * 1.5f, L * 0.96f, 1f); sheet.GetComponent<Renderer>().sharedMaterial = glass;
            GcGround(visual, "the young Cetacean's hover aquarium (stand-in)");
            return r.gameObject;
        }
    }
}
