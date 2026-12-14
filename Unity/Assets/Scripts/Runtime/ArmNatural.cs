using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF75 (3) - Dan: pocketing a crystal bends her elbow in a way an elbow can't bend. QF73's arm was a plain two-bone solve: it put the
    /// wrist in the right place with the elbow thrown out sideways, and never turned the upper arm with it, so the forearm folded across
    /// the elbow's hinge instead of about it. Here the arm is solved the way an arm is made:
    ///  - the elbow's own hinge is read from her rig (<see cref="Calibrate"/>: the Humanoid's "Forearm Stretch" muscle moved alone);
    ///  - the elbow goes behind her and a little out, the upper arm is turned so the hinge lies across the bend: it can only fold forward;
    ///  - the turn the hand needs is shared between the forearm and the wrist.
    /// </summary>
    public static class ArmNatural
    {
        public class Rig { public Transform U, L, H; public Vector3 UDir, UHinge, LDir, LHinge; public Quaternion HandRest; public bool Ok; }
        static readonly Dictionary<Animator, Rig> _rigs = new Dictionary<Animator, Rig>(), _rigsL = new Dictionary<Animator, Rig>();

        public static Rig Of(Animator an, bool right = true) { var d = right ? _rigs : _rigsL; if (!d.TryGetValue(an, out var r) || r.U == null) d[an] = r = Calibrate(an, right); return r; }
        static Rig Calibrate(Animator an, bool right)
        {
            var r = new Rig { U = an.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm), L = an.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm), H = an.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand) };
            if (r.U == null || r.L == null || r.H == null || an.avatar == null || !an.avatar.isHuman) return r;
            var all = an.GetComponentsInChildren<Transform>(true); var ps = new Vector3[all.Length]; var qs = new Quaternion[all.Length];
            for (int i = 0; i < all.Length; i++) { ps[i] = all[i].localPosition; qs[i] = all[i].localRotation; }
            try
            {
                using (var hp = new HumanPoseHandler(an.avatar, an.transform))
                {
                    var p = new HumanPose(); hp.GetHumanPose(ref p); var names = HumanTrait.MuscleName; string s = right ? "Right" : "Left";
                    for (int m = 0; m < names.Length && m < p.muscles.Length; m++)
                        if (names[m].StartsWith(s + " Forearm") || names[m].StartsWith(s + " Hand") || names[m].StartsWith(s + " Arm")) p.muscles[m] = names[m] == s + " Forearm Stretch" ? -0.2f : 0f;
                    hp.SetHumanPose(ref p);
                }
                var u = (r.L.position - r.U.position).normalized; var f = (r.H.position - r.L.position).normalized; var n = Vector3.Cross(u, f);
                if (n.magnitude > 0.2f)
                {
                    n.Normalize(); r.UDir = r.U.InverseTransformDirection(u); r.UHinge = r.U.InverseTransformDirection(n); r.LDir = r.L.InverseTransformDirection(f); r.LHinge = r.L.InverseTransformDirection(n);
                    r.HandRest = r.H.localRotation; r.Ok = true;
                }
            }
            catch (System.Exception e) { Debug.Log("[Seven] ELBOW NATURAL (QF75 3): the rig could not be read: " + e.Message); }
            for (int i = 0; i < all.Length; i++) { all[i].localPosition = ps[i]; all[i].localRotation = qs[i]; }
            Debug.Log($"[Seven] ELBOW NATURAL (QF75 3): her {(right ? "right" : "left")} elbow's hinge read from her rig {(r.Ok ? "ok" : "FAILED")} (upper arm {r.UHinge:0.00}, forearm {r.LHinge:0.00})");
            return r;
        }

        static Quaternion Map(Vector3 dirL, Vector3 upL, Vector3 dirW, Vector3 upW) => Quaternion.LookRotation(dirW, upW) * Quaternion.Inverse(Quaternion.LookRotation(dirL, upL));
        static float TwistAbout(Quaternion q, Vector3 axis) { var v = new Vector3(q.x, q.y, q.z); float s = Vector3.Dot(v, axis); float a = 2f * Mathf.Atan2(s, q.w) * Mathf.Rad2Deg; return Mathf.DeltaAngle(0f, a); }

        /// <summary>The wrist to target with the elbow toward pole; the hand ends turned to handWorld. False = the rig could not be read.</summary>
        public static bool Solve(Rig r, Vector3 target, Vector3 pole, Quaternion handWorld, float w)
        {
            if (r == null || !r.Ok) return false; if (w <= 0.001f) return true;
            Quaternion u0 = r.U.rotation, l0 = r.L.localRotation, h0 = r.H.localRotation;
            float la = Vector3.Distance(r.U.position, r.L.position), lb = Vector3.Distance(r.L.position, r.H.position);
            var to = target - r.U.position; float d = Mathf.Clamp(to.magnitude, Mathf.Abs(la - lb) + 0.02f, (la + lb) * 0.995f); var dir = to.normalized;
            var pn = Vector3.ProjectOnPlane(pole - r.U.position, dir).normalized;
            float A = Mathf.Acos(Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f));
            var elbow = r.U.position + dir * Mathf.Cos(A) * la + pn * Mathf.Sin(A) * la; var wrist = r.U.position + dir * d;
            var hinge = Vector3.Cross(dir, -pn).normalized;                         // the forearm folds away from the pole
            r.U.rotation = Map(r.UDir, r.UHinge, (elbow - r.U.position).normalized, hinge);
            var fore = (wrist - r.L.position).normalized;
            r.L.rotation = Map(r.LDir, r.LHinge, fore, hinge);
            float tw = TwistAbout(handWorld * Quaternion.Inverse(r.L.rotation * r.HandRest), fore);
            r.L.rotation = Quaternion.AngleAxis(Mathf.Clamp(tw * 0.5f, -50f, 50f), fore) * r.L.rotation;
            r.H.rotation = handWorld;
            if (w < 0.999f)
            {
                Quaternion u1 = r.U.rotation, l1 = r.L.localRotation, h1 = r.H.localRotation;
                r.U.rotation = Quaternion.Slerp(u0, u1, w); r.L.localRotation = Quaternion.Slerp(l0, l1, w); r.H.localRotation = Quaternion.Slerp(h0, h1, w);
            }
            return true;
        }

        /// <summary>An arm already posed by another solver (a hold): every joint stays where it is and the hand as it is turned, but the upper
        /// arm and forearm are rolled so that the bend is on the elbow's hinge (w = the hold's weight).</summary>
        public static void Align(Rig r, float w, Vector3 outward, Vector3 forward, float wider = 0f)
        {
            if (r == null || !r.Ok || w <= 0.001f) return;
            // the elbow clear of her ribs: swung out about the line from her shoulder to her wrist (the hand stays exactly where it is)
            var hr0 = r.H.rotation; var axis = (r.H.position - r.U.position).normalized;
            // (and low, never in front of her: the smallest swing that gives a natural elbow)
            float Off()
            {
                var ua = r.L.position - r.U.position; var un = ua.normalized; var e = Vector3.ProjectOnPlane(un, axis); float fwd = e.magnitude > 0.15f ? Vector3.Dot(e.normalized, forward) : 0f;
                return Mathf.Max(0f, MinOut + wider - Vector3.Dot(ua, outward)) * 8f + Mathf.Max(0f, un.y + 0.06f) * 4f + Mathf.Max(0f, fwd - 0.2f) * 2f;
            }
            if (Off() > 1e-3f)
            {
                var uq = r.U.rotation; float best = Off(); var bq = uq;
                for (int i = 1; i <= 15; i++) foreach (float sg in new[] { 1f, -1f })
                { r.U.rotation = Quaternion.AngleAxis(sg * i * 4f, axis) * uq; float o = Off() + i * 0.004f; if (o < best - 1e-4f) { best = o; bq = r.U.rotation; } }
                r.U.rotation = Quaternion.Slerp(uq, bq, w); r.H.rotation = hr0;
            }
            var u = (r.L.position - r.U.position).normalized; var f = (r.H.position - r.L.position).normalized; var n = Vector3.Cross(u, f); float k = w * Mathf.InverseLerp(0.1f, 0.3f, n.magnitude); if (k <= 0f) return;
            n.Normalize(); var hw = r.H.rotation; Quaternion u0 = r.U.rotation, l0 = r.L.rotation;
            var l1 = Map(r.LDir, r.LHinge, f, n); float tw = TwistAbout(hw * Quaternion.Inverse(l1 * r.HandRest), f); l1 = Quaternion.AngleAxis(Mathf.Clamp(tw * 0.5f, -50f, 50f), f) * l1;
            r.U.rotation = Quaternion.Slerp(u0, Map(r.UDir, r.UHinge, u, n), k); r.L.rotation = Quaternion.Slerp(l0, l1, k); r.H.rotation = hw;
        }

        static readonly float MinOut = OutArg();
        static float OutArg() { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-minout"); return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0.12f; }

        // ------------------------------------------------------------------------------------------ the check
        /// <summary>The pocket's arm has the hand (before that it is still the two-handed hold's wrist, which HOLD CHECK measures).</summary>
        public static bool Owns; public static string Note = "";
        public const float BendMax = 140f, HingeMax = 22f, OutMax = 48f, WristMax = 65f, TwistMax = 95f, BackMax = 60f;
        static int _moves, _failed, _frames, _bad, _f, _b; static string _what = "", _first; static bool _on; static float _mBend, _mOff, _mOut, _mWrist, _mTwist, _mBack; static readonly List<string> _fails = new List<string>();
        public static bool Any => _moves > 0;
        public static void Open(string what) { _what = what; _f = _b = 0; _first = null; _mBend = _mOff = _mOut = _mWrist = _mTwist = _mBack = 0f; _on = true; }
        public static void Tick(Animator an, float t)
        {
            if (!_on || an == null) return; var r = Of(an); if (!r.Ok) return; _f++;
            var u = (r.L.position - r.U.position).normalized; var f = (r.H.position - r.L.position).normalized; var body = an.transform;
            float bend = Vector3.Angle(u, f), off = 0f; string why = null;
            if (bend > 12f)
            {
                // the axis it really folds about against the axis the joint has
                off = Vector3.Angle(Vector3.Cross(u, f), r.U.TransformDirection(r.UHinge));
                if (off > HingeMax) why = $"folds {off:0} deg off its hinge";
                var line = (r.H.position - r.U.position).normalized; var e = Vector3.ProjectOnPlane(u, line).normalized;
                if (bend > 25f && Vector3.Dot(e, body.forward) > 0.35f) why = why ?? "the elbow points forward";
                if (Vector3.Dot(u, body.up) > 0.1f) why = why ?? "the elbow is above her shoulder";
            }
            // the upper arm out from her side (seen from the front)
            float outw = Mathf.Asin(Mathf.Clamp(Vector3.Dot(u, body.right), -1f, 1f)) * Mathf.Rad2Deg; // how far the upper arm goes behind the plane of her own chest (a shoulder reaches about 60 degrees back)
            var sh2 = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var hp2 = an.GetBoneTransform(HumanBodyBones.Hips); var mid = (sh2.position + r.U.position) * 0.5f;
            var chestF = Vector3.Cross(r.U.position - sh2.position, (mid - hp2.position)).normalized; if (Vector3.Dot(chestF, body.forward) < 0f) chestF = -chestF;
            float back = Mathf.Asin(Mathf.Clamp(-Vector3.Dot(u, chestF), -1f, 1f)) * Mathf.Rad2Deg;
            float wrist = Vector3.Angle(f, (Finger(an) - r.H.position).normalized);
            float tw = Mathf.Abs(TwistAbout(Quaternion.Inverse(r.L.rotation) * r.H.rotation * Quaternion.Inverse(r.HandRest), r.LDir) + TwistAbout(Quaternion.Inverse(Map(r.LDir, r.LHinge, f, r.U.TransformDirection(r.UHinge))) * r.L.rotation, r.LDir));
            if (bend > BendMax) why = why ?? $"bent {bend:0} deg";
            if (Mathf.Abs(outw) > OutMax) why = why ?? $"the upper arm {Mathf.Abs(outw):0} deg out from her side";
            if (back > BackMax) why = why ?? $"the upper arm swung back {back:0} deg";
            if (Owns && wrist > WristMax) why = why ?? $"the wrist bent {wrist:0} deg";
            if (Owns && tw > TwistMax) why = why ?? $"the forearm turned {tw:0} deg";
            _mBend = Mathf.Max(_mBend, bend); _mOff = Mathf.Max(_mOff, off); _mOut = Mathf.Max(_mOut, Mathf.Abs(outw)); _mBack = Mathf.Max(_mBack, back); if (Owns) _mWrist = Mathf.Max(_mWrist, wrist); if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-elbowtrace") >= 0) ChapterCapture.I?.Log($"elbow trace {t:0.00} s: bend {bend:0} off {off:0} out {outw:0} back {back:0} wrist {wrist:0} turned {tw:0} {Note}"); if (Owns) _mTwist = Mathf.Max(_mTwist, tw);
            if (why != null) { _b++; _first = _first ?? $"{why} at {t:0.00} s"; }
        }
        static Vector3 Finger(Animator an) { var m = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal); return m != null ? m.position : an.GetBoneTransform(HumanBodyBones.RightHand).position; }
        public static string Close()
        {
            if (!_on) return null; _on = false; _moves++; _frames += _f; _bad += _b; bool ok = _b == 0 && _f > 0; if (!ok) { _failed++; _fails.Add($"{_what}: {_b} of {_f} ({_first ?? "not measured"})"); }
            return $"ELBOW NATURAL (QF75 3) {_what}: {_f} frames, past an elbow's range in {_b} (must be 0){(_first != null ? "; first: " + _first : "")}; most bent {_mBend:0} deg, off its hinge {_mOff:0} (max {HingeMax:0}), upper arm out {_mOut:0} (max {OutMax:0}) and back {_mBack:0} (max {BackMax:0}), wrist {_mWrist:0} (max {WristMax:0}), forearm turned {_mTwist:0} (max {TwistMax:0}) - {(ok ? "PASS" : "FAIL")}";
        }
        public static string Summary() => $"ELBOW NATURAL (QF75 3) SUMMARY: {_moves} pocketing(s) / take-out(s), {_frames} frames, past an elbow's range {_bad} (must be 0) - {(_failed == 0 ? "PASS" : "FAIL: " + string.Join("; ", _fails))}";
    }
}
