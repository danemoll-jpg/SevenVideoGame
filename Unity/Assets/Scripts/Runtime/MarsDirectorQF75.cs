using System.Collections;
using UnityEngine;
using L = Seven.MarsLayout;

namespace Seven
{
    /// <summary>
    /// QF75 (2) - Dan: she could walk through Viper's jail cell. The gatehouse's bars were only copied into the collision world as they hung
    /// raised at load, and its walls stood on open walking ground. Now its back and side walls are solid boxes from the start, and the whole
    /// bay is one solid box from the moment the portcullis is down - for her and everyone who walks (Panther stays aboard here), from every side, whatever she
    /// is doing (Ground.Boxes: walk, run, dodge and jump all go through the same clamp). CELL SOLID checks it every frame, and a check run's
    /// test player tries the bars once.
    /// </summary>
    public partial class MarsDirector
    {
        const float CellWestX = L.GateX - 0.12f;                         // the bars' outer face
        static readonly Ground.Box CellS = new Ground.Box("gatehouse south wall", 16.3f, 21.8f, L.GateZ0 - 0.8f, L.GateZ0), CellN = new Ground.Box("gatehouse north wall", 16.3f, 21.8f, L.GateZ1, L.GateZ1 + 0.8f),
                                   CellB = new Ground.Box("gatehouse back wall", 21.0f, 21.8f, L.GateZ0 - 0.8f, L.GateZ1 + 0.8f), CellBay = new Ground.Box("the bars and the bay", CellWestX, 21.8f, L.GateZ0 - 0.1f, L.GateZ1 + 0.1f);
        bool CellShut => ViperGate != null && ViperGate.localPosition.y < 0.6f;
        int _cellFrames, _cellIn; float _cellNear = 99f; string _cellWho = "-"; bool _cellLogged;
        public bool CellTestActive { get; private set; }

        void CellTick()
        {
            Ground.Boxes.Clear(); Ground.Boxes.Add(CellS); Ground.Boxes.Add(CellN); Ground.Boxes.Add(CellB);
            if (!CellShut) return;
            Ground.Boxes.Add(CellBay);
            if (DemoBoot.CaptureDir == null || _cut || Seven == null || !Seven.gameObject.activeInHierarchy) return;
            _cellFrames++;
            Inside(P7, "7");
            foreach (var f in AllFolk()) if (f != null && f != Viper && f.gameObject.activeInHierarchy) Inside(f.transform.position, f.name);
            float dx = Mathf.Max(CellBay.X0 - P7.x, P7.x - CellBay.X1, CellBay.Z0 - P7.z, P7.z - CellBay.Z1); _cellNear = Mathf.Min(_cellNear, dx);
            if (Viper != null && Viper.gameObject.activeInHierarchy && !CellBay.Has(Viper.transform.position, 0.1f)) { _cellIn++; _cellWho = "Viper OUTSIDE"; }
        }
        void Inside(Vector3 p, string who)
        {
            foreach (var b in Ground.Boxes) if (b.Has(p, -0.02f)) { _cellIn++; _cellWho = $"{who} in {b.Name} at {p:0.00}"; return; }
        }
        void CellReport(string when)
        {
            if (_cellFrames == 0 || _cellLogged) return; _cellLogged = true;
            Log($"CELL SOLID (QF75 2) {when}: {_cellFrames} frames with the gate down, 7 or anyone on foot inside the walls or bars in {_cellIn} (must be 0; {_cellWho}); the nearest she came {_cellNear:0.00} m; Viper inside - {(_cellIn == 0 ? "PASS" : "FAIL")}");
        }

        /// <summary>The three in formation beyond the control, flying at it; the camera low behind the control, all three clear of the mast, the
        /// worker and her. (Before: two people talking about sentries that were thirty metres off behind the camera.)</summary>
        void SentriesComing(System.Collections.Generic.List<MarsSentry> ss)
        {
            if (ss.Count == 0) return; var c0 = L.WestControl; var cam = Cam.GetComponent<Camera>();
            var cands = new System.Collections.Generic.List<Vector3>(); Vector3 best = Vector3.zero, look = Vector3.zero; bool found = false;
            foreach (float a in new[] { 0f, 25f, -25f, 50f, -50f, 80f, -80f })
            {
                var dir = Quaternion.Euler(0f, a, 0f) * Flat(L.JammerFrom[0] - c0).normalized; var r = Vector3.Cross(Vector3.up, dir); var mid = c0 + dir * 13f + Vector3.up * 4.4f; cands.Clear();
                var at = new Vector3[3]; for (int i = 0; i < 3; i++) at[i] = mid + r * ((i - 1) * 3.2f) + Vector3.up * (i == 1 ? 0.9f : 0f);
                foreach (float bk in new[] { 2.5f, 4f, 1f }) foreach (float sd in new[] { 1.6f, -1.6f, 2.8f, -2.8f }) foreach (float up in new[] { 1.5f, 2.1f })
                {
                    var c = c0 - dir * bk + r * sd + Vector3.up * up; if (RideProbe.Overlap(c, 0.3f, null, null, false)) continue;
                    bool ok = true; foreach (var p in at) if (!ChapterCamera.ClearLine(c, p) || !ChapterCamera.ClearLine(c, Vector3.Lerp(p, c0 + Vector3.up * 1.4f, 0.4f) + r * 0.2f)) ok = false;
                    foreach (var who in new[] { Seven.transform, Worker != null ? Worker.transform : null }) if (who != null) { var ab = Flat(mid - c); float k = Mathf.Clamp01(Vector3.Dot(Flat(who.position - c), ab) / ab.sqrMagnitude); if (k > 0f && (Flat(who.position - c) - ab * k).magnitude < 0.8f && Flat(who.position - c).magnitude < 4f) ok = false; }
                    if (ok) cands.Add(c);
                }
                if (cands.Count == 0) continue;
                for (int i = 0; i < ss.Count && i < 3; i++) ss[i].transform.SetPositionAndRotation(at[i], Quaternion.LookRotation(-dir));
                look = mid + Vector3.down * 1.1f; ViewPick.Pick(cam, cands, look, 46f, out best, out _); found = true; break;
            }
            if (!found) { Log("SENTRIES (QF75 4): no clear framing of all three - the shot toward them"); return; }
            Shoot(best, look, 46f, 0.01f);
        }
        IEnumerator SentryFrame(System.Func<Vector3?> at)
        {
            if (DemoBoot.CaptureDir == null) yield break; yield return Wait(1.3f);
            if (at().HasValue) ImageGate.ExpectPoint(at().Value, "Viper's sentries at the worker's control", 0f, "qf75_04b");
            yield return Shot("qf75_04b_his_sentries_in_view");
        }
        IEnumerator SentryFrameInPlay(System.Func<Vector3?> at)
        {
            if (DemoBoot.CaptureDir == null) yield break; yield return Wait(1.5f);
            if (at().HasValue) ImageGate.ExpectPoint(at().Value, "the sentries, in her view as control comes back", 0f, "qf75_04c");
            yield return Shot("qf75_04c_the_sentries_in_play");
        }

        /// <summary>Check runs: from outside, at the bars (walking, running, jumping) and along the walls, then back where she was.</summary>
        IEnumerator CellTest()
        {
            if (DemoBoot.CaptureDir == null || PlaythroughRecorder.On || !CellShut || Riding) yield break;
            CellTestActive = true; var s = Seven; bool sd = s.ScriptDriven; var p0 = P7; var r0 = s.transform.rotation; s.ScriptDriven = true;
            float z = L.GateCell.z; int bad = 0; string worst = "";
            IEnumerator Push(string how, Vector3 from, Vector3 dir, bool run, bool jump, float secs)
            {
                s.Place(Ground.ClampToArena(from), dir); Cam.SnapBehind(); yield return null;
                for (float t = 0f; t < secs; t += Time.deltaTime)
                {
                    s.ScriptMove = dir; s.ScriptRun = run; if (jump && s.Current == ChapterSeven.Mode.Free && Mathf.Repeat(t, 0.9f) < Time.deltaTime) s.ScriptJump = true;
                    foreach (var b in Ground.Boxes) if (b.Has(P7, -0.02f)) { bad++; worst = $"{how}: in {b.Name}"; }
                    yield return null;
                }
                s.ScriptMove = Vector3.zero; s.ScriptRun = false; s.ScriptJump = false;
            }
            yield return Push("walking at the bars", new Vector3(L.GateX - 3f, 0f, z), Vector3.right, false, false, 1.9f);
            yield return Push("running at the bars", new Vector3(L.GateX - 4f, 0f, z - 1.2f), Vector3.right, true, false, 1.6f);
            yield return Wait(0.4f);
            float stop = P7.x;
            if (Shots)
            {
                var a = P7 + new Vector3(-2.6f, 1.5f, -2.4f); var look = P7 + new Vector3(0.5f, 1.15f, 0.25f);
                ImageGate.ExpectSide("qf75_02_stopped_at_the_bars", s.transform, "7 stopped against the bars of Viper's cell");
                yield return Cap.ShotFrom("qf75_02_stopped_at_the_bars", a, look, 48f);
            }
            yield return Push("jumping at the bars", new Vector3(L.GateX - 3.5f, 0f, z + 1.2f), Vector3.right, true, true, 2.2f);
            yield return Push("at the south wall", new Vector3(18.6f, 0f, L.GateZ0 - 2.6f), Vector3.forward, true, false, 1.2f);
            yield return Push("at the north wall", new Vector3(18.6f, 0f, L.GateZ1 + 2.6f), Vector3.back, true, false, 1.2f);
            // the dodge and a fight step go through the same clamp: a dash's worth of steps straight at it from every side
            int n = 0, through = 0;
            for (int i = 0; i < 24; i++)
            {
                var d = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward; var c = new Vector3((CellBay.X0 + CellBay.X1) * 0.5f, 0f, z); var q = c - d * 6f; n++;
                for (int k = 0; k < 60; k++) { q = Ground.ClampToArena(q + d * 0.15f); if (CellBay.Has(q, -0.02f)) { through++; break; } }
            }
            s.Place(p0, r0 * Vector3.forward); s.ScriptDriven = sd; Cam.SnapBehind(); CellTestActive = false;
            Log($"CELL SOLID (QF75 2) the test player at the cell: walking, running and jumping at the bars, running at both walls - inside in {bad} frames {worst}; stopped {CellWestX - stop:0.00} m short of the bars; {n} dashes from all round, through {through} - {(bad == 0 && through == 0 ? "PASS" : "FAIL")}");
        }
    }
}
