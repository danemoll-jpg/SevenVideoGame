using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF45 (14) - her dodge, rebuilt. What made the old one clunky: one clip (7_dodge, a lean-back) at 1.6x speed for every
    /// direction; the body was slid 1.15 m in 0.22 s beside it (no root motion: her feet skated), input was locked for 0.26 s whatever
    /// she wanted to do, and the clip was then cut off half-way into a snap back to the guard.
    /// The project has no other evade clip of hers (Art/Mixamo holds only 7_dodge; new Mixamo clips are Dan's downloads), so the
    /// four moves are built on her guard pose, the travel and the pose driven by the same clock (nothing can slide against it):
    ///  - sidestep left / right and backstep: a low, quick two-step - she pushes off, the leading foot travels and plants, the
    ///    trailing foot follows (each foot moved by IK from where it stood to where it lands, locked to the floor while planted),
    ///    hips low, the body leaning into the move and back, her guard up, always facing him;
    ///  - forward (toward him / along the run): a combat roll - she tucks, goes over her back once, and comes up facing him; her
    ///    lowest body point is kept exactly on the floor (head / helmet, knees, boots, hands never go through it).
    /// 0.42-0.6 s, 2-3 m, in over 0.06 s from anything, safe in the middle, and from 70 % of the move she can already attack, block,
    /// dodge again or walk on. Dust and a whoosh; no camera jerk (the follow camera just follows).
    /// </summary>
    public partial class ChapterSeven
    {
        public enum DodgeKind { Left, Right, Back, Roll }
        public DodgeKind LastDodge { get; private set; }
        Vector3 _dDir; float _dLen, _dTime = 0.45f, _dDone, _dW, _dU; bool _dActive, _dLanded;
        Vector3 _dFootL, _dFootR, _dOffL, _dOffR; bool _dFeet, _dLeadRight; float _dYaw0;
        Vector3 _plantL, _plantR, _endL, _endR; bool _wasPlantL, _wasPlantR, _endSetL, _endSetR;
        static readonly HashSet<string> _dShots = new HashSet<string>();
        /// <summary>From here on she may act again (attack, block, dodge, move).</summary>
        const float DodgeCancelAt = 0.7f;
        bool DodgeSafe => Act == FightAct.Dodge && _dU < (IsDash ? DashSafeTo : 0.72f);
        /// <summary>QF55 (36): the side-dash (a dodge with the stick to his side): quick, light, chainable.</summary>
        public bool IsDash => LastDodge == DodgeKind.Left || LastDodge == DodgeKind.Right;
        public const float DashLen = 2.4f, DashTime = 0.26f, DashSafeTo = 0.9f;
        /// <summary>Where the dodge goes and what kind it is, from the stick and where he is (no stick: a backstep).</summary>
        DodgeKind DodgeKindFor() => DodgeKindFor(out _);
        DodgeKind DodgeKindFor(out Vector3 dir)
        {
            var mv = MoveInput(out _); var f = Flat(transform.forward).normalized;
            var toHim = _target != null ? Flat(_target.transform.position - transform.position).normalized : f;
            if (toHim.sqrMagnitude < 0.1f) toHim = f;
            dir = mv.sqrMagnitude > 0.1f ? mv.normalized : -toHim;
            float ang = Vector3.SignedAngle(toHim, dir, Vector3.up);
            var k = Mathf.Abs(ang) < 52f ? DodgeKind.Roll : Mathf.Abs(ang) > 128f ? DodgeKind.Back : ang > 0f ? DodgeKind.Right : DodgeKind.Left;
            if (_target == null && mv.sqrMagnitude > 0.1f) k = DodgeKind.Roll;
            return k;
        }
        /// <summary>QF55 (36): left before its end by a cancel (a chained dash, an attack out of it).</summary>
        void EndDodgeEarly() { if (!_dActive) return; DodgeStats.End(_dDone, Time.time - _dodgeStart, true); _dActive = false; }
        static float DodgeTravel(float u) => Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.6f);

        void BeginDodge()
        {
            LastDodge = DodgeKindFor(out var dir);                                     // no stick: a backstep
            _dDir = dir;
            // QF55 (36): the sidestep is a quick side-dash now (0.45 s -> 0.26 s, chainable), the roll a little quicker (0.6 -> 0.5 s)
            (_dLen, _dTime) = LastDodge == DodgeKind.Roll ? (2.9f, 0.5f) : LastDodge == DodgeKind.Back ? (2.1f, 0.4f) : (DashLen, DashTime);
            Afterimage.For(this).Trail(_dTime * 0.8f);
            _dDone = 0f; _dU = 0f; _dActive = true; _dLanded = false; _dFeet = false; _dYaw0 = transform.eulerAngles.y;
            Play("fight_idle", 0.06f);
            AudioKit.Play("fight_swing", transform.position + Vector3.up, 0.55f, 0.12f, AudioKit.Bus.Sfx, 20f);
            QF45Fx.Dust(transform.position, 12);
            DodgeStats.Begin(LastDodge.ToString());
        }

        /// <summary>One frame of the move (from UpdateFight). True = still in it; false = she may act (the cancel window / the end).</summary>
        bool DodgeStep(bool wantsOut)
        {
            float dt = Time.deltaTime;
            _dU = Mathf.Clamp01((Time.time - _dodgeStart) / _dTime);
            float want = _dLen * DodgeTravel(_dU), step = want - _dDone; _dDone = want;
            int n = Mathf.Max(1, Mathf.CeilToInt(step / 0.12f));
            for (int i = 0; i < n; i++) { transform.position += _dDir * (step / n); ClampToArena(); }
            if (LastDodge == DodgeKind.Roll)
            {
                if (_dU < 0.72f) FaceTowards(transform.position + _dDir, 1400f); else if (_target != null) FaceTarget(900f);       // comes up turning to him
            }
            else if (_target != null) FaceTarget(FightTurn);
            if (!_dLanded && _dU > (LastDodge == DodgeKind.Roll ? 0.8f : 0.62f)) { _dLanded = true; QF45Fx.Dust(transform.position, 9); AudioKit.Play("land_soft", transform.position, 0.4f, 0.1f, AudioKit.Bus.Sfx, 14f); }
            // check runs: each kind of dodge once per boss, half-way, from the side
            if (DemoBoot.CaptureDir != null && _dU > 0.42f && ChapterCapture.I != null)
            {
                string key = $"{LastDodge}_{(BossFight.Active != null ? BossFight.Active.Def.id : "fight")}".ToLower();
                if (!_dShots.Contains(key))
                {
                    // from the side, in the open (a fixed side put the Finale's camera inside his rig)
                    var sd = Vector3.Cross(Vector3.up, LastDodge == DodgeKind.Left || LastDodge == DodgeKind.Right ? Vector3.Cross(Vector3.up, _dDir) : _dDir); var mid = transform.position + Vector3.up * 0.75f;
                    foreach (float deg in new[] { 0f, 180f, 30f, -30f, 150f, -150f, 60f, -60f })
                    {
                        var c = transform.position + Quaternion.AngleAxis(deg, Vector3.up) * sd * 3.4f + Vector3.up * 1.3f;
                        if (RideProbe.Overlap(c, 0.3f, null, null, true) || !ChapterCamera.ClearLine(c, mid) || !ChapterCamera.ClearLine(c, transform.position + Vector3.up * 0.2f) || !ChapterCamera.ClearLine(c, transform.position + Vector3.up * 1.5f)) continue;      // QF48: her feet and head too (rc11 gate: the finale table in front of her)
                        if (BossFight.Active != null) { var f = c - BossFight.Active.transform.position; f.y = 0f; if (f.magnitude < 4f) continue; }
                        // QF51: never through his attack's white telegraph marker (no collider, so ClearLine can't see it: the rc13 gate's
                        // dodge_back_tunneler was 24 % white, the sweep's marker between the camera and her)
                        if (Markers.Crosses(c, mid) || Markers.Crosses(c, transform.position + Vector3.up * 0.2f) || Markers.Crosses(c, transform.position + Vector3.up * 1.5f)) continue;
                        _dShots.Add(key); ImageGate.ExpectSide("qf45_14_dodge_" + key, transform, "7 in the dodge"); StartCoroutine(ChapterCapture.I.ShotFrom("qf45_14_dodge_" + key, c, mid, 46f)); break;
                    }
                }
            }
            if (_dU >= 1f || _dU >= DodgeCancelAt && wantsOut) { DodgeStats.End(_dDone, Time.time - _dodgeStart, _dU < 1f); _dActive = false; return false; }
            return true;
        }

        /// <summary>The pose, after the animator (before the blades and the wall clearance read her bones).</summary>
        void DodgePose()
        {
            bool on = _dActive && Act == FightAct.Dodge; if (!on) _dActive = false;
            _dW = Mathf.MoveTowards(_dW, on ? 1f : 0f, Time.deltaTime / (on ? 0.06f : 0.13f));
            if (_dW <= 0.001f) { _dFeet = false; return; }
            float w = Mathf.SmoothStep(0f, 1f, _dW);
            if (LastDodge == DodgeKind.Roll) RollPose(w); else StepPose(w);
        }

        void StepPose(float w)
        {
            var hips = Bone(HumanBodyBones.Hips); if (hips == null) return;
            var fl = Bone(HumanBodyBones.LeftFoot); var fr = Bone(HumanBodyBones.RightFoot);
            if (fl == null || fr == null) return;
            var root = transform.position; float u = _dU, mid = Mathf.Sin(u * Mathf.PI);
            if (!_dFeet)
            {
                _dFeet = true; _dFootL = fl.position; _dFootR = fr.position; _dOffL = fl.position - root; _dOffR = fr.position - root;
                _endSetL = _endSetR = false; _dLeadRight = Vector3.Dot(_dOffR - _dOffL, _dDir) > 0f; _wasPlantL = _wasPlantR = false;
            }
            // the body: low in the middle, leaning into the move first and back against it as she lands
            var axis = Vector3.Cross(Vector3.up, _dDir);
            float lean = Mathf.Lerp(15f, -7f, Mathf.SmoothStep(0f, 1f, u)) * Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI);
            hips.position += Vector3.down * (0.06f + 0.13f * mid) * w;
            hips.rotation = Quaternion.AngleAxis(lean * 0.5f * w, axis) * hips.rotation;
            foreach (var bb in new[] { HumanBodyBones.Spine, HumanBodyBones.Chest }) { var b = Bone(bb); if (b != null) b.rotation = Quaternion.AngleAxis(lean * 0.35f * w, axis) * Quaternion.AngleAxis(7f * mid * w, transform.right) * b.rotation; }
            var head = Bone(HumanBodyBones.Head); if (head != null) head.rotation = Quaternion.AngleAxis(-lean * 0.8f * w, axis) * Quaternion.AngleAxis(-9f * mid * w, transform.right) * head.rotation;      // her eyes stay level, on him
            // the feet: the leading one travels and plants, then the trailing one
            float remain = Mathf.Max(0f, _dLen - _dDone);
            Foot(false, fl, _dFootL, _dOffL, !_dLeadRight, remain, u, w); Foot(true, fr, _dFootR, _dOffR, _dLeadRight, remain, u, w);
        }
        void Foot(bool right, Transform f, Vector3 from, Vector3 off, bool lead, float remain, float u, float w)
        {
            float s = lead ? Mathf.Clamp01((u - 0.02f) / 0.56f) : Mathf.Clamp01((u - 0.34f) / 0.62f), e = Mathf.SmoothStep(0f, 1f, s);
            var turn = Quaternion.Euler(0f, Mathf.DeltaAngle(_dYaw0, transform.eulerAngles.y), 0f);
            var to = transform.position + turn * off + _dDir * remain; to.y = transform.position.y + off.y;
            var p = Vector3.Lerp(from, to, e) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * (lead ? 0.13f : 0.1f));
            ref var plant = ref (right ? ref _plantR : ref _plantL); ref var was = ref (right ? ref _wasPlantR : ref _wasPlantL);
            bool planted = s <= 0f || s >= 1f;
            if (s >= 1f) { ref var set = ref (right ? ref _endSetR : ref _endSetL); ref var end = ref (right ? ref _endR : ref _endL); if (!set) { set = true; end = p; } p = end; }       // once down it stays where it landed
            if (planted && was && _dW > 0.95f && _dActive) DodgeStats.Slip((Flat(p) - Flat(plant)).magnitude);
            plant = p; was = planted;
            var up = Bone(right ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg); var lo = Bone(right ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg);
            if (up == null || lo == null) return;
            LegTo(up, lo, f, Vector3.Lerp(f.position, p, w), lo.position + transform.forward * 0.5f + transform.right * (right ? 0.12f : -0.12f));
        }

        static readonly (HumanBodyBones b, float r)[] RollBody =
        {
            (HumanBodyBones.Head, 0.12f), (HumanBodyBones.UpperChest, 0.13f), (HumanBodyBones.Chest, 0.13f), (HumanBodyBones.Spine, 0.12f), (HumanBodyBones.Hips, 0.14f),
            (HumanBodyBones.LeftUpperArm, 0.07f), (HumanBodyBones.RightUpperArm, 0.07f), (HumanBodyBones.LeftLowerArm, 0.05f), (HumanBodyBones.RightLowerArm, 0.05f), (HumanBodyBones.LeftHand, 0.06f), (HumanBodyBones.RightHand, 0.06f),
            (HumanBodyBones.LeftLowerLeg, 0.08f), (HumanBodyBones.RightLowerLeg, 0.08f), (HumanBodyBones.LeftFoot, 0.085f), (HumanBodyBones.RightFoot, 0.085f), (HumanBodyBones.LeftToes, 0.04f), (HumanBodyBones.RightToes, 0.04f),
        };
        BubbleHelmet _dHelmet; bool _dHelmetLooked;
        float LowestBody()
        {
            if (!_dHelmetLooked) { _dHelmetLooked = true; _dHelmet = GetComponent<BubbleHelmet>(); }
            float low = float.MaxValue;
            foreach (var (bb, r) in RollBody) { var b = Bone(bb); if (b == null) continue; float rr = bb == HumanBodyBones.Head && _dHelmet != null && _dHelmet.On ? 0.24f : r; low = Mathf.Min(low, b.position.y - rr); }
            return low;
        }
        void RollPose(float w)
        {
            var hips = Bone(HumanBodyBones.Hips); if (hips == null) return;
            float u = _dU, tuck = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.22f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.7f) / 0.3f))) * w;
            float turn = 360f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.07f) / 0.82f));
            if (!_dActive) turn = 360f;                                                  // leaving early: she is already upright again in the pose
            var right = transform.right; float ground = transform.position.y;
            float stand = LowestBody();                                                  // as the guard pose stands
            void Bend(HumanBodyBones bb, float deg) { var b = Bone(bb); if (b != null) b.rotation = Quaternion.AngleAxis(deg * tuck, right) * b.rotation; }
            // tucked: knees to the chest, the back round, the chin in
            Bend(HumanBodyBones.Spine, 20f); Bend(HumanBodyBones.Chest, 20f); Bend(HumanBodyBones.UpperChest, 14f); Bend(HumanBodyBones.Neck, 22f); Bend(HumanBodyBones.Head, 24f);
            foreach (var rt in new[] { false, true })
            {
                Bend(rt ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg, rt ? -108f : -98f);
                Bend(rt ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg, 122f);
            }
            foreach (var rt in new[] { false, true })
            {
                var knee = Bone(rt ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg); var foot = Bone(rt ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot); var sh = Bone(rt ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                if (knee == null || foot == null || sh == null || Anim == null) continue;
                var shin = Vector3.Lerp(knee.position, foot.position, 0.35f) + transform.forward * 0.08f + right * (rt ? 0.05f : -0.05f);
                HandHold.ArmTo(Anim, rt, shin, sh.position + right * (rt ? 0.4f : -0.4f) + Vector3.down * 0.2f, tuck);
            }
            // over once (a little across the shoulder), then kept exactly on the floor
            var axis = Quaternion.AngleAxis(9f * tuck, transform.up) * right;
            hips.rotation = Quaternion.AngleAxis(turn % 360f, axis) * hips.rotation;
            float low = LowestBody(), lift = ground + Mathf.Clamp(stand - ground, -0.03f, 0.06f) - low;
            hips.position += Vector3.up * lift * Mathf.Clamp01(w * 1.5f);
            if (_dW > 0.98f) DodgeStats.Floor(LowestBody() - ground);
        }
    }

    /// <summary>QF45 (14): the dodges' measurements in a check run. `DODGE (QF45 14)`.</summary>
    public static class DodgeStats
    {
        public static int Count; static string _now; static readonly Dictionary<string, (int n, float dist, float time, int cancelled)> _by = new Dictionary<string, (int, float, float, int)>();
        static float _slip, _floor = 9f;
        public static void Begin(string kind) { Count++; _now = kind; }
        public static void End(float dist, float time, bool cancelled) { if (_now == null) return; _by.TryGetValue(_now, out var v); _by[_now] = (v.n + 1, v.dist + dist, v.time + time, v.cancelled + (cancelled ? 1 : 0)); _now = null; }
        public static void Slip(float m) { _slip = Mathf.Max(_slip, m); }
        public static void Floor(float m) { _floor = Mathf.Min(_floor, m); }
        public static string Summary()
        {
            var l = new List<string>(); foreach (var kv in _by) l.Add($"{kv.Key} {kv.Value.n}x ({kv.Value.dist / kv.Value.n:0.0} m in {kv.Value.time / kv.Value.n:0.00} s, left early into the next move {kv.Value.cancelled}x)");
            return $"DODGE (QF45 14): {Count} dodges - {string.Join(", ", l)}; a planted foot moved at most {_slip * 100f:0.0} cm; lowest body point in a roll {(_floor > 8f ? 0f : _floor) * 100f:+0.0;-0.0} cm from the floor (never below -4)";
        }
    }
}
