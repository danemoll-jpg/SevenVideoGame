using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF73 (1): SELF CLIP - her arms against her own body, every frame of every stow and take-out, in every chapter (check runs). It never
    /// existed: QF71 / QF72 tested the bag / clasp against her body and her hands against the crystal's holder, so an arm through her own
    /// waist passed every time.
    /// Measured on her DRAWN skin (baked each frame, after every pose system), finer than bone capsules: every skin point of both forearms,
    /// hands and fingers, and of the upper arms beyond the armpit, against the surface of her torso, hips and thighs. A point more than
    /// <see cref="Deep"/> under that surface = a clipped frame. Must be 0.
    /// </summary>
    [DefaultExecutionOrder(320)]
    public class SelfClip : MonoBehaviour
    {
        public const float Deep = 0.006f;
        static SelfClip _me;
        class Skin { public SkinnedMeshRenderer R; public int[] Arm, ArmSeg, Body, BodySeg; }
        readonly List<Skin> _skins = new List<Skin>(); Animator _an; bool _on; string _what; int _frames, _clip; float _worst; string _worstAt; float _t0, _firstAt = -1f, _lastAt;
        static int _stows, _failed, _allFrames, _allClip; static float _allWorst; static string _allWhere = "-"; static readonly List<string> _fails = new List<string>();
        Mesh _bake; string _trace = "";
        static readonly string[] Seg = { "left upper arm", "right upper arm", "left forearm", "right forearm", "left hand", "right hand", "left fingers", "right fingers" };
        static readonly string[] BSeg = { "hips", "torso", "left thigh", "right thigh" };
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }

        public static void Begin(Animator an, string what)
        {
            if (DemoBoot.CaptureDir == null || an == null) return;
            if (_me == null) _me = new GameObject("QF73_SelfClip").AddComponent<SelfClip>();
            _me.Open(an, what);
        }
        public static void End() { if (_me != null) _me.Close(); }

        void Open(Animator an, string what)
        {
            if (_on) Close();
            if (an != _an || _skins.Count == 0 || _skins[0].R == null) Classify(an);
            ArmNatural.Open(what);
            _what = what; _on = true; _frames = _clip = 0; _worst = 0f; _worstAt = "-"; _t0 = Time.time; _firstAt = -1f; _trace = "";
        }
        void Close()
        {
            if (!_on) return; _on = false; _stows++; Log(ArmNatural.Close()); _allFrames += _frames; _allClip += _clip;
            bool ok = _clip == 0 && _frames > 0 && _skins.Count > 0; if (!ok) { _failed++; _fails.Add($"{_what}: {_clip} frame(s), {_worst * 1000f:0} mm, {_worstAt}"); }
            if (_worst > _allWorst) { _allWorst = _worst; _allWhere = $"{_what}: {_worstAt}"; }
            Log($"SELF CLIP (QF73 1) {_what}: {_frames} frames, her arm inside her own body in {_clip} (must be 0){(_worst > 0f ? $"; deepest {_worst * 1000f:0.0} mm ({_worstAt}; under {Deep * 1000f:0} mm = touching)" : "; never touching")}{(_clip > 0 ? $", {_firstAt:0.00}-{_lastAt:0.00} s in [{_trace.Trim()}]" : "")} - {(ok ? "PASS" : "FAIL")}");
        }
        public static bool Any => _stows > 0;
        public static string Summary() => $"SELF CLIP (QF73 1) SUMMARY: {_stows} stow(s) / take-out(s), {_allFrames} frames, clipped {_allClip} (must be 0), deepest touch {_allWorst * 1000f:0.0} mm ({_allWhere}) - {(_failed == 0 ? "PASS" : "FAIL: " + string.Join(" | ", _fails))}";

        void Classify(Animator an)
        {
            _an = an; _skins.Clear(); if (_bake == null) _bake = new Mesh();
            var map = new Dictionary<Transform, int>();                  // bone -> 0..7 arm parts, 10..13 body parts, -1 neither
            void M(HumanBodyBones b, int k) { var t = an.GetBoneTransform(b); if (t != null) map[t] = k; }
            M(HumanBodyBones.Hips, 10); M(HumanBodyBones.Spine, 11); M(HumanBodyBones.Chest, 11); M(HumanBodyBones.UpperChest, 11); M(HumanBodyBones.LeftUpperLeg, 12); M(HumanBodyBones.RightUpperLeg, 13);
            M(HumanBodyBones.LeftLowerLeg, -1); M(HumanBodyBones.RightLowerLeg, -1); M(HumanBodyBones.Neck, -1); M(HumanBodyBones.Head, -1); M(HumanBodyBones.LeftShoulder, -1); M(HumanBodyBones.RightShoulder, -1);
            M(HumanBodyBones.LeftUpperArm, 0); M(HumanBodyBones.RightUpperArm, 1); M(HumanBodyBones.LeftLowerArm, 2); M(HumanBodyBones.RightLowerArm, 3); M(HumanBodyBones.LeftHand, 4); M(HumanBodyBones.RightHand, 5);
            for (var b = HumanBodyBones.LeftThumbProximal; b <= HumanBodyBones.LeftLittleDistal; b++) M(b, 6);
            for (var b = HumanBodyBones.RightThumbProximal; b <= HumanBodyBones.RightLittleDistal; b++) M(b, 7);
            int Of(Transform t) { for (int i = 0; t != null && i < 12; i++, t = t.parent) if (map.TryGetValue(t, out int k)) return k; return -1; }
            int na = 0, nb = 0;
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || smr.sharedMesh == null) continue; var nm = smr.name.ToLowerInvariant(); if (nm.Contains("hair") || nm.Contains("pony")) continue;
                if (!smr.sharedMesh.isReadable) { Log($"SELF CLIP (QF73 1): {smr.name} is not readable - NOT MEASURED"); continue; }
                var w = smr.sharedMesh.boneWeights; var bones = smr.bones; var kind = new int[bones.Length]; for (int i = 0; i < bones.Length; i++) kind[i] = Of(bones[i]);
                smr.BakeMesh(_bake, true); var mx = smr.transform.localToWorldMatrix; var vs = _bake.vertices;
                var arm = new List<int>(); var aseg = new List<int>(); var body = new List<int>(); var bseg = new List<int>();
                for (int i = 0; i < w.Length; i++)
                {
                    int k = kind[w[i].boneIndex0]; if (k < 0) continue;
                    if (k >= 10) { body.Add(i); bseg.Add(k - 10); continue; }
                    if (k < 2)
                    {   // the upper arm: only beyond the armpit (above it arm and torso are one skin)
                        var a = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm).position; var b = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm).position;
                        if (Vector3.Dot(mx.MultiplyPoint3x4(vs[i]) - a, b - a) / (b - a).sqrMagnitude < 0.5f) continue;
                    }
                    arm.Add(i); aseg.Add(k);
                }
                na += arm.Count; nb += body.Count; _skins.Add(new Skin { R = smr, Arm = arm.ToArray(), ArmSeg = aseg.ToArray(), Body = body.ToArray(), BodySeg = bseg.ToArray() });
            }
            Log($"SELF CLIP (QF73 1): her skin read - {na} arm / hand points against {nb} torso / hip / thigh points");
        }

        const float Cell = 0.03f; readonly Dictionary<long, int> _headOf = new Dictionary<long, int>(8192); readonly List<int> _next = new List<int>(), _bs = new List<int>(), _as = new List<int>(); readonly List<Vector3> _bv = new List<Vector3>(), _bn = new List<Vector3>(), _av = new List<Vector3>();
        static long Key(int x, int y, int z) => ((long)(x & 0xFFFFF) << 40) | ((long)(y & 0xFFFFF) << 20) | (long)(z & 0xFFFFF);
        static int C(float v) => Mathf.FloorToInt(v / Cell);
        void LateUpdate()
        {
            if (!_on || _an == null) return;
            ArmNatural.Tick(_an, Time.time - _t0);
            _frames++; _headOf.Clear(); _next.Clear(); _bv.Clear(); _bn.Clear(); _bs.Clear(); _av.Clear(); _as.Clear();
            foreach (var s in _skins)
            {
                if (s.R == null || !s.R.enabled) continue;
                s.R.BakeMesh(_bake, true); var mx = s.R.transform.localToWorldMatrix; var v = _bake.vertices; var n = _bake.normals;
                for (int i = 0; i < s.Body.Length; i++)
                {
                    int q = s.Body[i]; if (q >= v.Length) continue; var p = mx.MultiplyPoint3x4(v[q]); long k = Key(C(p.x), C(p.y), C(p.z)); int id = _bv.Count;
                    _bv.Add(p); _bn.Add(mx.MultiplyVector(n[q]).normalized); _bs.Add(s.BodySeg[i]); _next.Add(_headOf.TryGetValue(k, out int h) ? h : -1); _headOf[k] = id;
                }
                for (int i = 0; i < s.Arm.Length; i++) { int q = s.Arm[i]; if (q < v.Length) { _av.Add(mx.MultiplyPoint3x4(v[q])); _as.Add(s.ArmSeg[i]); } }
            }
            float worst = 0f; string at = "-";
            for (int i = 0; i < _av.Count; i++)
            {
                var p = _av[i]; int cx = C(p.x), cy = C(p.y), cz = C(p.z); float best = 0.04f * 0.04f; int bi = -1;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                            if (_headOf.TryGetValue(Key(cx + x, cy + y, cz + z), out int id)) for (; id >= 0; id = _next[id]) { float d = (_bv[id] - p).sqrMagnitude; if (d < best) { best = d; bi = id; } }
                if (bi < 0) continue;
                float under = -Vector3.Dot(p - _bv[bi], _bn[bi]); if (under <= worst) continue;
                if (((p - _bv[bi]) + _bn[bi] * under).magnitude > 0.02f) continue;                 // beside the surface's edge, not under it
                worst = under; at = $"{Seg[_as[i]]} in her {BSeg[_bs[bi]]}";
            }
            if (worst > _worst) { _worst = worst; _worstAt = at; }
            if (worst > Deep) { if (_trace.Length < 700) _trace += $" {Time.time - _t0:0.00}s {worst * 1000f:0}mm {at};"; _clip++; _lastAt = Time.time - _t0; if (_firstAt < 0f) _firstAt = _lastAt; }
        }
    }
}
