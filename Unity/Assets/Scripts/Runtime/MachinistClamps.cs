using System.Collections;
using UnityEngine;
using L = Seven.AsteroidLayout;

namespace Seven
{
    /// <summary>
    /// QF45 (13 / 15 / 16) - the clamps do what Panther says they do. Before: at each phase mark the code slid him up to a
    /// station by itself, the station's jaws (4.8 m up - above his head) shut on nothing and a tool flew off his arm into them; the
    /// player never did anything with a clamp, and the third station was never used.
    /// Now each phase ends at a service station: at the phase's mark he staggers, the station nearest to him lights (the third is
    /// the one before his cradle) - "Lure his arm into the clamp". He plants himself before it; she stands at the lit ring
    /// between him and the jaws; he swings, she evades, and the arm slams into the open jaws. X at the control: the clamp
    /// closes ON the arm (sparks, a clank, the arm held there by IK). He tears free and leaves the tool in the jaws - the cutter,
    /// then the restraint tool - so each phase he has one attack fewer and is slower; the third clamp holds the bare arm, and
    /// the maintenance cradle comes to him (<see cref="AsteroidDirector"/>).
    /// </summary>
    public partial class MachinistFight
    {
        readonly bool[] _clamped = new bool[3]; readonly bool[] _used = new bool[8];
        int _lure = -1; bool _armIn, _busy, _lureWalk; float _armUntil, _armW, _armWant, _awaySince, _lureSince; bool _armRight = true;
        GameObject _col, _ring; Light _ringLight;
        public int ClampsEngaged => (_clamped[0] ? 1 : 0) + (_clamped[1] ? 1 : 0) + (_clamped[2] ? 1 : 0);
        public bool ArmInJaws => _armIn; public bool Luring => _lure >= 0;
        /// <summary>Raised as a station lights (its index), as the arm slams in, and as the clamp closes (the director's lines / shots).</summary>
        public System.Action<string, int> ClampMoment;
        public override int ObjectivesDone(int phase) => phase < 3 && _clamped[phase] ? 1 : 0;
        protected override bool ObjectiveDone => _clamped[Mathf.Clamp(Phase, 0, 2)];
        protected override bool LastNeedsObjective => true;
        public AstClamp LureStation => _lure >= 0 && StationClamps != null && _lure < StationClamps.Length ? StationClamps[_lure] : null;
        Vector3 Bait => LureStation.StandAt(2.5f);
        Vector3 Post => ClampBoss(LureStation.StandAt(6.6f));
        /// <summary>Where he stands for that arm's hand to be in the grip: his shoulder's place in his body and his real arm length (a
        /// fixed spot left the hand 55-70 cm short of the jaws).</summary>
        Vector3 HisStand
        {
            get
            {
                var st = LureStation; var grip = st.Grip.position; var rot = Quaternion.LookRotation(-st.Front); float flat = 1.3f; var off = new Vector3(_armRight ? 0.5f : -0.5f, 0f, 0f);
                if (_an != null && _an.isHuman)
                {
                    var sh = _an.GetBoneTransform(_armRight ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm); var lo = _an.GetBoneTransform(_armRight ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm); var h = _an.GetBoneTransform(_armRight ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand); var ul = _an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var ur = _an.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    if (sh != null && lo != null && h != null && ul != null && ur != null)
                    {
                        float arm = Vector3.Distance(sh.position, lo.position) + Vector3.Distance(lo.position, h.position), half = Vector3.Distance(ul.position, ur.position) * 0.5f;
                        float dy = Mathf.Max(0f, (ul.position.y + ur.position.y) * 0.5f - 0.15f - grip.y);
                        off = new Vector3(_armRight ? half : -half, 0f, 0.3f); flat = Mathf.Sqrt(Mathf.Max(0.3f, arm * arm * 0.8f - dy * dy));
                    }
                }
                var p = grip + st.Front * flat - rot * off; float outw = Vector3.Dot(Flat(p - st.transform.position), st.Front); if (outw < 2.5f) p += st.Front * (2.5f - outw);
                p.y = Ground.Height(p.x, p.z); return p;
            }
        }
        static string LureAttack(int phase) => phase == 0 ? "cutter_swing" : phase == 1 ? "clamp_swing" : "arm_swing";
        bool HerAtBait => _lure >= 0 && Flat(Her - Bait).magnitude < 3.2f;
        public override string LiveObjective => _lure < 0 ? null : _armIn ? "Now - engage the clamp (X at its control)" : "Lure his arm into the clamp: stand in the lit ring, dodge his swing";
        protected override bool CanMove => _lure < 0 && !_armIn;
        protected override bool MayAttack => _lure < 0 || Flat(transform.position - Post).magnitude < 1.2f && (HerAtBait || Time.time - _awaySince > 6f);

        bool LureAllows(AttackDef a)
        {
            if (a.id == "arm_swing") return Phase == 2 && (_lure < 0 || HerAtBait);            // his bare arm (both tools gone)
            if (_lure < 0) return true;
            return HerAtBait ? a.id == LureAttack(Phase) : a.kind == "ring" || a.kind == "lunge";
        }

        protected override void Arena(float dt)
        {
            KeepAmmo(dt);                                  // QF48 (16)
            if (WaitingOnObjective && _lure < 0 && !Paused && !_busy && State != St.Active && State != St.Telegraph) BeginLure();
            if (_lure < 0) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f);
            var st = LureStation;
            if (st.Lamp != null) Glowing.Set(st.Lamp, 1.4f + 1.6f * pulse);
            if (st.ControlLamp != null) Glowing.Set(st.ControlLamp, _armIn ? 2.2f + 1.5f * pulse : 0.5f);
            if (_ringLight != null) _ringLight.intensity = 1f + pulse;
            if (_ring != null && _ring.activeSelf == _armIn) _ring.SetActive(!_armIn);
            if (UI != null && !Paused) UI.SetMarker(_armIn ? st.ControlAt + Vector3.up * 1.2f : Bait + Vector3.up * 1.0f);
            if (!HerAtBait) { if (_awaySince < 0f) _awaySince = Time.time; } else { _awaySince = Time.time; }
            // he plants himself before the station (walking there), she between him and it
            _lureWalk = false;
            if (!Paused && !_armIn && State == St.Idle)
            {
                var to = Flat(Post - transform.position);
                if (to.magnitude > 0.4f) { _lureWalk = true; transform.position += to.normalized * Mathf.Min(to.magnitude, P.moveSpeed * 1.15f * dt); var p = transform.position; p.y = Ground.Height(p.x, p.z); transform.position = p; }
            }
            if (_armIn && !_busy && !Paused && Time.time > _armUntil)
            {
                Log($"boss machinist: CLAMP {ClampsEngaged + 1} - nobody engaged it: he pulls his arm out again (lure him once more)");
                _armIn = false; _armWant = 0f; Resume(1.0f);
            }
        }
        void BeginLure()
        {
            // the third is the station before his cradle; the first two: whichever free one is nearest to him
            int best = 2; float bd = float.MaxValue;
            if (Phase < 2) for (int i = 0; i < 2; i++) if (!_used[i]) { float d = Flat(StationClamps[i].transform.position - transform.position).magnitude; if (d < bd) { bd = d; best = i; } }
            _lure = best; _lureSince = Time.time; _awaySince = Time.time;
            var st = LureStation; st.Set(false);
            _col = QF45Fx.Column(st.transform.position, 13f, 0.5f, 0.14f);
            _ring = new GameObject("ClampBaitRing"); _ring.transform.position = Bait + Vector3.up * 0.05f;
            _ring.AddComponent<MeshFilter>().sharedMesh = Markers.RingMesh(1.15f, 1.35f, 0f); var r = _ring.AddComponent<MeshRenderer>(); r.sharedMaterial = Markers.Additive(0.9f); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ringLight = new GameObject("ClampBaitLight").AddComponent<Light>(); _ringLight.type = LightType.Point; _ringLight.range = 6f; _ringLight.shadows = LightShadows.None; _ringLight.transform.position = Bait + Vector3.up * 2.2f;
            AudioKit.Play("ast_alarm", st.transform.position, 0.6f, 0f, AudioKit.Bus.Sfx, 60f);
            if (Rig != null) Rig.Falter(1.1f);
            Log($"boss machinist: CLAMP {ClampsEngaged + 1} of 3 (QF45 13) - his energy is at the mark, he staggers; service station {_lure + 1} lights ({Flat(st.transform.position - transform.position).magnitude:0} m from him): lure his {(Phase == 0 ? "cutter" : Phase == 1 ? "restraint" : "bare")} arm into it");
            ClampMoment?.Invoke("lit", _lure);
        }
        void EndLure()
        {
            if (_col != null) Destroy(_col); if (_ring != null) Destroy(_ring); if (_ringLight != null) Destroy(_ringLight.gameObject);
            if (UI != null) UI.SetMarker(null);
            _lure = -1; _armIn = false; _lureWalk = false;
        }
        protected override bool AttackWasted(AttackDef a)
        {
            if (_lure < 0 || _armIn || _busy || a.id != LureAttack(Phase)) return false;
            var st = LureStation; var to = Flat(st.Grip.position - transform.position); float reach = Flat(HisStand - transform.position).magnitude;
            if (reach > 5.5f || Vector3.Angle(to, AimDir) > 75f) return false;
            _armRight = Phase != 1;
            StartCoroutine(SlamIn(Flat(HisStand - transform.position).magnitude));
            return true;
        }
        IEnumerator SlamIn(float reach)
        {
            // the swing carries him on: his weight follows the arm into the open jaws (a fast overreach, never a jump)
            _busy = true; _armIn = false; SetState(St.Hold, 0f);
            _armWant = 1f;
            var a = transform.position; var b = HisStand; b.y = a.y; var qa = transform.rotation; var qb = Quaternion.LookRotation(-LureStation.Front);
            float secs = Mathf.Max(0.35f, reach / 7.5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { float u = Mathf.SmoothStep(0f, 1f, t); transform.SetPositionAndRotation(Vector3.Lerp(a, b, u), Quaternion.Slerp(qa, qb, u)); yield return null; }
            transform.SetPositionAndRotation(b, qb);
            for (float t = 0f; t < 0.15f; t += Time.deltaTime) yield return null;
            AudioKit.Play("land_hard", LureStation.Grip.position, 1f, 0f, AudioKit.Bus.Sfx, 70f); AudioKit.Play("ast_clamp", LureStation.Grip.position, 0.5f, 0f, AudioKit.Bus.Sfx, 60f);
            CameraShake.Quake(0.45f, 0.3f); QF45Fx.Sparks(LureStation.Grip.position, 45);
            _armIn = true; _busy = false; _armUntil = Time.time + 9f;
            Log($"boss machinist: CLAMP {ClampsEngaged + 1} - she evaded: his {(Phase == 0 ? "cutter" : Phase == 1 ? "restraint" : "bare")} arm slams into station {_lure + 1}'s open jaws (hand {HandGap() * 100f:0} cm from the grip); X at its control, 9 s");
            ClampMoment?.Invoke("slam", _lure);
            if (DemoBoot.CaptureDir != null && Cap != null) StartCoroutine(Shoot($"qf45_13_clamp{ClampsEngaged + 1}_arm_in_the_jaws", 0.5f));
        }
        /// <summary>Measured at the end of a frame (after the arm's IK).</summary>
        float _gapNow = 9f;
        float HandGap() => _gapNow;
        float MeasureGap() { var h = _an != null && _an.isHuman ? _an.GetBoneTransform(_armRight ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand) : null; return h != null && LureStation != null ? Vector3.Distance(h.position, LureStation.Grip.position) : 9f; }

        protected override string ObjectiveUseLabel() => _lure >= 0 && _armIn && !_busy && NearUse(LureStation.ControlAt) ? "Engage the clamp" : null;
        protected override void ObjectiveUse() { if (_lure >= 0 && _armIn && !_busy) StartCoroutine(Engage()); }
        public override (Vector3 at, string how)? PilotObjective()
        {
            if (_lure < 0 || _busy) return null;
            return _armIn ? (LureStation.ControlAt, "use") : (Bait, "bait");
        }
        protected override void SkipObjectives()
        {
            // the fairness skip (and a check run's): this phase's clamp is engaged for her
            int p = Mathf.Clamp(Phase, 0, 2); if (_clamped[p]) return;
            if (_lure < 0) BeginLure();
            _used[_lure] = true; _clamped[p] = true; LureStation.Set(true); TakeTool(p, LureStation, true);
            if (p == 2) { var b = HisStand; b.y = transform.position.y; StartCoroutine(FinishAtTheLast(b)); } else EndLure();
        }
        IEnumerator FinishAtTheLast(Vector3 b)
        {
            Paused = true; _armRight = true; _armWant = 1f; var a = transform.position; float secs = Mathf.Max(0.5f, (b - a).magnitude / 6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { transform.position = Vector3.Lerp(a, b, t); Folk.Play("walk", 0.1f); yield return null; }
            transform.rotation = Quaternion.LookRotation(-LureStation.Front); Held();
        }
        void TakeTool(int phase, AstClamp st, bool atOnce)
        {
            var tool = phase == 0 ? Rig?.CutterTool : phase == 1 ? Rig?.ClampTool : null;
            if (tool == null) return;
            ToolsLocked++;
            StartCoroutine(Rig.ToolInto(tool, st.Grip, atOnce ? 0.05f : 0.35f));
        }

        /// <summary>X at the control: a short cut - the clamp closes on the arm; he tears free without the tool (or, the third time,
        /// is held).</summary>
        IEnumerator Engage()
        {
            _busy = true; Paused = true; SetState(St.Hold, 0f);
            if (_col != null) _col.SetActive(false); if (_ring != null) _ring.SetActive(false);
            int n = ClampsEngaged + 1, ph = Mathf.Clamp(Phase, 0, 2); var st = LureStation; var grip = st.Grip.position;
            AudioKit.Play("lever_pull", st.ControlAt, 0.9f, 0f, AudioKit.Bus.Sfx, 30f);
            if (st.Lever != null) StartCoroutine(Throw(st.Lever));
            // the camera beside the jaws: the arm between them, his chest and head behind
            var side = Vector3.Cross(Vector3.up, st.Front); var look = grip + Vector3.up * 0.35f + st.Front * 0.5f; var cam = grip + side * 4.4f + st.Front * 1.6f + Vector3.up * 0.6f;
            foreach (var c in new[] { grip + side * 4.4f + st.Front * 1.6f + Vector3.up * 0.6f, grip - side * 4.4f + st.Front * 1.6f + Vector3.up * 0.6f, grip + side * 5f + st.Front * 3.4f + Vector3.up * 1.4f, grip - side * 5f + st.Front * 3.4f + Vector3.up * 1.4f })
                if (ChapterCamera.ClearLine(c, look) && !RideProbe.Overlap(c, 0.3f, null, null, false)) { cam = c; break; }
            if (Cam != null) { Cam.Subjects.Clear(); Cam.Shot(cam, look, 0.01f, true, 46f); }
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) yield return null;
            float gap = HandGap();
            yield return st.Close(0.28f);
            QF45Fx.Sparks(grip, 90, 7f);
            ImageGate.Expect(Folk.transform, $"clamp {n} closed on his arm", 0f, $"qf45_13_clamp{n}_closed");
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) yield return null;
            if (DemoBoot.CaptureDir != null && Cap != null) yield return Cap.Shot($"qf45_13_clamp{n}_closed_on_his_arm");
            ClampMoment?.Invoke("closed", n - 1);
            for (int k = 0; k < 2; k++) { for (float t = 0f; t < 0.45f; t += Time.deltaTime) yield return null; QF45Fx.Sparks(grip, 30); AudioKit.Play("ast_servo_heavy", grip, 0.8f, 0.05f, AudioKit.Bus.Sfx, 60f); CameraShake.Quake(0.2f, 0.12f); }
            _used[_lure] = true;
            Log($"boss machinist: CLAMPS ENGAGED {n} / 3 (QF45 13) - station {_lure + 1}'s jaws closed on his {(ph == 0 ? "cutter" : ph == 1 ? "restraint" : "bare")} arm (hand {gap * 100f:0} cm from the grip){(ph < 2 ? "; he tears free and leaves the tool in the jaws" : "; it holds him")}");
            if (ph < 2)
            {
                TakeTool(ph, st, false);
                for (float t = 0f; t < 0.4f; t += Time.deltaTime) yield return null;
                st.Set(true);
                // he wrenches himself free: the arm comes out of the jaws without its tool, he reels back three steps
                AudioKit.Play("ast_steam_hiss", grip, 1f, 0f, AudioKit.Bus.Sfx, 60f); QF45Fx.Sparks(grip, 70, 8f); CameraShake.Quake(0.4f, 0.25f);
                _armWant = 0f; Rig?.Hurt(ph + 1); Folk.Play(Folk.HasState("hit") ? "hit" : "idle", 0.1f);
                var a = transform.position; var b = ClampBoss(a + st.Front * 2.6f); b.y = a.y;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
                if (DemoBoot.CaptureDir != null && Cap != null) { ImageGate.Expect(Folk.transform, "he tore free without the tool", 0f, $"qf45_13_clamp{n}_torn"); yield return Cap.Shot($"qf45_13_clamp{n}_torn_free_without_the_tool"); }
                EndLure(); _clamped[ph] = true; _busy = false;
                if (Cam != null) { Cam.Follow(); Cam.SnapBehind(); }
                Paused = false; Resume(1f); ObjectiveProgress();
            }
            else { _clamped[2] = true; Held(); }
        }
        /// <summary>The third clamp holds him: the fight is over; the director brings the cradle to him.</summary>
        void Held()
        {
            _armWant = 1f; _armIn = true; _busy = true; HeldArm = true;
            if (_col != null) Destroy(_col); if (_ring != null) Destroy(_ring); if (_ringLight != null) Destroy(_ringLight.gameObject); if (UI != null) UI.SetMarker(null);
            FinishHeld("the third clamp holds his arm - the cradle takes him");
        }
        /// <summary>His arm is still in the last clamp (the director lets go once the cradle has him).</summary>
        public bool HeldArm { get; private set; }
        public void ReleaseArm() { HeldArm = false; _armWant = 0f; }
        IEnumerator Throw(Transform lever) { var q0 = lever.localRotation; for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { lever.localRotation = q0 * Quaternion.Euler(70f * Mathf.SmoothStep(0f, 1f, t), 0f, 0f); yield return null; } }

        /// <summary>After the animator: his forearm into the jaws (two-bone), held there while it is clamped.</summary>
        void ClampArm()
        {
            _armW = Mathf.MoveTowards(_armW, _armWant, Time.deltaTime * 4f);
            if (_armW <= 0.001f || _an == null || !_an.isHuman || _lure < 0 && !HeldArm) return;
            var st = LureStation; if (st == null) return;
            var target = st.Grip.position; var sh = _an.GetBoneTransform(_armRight ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            if (sh == null) return;
            // a lean toward the jaws so the arm reaches them
            float far = Vector3.Distance(sh.position, target);
            if (_spine != null) _spine.rotation = Quaternion.AngleAxis(Mathf.Clamp((far - 1.2f) * 24f, 4f, 24f) * _armW, transform.right) * _spine.rotation;
            HandHold.ArmTo(_an, _armRight, target, sh.position + transform.right * (_armRight ? 1.2f : -1.2f) + Vector3.down * 0.6f, Mathf.SmoothStep(0f, 1f, _armW));
            _gapNow = MeasureGap();
        }
    }
}
