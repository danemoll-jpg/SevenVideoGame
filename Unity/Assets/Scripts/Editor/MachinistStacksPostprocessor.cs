using UnityEditor;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF69 (21) - the Machinist's exhaust stacks "droop down onto his chest" (Dan). The real cause, measured in Blender on
    /// Art/Mixamo/machinist/machinist_body_mixamo.fbx (Docs/Previews/qf69/machinist_stacks_*): Mixamo's auto-rig skinned the two
    /// stacks AND the whole back block / collar top they stand on (about 1140 vertices behind and beside the helmet) 100 % to
    /// the HEAD bone, whose pivot is the neck (3.43 m). Every nod of his head (his idle / walk clips, the kneel, dazed, knocked
    /// down, MachinistRig's look down at her) swung them forward over the helmet and down onto his chest; QF55 folded the top
    /// of the stacks away and built new ones lower on his back, but the head-weighted stubs and collar still rode the head (and
    /// the Grand Circuit's rider used the raw model).
    /// The fix, at the source for every Machinist (the asteroid, the hall, the finale's stills, the Grand Circuit): on import
    /// of the model, every vertex weighted to the Head that is NOT part of the helmet gets that weight moved to Spine2 (the
    /// upper chest) - the stacks and the back block now ride rigidly with his chest, upright as in the reference
    /// (Art/Reference/machinist_ref_front.png: rising up and a little outward behind the shoulders, above the shoulder plates).
    /// The helmet = within 0.30 m of his centre line and less than 0.217 m behind the head bone (on the 4.0 m model).
    /// </summary>
    public class MachinistStacksPostprocessor : AssetPostprocessor
    {
        const float ModelHeight = 4.0017f, HelmetHalfWidth = 0.30f, HelmetBehind = 0.217f;
        public override uint GetVersion() => 1;

        void OnPostprocessModel(GameObject g)
        {
            if (!assetPath.Replace('\\', '/').EndsWith("machinist_body_mixamo.fbx")) return;
            foreach (var smr in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh; if (mesh == null) continue;
                int hi = -1, si = -1;
                for (int i = 0; i < smr.bones.Length; i++)
                {
                    var b = smr.bones[i]; if (b == null) continue;
                    if (b.name.EndsWith(":Head") || b.name == "Head") hi = i;
                    if (b.name.EndsWith(":Spine2") || b.name == "Spine2") si = i;
                }
                if (hi < 0 || si < 0 || mesh.bindposes.Length <= Mathf.Max(hi, si)) { Debug.Log($"[FightDemoBuilder] MACHINIST STACKS (QF69 21): {smr.name}: no Head / Spine2 bone - weights left as they were"); continue; }
                // everything in the skinned mesh's own (bind) space: the head bone's bind position, the model's up / forward there
                var verts = mesh.vertices; var bw = mesh.boneWeights;
                if (bw.Length != verts.Length) { Debug.Log($"[FightDemoBuilder] MACHINIST STACKS (QF69 21): {smr.name}: no bone weights"); continue; }
                Vector3 head = mesh.bindposes[hi].inverse.MultiplyPoint3x4(Vector3.zero);
                Vector3 up = smr.transform.InverseTransformDirection(g.transform.up).normalized;
                Vector3 fwd = smr.transform.InverseTransformDirection(g.transform.forward).normalized;
                Vector3 right = Vector3.Cross(up, fwd).normalized;
                float lo = float.MaxValue, top = float.MinValue;
                foreach (var v in verts) { float h = Vector3.Dot(v, up); lo = Mathf.Min(lo, h); top = Mathf.Max(top, h); }
                float k = (top - lo) / ModelHeight;
                if (k <= 1e-6f) continue;
                // which way is "behind": the stacks are the highest points and stand behind the head bone
                float behindTop = 0f; int nTop = 0;
                for (int i = 0; i < verts.Length; i++) if (Vector3.Dot(verts[i], up) > top - 0.05f * k) { behindTop += Vector3.Dot(head - verts[i], fwd); nTop++; }
                if (nTop > 0 && behindTop / nTop < 0f) { fwd = -fwd; Debug.Log("[FightDemoBuilder] MACHINIST STACKS (QF69 21): the model faces -z in its mesh space - forward flipped for the measure"); }
                int moved = 0, helmet = 0, stackVerts = 0;
                float stackLow = float.MaxValue;
                for (int i = 0; i < verts.Length; i++)
                {
                    var w = bw[i];
                    float hw = (w.boneIndex0 == hi ? w.weight0 : 0f) + (w.boneIndex1 == hi ? w.weight1 : 0f) + (w.boneIndex2 == hi ? w.weight2 : 0f) + (w.boneIndex3 == hi ? w.weight3 : 0f);
                    if (hw <= 0f) continue;
                    var d = verts[i] - head;
                    float lx = Mathf.Abs(Vector3.Dot(d, right)) / k, behind = Vector3.Dot(-d, fwd) / k;
                    if (lx < HelmetHalfWidth && behind < HelmetBehind) { helmet++; continue; }
                    // the head's share goes to Spine2 (merged when Spine2 is already one of the four)
                    var ws = new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) };
                    float sp = 0f; var rest = new System.Collections.Generic.List<(int, float)>();
                    foreach (var (bi, wt) in ws) { if (wt <= 0f) continue; if (bi == hi || bi == si) sp += wt; else rest.Add((bi, wt)); }
                    rest.Add((si, sp)); rest.Sort((a, b) => b.Item2.CompareTo(a.Item2));
                    var nw = new BoneWeight();
                    float tot = 0f; for (int j = 0; j < rest.Count && j < 4; j++) tot += rest[j].Item2;
                    if (tot <= 0f) continue;
                    for (int j = 0; j < rest.Count && j < 4; j++)
                    {
                        float wt = rest[j].Item2 / tot;
                        if (j == 0) { nw.boneIndex0 = rest[j].Item1; nw.weight0 = wt; }
                        else if (j == 1) { nw.boneIndex1 = rest[j].Item1; nw.weight1 = wt; }
                        else if (j == 2) { nw.boneIndex2 = rest[j].Item1; nw.weight2 = wt; }
                        else { nw.boneIndex3 = rest[j].Item1; nw.weight3 = wt; }
                    }
                    bw[i] = nw; moved++;
                    float hgt = (Vector3.Dot(verts[i], up) - lo) / k;
                    if (hgt > 3.745f && lx > 0.25f && behind > 0.3f) { stackVerts++; stackLow = Mathf.Min(stackLow, hgt); }
                }
                mesh.boneWeights = bw;
                Debug.Log($"[FightDemoBuilder] MACHINIST STACKS (QF69 21): {assetPath} - {moved} vertices of the collar back + the two exhaust stacks moved from the Head bone to Spine2 (rigid with his chest; {stackVerts} of them the stacks' upper parts), {helmet} helmet vertices stay on the Head (model {top - lo:0.00} units = 4.0 m, k {k:0.000})");
            }
        }
    }
}
