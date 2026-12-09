using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Seven.EditorTools
{
    /// <summary>QF64 (5, Dan): the Tunneler's drill rig in the story scenes - the same approved model as his Grand Circuit racer
    /// (GcOwnVehicle "tunneler_rig": the spinning cone on its own axis, the stand at the levers), with the runtime TunnelerDrillRig
    /// (board, bore) and a spray of grit / ice from the nose. Europa: his escape; the finale: his entrance.</summary>
    public static partial class FightDemoBuilder
    {
        static Seven.TunnelerDrillRig StoryDrillRig(Transform parent, string name, Color spray)
        {
            var path = Path.Combine(RepoRoot, "Tools", "Model", "qf64_points.json");
            var pts = File.Exists(path) ? JsonUtility.FromJson<QfPoints>(File.ReadAllText(path)).items.Where(p => p.vehicle == "tunneler_rig").ToArray() : new QfPoint[0];
            var go = GcOwnVehicle(parent, "tunneler_rig", pts);
            if (go == null) return null;
            go.name = name;
            var rig = go.AddComponent<Seven.TunnelerDrillRig>();
            var all = go.GetComponentsInChildren<Transform>(true);
            rig.Stand = all.FirstOrDefault(t => t.name == "Stand");
            rig.Cone = go.GetComponentInChildren<Seven.GcDrillSpin>(true);
            if (rig.Cone != null) rig.Cone.Rpm = 0f;                         // still until a scene drives it
            var rs = go.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            rig.Length = b.size.z;
            foreach (var r in rs) r.shadowCastingMode = ShadowCastingMode.On;
            var nose = new GameObject("Nose").transform; nose.SetParent(go.transform, false); nose.position = new Vector3(b.center.x, b.center.y, b.max.z - 0.3f); rig.Nose = nose;
            var ps = new GameObject("Spray").AddComponent<ParticleSystem>(); ps.transform.SetParent(nose, false); ps.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var mn = ps.main; mn.playOnAwake = false; mn.loop = true; mn.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f); mn.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            mn.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.22f); mn.startColor = spray; mn.gravityModifier = 0.6f; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.maxParticles = 600;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 55f; sh.radius = 0.5f;
            var em = ps.emission; em.rateOverTime = 260f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = AdditiveMatTex("Tunneler_rig_spray", 0.5f);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Log($"TUNNELER RIG (QF64 5): '{name}' - Dan's drill rig, {b.size.z:0.0} m long, stand {(rig.Stand != null ? "placed" : "MISSING")}, cone {(rig.Cone != null ? "on its own axis" : "MISSING")}");
            return rig;
        }
    }
}
