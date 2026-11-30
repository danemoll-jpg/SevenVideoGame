using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (9): the floor seat (Kind.SitFloor: BIA_12's reunion aboard, the in-engine meadow) really rests on the floor. Before, the
    /// hips went down by a fixed 0.80 m from the idle pose and the legs kept fixed angles that put the soles ~12 cm lower than the
    /// seat: with the boots on the floor her seat was in the air (Dan's CAT_03 picture; BIA_12 was the same). Now the hips go to the
    /// floor (her root's height) plus the thickness of her drawn body, the legs are solved to ankles on the floor in front of
    /// her, and both are fitted to her baked mesh (seat and soles) twice.
    /// </summary>
    public partial class SevenRestPose
    {
        float _fSeat = 0.13f, _fSole = 0.1f, _fAt; int _fFits; Kind _fFor = Kind.None;
        static readonly List<Vector3> _fPts = new List<Vector3>();

        /// <summary>Before the spine: the hip joints at the height of a seat on the floor.</summary>
        void FloorBegin(Transform hips, float w)
        {
            if (_fFor != Pose) { _fFor = Pose; _fFits = 0; _fAt = 0f; }
            var a = B(HumanBodyBones.LeftUpperLeg); var b = B(HumanBodyBones.RightUpperLeg); if (a == null || b == null) return;
            float y = (a.position.y + b.position.y) * 0.5f, want = transform.position.y + _fSeat;
            hips.position += Vector3.up * ((want - y) * w);
        }
        /// <summary>One leg: the knee up, the ankle on the floor in front of her.</summary>
        void FloorLeg(bool left, Transform u, Transform l, Transform f, Transform toe, float w)
        {
            if (u == null || l == null || f == null) return;
            var F = transform.forward; var side = left ? -transform.right : transform.right;
            float la = Vector3.Distance(u.position, l.position), lb = Vector3.Distance(l.position, f.position);
            var t = u.position + F * ((la + lb) * LegReach) + side * (LegReach > 0.8f ? 0.02f : 0.05f); t.y = transform.position.y + _fSole;
            t = Vector3.Lerp(f.position, t, w);
            var d0 = t - u.position; float d = Mathf.Clamp(d0.magnitude, Mathf.Abs(la - lb) + 0.01f, (la + lb) * 0.999f); var dir = d0.normalized;
            var pn = Vector3.ProjectOnPlane(Vector3.up + F * 0.2f + side * (LegReach > 0.8f ? 0.04f : 0.12f), dir).normalized; if (pn.sqrMagnitude < 1e-4f) return;
            float c = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f);
            var knee = u.position + dir * (c * la) + pn * (Mathf.Sqrt(1f - c * c) * la);
            u.rotation = Quaternion.FromToRotation(l.position - u.position, knee - u.position) * u.rotation;
            l.rotation = Quaternion.FromToRotation(f.position - l.position, u.position + dir * d - l.position) * l.rotation;
            Aim(f, toe, (F * 0.9f - Vector3.up * 0.42f + side * 0.08f).normalized);
        }
        /// <summary>Fitted to her drawn body: the underside of her seat and the lower sole on the floor.</summary>
        void FloorEnd(float w)
        {
            if (w < 0.999f || _rising || _fFits >= 2) return;
            _fAt += Time.deltaTime; if (_fAt < 0.1f * (_fFits + 1)) return;
            _fFits++;
            DrawnBody.Sample(transform, _fPts, 9000); if (_fPts.Count < 200) return;
            var a = B(HumanBodyBones.LeftUpperLeg); var b = B(HumanBodyBones.RightUpperLeg); var fl = B(HumanBodyBones.LeftFoot); var fr = B(HumanBodyBones.RightFoot);
            if (a == null || b == null || fl == null || fr == null) return;
            float floor = transform.position.y, seat = SeatSurface.Lowest(_a, _fPts, out float sy, out _) ? sy : float.PositiveInfinity, sole = Mathf.Min(FloorLow(fl.position + transform.forward * 0.06f, 0.14f), FloorLow(fr.position + transform.forward * 0.06f, 0.14f));
            if (!float.IsInfinity(seat)) _fSeat = Mathf.Clamp(_fSeat - (seat - floor), 0.05f, 0.25f);
            if (!float.IsInfinity(sole)) _fSole = Mathf.Clamp(_fSole - (sole - floor), 0.04f, 0.2f);
            if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log($"floor seat (QF46 9) fit {_fFits}: her seat was {(seat - floor) * 100f:0.0} cm and her lower sole {(sole - floor) * 100f:0.0} cm above the floor - hip joints now {_fSeat:0.000} m, ankles {_fSole:0.000} m up");
        }
        float _kHip;          // a little more hip drop, so the knee pads rest on the floor
        float _kAnkle = 0.1f, _kAt; int _kFits; Kind _kFor = Kind.None;
        /// <summary>QF46 (9): kneeling, the shin runs back along the floor and the instep lies on it. Before (Round 19 - rc9) the shin and
        /// the foot had fixed angles tipped down, which put both boots ~15 cm through the floor in FIN_10.</summary>
        void KneelShin(Transform l, Transform f, Transform toe, Vector3 back)
        {
            if (l == null || f == null) return;
            if (_kFor != Pose) { _kFor = Pose; _kFits = 0; _kAt = 0f; _kHip = 0f; }
            float len = Vector3.Distance(l.position, f.position), dy = Mathf.Clamp((transform.position.y + _kAnkle - l.position.y) / Mathf.Max(0.05f, len), -0.6f, 0.6f);
            back = Vector3.ProjectOnPlane(back, Vector3.up).normalized;
            Aim(l, f, back * Mathf.Sqrt(1f - dy * dy) + Vector3.up * dy);
            Aim(f, toe, back * 0.985f + Vector3.down * 0.17f);
        }
        /// <summary>Fitted to her drawn body: the lowest point of the lower boot on the floor.</summary>
        void KneelEnd(float w)
        {
            if (w < 0.999f || _rising || _kFits >= 5) return;
            _kAt += Time.deltaTime; if (_kAt < 0.1f * (_kFits + 1)) return;
            _kFits++;
            DrawnBody.Sample(transform, _fPts, 9000); if (_fPts.Count < 200) return;
            var fl = B(HumanBodyBones.LeftFoot); var fr = B(HumanBodyBones.RightFoot); if (fl == null || fr == null) return;
            var b = -transform.forward * 0.08f + Vector3.up * 0.1f; float floor = transform.position.y, low = Mathf.Min(FloorLow(fl.position + b, 0.16f), FloorLow(fr.position + b, 0.16f));
            if (float.IsInfinity(low)) return;
            _kAnkle = Mathf.Clamp(_kAnkle - (low - floor), 0.05f, 0.3f);
            var kl = B(HumanBodyBones.LeftLowerLeg); var kr = B(HumanBodyBones.RightLowerLeg); float knee = float.PositiveInfinity;
            if (kl != null && kr != null) { var up = Vector3.up * 0.06f; knee = Mathf.Min(FloorLow(kl.position + up, 0.11f), FloorLow(kr.position + up, 0.11f)); if (!float.IsInfinity(knee)) _kHip = Mathf.Clamp(_kHip + (knee - floor), -0.06f, 0.1f); }
            if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log($"kneel (QF46 9) fit {_kFits}: her lower boot was {(low - floor) * 100f:0.0} cm above the floor -> ankles at {_kAnkle * 100f:0.0} cm; the lower knee was {(knee - floor) * 100f:0.0} cm above it -> hips {_kHip * 100f:0.0} cm lower");
        }
        static float FloorLow(Vector3 c, float r)
        {
            float low = float.PositiveInfinity;
            foreach (var q in _fPts) { float x = q.x - c.x, z = q.z - c.z; if (x * x + z * z < r * r && q.y < c.y + 0.02f && q.y < low) low = q.y; }
            return low;
        }
    }
}
