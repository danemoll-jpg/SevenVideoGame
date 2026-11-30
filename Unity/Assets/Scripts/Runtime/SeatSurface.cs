using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (9): the underside of a person's seat on the drawn body - the ONE measure for the crate (SevenRestPoseSeat), the floor seat
    /// (SevenRestPoseFloor) and the SEAT CONTACT check.
    ///
    /// What was wrong before: all three took "the lowest points in a circle round the hips". When a leg goes down near the seat, that
    /// circle also holds the shin. On the crate, her wide idle stance left one boot 35 cm behind her root: that shin ran down through
    /// the crate 10 cm from her hips. SEAT FIT's "-199 mm" was the edge of its own window (it only looked 200 mm down), so every pass
    /// asked for 20 cm more height until it hit its limit: she ended up in the air, and the check called it "19.4 cm into it".
    ///
    /// Her mesh is not readable in a build (no bone weights), so a point belongs to the nearest bone SEGMENT: it counts only when that is
    /// the pelvis, the lower spine or the first third of a thigh - never a shin, boot, arm, hand, or the straps further down the thigh -
    /// and only behind / just ahead of the hip joints. Checked in Blender against her real weights (sit_idle, Seated Idle): the
    /// same height to 1 mm, no point weighted to a shin. The surface is the mean of the lowest 3 % of those points.
    /// </summary>
    public static class SeatSurface
    {
        static readonly List<Vector3> _l = new List<Vector3>();
        public static bool Lowest(Animator an, List<Vector3> body, out float y, out Vector3 at)
        {
            y = 0f; at = Vector3.zero; if (an == null || !an.isHuman || body == null) return false;
            Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
            var ul = B(HumanBodyBones.LeftUpperLeg); var ur = B(HumanBodyBones.RightUpperLeg); var kl = B(HumanBodyBones.LeftLowerLeg); var kr = B(HumanBodyBones.RightLowerLeg);
            var fl = B(HumanBodyBones.LeftFoot); var fr = B(HumanBodyBones.RightFoot); var hips = B(HumanBodyBones.Hips); var head = B(HumanBodyBones.Head);
            if (ul == null || ur == null || kl == null || kr == null || fl == null || fr == null || hips == null || head == null) return false;
            var seg = new List<(Vector3 a, Vector3 b, int kind)>();      // kind: 0 the seat, 1 a thigh (its first third counts), 2 anything else
            void S(Transform a, Transform b, int kind) { if (a != null && b != null) seg.Add((a.position, b.position, kind)); }
            S(ul, ur, 0); S(hips, B(HumanBodyBones.Spine) != null ? B(HumanBodyBones.Spine) : head, 0);
            S(B(HumanBodyBones.Spine), head, 2);
            S(ul, kl, 1); S(ur, kr, 1); S(kl, fl, 2); S(kr, fr, 2);
            S(fl, B(HumanBodyBones.LeftToes), 2); S(fr, B(HumanBodyBones.RightToes), 2);
            foreach (var left in new[] { true, false })
            {
                var ua = B(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var la = B(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var hd = B(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); var md = B(left ? HumanBodyBones.LeftMiddleDistal : HumanBodyBones.RightMiddleDistal);
                S(ua, la, 2); S(la, hd, 2); S(hd, md, 2);
            }
            var mid = (ul.position + ur.position) * 0.5f; var f = (kl.position + kr.position) * 0.5f - mid; f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) return false;
            f.Normalize(); float k = Vector3.Distance(ul.position, kl.position) / 0.435f;
            _l.Clear();
            foreach (var p in body)
            {
                var d = p - mid; if (d.y > 0.05f * k || d.y < -0.45f * k) continue;
                float along = Vector3.Dot(d, f); if (along < -0.22f * k || along > 0.10f * k) continue;
                float best = float.MaxValue, bt = 0f; int kind = 2;
                foreach (var (a, b, kd) in seg)
                {
                    var ab = b - a; float t = Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude); float q = (p - (a + ab * Mathf.Clamp01(t))).sqrMagnitude;
                    if (q < best) { best = q; bt = t; kind = kd; }
                }
                if (kind == 0 || kind == 1 && bt < 0.35f) _l.Add(p);
            }
            if (_l.Count < 12) return false;
            _l.Sort((a, b) => a.y.CompareTo(b.y)); int n = Mathf.Max(1, _l.Count / 30);
            for (int i = 0; i < n; i++) { y += _l[i].y; at += _l[i]; }
            y /= n; at /= n; return true;
        }
    }
}
