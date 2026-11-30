using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (9): sitting on a real seat (the cardboard crate on Cattalus). The old "low step" (CAT_03) was the floor-sitting pose with
    /// nothing under it. Here the hips go to a declared seat top, the boots stay planted where they stood (two-bone legs, so she never
    /// slides), she leans forward on the way down and up, and the hands lie on top of the thighs. Everything is fitted to the DRAWN
    /// body (baked): the underside of her seat against the crate's top, the hands against the top of the thighs.
    /// </summary>
    public partial class SevenRestPose
    {
        static readonly P SeatP = new P
        {
            hipDrop = 0f, spine = new Vector3(0f, 3f, 6f), neck = 10f, head = 6f,
            upL = new Vector3(0.30f, -0.92f, 0.26f), foreL = new Vector3(0.90f, -0.36f, -0.22f),
            upR = new Vector3(0.30f, -0.92f, 0.26f), foreR = new Vector3(0.90f, -0.36f, -0.22f),
        };
        public float SitTime = 1.4f;
        /// <summary>The seat: where her hip joints rest (xz) and the height of its top.</summary>
        public Vector3 SeatAt; public float SeatTop;
        /// <summary>Her right hand goes to this point instead of her thigh (beside Panther, on him); null = the thigh.</summary>
        public Vector3? ReachRight; public Vector3 ReachNormal = Vector3.up;
        // the thigh's half-thickness starts 9 cm too large: the hands hover clear of the legs until the drawn thighs have been measured
        float _flesh = 0.125f, _fleshTo = 0.125f, _thigh = 0.215f, _thighTo = 0.215f, _reach; Vector3 _reachP; int _fits; float _fitT;
        readonly Vector3[] _ankle = new Vector3[2]; readonly Quaternion[] _ankleR = new Quaternion[2]; readonly Vector3[] _kneeDir = new Vector3[2];
        /// <summary>The last fit (mm): seat gap (+ = above the top), the boots against the floor, the lowest finger joint above the thigh.</summary>
        public string FitReport { get; private set; } = "not measured";
        public bool FitOk { get; private set; }

        /// <summary>Sit down on a seat (eased): she stands just in front of it with her back to it. Stand up again with Rise().</summary>
        public static SevenRestPose SitOn(GameObject seven, Vector3 hipsAt, float top)
        {
            var r = On(seven, Kind.SitSeat);
            r.SeatAt = hipsAt; r.SeatTop = top; r.EaseIn = true; r.RiseTime = 1.3f; r.ReachRight = null; r._reach = 0f;
            r._flesh = r._fleshTo = 0.125f; r._thigh = r._thighTo = 0.215f; r._fits = 0; r._fitT = 0f; r.FitOk = false; r.FitReport = "not measured"; r.Bow = r.Sob = 0f;
            r.PinHere();
            return r;
        }

        /// <summary>Before the spine: the planted ankles are remembered, the hips go back and down onto the seat. Returns the extra lean.</summary>
        float SeatBegin(Transform hips, float w)
        {
            for (int i = 0; i < 2; i++)
            {
                var ul = B(i == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var ll = B(i == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var ft = B(i == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                if (ul == null || ll == null || ft == null) continue;
                _ankle[i] = ft.position; _ankleR[i] = ft.rotation; _kneeDir[i] = (ll.position - (ul.position + ft.position) * 0.5f).normalized;
            }
            var a = B(HumanBodyBones.LeftUpperLeg); var b = B(HumanBodyBones.RightUpperLeg); if (a == null || b == null) return 0f;
            _flesh = Mathf.MoveTowards(_flesh, _fleshTo, Time.deltaTime * 0.12f);
            var mid = (a.position + b.position) * 0.5f;
            // back first, then down
            float back = 1f - Mathf.Pow(1f - w, 1.6f), down = Mathf.Pow(w, 1.35f);
            var to = new Vector3(Mathf.Lerp(mid.x, SeatAt.x, back), Mathf.Lerp(mid.y, SeatTop + _flesh, down), Mathf.Lerp(mid.z, SeatAt.z, back));
            hips.position += to - mid;
            return 30f * Mathf.Sin(Mathf.Clamp01(w) * Mathf.PI);
        }

        void SeatLeg(bool left, Transform u, Transform l, Transform f, float w)
        {
            if (u == null || l == null || f == null) return;
            int i = left ? 0 : 1; var side = left ? -transform.right : transform.right;
            var pole = Vector3.Slerp(_kneeDir[i].sqrMagnitude > 0.1f ? _kneeDir[i] : transform.forward, (transform.forward + transform.up * 0.5f + side * 0.1f).normalized, w);
            float la = Vector3.Distance(u.position, l.position), lb = Vector3.Distance(l.position, f.position);
            var toT = _ankle[i] - u.position; float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(la - lb) + 0.01f, (la + lb) * 0.9995f); var dir = toT.normalized;
            var pn = Vector3.ProjectOnPlane(pole, dir).normalized; if (pn.sqrMagnitude < 1e-4f) pn = transform.forward;
            float ang = Mathf.Acos(Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f));
            var knee = u.position + dir * Mathf.Cos(ang) * la + pn * Mathf.Sin(ang) * la;
            u.rotation = Quaternion.FromToRotation(l.position - u.position, knee - u.position) * u.rotation;
            l.rotation = Quaternion.FromToRotation(f.position - l.position, _ankle[i] - l.position) * l.rotation;
            f.rotation = _ankleR[i];
        }

        /// <summary>After the arms: the hands on the thighs (or the right one on its reach point), the fingers laid along the top.</summary>
        void SeatEnd(float w)
        {
            float hw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, w));
            _thigh = Mathf.MoveTowards(_thigh, _thighTo, Time.deltaTime * 0.18f);
            if (ReachRight.HasValue) _reachP = _reach < 0.05f ? ReachRight.Value : Vector3.MoveTowards(_reachP, ReachRight.Value, Time.deltaTime * 0.25f);
            _reach = Mathf.MoveTowards(_reach, ReachRight.HasValue && !_rising ? 1f : 0f, Time.deltaTime / 0.9f);
            if (hw > 0.001f) { SeatHand(false, hw, 0f); SeatHand(true, hw, Mathf.SmoothStep(0f, 1f, _reach)); }
            if (w > 0.999f && !_rising)
            {
                _fitT += Time.deltaTime;
                if (_fits < 3 && _fitT > 0.12f && Mathf.Abs(_flesh - _fleshTo) < 1e-4f && Mathf.Abs(_thigh - _thighTo) < 1e-4f) { _fitT = 0f; Fit(); }
            }
        }

        static readonly HumanBodyBones[][] FingersL =
        {
            new[] { HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal },
            new[] { HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal },
            new[] { HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal },
            new[] { HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal },
            new[] { HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal },
        };
        static readonly HumanBodyBones[][] FingersR =
        {
            new[] { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal },
            new[] { HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal },
            new[] { HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal },
            new[] { HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal },
            new[] { HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal },
        };

        /// <summary>The line of a thigh (hip joint, direction to the knee, length) and the direction away from its top.</summary>
        bool Thigh(bool right, out Vector3 hip, out Vector3 along, out float len, out Vector3 up)
        {
            var u = B(right ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg); var l = B(right ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg);
            hip = along = up = Vector3.zero; len = 0f; if (u == null || l == null) return false;
            hip = u.position; along = l.position - hip; len = along.magnitude; along /= Mathf.Max(1e-4f, len);
            up = Vector3.ProjectOnPlane(Vector3.up, along).normalized;
            return up.sqrMagnitude > 0.1f;
        }

        /// <summary>Where along the thigh the wrist lies (share of its length); half the hand's thickness at the knuckles (m).</summary>
        const float WristFrom = 0.34f, HandThick = 0.020f;
        void SeatHand(bool right, float w, float reach)
        {
            if (!Thigh(right, out var hip, out var along, out var len, out var up)) return;
            var hand = B(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand); var elbow = B(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            if (hand == null || elbow == null) return;
            var side = right ? transform.right : -transform.right;
            var at = hip + along * (WristFrom * len) + up * (_thigh + HandThick);
            var n = up; var wantAlong = Vector3.ProjectOnPlane(along - side * 0.15f, up).normalized;
            if (reach > 0.001f)
            {
                // lifted clear of her leg on the way over
                at = Vector3.Lerp(at, _reachP, reach) + Vector3.up * (0.07f * Mathf.Sin(reach * Mathf.PI));
                var rn = ReachNormal.sqrMagnitude > 0.1f ? ReachNormal.normalized : up; n = Vector3.Slerp(n, rn, reach).normalized;
                var ra = Vector3.ProjectOnPlane(Vector3.Slerp(wantAlong, (transform.forward + side * 0.5f).normalized, reach), n);
                if (ra.sqrMagnitude > 0.01f) wantAlong = ra.normalized;
            }
            HandHold.ArmTo(_a, right, at, elbow.position + side * 0.10f - transform.forward * 0.15f - Vector3.up * 0.10f, w);
            if (HandHold.Palm(_a, right, out _, out var palm, out var dir) && wantAlong.sqrMagnitude > 0.1f)
            {
                var q = Quaternion.LookRotation(wantAlong, -n) * Quaternion.Inverse(Quaternion.LookRotation(dir, palm));
                hand.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * hand.rotation;
            }
            // the fingers lie straight along the top, a little apart, the tips just resting (never curled down into her legs)
            var set = right ? FingersR : FingersL; var thumbSide = -side; thumbSide = Vector3.ProjectOnPlane(thumbSide, n).normalized;
            for (int f = 0; f < 5; f++)
            {
                float spread = f == 4 ? 0.85f : 0.07f * (1.3f - f);
                for (int j = 0; j < 3; j++)
                {
                    var bone = B(set[f][j]); if (bone == null || bone.childCount == 0) continue;
                    var child = j < 2 ? B(set[f][j + 1]) : bone.GetChild(0); if (child == null) continue;
                    var want = (wantAlong + thumbSide * spread - n * (f == 4 ? 0f : j * 0.035f)).normalized;
                    var cur = child.position - bone.position; if (cur.sqrMagnitude < 1e-8f) continue;
                    bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur.normalized, want), w) * bone.rotation;
                }
            }
        }

        static Mesh _bake; static readonly List<Vector3> _bv = new List<Vector3>(), _pts = new List<Vector3>();
        /// <summary>Measure the drawn body against the seat, the floor and the thighs, and move what is off.</summary>
        void Fit()
        {
            _fits++;
            if (_bake == null) _bake = new Mesh();
            _pts.Clear();
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || smr.sharedMesh == null || smr.sharedMesh.vertexCount < 2000) continue;
                smr.BakeMesh(_bake, true); _bake.GetVertices(_bv);
                var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                foreach (var v in _bv) _pts.Add(m.MultiplyPoint3x4(v));
            }
            if (_pts.Count == 0) return;
            var f = Flat(transform.forward).normalized; var r = Flat(transform.right).normalized;
            float seat = float.MaxValue; var boot = new[] { float.MaxValue, float.MaxValue };
            foreach (var v in _pts)
            {
                var d = Flat(v - SeatAt); float a = Vector3.Dot(d, f), s = Vector3.Dot(d, r);
                if (a > -0.17f && a < 0.12f && Mathf.Abs(s) < 0.21f && v.y > SeatTop - 0.2f) seat = Mathf.Min(seat, v.y);
                for (int i = 0; i < 2; i++) if (Flat(v - _ankle[i]).sqrMagnitude < 0.2f * 0.2f && v.y < _ankle[i].y) boot[i] = Mathf.Min(boot[i], v.y);
            }
            float gap = seat < float.MaxValue ? seat - SeatTop : 0f;
            // the top of each thigh under the hand. The first pass leaves the arm and hand out (they still hover a few cm above the legs);
            // later passes keep that height and only check the fingers against it.
            float top = 0f, finger = float.MaxValue;
            foreach (var right in new[] { false, true })
            {
                if (right && _reach > 0.01f) continue;
                if (!Thigh(right, out var hip, out var along, out var len, out var up)) continue;
                var hd = B(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand); var el = B(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                if (hd == null || el == null) continue;
                var joints = new List<Vector3>();
                foreach (var chain in right ? FingersR : FingersL)
                    foreach (var hb in chain) { var bone = B(hb); if (bone != null) { joints.Add(bone.position); if (bone.childCount > 0) joints.Add(bone.GetChild(0).position); } }
                int fingers = joints.Count;
                joints.Add(hd.position); for (int k = 1; k < 5; k++) joints.Add(Vector3.Lerp(hd.position, el.position, k / 4f));
                float h = _thighTop;
                if (_fits == 1)
                {
                    var lat = Vector3.Cross(along, up); h = 0f;
                    foreach (var v in _pts)
                    {
                        var d = v - hip; float a = Vector3.Dot(d, along);
                        if (a < WristFrom * len || a > WristFrom * len + 0.19f || Mathf.Abs(Vector3.Dot(d, lat)) > 0.06f) continue;
                        float y = Vector3.Dot(d, up); if (y < 0.03f || y > 0.2f) continue;
                        bool arm = false; foreach (var j in joints) if ((v - j).sqrMagnitude < 0.045f * 0.045f) { arm = true; break; }
                        if (!arm) h = Mathf.Max(h, y);
                    }
                }
                top = Mathf.Max(top, h);
                for (int k = 0; k < fingers; k++) { var d = joints[k] - hip; float a = Vector3.Dot(d, along); if (a > 0f && a < len) finger = Mathf.Min(finger, Vector3.Dot(d, up) - h); }
            }
            if (_fits == 1)
            {
                _fleshTo = Mathf.Clamp(_flesh - gap, 0.06f, 0.2f);
                _thighTop = top > 0.05f ? top : 0.122f;
                _thighTo = Mathf.Clamp(_thighTop + 0.003f, 0.09f, 0.17f);
            }
            else if (Mathf.Abs(gap) > 0.006f) _fleshTo = Mathf.Clamp(_flesh - gap, 0.06f, 0.2f);
            float g0 = Ground.Height(_ankle[0].x, _ankle[0].z), g1 = Ground.Height(_ankle[1].x, _ankle[1].z);
            FitOk = _fits > 1 && Mathf.Abs(gap) < 0.02f && Mathf.Abs(boot[0] - g0) < 0.03f && Mathf.Abs(boot[1] - g1) < 0.03f && finger > 0f;
            FitReport = $"pass {_fits}: the underside of her seat {gap * 1000f:0} mm from the top ({SeatTop:0.00} m), boots {(boot[0] - g0) * 1000f:0} / {(boot[1] - g1) * 1000f:0} mm from the floor, thigh top {top * 1000f:0} mm over the bone, lowest finger joint {finger * 1000f:0} mm above the thigh ({(FitOk ? "ok" : _fits < 3 ? "fitting" : "FAIL")})";
            string msg = "SEAT FIT (QF46 9): " + FitReport;
            Debug.Log("[Seven] " + msg);
            if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(msg);
        }
        float _thighTop = 0.122f;

        /// <summary>Seated and fitted (the hands down on her thighs).</summary>
        public bool Settled => Pose == Kind.SitSeat && Weight >= 0.999f && _fits >= 2 && Mathf.Abs(_thigh - _thighTo) < 1e-3f && Mathf.Abs(_flesh - _fleshTo) < 1e-3f;
    }
}
