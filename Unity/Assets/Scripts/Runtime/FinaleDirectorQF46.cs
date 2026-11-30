using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using L = Seven.FinaleLayout;

namespace Seven
{
    /// <summary>
    /// QF46 - the finale: the way in (18: cover to cover past the surveillance light, caught by the Scree, recognised from Europa), the
    /// seven pedestals wondered about before the runes go in (19), the one side bay with its chimes, frame and shutters (20), the
    /// working cranes (17) and the arc blades in the fight (21).
    /// </summary>
    public partial class FinaleDirector
    {
        [Header("QF46")]
        public Transform ShutterFront, ShutterRear; public ChimeCurtain Chimes;
        public Transform[] TwinHolders, SocketDust; public Renderer[] SocketMarks;
        public MiningCrane[] Cranes;
        public Transform SweepHead, AlarmLeverT; public Light SweepSpot; public Renderer SweepCone, SweepPool;
        public ScreeGuard[] SneakFolk;

        // ------------------------------------------------------------------------------------------ (17) the cranes
        void TickCranes() { if (Cranes != null) foreach (var c in Cranes) if (c != null) c.Working = _drillsOn; }
        static void CraneShotAt(MiningCrane c, out Vector3 cam, out Vector3 look)
        {
            // from the berth's side of the crane, level with its head: the jib, the rock it digs and the hopper are all in the frame
            var h = c.Head.position; float s = c.DumpYaw < 0f ? 1f : -1f;
            cam = h + new Vector3(s * 24f, -1.5f, 35f); look = h + new Vector3(-s * 3.5f, -9.5f, 9f);
        }
        /// <summary>-q46cranes: one crane through its whole cycle, a frame a second, from one fixed camera (Dan's clip).</summary>
        IEnumerator CraneCycleCaptures()
        {
            if (!Shots || Cranes == null || Cranes.Length == 0 || !System.Environment.CommandLine.Contains("-q46cranes")) yield break;
            CraneShotAt(Cranes[0], out var cam, out var look); float t0 = Time.time; int n = 0;
            while (Time.time - t0 < MiningCrane.Cycle + 1f) { ImageGate.Expect(Cranes[0].Head, "the crane at work"); yield return Cap.ShotFrom($"q46_17_cycle_{n:00}", cam, look, 52f); n++; float w = t0 + n * 0.75f; while (Time.time < w) yield return null; }
            Cap.Finish($"QF46 (17): the crane's cycle captured, {n} frames over {Time.time - t0:0.0} s (one cycle is {MiningCrane.Cycle:0.0} s)");
        }

        // ------------------------------------------------------------------------------------------ (18) the way in
        bool _sneaking, _sweepParked, _resetting; float _sweepT; int _cover = -1, _sneakCatches; float _holdSince = -1f;
        Vector3 _pool;
        float[] _pathAt;
        /// <summary>Where the pool of light is at sweep time t (there and back along SweepPath, resting a moment at each end).</summary>
        Vector3 PoolAt(float t)
        {
            var p = L.SweepPath;
            if (_pathAt == null) { _pathAt = new float[p.Length]; for (int i = 1; i < p.Length; i++) _pathAt[i] = _pathAt[i - 1] + (p[i] - p[i - 1]).magnitude; }
            float len = _pathAt[p.Length - 1], run = len / L.SweepSpeed, rest = _sneakCatches >= 3 ? 4.5f : 1.4f, per = 2f * (run + rest);
            float u = Mathf.Repeat(t, per), s = u < run ? u * L.SweepSpeed : u < run + rest ? len : u < 2f * run + rest ? len - (u - run - rest) * L.SweepSpeed : 0f;
            for (int i = 1; i < p.Length; i++) if (s <= _pathAt[i] + 1e-3f) return Vector3.Lerp(p[i - 1], p[i], (s - _pathAt[i - 1]) / Mathf.Max(0.01f, _pathAt[i] - _pathAt[i - 1]));
            return p[p.Length - 1];
        }
        void TickSweep()
        {
            if (SweepHead == null) return;
            if (!_sweepParked) _sweepT += Time.deltaTime;
            var want = _sweepParked ? L.SweepPath[0] : PoolAt(_sweepT);
            _pool = _pool == Vector3.zero ? want : Vector3.MoveTowards(_pool, want, 6f * Time.deltaTime);
            var to = _pool - SweepHead.position; float d = Mathf.Max(0.5f, to.magnitude);
            SweepHead.rotation = Quaternion.LookRotation(to);
            if (SweepSpot != null) { SweepSpot.spotAngle = Mathf.Clamp(2f * Mathf.Atan2(L.SweepR, d) * Mathf.Rad2Deg, 8f, 60f); SweepSpot.innerSpotAngle = SweepSpot.spotAngle * 0.75f; }
            if (SweepCone != null) SweepCone.transform.localScale = new Vector3(L.SweepR, L.SweepR, d - 0.3f);
            if (SweepPool != null) { SweepPool.transform.position = _pool + Vector3.up * 0.025f; SweepPool.transform.localScale = new Vector3(L.SweepR, 1f, L.SweepR); SweepPool.enabled = _sneaking; }
        }
        bool InCover(Vector3 p) { foreach (var c in L.Covers) if (Flat(p - c.hide).magnitude < 0.95f) return true; return false; }
        /// <summary>Could she go from a to b now without the light crossing her (with a margin)?</summary>
        bool ClearToGo(Vector3 a, Vector3 b)
        {
            var p = a; float at = 0f;
            for (int leg = 0; leg < 3; leg++)
            {
                var n = SneakStep(p, b); float secs = Flat(n - p).magnitude / Mathf.Max(0.5f, Seven.SneakSpeed * 0.8f);
                for (float t = 0f; t <= secs + 0.2f; t += 0.15f) { var q = Vector3.Lerp(p, n, t / Mathf.Max(0.1f, secs)); if (!InCover(q) && Flat(PoolAt(_sweepT + at + t) - q).magnitude < L.SweepR + 0.45f) return false; }
                at += secs; p = n; if (n == b) break;
            }
            return true;
        }
        /// <summary>The next point on the way to <paramref name="to"/>: round a cover's open side when the cover stands in the line.</summary>
        static Vector3 SneakStep(Vector3 from, Vector3 to)
        {
            for (int j = 0; j < L.Covers.Length; j++)
            {
                var c = L.Covers[j].prop; if (from.z < c.z - 0.2f || to.z > c.z) continue;
                var ab = Flat(to - from); float t = Mathf.Clamp01(Vector3.Dot(Flat(c - from), ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                var off = Flat(c - (from + ab * t)); if (Mathf.Abs(off.z) < 1.25f && Mathf.Abs(off.x) < 1.75f && Flat(L.CoverRound[j] - from).magnitude > 0.45f) return L.CoverRound[j];
            }
            return to;
        }
        Vector3 SneakNext => _cover + 1 < L.Covers.Length ? L.Covers[_cover + 1].hide : L.CaughtAt;
        /// <summary>For a person at the pad it is the moment they would wait: in cover, the light on its way across (the player-style runs).</summary>
        public bool WaitForLight
        {
            get
            {
                if (!_sneaking || _cut || !InCover(P7) && _cover >= 0 || ClearToGo(P7, SneakNext)) { _holdSince = -1f; return false; }
                if (_holdSince < 0f) _holdSince = Time.time;
                return Time.time - _holdSince < 25f;
            }
        }
        IEnumerator SneakIn()
        {
            if (FinaleState.StepDone("sneak")) { _sweepParked = true; _sneaking = false; yield break; }
            float began = Time.time;
            // why: his light is on the only way down, his workers are under it - then Panther says it
            yield return Cutscene(true);
            var start = new Vector3(11.5f, L.Y, -93.6f);
            Seven.Place(start, Vector3.back); if (Cat != null) Cat.Place(start + new Vector3(0.85f, 0f, 0.35f), Vector3.back);
            _sweepT = 1.2f; _sneaking = true; _cover = -1;
            Shoot(start + new Vector3(1.7f, 2.5f, 3.2f), new Vector3(11.0f, L.Y + 2.7f, -106f), 44f, 0.01f);
            ImageGate.Expect(SweepHead, "Tunneler's surveillance light sweeping the way down");
            yield return Wait(1.8f);
            yield return Shot("q46_18_a_the_light_over_the_walkway");
            TwoShot((P7 + Cat.transform.position) * 0.5f, Vector3.right, 2.4f, 0.8f, 0.75f, 42f, 0.01f);
            yield return SayIds("FIN_03_S1");                       // Quietly. This is still his mine.
            yield return Cutscene(false);
            Objective("Get down to the junction from cover to cover - keep out of the light");
            StartCoroutine(SneakRules());
            for (int k = 0; k < L.Covers.Length; k++)
            {
                int kk = k; var hide = L.Covers[k].hide;
                if (P7.z < L.CaughtAt.z + 0.4f) break;
                ShowGuide(hide);
                if (Auto) StartCoroutine(SneakAuto(hide, kk));
                // at the cover, or past it (a later cover, or well beyond)
                yield return Until(() => Flat(P7 - hide).magnitude < 0.8f || PastCover(kk), $"cover {k + 1} of {L.Covers.Length} (the way in)", 70f, "Stay behind cover until the light has passed", hide, () => Seven.Place(hide, Vector3.back));
                _cover = Mathf.Max(_cover, k);
                if (k == 1 || k == 3) StartCoroutine(SneakShot(k));
            }
            ShowGuide(L.CaughtAt);
            if (Auto) StartCoroutine(SneakAuto(L.CaughtAt, L.Covers.Length));
            yield return Until(() => Flat(P7 - L.CaughtAt).magnitude < 1.5f || P7.z < -111.2f, "past the damaged junction", 70f, "Slip past the damaged junction", L.CaughtAt, () => Seven.Place(L.CaughtAt, Vector3.back));
            HideGuide(); StopWalks();
            _sneaking = false; Seven.Sneak = false;
            Log($"SNEAK (QF46 18): the way in took {Time.time - began:0.0} s of play (target 45-60 s), the light caught her {_sneakCatches}x");
            yield return Caught();
            FinaleState.DoStep("sneak");
        }
        bool PastCover(int k)
        {
            for (int j = k + 1; j < L.Covers.Length; j++) if (Flat(P7 - L.Covers[j].hide).magnitude < 0.9f) return true;
            return P7.z < L.Covers[k].hide.z - 5.5f || P7.z < L.CaughtAt.z + 0.4f;
        }
        IEnumerator SneakAuto(Vector3 to, int k)
        {
            yield return Wait(0.4f);
            float t0 = Time.time; while (!ClearToGo(P7, to) && Time.time - t0 < 30f) yield return null;
            for (int leg = 0; leg < 4 && _sneaking && _cover < k && !_cut && Flat(to - P7).magnitude > 0.5f && !_resetting; leg++) yield return WalkSeven(SneakStep(P7, to), 14f);
        }
        IEnumerator SneakShot(int k)
        {
            yield return Wait(1.1f);
            var c = L.Covers[k]; float s = c.prop.x > 11.5f ? -1f : 1f;
            ImageGate.Expect(Seven.transform, "7 crouched behind cover, the light passing");
            if (Shots) yield return Cap.ShotFrom($"q46_18_b_cover_{k + 1}_she_waits", c.hide + new Vector3(s * 3.2f, 1.7f, 0.5f), c.hide + new Vector3(0f, 0.75f, -0.5f), 52f);
        }
        /// <summary>While she sneaks: she stays low, and if the light crosses her outside cover - a short alarm tone, back to the last cover.</summary>
        IEnumerator SneakRules()
        {
            while (_sneaking)
            {
                if (!_cut && Seven.Current == ChapterSeven.Mode.Free)
                {
                    Seven.Sneak = true; Seven.Crouched = true; if (NextMarker.HasValue) ShowGuide(SneakStep(P7, SneakNext));   // the light leads her round the cover's open side
                    if (!InCover(P7) && Flat(P7 - _pool).magnitude < L.SweepR - 0.1f) yield return SweepCatches();
                }
                yield return null;
            }
            Seven.Sneak = false; Seven.Crouched = false;
        }
        IEnumerator SweepCatches()
        {
            _sneakCatches++; _resetting = true; StopWalks();
            Seven.Lock(true);
            float i0 = SweepSpot != null ? SweepSpot.intensity : 0f; if (SweepSpot != null) SweepSpot.intensity = i0 * 2f;
            var tone = AudioKit.Play("europa_alarm", SweepHead.position, 0.55f, 0f, AudioKit.Bus.Sfx, 40f);
            yield return Wait(0.45f);
            yield return UI.Fade(1f, 0.35f);
            if (tone != null) tone.Stop();
            var back = _cover >= 0 ? L.Covers[_cover].hide : new Vector3(11.5f, L.Y, -93.9f);
            Seven.Place(back, Vector3.back); if (Cat != null) { Cat.Place(back + new Vector3(0.5f, 0f, 0.75f), Vector3.back); Cat.Follow(); }
            if (SweepSpot != null) SweepSpot.intensity = i0;
            FollowCamera(); Cam.SnapBehind();
            Log($"SNEAK (QF46 18): the light caught her ({_sneakCatches}x) - the tone, back at {(_cover >= 0 ? "cover " + (_cover + 1) : "the start")}{(_sneakCatches == 3 ? "; from now on it rests longer at its ends" : "")}");
            yield return UI.Fade(0f, 0.4f);
            Seven.Lock(false); _resetting = false;
            if (Auto && _sneaking) StartCoroutine(SneakAuto(SneakNext, _cover + 1));
        }

        /// <summary>They step out round her, tools raised, a hand on the alarm - then they know her.</summary>
        IEnumerator Caught()
        {
            yield return Cutscene(true);
            Objective(null);
            Seven.Sneak = false; Seven.Crouched = false; _sweepParked = true;
            var ring = new[] { Worker, Elder, SneakFolk != null && SneakFolk.Length > 0 ? SneakFolk[0] : null, SneakFolk != null && SneakFolk.Length > 1 ? SneakFolk[1] : null };
            var toW = Flat(L.Ring[0] - L.CaughtAt).normalized;
            Seven.Place(L.CaughtAt, toW); if (Cat != null) { Cat.Place(L.CaughtAt + new Vector3(0.55f, 0f, 0.75f), toW); Cat.Hold(L.Ring[0] + Vector3.up, "idle"); }
            for (int i = 0; i < ring.Length; i++)
            {
                var g = ring[i]; if (g == null) continue; g.gameObject.SetActive(true); g.Stand();
                var away = Flat(L.Ring[i] - L.CaughtAt).normalized; bool lever = i == 1;
                g.transform.position = L.Ring[i] + (lever ? Vector3.zero : away * 0.95f); g.transform.rotation = Quaternion.LookRotation(-away);
                var sp = g.GetComponent<ScreePose>(); if (sp != null) sp.Snap(!lever, lever ? AlarmLeverT : null);
            }
            AudioKit.Play("scree_chirp", L.CaughtAt + Vector3.up, 0.7f); AudioKit.Play("scree_step_1", L.Ring[2], 0.8f);
            Shoot(L.CaughtAt + new Vector3(-3.6f, 3.3f, 4.4f), L.CaughtAt + new Vector3(0.3f, 0.9f, -0.6f), 50f, 0.01f);
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { for (int i = 0; i < ring.Length; i++) if (i != 1 && ring[i] != null) ring[i].StepTo(L.Ring[i]); yield return null; }
            for (int i = 0; i < ring.Length; i++) if (ring[i] != null) { ring[i].Stand(); ring[i].transform.rotation = Quaternion.LookRotation(Flat(L.CaughtAt - ring[i].transform.position)); }
            ImageGate.Expect(Seven.transform, "7 in the middle of the workers, tools raised");
            yield return Shot("q46_18_c_surrounded_tools_raised");
            var lv = Elder != null ? Elder.GetComponent<ScreePose>() : null;
            if (lv != null) { Shoot(L.AlarmLever + new Vector3(-1.8f, 0.3f, -0.9f), L.AlarmLever + new Vector3(-0.15f, 0.1f, 0.2f), 40f, 0.01f); ImageGate.ExpectPoint(L.AlarmLever, "the elder's hand on the alarm lever"); yield return Wait(0.7f); yield return Shot("q46_18_d_a_hand_on_the_alarm"); Log($"SNEAK (QF46 18): the elder's hand is {lv.ReachGap * 100f:0.0} cm from the alarm lever's grip"); }
            OverHer(Worker); yield return SayIds("FIN_03_C1");       // Don't move.
            if (Cat != null) { var cp = Cat.transform.position; var cf = Flat(Cat.transform.forward).normalized; Shoot(cp + cf * 1.35f + Vector3.Cross(Vector3.up, cf) * 0.4f + Vector3.up * 0.5f, cp + Vector3.up * 0.27f, 38f, 0.01f); }
            yield return SayIds("FIN_03_C2");                        // So much for quietly.
            var ik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>(); ik.enabled = true; ik.Alive = true; ik.Ease = 2.4f;
            var f7 = Seven.transform.forward; var r7 = Seven.transform.right;
            ik.RightPos = P7 + r7 * 0.4f + f7 * 0.28f + Vector3.up * 1.08f; ik.LeftPos = P7 - r7 * 0.4f + f7 * 0.28f + Vector3.up * 1.08f;
            ik.RightPalmN = ik.LeftPalmN = (Vector3.up + f7 * 0.7f).normalized; ik.RightPalmW = ik.LeftPalmW = 1f; ik.RightFingerDir = (f7 + r7 * 0.5f).normalized; ik.LeftFingerDir = (f7 - r7 * 0.5f).normalized; ik.RightW = ik.LeftW = 1f;
            Shoot(P7 + f7 * 2.1f + r7 * 0.95f + Vector3.up * 1.5f, P7 + Vector3.up * 1.3f, 40f, 0.01f);
            StartCoroutine(OpenHandsShot());
            yield return SayIds("FIN_03_C3");                        // We're not here to hurt anyone.
            // the worker comes closer, looks at her face - the tool comes down, the hand comes off the lever
            var close = L.CaughtAt + toW * 1.45f;
            TwoShot((L.CaughtAt + close) * 0.5f, Vector3.Cross(Vector3.up, toW), 2.9f, 1.5f, 1.35f, 42f, 0.01f);
            for (float t = 0f; t < 1.8f; t += Time.deltaTime) { if (Worker != null && Worker.StepTo(close)) break; yield return null; }
            if (Worker != null) Worker.Stand();
            foreach (var g in ring) { var sp = g != null ? g.GetComponent<ScreePose>() : null; if (sp != null) { sp.Raise = false; sp.Reach = null; } }
            ik.ReleaseAll("they know her (QF46 18)");
            yield return Wait(0.6f);
            OverHer(Worker);
            yield return Wait(0.3f); yield return Shot("q46_18_f_we_know_you");
            yield return SayIds("FIN_03_C4");                        // We know you. You freed our people on Europa...
            if (Elder != null) { var e = Elder.transform; Shoot(e.position + e.forward * 1.7f + e.right * 0.5f + Vector3.up * 1.75f, e.position + Vector3.up * 1.65f, 40f, 0.01f); }
            yield return SayIds("FIN_03_C5");                        // Can you free us too?
            HerFaceCloseUp(); yield return SayIds("FIN_03_C6");      // That's why we came back.
            // the others go back to their stations; one keeps watch on the surveillance light (held on the empty walkway now)
            if (Elder != null) Elder.ReturnTo(new Vector3(19f, L.Y, -114.5f), Vector3.left, "work");
            if (ring[2] != null) ring[2].ReturnTo(L.SneakWorkers[0].at, L.SneakWorkers[0].face, "work");
            if (ring[3] != null) { var look = new Vector3(17.2f, L.Y, -106.4f); ring[3].ReturnTo(look, Flat(L.SweepAt - look), "idle"); _watcher = ring[3]; _watchAt = look; }
            Log("SNEAK (QF46 18): caught by the Scree, recognised from Europa (FIN_03_C1-C6); they go back to their stations, one watches the surveillance light");
        }
        /// <summary>On the cut to the junction the one who keeps watch is at his place (he walked through the next shot's camera).</summary>
        void WatcherInPlace() { if (_watcher == null) return; _watcher.transform.position = _watchAt; _watcher.ReturnTo(_watchAt, Flat(L.SweepAt - _watchAt), "idle"); _watcher = null; }
        ScreeGuard _watcher; Vector3 _watchAt;
        IEnumerator OpenHandsShot() { yield return Wait(0.9f); ImageGate.Expect(Seven.transform, "7, open hands"); yield return Shot("q46_18_e_open_hands"); }
        void OverHer(ScreeGuard g)
        {
            if (g == null) { HerFaceCloseUp(); return; }
            var to = Flat(g.transform.position - P7).normalized; var sd = Vector3.Cross(Vector3.up, to);
            Shoot(P7 - to * 0.95f - sd * 0.55f + Vector3.up * 1.72f, g.transform.position + Vector3.up * 1.55f, 40f, 0.01f);
            ImageGate.Expect(g.transform, "the worker who speaks");
        }
        /// <summary>A restart past the way in: nobody is left standing in the ring.</summary>
        void QF46Restore(int cp)
        {
            if (cp > L.CpJunction || FinaleState.StepDone("sneak")) _sweepParked = true;
            for (int i = 0; i < 7; i++) MarkLit(i, i < FinaleState.RunesPlaced || cp > L.CpChamber);
            if (cp > L.CpChamber || FinaleState.StepDone("pedestals")) for (int i = 0; i < 7; i++) if (SocketDust != null && i < SocketDust.Length && SocketDust[i] != null && (cp > L.CpChamber || i < FinaleState.RunesPlaced || i == 1)) SocketDust[i].gameObject.SetActive(false);
            if (Chimes != null && (cp > L.CpConfront || cp == L.CpConfront && FinaleState.SceneDone("FIN_08_entrance"))) Chimes.ShatterNow();
            if (cp > L.CpConfront) { ShuttersNow(); if (Chimes != null) Chimes.Settle(); }
        }

        // ------------------------------------------------------------------------------------------ (19) the seven pedestals
        void MarkLit(int i, bool on) { if (SocketMarks != null && i < SocketMarks.Length) Glow(SocketMarks[i], on ? 1.5f : i == 0 ? 0.9f : 0.02f); }
        /// <summary>A pedestal's dust goes (brushed off, or as its rune goes in): a puff, and the twin of its holder shows.</summary>
        IEnumerator DustOff(int i, bool brushed)
        {
            var d = SocketDust != null && i < SocketDust.Length ? SocketDust[i] : null; if (d == null || !d.gameObject.activeSelf) yield break;
            Puff(L.SocketTop(i) + Vector3.up * 0.05f, brushed ? 34 : 18);
            var y = d.localPosition; float secs = brushed ? 1.1f : 0.45f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { d.localPosition = y + Vector3.down * 0.16f * Mathf.SmoothStep(0f, 1f, t); Polish(i, t); yield return null; }
            Polish(i, 1f); d.gameObject.SetActive(false); d.localPosition = y;
        }
        void Polish(int i, float u) { if (TwinHolders == null || i >= TwinHolders.Length || TwinHolders[i] == null) return; foreach (var r in TwinHolders[i].GetComponentsInChildren<Renderer>()) { var m = r.material; m.SetColor("_BaseColor", Color.Lerp(new Color(0.34f, 0.34f, 0.34f), new Color(0.66f, 0.66f, 0.66f), u)); m.SetFloat("_Smoothness", Mathf.Lerp(0.04f, 0.5f, u)); } }
        void Puff(Vector3 at, int n)
        {
            var go = new GameObject("BrushedDust"); go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.duration = 0.8f; m.loop = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.5f); m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.2f); m.startColor = new Color(0.75f, 0.75f, 0.75f, 0.25f); m.gravityModifier = 0.06f;
            var em = ps.emission; em.rateOverTime = n; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(n / 2)) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.3f; go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Markers.AdditiveMatTex(0.25f);
            ps.Play(); AudioKit.Play("dust_fall", at, 0.35f); Destroy(go, 4f);
        }
        void SocketShot(int i, float back, float h, float side, float lookH, float ease, float fov = 40f)
        {
            var s = L.Socket(i); var toS = Flat(s - L.ChamberC).normalized; var sd = Vector3.Cross(Vector3.up, toS);
            Shoot(s - toS * back + sd * side + Vector3.up * h, s + Vector3.up * lookH, fov, ease);
        }
        /// <summary>They walk in and wonder what the seven pedestals are; she brushes the dust off one and knows it; the marks show an order
        /// (the placement itself plays as it always has: the Moon's first, then round the ring).</summary>
        IEnumerator WonderAtPedestals()
        {
            if (FinaleState.StepDone("pedestals")) yield break;
            Objective(null);
            for (int i = 0; i < 7; i++) { Polish(i, 0f); MarkLit(i, false); }
            // they walk in past the Moon's pedestal, looking round
            Seven.Place(new Vector3(9.9f, L.Y, -151.9f), Vector3.back); if (Cat != null) { Cat.Place(new Vector3(9.0f, L.Y, -151.6f), Vector3.back); Cat.GoTo(new Vector3(8.8f, L.Y, -154.2f), 1.2f, L.ChamberC); }
            Shoot(L.ChamberC + new Vector3(-9.2f, 4.6f, 8.6f), L.ChamberC + new Vector3(4f, 0.6f, -2f), 56f, 0.01f);
            StartCoroutine(WalkInSlow(new Vector3(9.9f, L.Y, -154.4f)));
            yield return Wait(0.5f);
            Shoot(L.ChamberC + new Vector3(-4.0f, 4.0f, 10.4f), L.ChamberC + new Vector3(-1.5f, 0.6f, -5f), 56f, 6f);
            yield return Wait(0.6f); ImageGate.ExpectPoint(L.ChamberC + Vector3.up, "the ring of dull, dusty pedestals"); yield return Shot("q46_19_a_the_seven_dull_pedestals");
            yield return DialogueFraming.Over("the ring of pedestals she turns to look at (QF46 19)", SayIds("FIN_05_A1"));      // Seven of them.
            Seven.ScriptMove = Vector3.zero; StopWalks(); Seven.Lock(true);
            if (Cat != null) { Cat.Place(P7 + new Vector3(-0.95f, 0f, 0.15f), Vector3.back); Cat.Hold(L.Socket(6) + Vector3.up, "sit"); }
            StartCoroutine(TurnTo(L.Socket(6) - P7, 1.4f));
            TwoShot((P7 + Cat.transform.position) * 0.5f, Vector3.back, 2.7f, 0.9f, 0.85f, 42f, 0.01f);
            yield return SayIds("FIN_05_A2", "FIN_05_A3");           // Seats? For very small guests? / Too narrow. Pedestals, maybe...
            // the Venus pedestal: her hand brushes the dust away, the cage shows
            var s1 = L.Socket(1); var to1 = Flat(s1 - L.ChamberC).normalized; var sd1 = Vector3.Cross(Vector3.up, to1);
            Seven.Place(s1 - to1 * 0.8f, to1); if (Cat != null) { Cat.Place(s1 - to1 * 1.1f - sd1 * 0.95f, to1); Cat.Hold(s1 + Vector3.up, "sit"); }
            var ik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>(); ik.enabled = true; ik.Alive = true; ik.Ease = 2.4f;
            Vector3 Palm(float u) => L.SocketTop(1) - to1 * 0.24f + sd1 * Mathf.Lerp(0.22f, -0.2f, u) + Vector3.up * 0.015f;
            ik.RightPos = Palm(0f); ik.RightPalmN = Vector3.up; ik.RightPalmW = 1f; ik.RightFingerDir = to1; ik.RightW = 1f; ik.Lean = 9f; ik.LeanDir = to1; ik.LookPos = L.SocketTop(1); ik.LookW = 0.7f;
            SocketShot(1, 1.5f, 1.85f, 1.75f, 1.2f, 0.01f, 42f);
            ImageGate.Expect(TwinHolders != null ? TwinHolders[1] : Seven.transform, "the Venus pedestal, her hand on its dust");
            yield return Wait(0.7f);
            yield return Shot("q46_19_b_her_hand_on_the_dust");
            StartCoroutine(DustOff(1, true));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { ik.RightPos = Palm(Mathf.PingPong(t * 2f, 1f)); yield return null; }
            ImageGate.Expect(TwinHolders != null ? TwinHolders[1] : Seven.transform, "the cage, the dust brushed off");
            yield return Shot("q46_19_c_the_cage_shows");
            ik.ReleaseAll("the dust brushed off (QF46 19)");
            HerFaceCloseUp();
            yield return SayIds("FIN_05_A4");                        // Wait. I've seen this. On Venus...
            FinaleState.DoStep("pedestals");
            if (Shots) { SocketShot(2, 2.1f, 1.75f, 1.0f, 1.15f, 0.01f, 38f); ImageGate.ExpectPoint(L.SocketTop(2), "the Europa pedestal's three prongs"); yield return Wait(0.2f); yield return Shot("q46_19_e_insert_the_europa_twin"); SocketShot(6, 2.1f, 1.75f, -1.0f, 1.15f, 0.01f, 38f); ImageGate.ExpectPoint(L.SocketTop(6), "the Cattalus pedestal's open cradle"); yield return Wait(0.2f); yield return Shot("q46_19_f_insert_the_trophy_twin"); }
            var pair = StartCoroutine(EuropaThenTrophy());
            yield return DialogueFraming.Over("the Europa pedestal, then the Cattalus one (QF46 19)", SayIds("FIN_05_A5"));      // And that one's the Europa setting. And the cradle from the trophy.
            StopCoroutine(pair);
            // she takes out the runes: the Moon's first, in both hands
            Seven.Place(s1 - to1 * 1.3f, Flat(L.Socket(0) - (s1 - to1 * 1.3f))); if (Cat != null) { Cat.Place(P7 + Seven.transform.right * -0.55f + Seven.transform.forward * 0.95f, -Seven.transform.forward); Cat.Hold(P7 + Vector3.up * 1.2f, "sit"); }
            var rune = _runes != null && _runes.Count > 0 ? _runes[0] : null; var hold = HoldPose.On(Seven.gameObject); var home = rune != null ? rune.position : Vector3.zero;
            if (rune != null) { rune.gameObject.SetActive(true); rune.position = P7 + Vector3.up * 1.05f + Seven.transform.forward * 0.34f; hold.Hold(rune, true, true, "the dodecahedron (QF46 19)", RuneR(0)); }
            Shoot(P7 + Seven.transform.forward * 1.9f + Seven.transform.right * 0.9f + Vector3.up * 1.5f, P7 + Vector3.up * 1.25f, 40f, 0.01f);
            yield return Wait(0.8f); yield return Shot("q46_19_d_she_takes_out_the_runes");
            yield return SayIds("FIN_05_A6");                        // They're the same places we found them. Every one.
            if (Cat != null) { var cp = Cat.transform.position; var cf = Flat(P7 - cp).normalized; var cs = Vector3.Cross(Vector3.up, cf); Shoot(cp + cf * 0.75f + cs * 1.25f + Vector3.up * 0.5f, cp + Vector3.up * 0.3f + cf * 0.1f, 40f, 0.01f); }
            yield return SayIds("FIN_05_A7");                        // Then they're meant to come home.
            hold.Release("the runes away until each is placed (QF46 19)");
            if (rune != null) { rune.gameObject.SetActive(false); rune.position = home; }
            // the marks round the bases: one by the entrance (already lit), two, three ...
            if (Shots) foreach (var mi in new[] { 0, 2, 6 }) { Glow(SocketMarks[mi], mi == 0 ? 0.9f : 0.5f); SocketShot(mi, 1.9f, 0.85f, 0.35f, 0.5f, 0.01f, 36f); ImageGate.ExpectPoint(L.Socket(mi) + Vector3.up * 0.5f - Flat(L.Socket(mi) - L.ChamberC).normalized * 0.36f, $"the {mi + 1} mark(s) on pedestal {mi + 1}"); yield return Wait(0.2f); yield return Shot($"q46_19_g_insert_marks_{mi + 1}"); MarkLit(mi, false); }
            var marks = StartCoroutine(MarksShot());
            yield return DialogueFraming.Over("the marks round the pedestals' bases (QF46 19)", SayIds("FIN_05_A8"));            // Not all at once, though. Look: the marks. They go in order.
            StopCoroutine(marks);
            // Panther beside the Moon's, its mark lit
            var s0 = L.Socket(0); var to0 = Flat(s0 - L.ChamberC).normalized; var sd0 = Vector3.Cross(Vector3.up, to0);
            Seven.Place(s0 - to0 * 1.7f + sd0 * 1.1f, Flat(s0 - (s0 - to0 * 1.7f + sd0 * 1.1f)));
            if (Cat != null) { Cat.Place(s0 - to0 * 1.0f - sd0 * 0.85f, sd0 + to0 * 0.4f); Cat.Hold(s0 + Vector3.up * 0.7f, "sit"); }
            Shoot(s0 - to0 * 3.3f - sd0 * 0.9f + Vector3.up * 0.75f, s0 + Vector3.up * 0.5f - to0 * 0.4f, 40f, 0.01f);
            yield return SayIds("FIN_05_A9");                        // Starting with ours, I'd guess.
            if (Cat != null) Cat.Follow();
            Log("QF46 (19): the pedestals wondered about (FIN_05_A1-A9); the placement plays as before - the Moon's first, then round the ring (its mark is the one already lit)");
        }
        IEnumerator WalkInSlow(Vector3 to) { bool sd = Seven.ScriptDriven; Seven.ScriptDriven = true; Seven.Lock(false); for (float t = 0f; t < 4f && Flat(to - P7).magnitude > 0.2f; t += Time.deltaTime) { Seven.ScriptMove = Flat(to - P7).normalized * 0.6f; yield return null; } Seven.ScriptMove = Vector3.zero; Seven.ScriptDriven = sd || Auto; Seven.Lock(true); }
        IEnumerator EuropaThenTrophy()
        {
            StartCoroutine(DustOff(2, false)); SocketShot(2, 2.1f, 1.75f, 1.0f, 1.15f, 0.01f, 38f);
            yield return Wait(2.0f);
            StartCoroutine(DustOff(6, false)); SocketShot(6, 2.1f, 1.75f, -1.0f, 1.15f, 0.01f, 38f);
            yield return Wait(20f);
        }
        IEnumerator MarksShot()
        {
            for (int i = 0; i < 4; i++)
            {
                StartCoroutine(MarkPulse(i)); SocketShot(i, 1.9f, 0.85f, 0.35f, 0.5f, 0.01f, 36f);
                yield return Wait(1.6f);
            }
            yield return Wait(20f);
        }
        IEnumerator MarkPulse(int i) { if (SocketMarks == null || i >= SocketMarks.Length) yield break; float rest = i == 0 ? 0.9f : 0.02f; for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f) { Glow(SocketMarks[i], Mathf.Max(rest, 0.5f * Mathf.Sin(t * Mathf.PI))); yield return null; } MarkLit(i, i < FinaleState.RunesPlaced); }

        // ------------------------------------------------------------------------------------------ (20) the bay
        /// <summary>FIN_08_P0: Panther, as Tunneler bursts in through the bay he pointed at.</summary>
        IEnumerator OfCourseTheSideBay()
        {
            if (Cat == null) yield break;
            var m = (P7 + Cat.transform.position) * 0.5f;
            Shoot(m + new Vector3(0.7f, 0.75f, -2.7f), m + Vector3.up * 0.75f, 44f, 0.01f);
            yield return Shot("q46_20_c_of_course_its_the_side_bay");
            yield return SayIds("FIN_08_P0");
        }
        IEnumerator ShuttersFall()
        {
            if (ShutterFront == null || ShutterRear == null) yield break;
            DoorSweep.Begin("the bay's front shutter", ShutterFront, 1.2f); DoorSweep.Begin("the bay's rear shutter", ShutterRear, 1.2f);
            var a = ShutterFront.position; var b = ShutterRear.position; var fa = new Vector3(a.x, L.Y + 0.02f, a.z); var fb = new Vector3(b.x, L.Y + 0.02f, b.z);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { float u = t * t; ShutterFront.position = Vector3.Lerp(a, fa, u); ShutterRear.position = Vector3.Lerp(b, fb, u); yield return null; }
            ShutterFront.position = fa; ShutterRear.position = fb;
            AudioKit.Play("barrier_close", L.BarrierAt + Vector3.up * 2f, 1f); AudioKit.Play("ast_clamp", L.BarrierAt, 0.8f); CameraShake.Quake(0.35f, 0.4f);
            if (BarrierField != null) BarrierField.gameObject.SetActive(true);
            if (Chimes != null) { Chimes.Gust(L.BarrierAt + Vector3.forward * 2f, 0.6f); StartCoroutine(SettleSoon()); }
            Log("QF46 (20): the barrier's two shutters slammed down, in front of him and behind him, in the bay he broke in through");
        }
        IEnumerator SettleSoon() { yield return Wait(4f); if (Chimes != null) Chimes.Settle(); }
        void ShuttersNow() { SetZone("Breach", false); SetZone("Cavern", false); if (ShutterFront != null) ShutterFront.position = new Vector3(ShutterFront.position.x, L.Y + 0.02f, ShutterFront.position.z); if (ShutterRear != null) ShutterRear.position = new Vector3(ShutterRear.position.x, L.Y + 0.02f, ShutterRear.position.z); if (BarrierField != null) BarrierField.gameObject.SetActive(true); }
        /// <summary>The way he is driven: wide round the light well and past Panther and her, straight in between the posts.</summary>
        static List<Vector3> BayRoute(Vector3 from)
        {
            var turn = new Vector3(L.BayX, L.Y, -171.4f); var c = new Vector3(21f, L.Y, -160f); var l = new List<Vector3>();
            for (int i = 0; i <= 40; i++) { float u = i / 40f; l.Add((1f - u) * (1f - u) * from + 2f * (1f - u) * u * c + u * u * turn); }
            for (int i = 1; i <= 16; i++) l.Add(Vector3.Lerp(turn, L.BayCentre, i / 16f));
            return l;
        }
        static Vector3 Along(List<Vector3> l, float u)
        {
            float len = 0f; for (int i = 1; i < l.Count; i++) len += (l[i] - l[i - 1]).magnitude;
            float s = Mathf.Clamp01(u) * len; for (int i = 1; i < l.Count; i++) { float d = (l[i] - l[i - 1]).magnitude; if (s <= d) return Vector3.Lerp(l[i - 1], l[i], d > 1e-4f ? s / d : 1f); s -= d; }
            return l[l.Count - 1];
        }
        bool _bladeShot;
        /// <summary>QF46 (21): the first arc-blade blow that lands on him, from her side.</summary>
        public void BladeLanded()
        {
            if (_bladeShot || !Shots || _fight == null) return; _bladeShot = true;
            var to = Flat(_fight.transform.position - P7).normalized; var sd = Vector3.Cross(Vector3.up, to); var m = Vector3.Lerp(P7, _fight.transform.position, 0.4f);
            ImageGate.Expect(Seven.transform, "an arc-blade strike on Tunneler's coupling");
            foreach (var s in new[] { 1f, -1f }) { var cam = m + sd * s * 4.4f - to * 0.8f + Vector3.up * 1.9f; if (!ChapterCamera.ClearLine(cam, P7 + Vector3.up * 1.3f) || !L.Walkable(cam, 0f)) continue; StartCoroutine(Cap.ShotFrom("q46_21_blade_strike_on_the_coupling", cam, m + Vector3.up * 1.2f, 50f)); return; }
            StartCoroutine(Cap.ShotFrom("q46_21_blade_strike_on_the_coupling", P7 - to * 2.6f + Vector3.up * 2.3f, _fight.transform.position + Vector3.up * 1f, 52f));
        }
    }
}
