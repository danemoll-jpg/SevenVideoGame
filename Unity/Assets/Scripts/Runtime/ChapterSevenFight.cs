using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF9 / QF10: 7's side of the chapter fighting (the terrace tutorial with the two Scree, and anything later). Reuses
    /// the fight demo's moves on her own controller - jab → cross → hook as a combo on Attack, hold Block, Dodge, and the
    /// finisher clip as a nonlethal takedown on a dazed Scree. Three unblocked blows put her down (<see cref="FightDown"/>);
    /// the director then resets the fight. <see cref="BeginFight"/> / <see cref="EndFight"/> switch it on and off.
    /// QF10 (Dan: "still clunky" - fast, light, easy to control):
    ///  - snappy starts: each strike's wind-up is trimmed so its first active frame comes <see cref="ActiveAfter"/> s after
    ///    the button (clips at <see cref="AttackSpeed"/>x);
    ///  - cancels + buffering: once a blow has landed (or whiffed) its recovery cancels into the next attack, a dodge or a
    ///    block at once; a press up to <see cref="Buffer"/> s early is kept and fires at the first moment it may;
    ///  - light movement: quick acceleration / deceleration, fast turning, a short fast dodge with a brief invulnerability;
    ///  - gentle aim assist: an attack turns her toward the nearest opponent in front of her (soft lock);
    ///  - hit feedback: a 2-3 frame hit-pause and a small camera nudge on contact.
    /// Still nonlethal: takedowns leave the Scree down, stunned, alive.
    /// </summary>
    /// <summary>QF17: anything 7 can fight - the terrace Scree, and the bosses (BossFight).</summary>
    public interface IFightTarget
    {
        Transform transform { get; }
        bool IsOut { get; }
        bool Dazed { get; }
        /// <summary>Her blow lands (already in reach). False = it cannot be hit now.</summary>
        bool TakeBlow(Vector3 dir, bool takedown);
    }

    public partial class ChapterSeven
    {
        public enum FightAct { Idle, Attack, Block, Dodge, Flinch, Down, Hop, Throw }
        public FightAct Act { get; private set; }
        public System.Func<IFightTarget> FightTarget;
        /// <summary>QF10: everyone she may fight (the soft lock picks the nearest in front of her).</summary>
        public System.Func<IEnumerable<IFightTarget>> FightTargets;
        // ---- QF17 (boss fights): the boss sets these for its fight; the terrace tutorial keeps the defaults
        /// <summary>Hits she can take before she goes down (the boss table's "sevenHits").</summary>
        [System.NonSerialized] public int MaxFightHits = 3;
        /// <summary>Movement in stance x this (a boss arena is bigger than the terrace); LB / Shift runs x1.5 on top.</summary>
        [System.NonSerialized] public float FightMoveScale = 1f;
        /// <summary>Jump (A) in the fight: a short hop over sweeps, shock rings and waves (bosses only).</summary>
        [System.NonSerialized] public bool FightHop;
        /// <summary>Telekinesis (RT) in the fight: where it would throw (null = nothing to throw now) and what happens at the
        /// peak of the gesture.</summary>
        public System.Func<Vector3?> TkAim; public System.Action TkFire;
        /// <summary>X / E near a fight objective (a pylon, a device): its label (null = none) and the action - takes the
        /// press instead of a strike.</summary>
        public System.Func<string> FightUseLabel; public System.Action FightUse;
        /// <summary>QF39 (1): the objective a press reaches (a little further than the prompt shows: a knockback / dodge never
        /// carries her out between seeing it and pressing) and whether an un-done X objective is near at all (then X never
        /// strikes or lunges unless he is right in front of her - the press waits <see cref="UseBuffer"/> s for her to be in reach).</summary>
        public System.Func<string> FightUsePressLabel; public System.Func<bool> FightUseNear;
        public const float UseBuffer = 0.35f, UseSafe = 0.6f;
        float _usePressAt = -9f, _padUseAt = -9f; bool _usePad;
        [System.NonSerialized] public bool AutoHop, AutoTk, AutoUse;
        public bool IsBlocking => Act == FightAct.Block;
        public bool IsDodging => DodgeSafe;
        public bool IsAirborne => Act == FightAct.Hop && _hopY > 0.22f;
        float _hopStart, _hopY, _invulnUntil; bool _tkFired;
        public const float HopTime = 0.62f, HopHeight = 0.85f, HitInvuln = 0.9f;
        public bool InFight => Current == Mode.Fight;
        public bool FightDown => Act == FightAct.Down;
        public int HitsTaken { get; private set; }
        public int HitsLanded { get; private set; }
        public int Blocks { get; private set; }
        public int Dodges { get; private set; }
        public int TkThrows { get; private set; }
        /// <summary>Script (check run) presses: set to true for one frame.</summary>
        [System.NonSerialized] public bool AutoAttack, AutoBlockHeld, AutoDodge, AutoTakedown, AutoKick;
        public event System.Action<string> FightEvent;

        // ---- feel (QF10)
        // QF55 (36): quicker again - strikes at 1.55x, the first active frame 0.11 s after the press, a 0.15 s input buffer
        public const float AttackSpeed = 1.55f;     // strike clips play this much faster
        public const float ActiveAfter = 0.11f;     // button -> first active frame (s)
        public const float Buffer = 0.15f;          // a press this early is kept, never dropped
        public const float ChainAfter = 0.05f;      // after the active frame, the next blow / dodge / block may cancel the rest
        public const float FightMoveSpeed = 2.3f, FightAccel = 16f, FightTurn = 900f;
        public const float DodgeDistance = 1.15f, DodgeTime = 0.22f, DodgeInvuln = 0.30f, DodgeRecover = 0.26f;
        public const float HitPauseFrames = 3f;     // at 60 fps: 0.05 s
        public const float AssistRange = 3.4f, AssistCone = 70f;

        static readonly string[] Combo = { "jab", "cross", "hook" };
        static readonly float[] ComboHit = { 0.32f, 0.36f, 0.42f };
        // QF18 (19c): in a boss fight her full chain - jab, cross, hook, the MMA kick, the roundhouse (her Mixamo clips; hit
        // moments measured in Round 1: mma kick 0.40, roundhouse 0.43)
        // QF20 (2): in a boss fight the kicks have their own button - X = punches (jab -> cross -> hook, round again),
        // Y = kicks (the MMA kick / the roundhouse, alternating; Y is the takedown only when he is dazed); mixing X and Y
        // chains one combo (each blow cancels into the next after its active frame).
        static readonly string[] Punches = { "jab", "cross", "hook" };
        static readonly string[] KickSet = { "mma_kick", "roundhouse" };
        static float HitOf(string s) => s == "jab" ? 0.32f : s == "cross" ? 0.36f : s == "hook" ? 0.42f : s == "mma_kick" ? 0.40f : s == "roundhouse" ? 0.43f : s == "heavy" ? 0.43f
                                      : s.StartsWith("blade_slash_in") ? 0.36f : s.StartsWith("blade_slash_out") ? 0.38f : s == "blade_combo" ? 0.30f : 0.4f;
        public static bool IsKick(string s) => s == "mma_kick" || s == "roundhouse" || s == "heavy" || s == "jump_kick";
        /// <summary>QF20: the boss kit (kicks on Y) - every boss fight; the chapter scenes all carry the kick states (build check).</summary>
        bool BossKit => FightHop && HasState("mma_kick") && HasState("roundhouse");
        int ChainMax => BossKit ? 99 : Combo.Length - 1;
        int _punch, _kickN; string _curBlow = "jab"; float _curHit = 0.32f;
        public int PunchesThrown { get; private set; }
        public int KicksThrown { get; private set; }
        /// <summary>The next blow of the chain: chained = it follows the last blow inside the combo window.</summary>
        string PickBlow(string kind, bool chained)
        {
            if (!BossKit) { _combo = chained && _combo < Combo.Length - 1 ? _combo + 1 : 0; return Combo[_combo]; }
            if (!chained) { _combo = 0; _punch = 0; _kickN = 0; } else _combo++;
            if (kind == "kick") { KicksThrown++; return KickSet[_kickN++ % KickSet.Length]; }
            if (BladeKit) return PickBladeBlow(chained);        // Round 16: X with the arc blades drawn = the blade chain
            PunchesThrown++; return Punches[_punch++ % Punches.Length];
        }
        /// <summary>QF18 (19): the blow that is landing now (jab / cross / hook / mma_kick / roundhouse / finisher).</summary>
        public string LastBlow { get; private set; }
        /// <summary>QF18 (19a): optional lock-on (R3 / Tab) - off by default: in a boss fight she moves and faces freely.</summary>
        public static bool LockOn;
        bool FreeFacing => FightHop && !LockOn;
        const float FinisherHit = 0.45f;
        int _combo; bool _hitDone; float _flinchUntil;
        IFightTarget _target;
        Vector3 _fightVel;
        float _atkPressedAt = -9f, _dodgePressedAt = -9f, _dodgeStart = -9f, _blowStart, _blowPressed, _hitAtTn, _activeAt;
        string _bufAtk;                              // buffered: "attack" / "takedown"
        /// <summary>Check runs: (move, button -> active frame s, recovery -> next action s) as measured in play.</summary>
        public readonly List<string> FightTimings = new List<string>();

        public void BeginFight()
        {
            StopTraversal(); Release();
            Current = Mode.Fight; Act = FightAct.Idle; HitsTaken = 0; _combo = 0; _fightVel = Vector3.zero; _bufAtk = null; ResetHop(); ComboBreak(); _dashChain = 0; _lastDashT = -9f;
            Crouched = false; Ground.BlockLow = true; _hopY = 0f;
            Play("fight_idle", 0.2f);
        }
        public void EndFight()
        {
            if (Current != Mode.Fight) return;
            Freeze(false);
            Current = Mode.Free; Act = FightAct.Idle; _hopY = 0f;
            MaxFightHits = 3; FightMoveScale = 1f; FightHop = false; TkAim = null; TkFire = null; FightUseLabel = null; FightUse = null; FightUsePressLabel = null; FightUseNear = null;
            Play("idle", 0.4f);
        }
        /// <summary>Back on her feet at the start of the fight (after being knocked down).</summary>
        public void ResetFight() { Freeze(false); Act = FightAct.Idle; _hopY = 0f; _invulnUntil = Time.time + 1.5f; HitsTaken = 0; _combo = 0; _punch = _kickN = 0; _fightVel = Vector3.zero; _bufAtk = null; ResetHop(); ComboBreak(); _dashChain = 0; Play("fight_idle", 0.2f); }

        bool AttackPressed => AutoAttack || !ScriptDriven && Input != null && Input.Attack.WasPressedThisFrame();
        bool BlockHeld => AutoBlockHeld || !ScriptDriven && Input != null && Input.Block.IsPressed();
        bool DodgePressed => AutoDodge || !ScriptDriven && Input != null && Input.Dodge.WasPressedThisFrame();
        bool TakedownPressed => AutoTakedown || AutoKick || !ScriptDriven && Input != null && Input.Takedown.WasPressedThisFrame();
        bool HopPressed => AutoHop || !ScriptDriven && Input != null && Input.Jump.WasPressedThisFrame();
        bool TkPressed => AutoTk || !ScriptDriven && Input != null && Input.Telekinesis.WasPressedThisFrame();
        bool RunHeld => ScriptDriven ? ScriptRun : Input != null && Input.Run.IsPressed();

        public bool IsDefending => Act == FightAct.Block || DodgeSafe;

        /// <summary>Where the trimmed wind-up starts (normalized) so the active frame comes ActiveAfter s after the press.</summary>
        float StartTn(string state, float hitTn) => Mathf.Clamp(hitTn - ActiveAfter * AttackSpeed / Length(state), 0f, hitTn - 0.03f);

        /// <summary>QF10 report: per move, button -> active frame and recovery -> next action, before (QF9) and after.</summary>
        public string FightFeelTable()
        {
            var sb = new System.Text.StringBuilder("fight feel (QF10), seconds - move: button->active before / after; recovery->next attack before / after; recovery->dodge or block before / after\n");
            for (int i = 0; i < 3; i++)
            {
                string st = Combo[i]; float L = Length(st), h = ComboHit[i];
                float bBefore = h * L, bAfter = (h - StartTn(st, h)) * L / AttackSpeed;
                float cBefore = Mathf.Max(0f, 0.62f - h) * L, cAfter = ChainAfter;
                float dBefore = Mathf.Max(0f, 0.80f - h) * L, dAfter = ChainAfter;
                sb.AppendLine($"  {st,-8} {bBefore:0.00} / {bAfter:0.00};  {cBefore:0.00} / {cAfter:0.00};  {dBefore:0.00} / {dAfter:0.00}  (clip {L:0.00}s)");
            }
            { float L = Length("finisher"); sb.AppendLine($"  takedown {FinisherHit * L:0.00} / {(FinisherHit - StartTn("finisher", FinisherHit)) * L / AttackSpeed:0.00}"); }
            { float L = Length("dodge"); sb.AppendLine($"  dodge    move 0.35 s for 0.90 m / {DodgeTime:0.00} s for {DodgeDistance:0.00} m; invulnerable ~{0.71f * L:0.00} / {DodgeInvuln:0.00} s; act again after {0.85f * L:0.00} / {DodgeRecover:0.00} s"); }
            sb.AppendLine($"  input buffer: none (QF9 queued only during an attack) / {Buffer:0.00} s for every move; movement in stance {WalkSpeed * 0.8f:0.0} m/s instant / {FightMoveSpeed:0.0} m/s with {FightAccel:0} m/s2; aim assist none / {AssistCone:0} deg cone, {AssistRange:0.0} m");
            return sb.ToString();
        }

        void UpdateFight()
        {
            Speed = 0f; Context = null;
            _target = PickTarget();
            bool autoAtk = AutoAttack;
            bool atk = AttackPressed, dodge = DodgePressed, takedown = TakedownPressed, block = BlockHeld;
            bool hop = FightHop && HopPressed, tk = TkAim != null && TkPressed, use = false;
            if (FightHop && !ScriptDriven && Input != null && Input.LockOn != null && Input.LockOn.WasPressedThisFrame()) { LockOn = !LockOn; _lockTarget = LockOn ? _target : null; FightEvent?.Invoke(LockOn ? "lock_on" : "lock_off"); }
            LockFlick();                                 // QF55 (36): a flick of the right stick switches the locked target
            // QF55 (36): Y held (a pad press or the pilot's) - a kick that rolls into the heavy blow
            if (takedown) { _yPressedAt = Time.time; _yHeavyUsed = false; }
            _yHeld = AutoKickHeld || !ScriptDriven && Input != null && Input.Takedown.IsPressed();
            AutoAttack = AutoDodge = AutoTakedown = AutoHop = AutoTk = AutoKick = false;
            BladeInput();                                // Round 16: RB / G - the arc blades in a fight too
            // QF20 (2): Y in a boss fight = a kick, unless he is dazed and in reach (then it is the takedown)
            bool kick = false;
            if (takedown && BossKit && !(_target != null && _target.Dazed && Dist(_target) < 2.4f)) { takedown = false; kick = true; }
            // QF17: X next to a fight objective uses it instead of striking. QF19: in reach, X ALWAYS uses it - whatever she is
            // doing (mid-strike, blocking, dodging, reeling from a hit) - never a strike; a strike only with no objective in reach.
            // QF39 (1): ... and under ANY attack - his telegraph showing, mid-dodge, mid-jump, reeling, blocking: the press goes to the
            // switch at once (no wind-up), never a dodge, a jump, a strike or a lunge. The press reaches a little further than the
            // prompt (BossFight.UseReachPress) and is kept UseBuffer s; near an un-done switch X never strikes unless he is right
            // in front of her. The switch makes her briefly safe (UseSafe s): his attacks pass, nothing interrupts it.
            string useLabel = FightUseLabel?.Invoke();
            bool padX = atk && !autoAtk, xPress = atk || AutoUse;
            if (xPress) { _usePressAt = Time.time; _usePad = padX; }
            bool wantUse = Time.time - _usePressAt <= UseBuffer && Act != FightAct.Down;
            string pressLabel = wantUse ? (FightUsePressLabel != null ? FightUsePressLabel() : useLabel) : null;
            bool nearUse = FightUseNear != null && FightUseNear();
            if (wantUse && pressLabel != null) { atk = false; use = true; }
            else if (xPress && nearUse && Act != FightAct.Down && !(_target != null && !_target.IsOut && Dist(_target) < 1.9f)) atk = false;   // held for the switch
            else if (xPress) _usePressAt = -9f;
            if (padX && (pressLabel != null || useLabel != null)) { var bf = BossFight.Active; if (bf != null) { bf.PadUsePresses++; if (!use) bf.PadUseToStrike++; } }
            AutoUse = false;
            if (use)
            {
                bool viaPad = _usePad; _usePressAt = -9f;
                if (viaPad) { _padUseAt = Time.time; var bf = BossFight.Active; if (bf != null) bf.PadUseTaken++; }
                _invulnUntil = Mathf.Max(_invulnUntil, Time.time + UseSafe);
                _bufAtk = null; _dodgePressedAt = -9f;
                // a strike / block / throw stops for the switch; a dodge or jump in the air finishes its motion (no snap to the floor)
                if (Act == FightAct.Attack || Act == FightAct.Block || Act == FightAct.Throw || Act == FightAct.Idle) { Freeze(false); ToFightIdle(); }
                FightUse?.Invoke(); FightEvent?.Invoke("use"); return;
            }
            if (atk) { _atkPressedAt = Time.time; _bufAtk = "attack"; }
            if (takedown) { _atkPressedAt = Time.time; _bufAtk = "takedown"; }
            if (kick) { _atkPressedAt = Time.time; _bufAtk = "kick"; }
            if (dodge) _dodgePressedAt = Time.time;
            bool wantAtk = _bufAtk != null && Time.time - _atkPressedAt <= Buffer;
            bool wantDodge = Time.time - _dodgePressedAt <= Buffer;
            if (!wantAtk) _bufAtk = null;
            // a dazed Scree in reach: the quiet context prompt (the teaching prompt shows the first time only)
            if (_target != null && _target.Dazed && Dist(_target) < 2.4f) Context = "takedown:Takedown";
            switch (Act)
            {
                case FightAct.Down:
                    return;                                              // the director resets the fight
                case FightAct.Hop:
                {
                    // QF55 (36): the hop runs on its own clock (a jump attack brings her down faster), with an air dash and a jump attack
                    _hopU += Time.deltaTime / HopTime * _hopRate; float u = _hopU;
                    var mv = MoveInput(out _);
                    if (mv.sqrMagnitude > 0.04f && !AirDashing) { var st = mv * FightMoveSpeed * FightMoveScale * Time.deltaTime; transform.position += st; ClampToArena(); }
                    if (BossKit && !_airDashed && dodge && _hopY > 0.08f) StartAirDash(mv);
                    AirDashStep();
                    if (BossKit && !_airAtk && wantAtk && _atkPressedAt >= _hopStart && _hopY > 0.12f && (_bufAtk == "attack" || _bufAtk == "kick")) StartAirAttack(u);
                    _hopY = u >= 1f ? 0f : Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * HopHeight;
                    var p = transform.position; p.y = Ground.Height(p.x, p.z) + _hopY; transform.position = p;
                    if (u >= 1f) { if (_airAtk) { LandAirAttack(); return; } ToFightIdle(); break; }
                    return;
                }
                case FightAct.Throw:
                {
                    var aim = TkAim?.Invoke();
                    if (aim.HasValue) FaceTowards(aim.Value, 720f);
                    if (!_tkFired && Tn >= 0.45f) { _tkFired = true; TkFire?.Invoke(); FightEvent?.Invoke("tk_throw"); SetEnergyPoint(1f, 0.6f); }
                    if (_tkFired && wantDodge) { StartDodge(); return; }
                    if (Tn >= 0.72f) { ToFightIdle(); break; }
                    return;
                }
                case FightAct.Flinch:
                    // QF55 (36): no long lock - a dodge gets her out of the flinch after its first moment
                    if (wantDodge && Time.time >= _flinchUntil - FlinchTime + FlinchDodgeAfter && StartDodge()) { Cancels++; return; }
                    if (Time.time >= _flinchUntil) ToFightIdle(); else return;
                    break;
                case FightAct.Attack:
                {
                    bool fin = State == "finisher";
                    float hitAt = fin ? FinisherHit : _curHit;
                    // QF55 (36): the spinning slash turns her once round before it lands, then she faces him again
                    if (_spinning && !_hitDone) { float k = Mathf.Clamp01(Mathf.InverseLerp(_spinTn0, hitAt, Tn)); transform.rotation = Quaternion.Euler(0f, _spinYaw0 + 360f * Mathf.SmoothStep(0f, 1f, k), 0f); }
                    else FaceTarget(FightTurn);
                    if (!_hitDone && Tn >= hitAt) { _hitDone = true; _activeAt = Time.time; LandBlow(fin); }
                    // QF55 (36): attack -> dodge / jump at any time after the first few frames (the blow is given up), not only after it lands
                    if (!_hitDone && !fin && Time.time - _blowStart >= AttackCancelAfter)
                    {
                        if (wantDodge && StartDodge()) { Cancels++; Timing("windup->dodge"); return; }
                        if (hop) { Cancels++; StartHop(); return; }
                    }
                    bool recovering = _hitDone && Time.time - _activeAt >= ChainAfter / AttackSpeed * 1.0f;
                    if (recovering && !fin)
                    {
                        // cancel the rest of the blow: dodge / block first (defence wins), else the next attack in the chain
                        if (wantDodge && StartDodge()) { Cancels++; Timing("recovery->dodge"); return; }
                        if (hop) { Cancels++; StartHop(); return; }
                        if (tk && TkAim() is Vector3 tkA) { Cancels++; StartThrow(tkA); return; }
                        if (block) { Timing("recovery->block"); StartBlock(); return; }
                        // QF55 (36): Y kept held through a kick rolls into the heavy blow
                        if (BossKit && _yHeld && !_yHeavyUsed && Time.time - _yPressedAt >= HeavyHold && !IsHeavyBlow(_curBlow)) { _yHeavyUsed = true; Timing("hold->heavy"); StartHeavy(); return; }
                        if (wantAtk && (_bufAtk == "attack" || _bufAtk == "kick" && BossKit) && _combo < ChainMax) { Timing("recovery->next"); StartChain(_bufAtk, true); return; }
                        if (wantAtk && _bufAtk == "takedown" && _target != null && _target.Dazed && Dist(_target) < 1.9f) { _combo = 0; StartBlow("finisher"); FightEvent?.Invoke("takedown"); return; }
                    }
                    if (Tn >= (fin ? 0.92f : 0.72f)) { _combo = wantAtk && !fin ? _combo : 0; ToFightIdle(); break; }
                    return;
                }
                case FightAct.Block:
                    FaceTarget(FightTurn);
                    if (Tn >= 0.45f) Freeze(true);
                    if (!block) { Freeze(false); ToFightIdle(); break; }
                    if (wantDodge) { StartDodge(); return; }
                    if (hop) { Freeze(false); StartHop(); return; }
                    return;
                case FightAct.Dodge:
                {
                    bool dash = IsDash;
                    if (dash) _lastDashT = Time.time;
                    // QF55 (36): dashes chain (B again from half-way, up to three in a row); an attack comes straight out of a dash
                    // (the dash strike) or out of a roll / backstep from 40 %
                    if (dash && wantDodge && _dU >= DashChainFrom && _dashChain < DashChainMax && StartDodge()) { Cancels++; return; }
                    if (wantAtk && _bufAtk != "takedown" && _dU >= (dash ? 0.12f : 0.4f)) { EndDodgeEarly(); Cancels++; StartChain(_bufAtk, false); return; }
                    // QF45 (14): the move drives the travel; from 70 % on anything she wants cancels the rest
                    if (DodgeStep(wantAtk || wantDodge || block || hop || tk || MoveInput(out _).sqrMagnitude > 0.1f && _dU > 0.85f)) return;
                    ToFightIdle();
                    break;
                }
            }
            // idle / moving (also the frame a cancel or a recovery ends: buffered presses fire here)
            if (hop) { StartHop(); return; }
            if (tk && TkAim() is Vector3 tkAt) { StartThrow(tkAt); return; }
            if (block) { StartBlock(); return; }
            if (wantDodge && StartDodge()) return;
            if (wantAtk && _bufAtk == "takedown" && _target != null && _target.Dazed && Dist(_target) < 1.9f) { _combo = 0; StartBlow("finisher"); FightEvent?.Invoke("takedown"); return; }
            if (BossKit && _yHeld && !_yHeavyUsed && Time.time - _yPressedAt >= HeavyHold && Time.time - _yPressedAt < 0.8f) { _yHeavyUsed = true; StartHeavy(); return; }
            if (wantAtk && (_bufAtk == "attack" || _bufAtk == "kick" && BossKit)) { StartChain(_bufAtk, Act == FightAct.Idle && Time.time - _activeAt < 0.6f && _combo < ChainMax); return; }
            var v = MoveInput(out _);
            // light movement: quick to start and stop, turns fast, no slide
            float spd = FightMoveSpeed * FightMoveScale * (FightMoveScale > 1f && RunHeld ? 1.5f : 1f);
            var want = v.sqrMagnitude > 0.04f ? v * spd : Vector3.zero;
            _fightVel = Vector3.MoveTowards(_fightVel, want, FightAccel * Time.deltaTime);
            if (_fightVel.sqrMagnitude > 0.0004f)
            {
                var step = _fightVel * Time.deltaTime;
                int n = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / 0.15f));
                float keepR = LockedRadius(v);
                for (int i = 0; i < n; i++) { transform.position += step / n; ClampToArena(); }
                if (keepR > 0f) KeepRadius(keepR);              // QF55 (36): locked on, sideways on the stick circles him
                string clip = spd > 3.2f && HasState("run") ? "run" : "walk";
                if (_held.Tick(transform.position, step.magnitude)) { if (State != "fight_idle") Play("fight_idle", 0.15f, 1f, false); }      // QF75 (4)
                else if (State != clip) Play(clip, 0.1f, clip == "run" ? 1f : 1.25f, false);
                if (_target != null && !FreeFacing) FaceTarget(FightTurn); else FaceTowards(transform.position + v, FightTurn);
            }
            else
            {
                if (State != "fight_idle") Play("fight_idle", 0.15f, 1f, false);
                if (!FreeFacing) FaceTarget(500f);
            }
        }

        /// <summary>QF39 (1): a dodge / jump right after an X press at a switch that its own button (B / A) did not ask for = X
        /// turned into an evade (counted; must stay 0).</summary>
        void EvadeAfterUse(bool ownPress) { if (Time.time - _padUseAt < 0.4f && !ownPress) { var bf = BossFight.Active; if (bf != null) bf.PadUseToEvade++; } }
        void StartHop()
        {
            EvadeAfterUse(true); Freeze(false); Act = FightAct.Hop; _hopStart = Time.time; _hopY = 0f; ResetHop();
            if (HasState("jump")) Play("jump", 0.05f, 1.5f, true, 0.18f); else Play("fight_idle", 0.05f);
            FightEvent?.Invoke("hop");
        }
        void StartThrow(Vector3 at)
        {
            Freeze(false); Act = FightAct.Throw; _tkFired = false;
            FaceTowards(at, 720f);
            Play("telekinesis", 0.05f, 2.2f, true, 0.24f);      // QF55 (36): a quick grab-and-throw (one press, a short wind-up)
            TkThrows++;
            SetEnergyPoint(1.9f, 0.15f);
            FightEvent?.Invoke("tk");
        }
        /// <summary>QF17: a boss's attack reaches her (the boss already checked block / dodge / jump). Knocked back by
        /// <paramref name="knock"/> m; <paramref name="damage"/> of her <see cref="MaxFightHits"/>; a short safe window after.</summary>
        public bool TakeBossHit(Vector3 dir, int damage, float knock)
        {
            if (Act == FightAct.Down || Time.time < _invulnUntil) return false;
            _invulnUntil = Time.time + HitInvuln;
            HitsTaken += Mathf.Max(1, damage);
            Freeze(false); _hopY = 0f;
            var p = transform.position; p.y = Ground.Height(p.x, p.z); transform.position = p;
            FightEvent?.Invoke("hit_taken");
            CameraKick.Nudge(dir * 0.09f);
            if (HitsTaken >= MaxFightHits)
            {
                Act = FightAct.Down;
                Play(HasState("crouch_idle") ? "crouch_idle" : "idle", 0.12f);
                Slide(dir, knock + 0.4f, 0.45f);
                FightEvent?.Invoke("down");
                return true;
            }
            Act = FightAct.Flinch; _flinchUntil = Time.time + FlinchTime;      // QF55 (36): 0.5 -> 0.38 s, and a dodge gets out of it sooner
            ComboBreak();
            Play(HasState("landing") ? "landing" : "fight_idle", 0.05f, 1.4f);
            Slide(dir, knock, 0.3f);
            return true;
        }
        public bool Invulnerable => Time.time < _invulnUntil;

        void Timing(string what) { FightTimings.Add($"{what} {Time.time - _activeAt:0.000}s"); }

        /// <summary>Soft lock: the nearest opponent in front of her (within the cone and range), else the director's target.</summary>
        IFightTarget PickTarget()
        {
            var locked = LockedTarget(); if (locked != null) return locked;      // QF55 (36): locked on, the lock wins
            IFightTarget best = null; float bestD = AssistRange;
            if (FightTargets != null)
                foreach (var s in FightTargets())
                {
                    if (s == null || s.IsOut) continue;
                    var to = Flat(s.transform.position - transform.position); float d = to.magnitude - (s is BossFight sbf ? sbf.ReachPad : 0f);
                    float ang = Vector3.Angle(Flat(transform.forward), to);
                    var mv = MoveInput(out _);
                    if (mv.sqrMagnitude > 0.1f) ang = Mathf.Min(ang, Vector3.Angle(mv, to));    // or where she is steering
                    if (d < bestD && ang < AssistCone) { best = s; bestD = d; }
                }
            best = best ?? (FightTarget != null ? FightTarget() : null);
            if (LockOn && _lockTarget == null && best != null && FightHop) _lockTarget = best;
            return best;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static float Pad(IFightTarget t) => t is BossFight b ? b.ReachPad : 0f;
        float Dist(IFightTarget s) => Flat(s.transform.position - transform.position).magnitude - Pad(s);
        void FaceTarget(float deg) { if (_target != null) FaceTowards(_target.transform.position, deg); }
        void ToFightIdle() { Freeze(false); Act = FightAct.Idle; Play("fight_idle", 0.12f); }

        void StartBlock() { Freeze(false); Act = FightAct.Block; Play("block", 0.06f, 1.3f); Blocks++; FightEvent?.Invoke("block"); _dodgePressedAt = -9f; }

        bool StartDodge()
        {
            // QF55 (36): side-dashes chain up to three; then a short breath before the next one (a dash is kept in the buffer meanwhile)
            var kind = DodgeKindFor();
            bool dash = kind == DodgeKind.Left || kind == DodgeKind.Right;
            bool chained = dash && (Act == FightAct.Dodge && IsDash || Time.time - _lastDashT < DashChainGap);
            if (dash && chained && _dashChain >= DashChainMax) return false;
            if (Act == FightAct.Dodge && _dActive) EndDodgeEarly();
            _dashChain = dash ? (chained ? _dashChain + 1 : 1) : 0;
            EvadeAfterUse(Time.time - _dodgePressedAt <= Buffer); Freeze(false);
            Act = FightAct.Dodge; Dodges++; FightEvent?.Invoke("dodge");
            _dodgeStart = Time.time; _dodgePressedAt = -9f;
            BeginDodge();                                  // QF45 (14): sidestep / backstep / roll (ChapterSevenDodge); QF55: the side-dash
            if (dash) { SideDashes++; _lastDashT = Time.time; FightEvent?.Invoke(_dashChain > 1 ? "dash_chain" : "dash"); }
            return true;
        }

        void StartBlow(string state) => StartBlowAs(state, state, state == "finisher" ? FinisherHit : HitOf(state), AttackSpeed);
        /// <summary>QF55 (36): a blow by its name (what lands: "heavy", "dash_strike", "blade_spin" ...) played on a clip of hers.</summary>
        void StartBlowAs(string name, string clip, float hit, float speed, float lunge = 1.2f, float windup = ActiveAfter)
        {
            _blowPressed = _atkPressedAt; _bufAtk = null; _spinning = name == "blade_spin" || name == "spin";
            Freeze(false);
            Act = FightAct.Attack; _hitDone = false;
            // soft lock: turn toward the target at once (up to 70 deg), and close the gap a little so the blow lands
            if (_target != null)
            {
                var to = Flat(_target.transform.position - transform.position);
                float ang = Vector3.SignedAngle(Flat(transform.forward), to, Vector3.up);
                transform.rotation = Quaternion.AngleAxis(Mathf.Clamp(ang, -AssistCone, AssistCone), Vector3.up) * transform.rotation;
                float d = to.magnitude - Pad(_target); if (d > 1.15f && d < AssistRange + Mathf.Max(0f, lunge - 1.2f)) Slide(to.normalized, Mathf.Min(d - 1.05f, lunge), 0.12f);   // QF31 (10): the lunge closes onto a big body's rim
            }
            _curBlow = name; _curHit = hit; _spinYaw0 = transform.eulerAngles.y;
            _spinTn0 = Mathf.Clamp(hit - windup * speed / Length(clip), 0f, hit - 0.03f);
            Play(clip, 0.05f, speed, true, _spinTn0);
            _blowStart = Time.time;
            if (FightHop) AudioKit.Play(IsBlade(name) || BladesDrawn ? "ast_blade_swing" : "fight_swing", transform.position + Vector3.up * 1.2f, IsHeavyBlow(name) ? 0.75f : 0.45f, 0.1f, AudioKit.Bus.Sfx, 16f);
            FightEvent?.Invoke(name);
        }

        void LandBlow(bool takedown)
        {
            LastBlow = takedown ? "finisher" : _curBlow;
            FightTimings.Add($"{LastBlow} button->active {Time.time - _blowPressed:0.000}s");
            if (_target == null) return;
            var to = Flat(_target.transform.position - transform.position);
            // QF31 (10): measured to his body's edge; kicks and the blades reach a little further; QF55 (36): the new moves by name
            if (to.magnitude - Pad(_target) > ReachOf(LastBlow)) { if (_target is BossFight wb) wb.Whiffs++; return; }
            if (_target.TakeBlow(to.normalized, takedown))
            {
                HitsLanded++; FightEvent?.Invoke(takedown ? "takedown_landed" : "hit");
                BlowFeel(LastBlow, to.normalized, takedown);
            }
        }

        /// <summary>QF55 (36): the hit-pause is the shared <see cref="HitStop"/> now (always restored, frame-counted in check runs).</summary>
        void HitPause(float frames) => HitStop.Do(frames / 60f);

        /// <summary>A Scree's punch reaches her (already checked: in range, she is not defending).</summary>
        public void TakeFightHit(Vector3 dir)
        {
            if (Act == FightAct.Down) return;
            HitsTaken++;
            Freeze(false);
            FightEvent?.Invoke("hit_taken");
            CameraKick.Nudge(dir * 0.05f);
            if (HitsTaken >= MaxFightHits)
            {
                Act = FightAct.Down;
                Play(HasState("crouch_idle") ? "crouch_idle" : "idle", 0.15f);   // down on one knee, winded (landing_hard flipped her in the air)
                Slide(dir, 0.6f, 0.4f);
                FightEvent?.Invoke("down");
                return;
            }
            Act = FightAct.Flinch; _flinchUntil = Time.time + 0.32f;
            Play("fight_idle", 0.05f);
            Slide(dir, 0.4f, 0.2f);
        }
    }

    /// <summary>QF10: a small camera nudge on contact (decays in ~0.12 s). Added to whatever camera renders after it has
    /// placed itself (runs late), and taken off again before the camera places itself the next frame.</summary>
    [DefaultExecutionOrder(1000)]
    public class CameraKick : MonoBehaviour
    {
        static Vector3 _kick; static float _t;
        Vector3 _applied;
        public static void Nudge(Vector3 v)
        {
            _kick = v; _t = 0f;
            var cam = Camera.main; if (cam != null && cam.GetComponent<CameraKick>() == null) cam.gameObject.AddComponent<CameraKick>();
        }
        void Update() { transform.position -= _applied; _applied = Vector3.zero; }
        void LateUpdate()
        {
            if (_kick == Vector3.zero) return;
            _t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(1f - _t / 0.12f);
            _applied = _kick * k * Mathf.Sin(Mathf.Min(1f, _t / 0.03f) * Mathf.PI * 0.5f);
            transform.position += _applied;
            if (k <= 0f) _kick = Vector3.zero;
        }
    }
}
