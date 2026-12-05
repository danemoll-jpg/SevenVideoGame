using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF55 (36) - Dan: "7 is clunky to handle; she should feel like a fighting-game character". Her new moves in a boss fight
    /// (the terrace tutorial keeps its simple set), on top of ChapterSevenFight / ChapterSevenDodge / ChapterSevenBlades:
    ///  - cancels: a blow gives way to a dodge / jump after its first <see cref="AttackCancelAfter"/> s, a dodge to an attack at once,
    ///    a flinch to a dodge after <see cref="FlinchDodgeAfter"/> s; the input buffer is 0.15 s;
    ///  - the side-dash: B with the stick to his side = a 0.26 s, 2.4 m dash, safe for most of it, chained up to three in a row;
    ///    B in the air = an air dash sideways (brief invulnerability); white afterimages behind both (<see cref="Afterimage"/>);
    ///  - attacks: X = the light chain (punches / with the blades drawn the blade chain), Y = kicks; X, X then Y (or Y kept held)
    ///    = the heavy blow (with the blades: the spinning slash); X out of a side-dash = the dash strike (with the blades: the dash
    ///    slash); X / Y in the air = the jump attack, landing with the hit;
    ///  - feel: hit-stop per blow (<see cref="HitStop"/>), white sparks / a zap on blade hits, a heavier shake on heavy blows, the
    ///    combo counter (<see cref="ComboShown"/>, ChapterUI.ComboCount);
    ///  - lock-on: the locked target stays the target, sideways on the stick circles him, a flick of the right stick switches target.
    /// Still nonlethal: every blow only wears a boss down.
    /// </summary>
    public partial class ChapterSeven
    {
        public const float AttackCancelAfter = 0.07f, FlinchTime = 0.38f, FlinchDodgeAfter = 0.16f, HeavyHold = 0.3f;
        public const float DashChainFrom = 0.5f, DashChainGap = 0.3f, AirDashLen = 2.1f, AirDashTime = 0.2f, ComboWindow = 1.8f;
        public const int DashChainMax = 3;
        // ---- stats (the proof: BossFight's COMBAT line)
        public int SideDashes { get; private set; }
        public int AirDashes { get; private set; }
        public int Cancels { get; private set; }
        public int DashStrikes { get; private set; }
        public int Heavies { get; private set; }
        public int JumpAttacks { get; private set; }
        public int Spins { get; private set; }
        public int MaxCombo { get; private set; }
        public int TargetSwitches { get; private set; }
        /// <summary>The pilot's Y kept held (check runs).</summary>
        [System.NonSerialized] public bool AutoKickHeld;

        float _lastDashT = -9f, _yPressedAt = -9f, _spinYaw0, _spinTn0, _hopU, _hopRate = 1f, _airDashT0 = -9f, _airDashDone, _comboT = -9f;
        int _dashChain, _lights, _comboNow;
        bool _yHeavyUsed, _yHeld, _spinning, _airDashed, _airAtk, _flickArmed = true;
        Vector3 _airDashDir;
        IFightTarget _lockTarget;

        /// <summary>The hits of the current combo (0 once it has lapsed: <see cref="ComboWindow"/> s without a hit, or a hit taken).</summary>
        public int ComboShown => Time.time - _comboT <= ComboWindow ? _comboNow : 0;
        /// <summary>A side-dash just ended or is under way: X now is the dash strike.</summary>
        public bool DashStrikeReady => IsDash && Time.time - _lastDashT < 0.22f;
        bool AirDashing => Act == FightAct.Hop && Time.time - _airDashT0 < AirDashTime;
        public static bool IsHeavyBlow(string n) => n == "heavy" || n == "blade_spin";
        public static bool IsJumpBlow(string n) => n == "jump_kick" || n == "jump_strike" || n == "blade_jump";
        public static bool IsDashBlow(string n) => n == "dash_strike" || n == "blade_dash";

        /// <summary>How far each blow reaches (to his body's edge).</summary>
        static float ReachOf(string b) => b == "blade_spin" ? 2.9f : IsDashBlow(b) ? 2.6f : IsHeavyBlow(b) || IsJumpBlow(b) ? 2.4f : IsBlade(b) ? 2.5f : IsKick(b) ? 2.2f : 1.9f;

        // ---------------------------------------------------------------- choosing the blow
        /// <summary>The next blow for X ("attack") / Y ("kick"): the dash strike out of a dash, the heavy after two or more light hits.</summary>
        void StartChain(string kind, bool chained)
        {
            if (BossKit && kind == "attack" && DashStrikeReady) { _lights = 0; if (chained) _combo++; StartDashStrike(); return; }
            if (!chained) _lights = 0;
            if (BossKit && kind == "kick" && chained && _lights >= 2) { _lights = 0; _combo++; StartHeavy(); return; }
            var b = PickBlow(kind, chained);
            if (kind == "attack") _lights++; else _lights = 0;
            StartBlow(b);
        }
        void StartHeavy()
        {
            Heavies++;
            if (BladeKit)
            {
                Spins++;
                string clip = HasState("blade_combo") ? "blade_combo" : "blade_slash_out";
                StartBlowAs("blade_spin", clip, HitOf(clip), AttackSpeed * 0.95f, 1.6f, 0.24f);
            }
            else StartBlowAs("heavy", HasState("roundhouse") ? "roundhouse" : "hook", 0.43f, AttackSpeed * 0.9f, 1.6f, 0.2f);
            FightEvent?.Invoke("heavy");
        }
        void StartDashStrike()
        {
            DashStrikes++;
            if (BladeKit) { string clip = HasState("blade_slash_out") ? "blade_slash_out" : "blade_slash_in"; StartBlowAs("blade_dash", clip, HitOf(clip), AttackSpeed * 1.1f, 2.8f); }
            else StartBlowAs("dash_strike", "hook", 0.42f, AttackSpeed * 1.1f, 2.8f);
            Afterimage.For(this).Trail(0.16f);
            FightEvent?.Invoke("dash_strike");
        }

        // ---------------------------------------------------------------- in the air
        void StartAirDash(Vector3 mv)
        {
            var dir = mv.sqrMagnitude > 0.1f ? mv.normalized : Vector3.zero;
            if (dir == Vector3.zero) { var to = _target != null ? Flat(_target.transform.position - transform.position) : Flat(transform.forward); dir = Vector3.Cross(Vector3.up, to.normalized); }
            _airDashed = true; _airDashDir = Flat(dir).normalized; _airDashT0 = Time.time; _airDashDone = 0f; _dodgePressedAt = -9f;
            _invulnUntil = Mathf.Max(_invulnUntil, Time.time + AirDashTime);       // brief invulnerability
            _hopRate = Mathf.Min(_hopRate, 0.85f);                                  // she hangs a moment longer
            AirDashes++; Afterimage.For(this).Trail(AirDashTime);
            AudioKit.Play("fight_swing", transform.position + Vector3.up, 0.55f, 0.12f, AudioKit.Bus.Sfx, 16f);
            FightEvent?.Invoke("air_dash");
        }
        bool AirDashStep()
        {
            if (_airDashT0 < 0f || _airDashDone >= AirDashLen - 1e-3f || Act != FightAct.Hop) return false;
            float u = Mathf.Clamp01((Time.time - _airDashT0) / AirDashTime), want = AirDashLen * Mathf.Sin(u * Mathf.PI * 0.5f), step = want - _airDashDone; _airDashDone = want;
            int n = Mathf.Max(1, Mathf.CeilToInt(step / 0.12f));
            for (int i = 0; i < n; i++) { transform.position += _airDashDir * (step / n); ClampToArena(); }
            return true;
        }
        void StartAirAttack(float u)
        {
            _airAtk = true; JumpAttacks++;
            _hopRate = 1.7f;
            float remain = Mathf.Max(0.08f, (1f - u) * HopTime / _hopRate);
            bool blade = BladeKit;
            string clip = blade ? "blade_slash_in" : HasState("mma_kick") ? "mma_kick" : "hook";
            float hit = HitOf(clip), L = Length(clip);
            _curBlow = blade ? "blade_jump" : clip == "mma_kick" ? "jump_kick" : "jump_strike"; _curHit = hit; _spinning = false;
            _blowPressed = _atkPressedAt; _bufAtk = null; _blowStart = Time.time;
            Play(clip, 0.04f, AttackSpeed, true, Mathf.Clamp(hit - remain * AttackSpeed / L, 0f, hit - 0.02f));
            if (_target != null)
            {
                FaceTarget(900f);
                var to = Flat(_target.transform.position - transform.position); float d = to.magnitude - Pad(_target);
                if (d > 1.2f && d < 4.5f) Slide(to.normalized, Mathf.Min(d - 1.0f, 1.8f), remain);
            }
            AudioKit.Play(blade ? "ast_blade_swing" : "fight_swing", transform.position + Vector3.up, 0.6f, 0.1f, AudioKit.Bus.Sfx, 16f);
            FightEvent?.Invoke("jump_attack");
        }
        void LandAirAttack()
        {
            _hopY = 0f; var p = transform.position; p.y = Ground.Height(p.x, p.z); transform.position = p;
            Act = FightAct.Attack; _hitDone = true; _activeAt = Time.time; _combo++; _airAtk = false;
            QF45Fx.Dust(transform.position, 16);
            LandBlow(false);
        }
        void ResetHop() { _hopU = 0f; _hopRate = 1f; _airDashed = false; _airAtk = false; _airDashT0 = -9f; }

        // ---------------------------------------------------------------- the feel of a landed blow
        void BlowFeel(string blow, Vector3 dir, bool takedown)
        {
            CountComboHit();
            bool heavy = takedown || IsHeavyBlow(blow) || IsJumpBlow(blow), blade = IsBlade(blow);
            HitStop.Do(heavy ? 0.08f : blade ? 0.055f : IsKick(blow) || IsDashBlow(blow) ? 0.05f : 0.04f);
            CameraKick.Nudge(dir * (heavy ? 0.07f : 0.035f));
            if (heavy) CameraShake.Quake(0.14f, 0.1f);
            var hp = _target is BossFight bf ? bf.HitPoint(transform.position + Vector3.up * 1.2f) : _target.transform.position + Vector3.up * 1.2f;
            if (blade)
            {
                QF45Fx.Sparks(hp, heavy ? 40 : 22, heavy ? 7f : 5.5f);
                AudioKit.Play("blade_zap", hp, heavy ? 0.75f : 0.5f, 0.12f, AudioKit.Bus.Sfx, 30f);
            }
            else if (heavy) { QF45Fx.Dust(hp - Vector3.up * 0.6f, 10); AudioKit.Play("land_hard", hp, 0.45f, 0.1f, AudioKit.Bus.Sfx, 25f); }
        }
        void CountComboHit()
        {
            if (Time.time - _comboT > ComboWindow) _comboNow = 0;
            _comboNow++; _comboT = Time.time; MaxCombo = Mathf.Max(MaxCombo, _comboNow);
        }
        void ComboBreak() { _comboNow = 0; _comboT = -9f; }

        // ---------------------------------------------------------------- lock-on
        /// <summary>The locked target stays the target while it is in the fight.</summary>
        IFightTarget LockedTarget()
        {
            if (!LockOn || _lockTarget == null) return null;
            if (_lockTarget is Object o && o == null || _lockTarget.IsOut) { _lockTarget = null; return null; }
            return _lockTarget;
        }
        /// <summary>A flick of the right stick (locked on, more than one opponent) switches to the next one on that side.</summary>
        void LockFlick()
        {
            if (!LockOn || ScriptDriven || Input == null || Input.Look == null || FightTargets == null) { _flickArmed = true; return; }
            float x = Input.Look.ReadValue<Vector2>().x;
            if (Mathf.Abs(x) < 0.3f) { _flickArmed = true; return; }
            if (!_flickArmed || Mathf.Abs(x) < 0.85f) return;
            _flickArmed = false;
            var cur = LockedTarget() ?? _target; if (cur == null) return;
            var from = Flat(cur.transform.position - transform.position);
            IFightTarget best = null; float bestA = 999f;
            foreach (var t in FightTargets())
            {
                if (t == null || t is Object o && o == null || t == cur || t.IsOut) continue;
                float a = Vector3.SignedAngle(from, Flat(t.transform.position - transform.position), Vector3.up) * Mathf.Sign(x);
                if (a <= 0f) a += 360f;
                if (a < bestA) { bestA = a; best = t; }
            }
            if (best != null) { _lockTarget = best; TargetSwitches++; FightEvent?.Invoke("lock_switch"); }
        }
        /// <summary>Locked on and the stick mostly sideways: the distance to keep (she circles him); 0 = move freely.</summary>
        float LockedRadius(Vector3 v)
        {
            if (!LockOn || _target == null || v.sqrMagnitude < 0.09f) return 0f;
            var to = Flat(_target.transform.position - transform.position); float d = to.magnitude; if (d < 0.8f) return 0f;
            float radial = Vector3.Dot(v, to / d), lateral = (v - to / d * radial).magnitude;
            return Mathf.Abs(radial) < 0.3f && lateral > 0.3f ? d : 0f;
        }
        void KeepRadius(float r)
        {
            if (_target == null) return;
            var c = _target.transform.position; var off = Flat(transform.position - c); if (off.sqrMagnitude < 0.01f) return;
            var np = c + off.normalized * r; np.y = transform.position.y; transform.position = np; ClampToArena();
        }
    }
}
