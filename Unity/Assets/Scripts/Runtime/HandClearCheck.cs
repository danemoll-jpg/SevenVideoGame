using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (14): her hands never pass through a crystal's holder (Dan, Mars: "her hand clips through the pedestal"). While watched
    /// (from the reach to the lift-away), every frame after every hand solver (HoldPose 260, the IK), small spheres on each hand's
    /// bones - the wrist, the palm, every finger joint and tip - are tested against every mesh of the holder (and the static meshes
    /// right round the crystal) with Physics.ComputePenetration on temporary colliders. Logged as HAND CLEAR (QF69 14) per chapter:
    /// frames, frames with a hand inside, the deepest overlap and where - FAIL on any overlap over 3 mm.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class HandClearCheck : MonoBehaviour
    {
        string _chapter, _what; Animator _an; SphereCollider _probe; readonly List<MeshCollider> _h = new List<MeshCollider>();
        int _frames, _hitFrames; float _deepest; string _worst = "-";
        public static int Watched, Failed; static readonly List<string> _lines = new List<string>();
        static readonly HumanBodyBones[] Bones =
        {
            HumanBodyBones.LeftHand, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
            HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingDistal, HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleDistal,
            HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbDistal,
            HumanBodyBones.RightHand, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
            HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingDistal, HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleDistal,
            HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbDistal,
        };
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }

        /// <summary>The holder's meshes: everything under <paramref name="holder"/> (not the crystal) plus every drawn static mesh within
        /// 0.35 m of the crystal (a holder that is not wired, a cup that is a sibling of its cage). Never her, never a case, never a big
        /// shell (floors / walls: over 6 m).</summary>
        public static List<MeshFilter> HolderMeshes(Transform rune, Transform holder)
        {
            var l = new List<MeshFilter>();
            if (rune == null) return l;
            var seven = ChapterSeven.Live != null ? ChapterSeven.Live.transform : null;
            bool Skip(MeshFilter mf) => mf == null || mf.sharedMesh == null || mf.transform.IsChildOf(rune) || (seven != null && mf.transform.IsChildOf(seven)) || mf.name.StartsWith("RuneCase") || mf.GetComponentInParent<BubbleHelmet>() != null || mf.name.Contains("Helmet") || (mf.transform.parent != null && mf.transform.parent.name == "RuneCase");
            if (holder != null) foreach (var mf in holder.GetComponentsInChildren<MeshFilter>()) if (!Skip(mf) && !l.Contains(mf)) l.Add(mf);
            var rb = new Bounds(rune.position, Vector3.one * 0.15f); foreach (var rr in rune.GetComponentsInChildren<Renderer>()) rb.Encapsulate(rr.bounds);
            rb.Expand(0.7f);
            foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (Skip(mf) || l.Contains(mf)) continue;
                var mr = mf.GetComponent<MeshRenderer>(); if (mr == null || !mr.enabled || !mf.gameObject.activeInHierarchy) continue;
                var b = mr.bounds; if (b.size.x > 6f || b.size.y > 6f || b.size.z > 6f) continue;
                if (b.Intersects(rb)) l.Add(mf);
            }
            return l;
        }

        public static HandClearCheck Watch(string chapter, Animator an, Transform rune, Transform holder, string what)
        {
            if (an == null || rune == null) return null;
            var go = new GameObject("QF69_HandClearCheck"); go.layer = 2;
            var c = go.AddComponent<HandClearCheck>(); c._chapter = chapter; c._what = what; c._an = an;
            c._probe = go.AddComponent<SphereCollider>(); c._probe.isTrigger = true; c._probe.radius = 0.012f;
            foreach (var mf in HolderMeshes(rune, holder))
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mc.convex = false;
                c._h.Add(mc);
            }
            Watched++;
            return c;
        }

        void LateUpdate()
        {
            if (_an == null || _probe == null) return;
            _frames++;
            Physics.SyncTransforms();
            bool hit = false;
            foreach (var b in Bones)
            {
                var t = _an.GetBoneTransform(b); if (t == null) continue;
                bool wrist = b == HumanBodyBones.LeftHand || b == HumanBodyBones.RightHand;
                _probe.radius = wrist ? 0.022f : 0.010f;                         // the wrist's / a finger's skin round its bone
                foreach (var h in _h)
                {
                    if (h == null) continue;
                    if (Physics.ComputePenetration(_probe, t.position, Quaternion.identity, h, h.transform.position, h.transform.rotation, out _, out float d) && d > 0.003f)
                    {
                        hit = true;
                        if (d > _deepest) { _deepest = d; _worst = $"{b} in {h.name}"; }
                    }
                }
            }
            if (hit) _hitFrames++;
        }

        public bool Stop()
        {
            bool ok = _hitFrames == 0;
            string s = $"HAND CLEAR (QF69 14) {_chapter}: {_what} - {_frames} frames from the reach to the lift-away, {_h.Count} holder mesh(es), a hand inside in {_hitFrames}, deepest {_deepest * 100f:0.0} cm{(_hitFrames > 0 ? " (" + _worst + ")" : "")} - {(ok ? "PASS" : "FAIL")}";
            if (!ok) Failed++;
            _lines.Add(s); Log(s);
            Cleanup(); Destroy(gameObject);
            return ok;
        }
        void Cleanup() { foreach (var h in _h) if (h != null) Destroy(h); _h.Clear(); }
        void OnDestroy() => Cleanup();
        public static string Summary() => $"HAND CLEAR (QF69 14) SUMMARY: {Watched} take(s) watched, failed {Failed} (must be 0)";
    }
}
