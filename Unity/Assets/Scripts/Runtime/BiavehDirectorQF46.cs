using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using L = Seven.BiavehLayout;
using K = Seven.BiavehLock;

namespace Seven
{
    /// <summary>
    /// QF46 - the mothership:
    ///  (3) what Panther's sensor map shows here (<see cref="MapFeed"/>): no signal until Nela links the ship (BIA_04_N1), then the
    ///      whole district: roads, rooms, the suspended bridge as it really hangs, the shell's contours, the three relays, the
    ///      barriers, the archive, 7, and Ratwing with his trail (<see cref="RatOnSensors"/>);
    ///  (4) each relay's pay-off on screen, and the three districts closing the compartment together (<see cref="NetworkCloses"/>);
    ///  (5) Ratwing's exit from his hang (<see cref="SwoopPath"/>);
    ///  (7) the climb in the airlock (<see cref="AirlockClimb"/>).
    /// </summary>
    public partial class BiavehDirector
    {
        [Header("QF46")]
        public Transform PartitionC; public MemoryEcho EchoRelay3; public Renderer[] NetLines, NetMarks, ConduitLine; public GameObject CableWhole, CableCut;

        /// <summary>End of a check run (QF45Watch.Report): the mothership's QF46 checks and the paw on the sensor map's glass.</summary>
        public static void ReportQF46()
        {
            if (AboardCutPaw.Any) QF45Watch.Log(AboardCutPaw.Summary());
            if (RatwingRig.HangAny) QF45Watch.Log(RatwingRig.HangSummary());
            if (_lockRuns.Count > 0) QF45Watch.Log($"AIRLOCK CLIMB (QF46 7) SUMMARY: {_lockRuns.Count} climb(s), not finished {_lockFails} (must be 0), palms more than 3 cm off the coupling {_palmBad} (must be 0; worst {_palmWorst * 100f:0.0} cm), runs where the player's camera failed (her head and chest hidden in over 2 % of the frames, under half of her in view in over 10 %, an unplanned cut, or more than 3 planned ones) {_camBad} (must be 0): {string.Join("; ", _lockRuns)}");
        }
        static readonly List<string> _lockRuns = new List<string>(); static int _lockFails, _palmBad, _camBad; static float _palmWorst;

        // ============================================================================== (3) the sensor map
        void SetupQF46()
        {
            foreach (var z in K.MakeZones()) { Ground.Zones.RemoveAll(q => q.Name == z.Name); Ground.Zones.Insert(0, z); }
            K.UseTraversal();
            (gameObject.GetComponent<BiavehLockDriver>() ?? gameObject.AddComponent<BiavehLockDriver>()).Director = this;
            if (AboardCut.I != null) { AboardCut.I.MapFeed = MapFeed; AboardCut.I.RatTrack = () => RatLinked ? RatOnSensors() : (Vector3?)null; }
        }
        bool Linked => _ratLinked || BiavehState.SceneDone("BIA_04");
        bool RatLinked => Linked && (BiavehState.SceneDone("BIA_05") || _ratSeen);
        bool _ratSeen;

        SensorMap.Feed MapFeed() => !Linked ? new SensorMap.Feed { Header = "SENSORS — NO LINK", Linked = false } : new SensorMap.Feed
        {
            Header = "INNER SENSORS — LINKED", Fit = new Rect(-26f, -58f, 314f, 248f), Shell = true,       // the whole district, filling the display inside the shell
            Area = new Rect(-40f, -60f, 340f, 260f), Step = 1.5f, Surface = (x, z) => 0f, Levels = new float[0],
            Points = MapPoints, Bars = MapBars, Lines = MapBridge,
        };
        readonly List<SensorMap.Point> _mp = new List<SensorMap.Point>(); readonly List<SensorMap.Bar> _mb = new List<SensorMap.Bar>(); readonly List<Vector3> _ml = new List<Vector3>();
        bool RelayLit(int i) => Dev(i == 0 ? Relay1Lamp : i == 1 ? Relay2Lamp : Relay3Lamp)?.Restored ?? BiavehState.StepDone("relay" + (i + 1));
        List<SensorMap.Point> MapPoints()
        {
            _mp.Clear();
            var at = new[] { L.CabinetAt, L.Relay2At, L.Relay3At };
            for (int i = 0; i < 3; i++) _mp.Add(new SensorMap.Point { At = at[i], Lit = RelayLit(i), Label = "RELAY " + (i + 1), LabelAt = new[] { new Vector2(-205f, -62f), new Vector2(-215f, 78f), new Vector2(-235f, 6f) }[i] });
            _mp.Add(new SensorMap.Point { At = L.TempleDoor + new Vector3(0f, 0f, 20f), Ring = true, Lit = RelaysDone == 3, Label = "ARCHIVE", LabelAt = new Vector2(70f, 6f) });
            return _mp;
        }
        static bool Shut(Transform t, System.Func<Transform, Vector3> home) => t != null && Mathf.Abs(t.localPosition.y - home(t).y) < 1f;
        List<SensorMap.Bar> MapBars()
        {
            _mb.Clear();
            void Bar(Vector3 c, Vector3 half, Transform t) => _mb.Add(new SensorMap.Bar { A = c - half, B = c + half, Closed = Shut(t, Home) });
            Bar(L.PartitionA, Vector3.right * 15f, PartitionA); Bar(L.UpperOpening, Vector3.right * 5f, UpperShutter); Bar(L.PartitionC, Vector3.forward * 15f, PartitionC);
            if (ChamberPartitions != null && ChamberPartitions.Length > 1 && BiavehState.Checkpoint >= L.CpFight) { Bar(L.Partitions[0], Vector3.right * 23f, ChamberPartitions[0]); Bar(L.Partitions[1], Vector3.forward * 22f, ChamberPartitions[1]); }
            if (BiavehState.Checkpoint >= L.CpFight) { Bar(L.OuterBarrier, Vector3.forward * 5f, OuterBarrier); Bar(L.InnerBarrier, Vector3.forward * 5f, InnerBarrier); }
            return _mb;
        }
        List<Vector3> MapBridge()
        {
            _ml.Clear();
            if (BridgeSegments != null)
                foreach (var s in BridgeSegments)
                    if (s != null)
                    {
                        Vector3 P(float x, float z) => s.TransformPoint(new Vector3(x, 0f, z));
                        var c = new[] { P(-6.6f, -2.6f), P(6.6f, -2.6f), P(6.6f, 2.6f), P(-6.6f, 2.6f) };
                        for (int i = 0; i < 4; i++) { _ml.Add(c[i]); _ml.Add(c[(i + 1) % 4]); }
                    }
            return _ml;
        }
        // where he prowls while he is out of her sight: every relay she restores closes ways, so the loop gets smaller
        static readonly Vector3[][] Prowl =
        {
            new[] { new Vector3(168f, 0f, -34f), new Vector3(205f, 0f, -40f), new Vector3(250f, 0f, -22f), new Vector3(292f, 0f, 24f), new Vector3(288f, 0f, 108f), new Vector3(230f, 0f, 146f), new Vector3(175f, 0f, 128f), new Vector3(122f, 0f, 92f), new Vector3(112f, 0f, 8f) },
            new[] { new Vector3(205f, 0f, -24f), new Vector3(250f, 0f, -22f), new Vector3(292f, 0f, 24f), new Vector3(288f, 0f, 108f), new Vector3(230f, 0f, 146f), new Vector3(222f, 0f, 96f), new Vector3(232f, 0f, 30f) },
            new[] { new Vector3(230f, 0f, 140f), new Vector3(200f, 0f, 100f), new Vector3(150f, 0f, 92f), new Vector3(140f, 0f, 140f), new Vector3(175f, 0f, 132f) },
            new[] { new Vector3(171f, 0f, 140f), new Vector3(179f, 0f, 141f), new Vector3(178f, 0f, 134f) },
        };
        Vector3 _prowlAt; float _prowlS; int _prowlStage = -1; float _prowlT;
        /// <summary>Where the ship's inner sensors have him now: his real place while he is in the level, else along the ways still
        /// open to him (13 m/s). It never jumps: from where he was last seen he flies to the loop first.</summary>
        Vector3? RatOnSensors()
        {
            if (Ratwing != null && Ratwing.gameObject.activeInHierarchy) { _prowlAt = Ratwing.position; _prowlStage = -1; _prowlT = Time.time; return _prowlAt; }
            float dt = Mathf.Clamp(Time.time - _prowlT, 0f, 0.2f); _prowlT = Time.time;
            int st = Mathf.Clamp(RelaysDone, 0, 3); var loop = Prowl[st]; float len = 0f; for (int i = 0; i < loop.Length; i++) len += (loop[(i + 1) % loop.Length] - loop[i]).magnitude;
            Vector3 At(float s) { s = Mathf.Repeat(s, len); for (int i = 0; i < loop.Length; i++) { var a = loop[i]; var b = loop[(i + 1) % loop.Length]; float l = (b - a).magnitude; if (s <= l) return Vector3.Lerp(a, b, s / l); s -= l; } return loop[0]; }
            if (_prowlStage != st) { if (_prowlStage < 0 && _prowlAt == Vector3.zero) _prowlAt = loop[0]; _prowlStage = st; float best = 1e9f; for (float s = 0f; s < len; s += 4f) { float d = (At(s) - _prowlAt).sqrMagnitude; if (d < best) { best = d; _prowlS = s; } } }
            var to = At(_prowlS); if ((to - _prowlAt).magnitude < 6f) _prowlS += 13f * dt;
            _prowlAt = Vector3.MoveTowards(_prowlAt, At(_prowlS), 16f * dt);
            return _prowlAt;
        }

        // ============================================================================== (4) the relays' pay-offs
        string RelayGoal(string where) => $"Restore the relays so the districts can trap Ratwing ({RelaysDone}/3)\n{where}";
        /// <summary>A district comes back: its lights return one after another, outward from its relay.</summary>
        IEnumerator DistrictBack(Renderer[] lights, Vector3 from, float secs = 1.5f)
        {
            if (lights == null || lights.Length == 0) yield break;
            var order = new List<Renderer>(); foreach (var r in lights) if (r != null) order.Add(r);
            order.Sort((a, b) => (a.bounds.center - from).sqrMagnitude.CompareTo((b.bounds.center - from).sqrMagnitude));
            foreach (var r in order) { Glow(r, 2.6f); AudioKit.Play("console_select", r.bounds.center, 0.25f, 0.1f, AudioKit.Bus.Sfx, 60f); yield return Wait(secs / order.Count); Glow(r, 1.3f); }
        }
        /// <summary>The links between the districts on the chamber's floor and the three marks at the compartment: lit for every
        /// relay that is restored.</summary>
        void Network(float k = 0.45f)
        {
            if (NetLines == null || NetMarks == null || NetMarks.Length < 3) return;
            int per = NetLines.Length / 3;
            for (int i = 0; i < 3; i++) { bool on = BiavehState.StepDone("relay" + (i + 1)); Glow(NetMarks[i], on ? 1.1f : 0.08f); for (int s = 0; s < per; s++) Glow(NetLines[i * per + s], on ? k : 0.05f); }
        }
        /// <summary>BIA_09: the compartment closes BECAUSE the three districts act together: the light runs in from each of them to
        /// the barrier, its three marks flash one by one as it arrives, then the barrier falls.</summary>
        IEnumerator NetworkCloses()
        {
            if (NetLines == null || NetLines.Length < 3 || NetMarks == null || NetMarks.Length < 3) yield break;
            int per = NetLines.Length / 3;
            AudioKit.Play("bia_route_share", L.BarrierControl, 0.9f, 0f, AudioKit.Bus.Sfx, 60f);
            for (int i = 0; i < 3; i++)
            {
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.22f)
                {
                    for (int s = 0; s < per; s++) { float d = t * (per + 2) - s; Glow(NetLines[i * per + s], d < 0f ? 0.45f : d < 3f ? 3f - d * 0.6f : 1.2f); }
                    yield return null;
                }
                for (int s = 0; s < per; s++) Glow(NetLines[i * per + s], 1.2f);
                Glow(NetMarks[i], 2.8f); AudioKit.Play("console_select", NetMarks[i].bounds.center, 0.7f, 0f, AudioKit.Bus.Sfx, 40f);
            }
            Log("BIA_09 (QF46 4): the light ran in from all three districts, the three marks lit - the barriers close together");
        }

        /// <summary>A camera that really shows a big panel: in front of its face, inside <paramref name="room"/> if given, with the most of
        /// five points of the panel (its middle and its corners) in open view; of those the nearest to the wanted distance.</summary>
        bool FaceView(Vector3 c, Vector3 n, float halfW, float halfH, float want, System.Func<Vector3, bool> room, out Vector3 cam, out int seen)
        {
            var side = Vector3.Cross(Vector3.up, n).normalized; cam = c + n * want; seen = -1; float best = 1e9f;
            foreach (var sg in room == null ? new[] { 1f, -1f } : new[] { 1f, -1f })
                foreach (var d in new[] { want, want * 0.75f, want * 1.3f, want * 1.7f })
                    foreach (var a in new[] { 25f, -25f, 45f, -45f, 8f, -8f, 60f, -60f })
                        foreach (var h in new[] { -0.35f, -0.8f, 0f, 0.4f })
                        {
                            var dir = Quaternion.AngleAxis(a, Vector3.up) * (n * sg); var p = c + dir * d + Vector3.up * h * Mathf.Min(d, 24f) * 0.6f;
                            p.y = Mathf.Max(p.y, Mathf.Max(0f, L.ShellRise(p.x, p.z)) + 1.6f);
                            if (room != null && !room(p) || RideProbe.Overlap(p, 0.4f, null, null, false)) continue;
                            int s = 0; foreach (var (x, y) in new[] { (0f, 0f), (-0.8f, -0.8f), (0.8f, -0.8f), (-0.8f, 0.8f), (0.8f, 0.8f) })
                            { var q = c + side * halfW * x + Vector3.up * halfH * y + n * sg * 1.2f; if (ChapterCamera.ClearLine(p, q) && ChapterCamera.ClearLine(q, p)) s++; }
                            float score = Mathf.Abs(d - want) * 0.2f + Mathf.Abs(a) * 0.03f + Mathf.Abs(h) * 2f;
                            if (s > seen || s == seen && score < best) { seen = s; best = score; cam = p; }
                        }
            return seen >= 3;
        }
        /// <summary>The shot of a panel: from the best clear place, wide enough for the panel and what is round it.</summary>
        void ShootFace(string what, Vector3 c, Vector3 n, float halfW, float halfH, float want, System.Func<Vector3, bool> room, string forShot)
        {
            bool ok = FaceView(c, n, halfW, halfH, want, room, out var cam, out int seen);
            float fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Max(halfH * 1.35f, halfW * 1.25f / 1.78f) / Mathf.Max(4f, (c - cam).magnitude)) * Mathf.Rad2Deg, 34f, 66f);
            Shoot(cam, c, fov, 0.01f);
            var to = (cam - c).normalized; ImageGate.ExpectPoint(c + to * 1.6f, what, 0f, forShot);
            Log($"VIEW (QF46) {what}: camera {cam}, {(c - cam).magnitude:0} m, {seen} of 5 points of it in open view{(ok ? "" : " (no better place)")}");
        }
        IEnumerator AirBack() { yield return RevealAir(false); yield return FogThin(0f, 1f); }
        Light _panelLight;
        /// <summary>A soft white light on a partition's face while a shot shows it.</summary>
        void PanelLight(Vector3 at, bool on)
        {
            if (!on) { if (_panelLight != null) _panelLight.enabled = false; return; }
            if (_panelLight == null) { _panelLight = new GameObject("PartitionLight").AddComponent<Light>(); _panelLight.type = LightType.Point; _panelLight.color = Color.white; _panelLight.range = 17f; _panelLight.intensity = 20f; _panelLight.shadows = LightShadows.None; }
            _panelLight.transform.position = at; _panelLight.enabled = true;
        }
        /// <summary>His stamina spent, he breaks off and climbs away toward the camera: a shot of its own, his face lit (before, the
        /// player's camera as the fight left it).</summary>
        IEnumerator HeFlees()
        {
            if (Ratwing == null || RRig == null) yield break;
            yield return Cutscene(true);
            var body = Ratwing.GetComponentInChildren<SkinnedMeshRenderer>(); var to = new Vector3(175f, 0f, 135f); var from = new Vector3(178.9f, 8.6f, 139.4f);
            Vector3 At() => body != null ? body.bounds.center : Ratwing.position + Vector3.up * (RRig.Height + 1.2f);
            Shoot(from, At(), 44f, 0.01f);
            var track = StartCoroutine(TrackRat(() => from, At, 44f)); StartCoroutine(FlyRat(to, 9f, 1.8f, RatwingRig.Mode.Fly));
            for (float t = 0f; t < 2.1f; t += Time.deltaTime) { RatKey(true, from, At()); yield return null; }
            ImageGate.Expect(Ratwing, "Ratwing fleeing", 0f, "b35_his_");
            yield return Shot("b35_his_stamina_spent_he_flees");
            StopCoroutine(track); RatKey(false);
        }
        /// <summary>Where the western city's lights are really seen from: of a few high places, the one with the most of them in open
        /// view (<paramref name="light"/> = a point in front of the one nearest the picture's middle).</summary>
        void CityView(out Vector3 cam, out Vector3 look, out Vector3 light, out int n)
        {
            look = new Vector3(-150f, 52f, 25f); cam = new Vector3(235f, 52f, 30f); light = look; n = -1;
            if (CityLights == null) return;
            foreach (var p in new[] { new Vector3(235f, 52f, 30f), new Vector3(225f, 64f, 22f), new Vector3(215f, 78f, 40f), new Vector3(120f, 44f, 60f), new Vector3(60f, 34f, 40f) })
            {
                if (RideProbe.Overlap(p, 0.5f, null, null, false)) continue;
                var f = (look - p).normalized; int seen = 0; float best = 1e9f; var at = look;
                foreach (var r in CityLights)
                {
                    if (r == null) continue;
                    var c = r.bounds.center; var q = c + (p - c).normalized * 5f; float a = Vector3.Angle(f, q - p);
                    if (a > 24f || !ChapterCamera.ClearLine(p, q) || !ChapterCamera.ClearLine(q, p)) continue;
                    seen++; if (a < best) { best = a; at = q; }
                }
                // (the first places frame the city between two dark structures: the nearer ones must show clearly more of it)
                if (seen > 0 && seen > n * 1.5f + 1f || seen > 0 && n <= 0) { n = seen; cam = p; light = at; }
            }
        }
        static bool InArena(Vector3 p) => p.x > 154f && p.x < 196f && p.z > 106f && p.z < 146f && p.y < 16f;

        // ============================================================================== (5) his exit
        /// <summary>He flies a smooth path (points: x / z on the ground, y = his height), turning and banking with it.</summary>
        IEnumerator SwoopPath(Vector3[] pts, float secs, System.Action<float> at = null)
        {
            if (Ratwing == null || RRig == null) yield break;
            var p = new List<Vector3> { new Vector3(Ratwing.position.x, RRig.Height, Ratwing.position.z) }; p.AddRange(pts);
            Vector3 Cr(int i, float u)
            {
                Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Count - 1)];
                return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u);
            }
            // at an even speed along the curve
            var pos = new List<Vector3>(); for (int i = 0; i + 1 < p.Count; i++) for (int k = 0; k < 16; k++) pos.Add(Cr(i, k / 16f)); pos.Add(p[p.Count - 1]);
            var len = new float[pos.Count]; for (int i = 1; i < pos.Count; i++) len[i] = len[i - 1] + (pos[i] - pos[i - 1]).magnitude;
            float total = len[pos.Count - 1]; int q = 1; var last = pos[0];
            RRig.Now = RatwingRig.Mode.Fly;
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs)
            {
                float s = Mathf.Lerp(t, t * t * (3f - 2f * t), 0.35f) * total; while (q < pos.Count - 1 && len[q] < s) q++;
                var now = Vector3.Lerp(pos[q - 1], pos[q], Mathf.InverseLerp(len[q - 1], len[q], s));
                Ratwing.position = new Vector3(now.x, 0f, now.z); RRig.Height = now.y;
                var d = Flat(now - last); if (d.sqrMagnitude > 1e-5f) Ratwing.rotation = Quaternion.Slerp(Ratwing.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-7f * Time.deltaTime));
                RRig.Pitch = Mathf.Clamp((last.y - now.y) / Mathf.Max(0.001f, Time.deltaTime) * 2.2f, -22f, 26f);
                last = now; at?.Invoke(t);
                yield return null;
            }
            RRig.Pitch = 0f;
        }
        /// <summary>The camera keeps him framed while he moves (its place can change on a cut).</summary>
        IEnumerator TrackRat(System.Func<Vector3> from, System.Func<Vector3> at, float fov)
        {
            while (true) { Cam.Shot(from(), at(), 0.18f, false, fov); yield return null; }
        }
        void Cable(bool cut) { if (CableWhole != null) CableWhole.SetActive(!cut); if (CableCut != null) CableCut.SetActive(cut); }

        // ============================================================================== (7) the airlock's climb
        bool _lockClimb, _lockDone; int _lockFalls, _lockFrames, _lockHidden, _lockPart, _lockCuts, _lockShots; float _lockT0;
        static Ground.Zone Zn(string n) => Ground.FindZone(n);
        bool OnHigh(string n) { var z = Zn(n); return z != null && z.Contains(P7.x, P7.z) && Mathf.Abs(z.Y0 - P7.y) < 0.35f; }
        bool OnFrame => OnHigh("LockFrame");
        bool OnLockFloor => Seven.Current == ChapterSeven.Mode.Free && P7.y < 0.5f;

        /// <summary>Before her update (<see cref="BiavehLockDriver"/>): the curved ledge is the wall's tangent where she is; the raised
        /// places are on only while she is up (the floor under the frame and the step has its own height), and while she stands up
        /// there the floor below is off - the edges hold her (she can't step off into a drop); hanging or falling it is on again.</summary>
        public void LockTick()
        {
            if (Seven == null || !Seven.gameObject.activeInHierarchy) return;
            var c = K.Curve; c.At(Seven.HangLedge == c ? Seven.HangU : c.UOf(P7), true);
            bool inLock = Flat(P7 - K.C).magnitude < 9f && !Riding;
            // "climb down" belongs to the first landing; on the second one the button she needs is the jump
            K.Down1.Radius = P7.x > K.C.x ? 0.85f : -1f;
            bool up = inLock && P7.y > 2.2f;
            var m = Seven.Current;
            bool stands = up && m != ChapterSeven.Mode.Air && m != ChapterSeven.Mode.Hang && m != ChapterSeven.Mode.Climb;
            LockLevel(up, stands);
        }
        void LockLevel(bool up, bool stands)
        {
            foreach (var n in K.HighNames) { var z = Zn(n); if (z != null) z.Enabled = up; }
            foreach (var n in K.FloorNames) { var z = Zn(n); if (z != null) z.Enabled = !stands; }
        }
        void LockPlace(Vector3 at, Vector3 face) { bool up = at.y > 2f; LockLevel(up, up); Seven.Place(at, face); }
        static readonly Vector3 LockFloorSpot = new Vector3(191.6f, 0f, 65.4f);
        bool _lockFalling;
        IEnumerator LockFall()
        {
            if (_lockFalling) yield break; _lockFalling = true;
            _lockFalls++; Log($"AIRLOCK CLIMB (QF46 7): she missed the floor ({P7}) - back on it, unhurt ({_lockFalls}x)");
            yield return UI.Fade(1f, 0.2f, 1f);
            LockPlace(LockFloorSpot, Vector3.forward); _rigOn = _rigOut = false; _cutSkip = 3; Cam.SnapBehind();
            yield return UI.Fade(0f, 0.4f, 1f);
            _lockFalling = false;
        }

        /// <summary>The coupling (0 = knocked loose, 1 = home) and the light along the conduit to the inner door.</summary>
        void CouplingAt(float k) { if (LockCoupling == null) return; K.CouplingPose(k, out var at, out var rot); LockCoupling.SetPositionAndRotation(at, rot); }
        Renderer CouplingGlow { get { var t = LockCoupling != null ? LockCoupling.Find("LockCoupling_Glow") : null; return t != null ? t.GetComponent<Renderer>() : null; } }
        void LockPower(bool on)
        {
            CouplingAt(on ? 1f : 0f); Glow(CouplingGlow, on ? 1.2f : 0.5f); Glow(PanelBLamp, on ? 1.4f : 0.1f);
            if (ConduitLine != null) foreach (var r in ConduitLine) Glow(r, on ? 0.9f : 0.04f);
        }
        IEnumerator CouplingFlicker()
        {
            while (!_lockDone && LockCoupling != null)
            {
                Glow(CouplingGlow, 1.1f + 0.7f * Mathf.Sin(Time.time * 4f) + 0.5f * Mathf.PerlinNoise(Time.time * 9f, 0f));
                if (Random.value < Time.deltaTime * 0.5f && Vector3.Distance(Cam.transform.position, LockCoupling.position) < 25f) { Sparks(K.Socket, 7); AudioKit.Play("spark", K.Socket, 0.3f, 0.1f, AudioKit.Bus.Sfx, 14f); }
                yield return null;
            }
        }

        /// <summary>BIA_08, inside the airlock: the outer door seals behind her, the inner one has no power - its coupling hangs loose
        /// at the top of the chamber. She climbs to it, pushes it home by hand, and the inner door opens below.</summary>
        IEnumerator Airlock()
        {
            yield return Cutscene(true);
            if (P7.x > 194.6f || P7.x < 187.4f) Seven.Place(new Vector3(191.6f, 0f, 66f), Vector3.left);
            Seven.Lock(true);
            Shoot(new Vector3(188.2f, 2.3f, 64.6f), new Vector3(195.6f, 1.7f, 66.2f), 54f, 0.01f);
            yield return Wait(0.3f);
            SetZone("LockDoorA", false); yield return DoorMove(LockDoorA, false, 1.2f);
            Glow(PanelALamp, 0.2f);
            yield return Shot("q46_7_01_the_outer_door_seals_behind_her");
            if (BiavehState.StepDone("lockcoupling"))
            {
                // (Continue after the coupling was already home: the lock cycles by itself)
                LockPower(true); Shoot(new Vector3(193.6f, 1.8f, 64.4f), L.LockInner + Vector3.up * 2f, 54f, 0.01f);
                yield return Wait(0.5f); yield return DoorMove(LockDoorB, true); SetZone("LockDoorB", true);
                Log("AIRLOCK (QF46 7): the coupling was already home (saved) - the inner door opens");
                yield return Cutscene(false); yield break;
            }
            LockPower(false); _lockDone = false; StartCoroutine(CouplingFlicker());
            // the dark lamp at the inner door, then her look up: the conduit, all the way to its loose coupling
            Seven.transform.rotation = Quaternion.LookRotation(Flat(K.Socket - P7));
            Shoot(L.LockPanelB + new Vector3(2.4f, 1.9f, 1.6f), L.LockPanelB + new Vector3(-0.2f, 1.3f, 0.5f), 46f, 0.01f);
            yield return Wait(0.9f);
            // (from the east side of the apse the line to the coupling passes north of the hanging frame; from the south the frame hid it)
            var eye = K.C + new Vector3(2.55f, 1.15f, 2.74f);
            Shoot(eye, P7 + Vector3.up * 1.5f, 52f, 0.01f);
            yield return Wait(0.35f);
            Cam.Shot(eye, K.Socket + new Vector3(0.1f, -0.15f, -0.35f), 1.2f, false, 40f);
            for (float t = 0f; t < 2.2f && (t < 1.3f || !Cam.Settled); t += Time.deltaTime) yield return null;
            yield return Wait(0.5f);
            ImageGate.ExpectPoint(LockCoupling != null ? LockCoupling.position : K.Socket, "the loose coupling high up", 0f, "q46_7_02");
            LineTarget.Check("BIA_08_N3", "the loose coupling high up on the wall", LockCoupling != null ? LockCoupling : (Transform)null, true);
            StartCoroutine(ShotSoonB("q46_7_02_the_loose_coupling_all_the_way_up", 0.1f));
            yield return DialogueFraming.Over("the loose coupling high up on the wall (QF46 7)", SayIds("BIA_08_N3"));   // No power. The coupling's knocked loose... all the way up there.
            yield return ReachSwallowed();                      // QF69 12: her telekinesis dies in the shielding - the reason she climbs
            yield return Cutscene(false);
            yield return AirlockClimb();
        }
        IEnumerator ShotSoonB(string n, float s) { yield return Wait(s); yield return Shot(n); }

        /// <summary>QF69 (12): she raises her hand toward the coupling, her glow flickers and dies in the shielding (BIA_08_N3b) -
        /// telekinesis needs a clear reach, so the climb has its reason on screen.</summary>
        IEnumerator ReachSwallowed()
        {
            Vector3 at = LockCoupling != null ? LockCoupling.position : P7 + Vector3.up * 6f;
            float e0 = Seven.EnergyPoint;
            Seven.Gesture(at); Seven.SetEnergyPoint(1.7f, 0.3f);
            yield return Wait(0.45f);
            foreach (var lv in new[] { 0.5f, 1.4f, 0.3f, 0.9f, 0.1f }) { Seven.SetEnergyPoint(lv, 0.06f); yield return Wait(0.12f); }
            Log("TK SHIELDED (QF69 12): her reach dies in the airlock's shielding - she climbs to the coupling");
            yield return DialogueFraming.Over("7 lowering her hand, the glow gone (QF69 12)", SayIds("BIA_08_N3b"));   // And the shielding swallows my reach too. By hand, then.
            Seven.SetEnergyPoint(e0, 0.8f);
        }

        IEnumerator AirlockClimb()
        {
            _lockT0 = Time.time; _lockClimb = true; _lockFrames = _lockHidden = _lockPart = _lockCuts = _lockPlanned = _lockShots = 0; _lockFalls = 0;
            Seven.FellOff = at => StartCoroutine(LockFall());
            Objective("Climb to the loose coupling and push it home");
            LockViews();
            // on the floor the follow camera, turned toward the brackets; once she leaves the floor the climb's own camera
            Cam.AutoBehind = false; var tb = Flat(K.Climb.Base - P7); if (tb.sqrMagnitude > 0.1f) { Cam.Yaw = Quaternion.LookRotation(tb).eulerAngles.y; Cam.Pitch = Cam.DefaultPitch; Cam.SnapTo(); }
            Cam.Rig = LockRig; StartCoroutine(LockWatch());
            bool bot = Auto || DemoBoot.PlayerSim;
            if (bot) StartCoroutine(LockBot(DemoBoot.PlayerSim, true));
            ShowGuide(K.P(K.Brackets, K.R - 0.45f, 1.3f));
            yield return Until(() => OnHigh("LockLanding1") || Seven.HangLedge == K.Curve || OnHigh("LockLanding2") || OnFrame, "airlock climb: up the conduit brackets", 120f,
                "The lit brackets on the round wall: climb them (A)", K.Climb.Base, () => LockPlace(K.P(K.Brackets, K.R + 0.7f, K.Y1), -K.Out(K.Brackets)));
            yield return Shot("q46_7_04_on_the_first_landing");
            ShowGuide(K.P(K.Brackets, K.R + 0.1f, K.Y1 + 0.5f));
            yield return Until(() => Seven.HangLedge == K.Curve || OnHigh("LockLanding2") || OnFrame, "airlock climb: down onto the ledge", 90f,
                "At the landing's edge climb down (B) into a hang on the lit ledge", K.Down1.Spot, () => LockPlace(K.P(158f, K.R + 0.7f, K.Y1), -K.Out(158f)));
            if (!OnHigh("LockLanding2") && !OnFrame) ShowGuide(K.P(156f, K.R - 0.2f, K.Y1 + 0.4f));
            yield return Until(() => OnHigh("LockLanding2") && Seven.Current == ChapterSeven.Mode.Free || OnFrame, "airlock climb: round the wall along the ledge", 120f,
                "Shimmy along the lit ledge round the wall, and climb up at its far end (A)", K.P(156f, K.R, K.Y1), () => LockPlace(K.P(158f, K.R + 0.7f, K.Y1), -K.Out(158f)));
            if (!OnFrame) { yield return Shot("q46_7_06_on_the_second_landing"); ShowGuide(K.C + new Vector3(K.FX0 + 0.1f, K.Y2 + 0.4f, 1.5f)); }
            yield return Until(() => OnFrame && Seven.Current == ChapterSeven.Mode.Free, "airlock climb: the jump to the hanging frame", 120f,
                "Jump across to the hanging frame's lit edge (A), then climb up onto it (A)", K.Grab.From, () => LockPlace(K.CouplingView, Vector3.forward));
            yield return Shot("q46_7_08_up_on_the_frame_beside_the_coupling");
            while (ClimbSection.BotActive) yield return null;
            float up = Time.time - _lockT0;
            yield return Interact(K.CouplingView, "Push the coupling home", "push the coupling home", "The loose coupling beside the hanging frame", new[] { K.CouplingView }, null, 1.1f);
            yield return PushCoupling();
            // down again: the frame's south edge, the step, the floor
            Objective("Climb down and go through the inner door");
            if (bot) StartCoroutine(LockBot(DemoBoot.PlayerSim, false));
            ShowGuide(K.DownFrame.Spot + new Vector3(0f, 0.4f, -0.4f));
            yield return Until(() => P7.y < K.Y2 - 0.6f, "airlock climb: down off the frame", 90f,
                "At the frame's lit south edge climb down (B) into a hang and let go onto the step", K.DownFrame.Spot, () => LockPlace(K.DownStep.Spot, Vector3.back));
            if (P7.y > 1f) ShowGuide(K.DownStep.Spot + new Vector3(0f, 0.4f, -0.4f));
            yield return Until(() => OnLockFloor, "airlock climb: down to the floor", 90f,
                "From the step's edge climb down (B) again and let go", K.DownStep.Spot, () => LockPlace(LockFloorSpot, Vector3.left));
            HideGuide(); while (ClimbSection.BotActive) yield return null;
            for (float t = 0f; _rigOn && t < 3f; t += Time.deltaTime) yield return null;             // the climb's camera has handed over
            _lockClimb = false; Seven.FellOff = null; Cam.AutoBehind = Auto; if (!_rigOn) Cam.Rig = null; if (!_cut) SetPrompt(null);
            yield return Shot("q46_7_12_down_again_the_inner_door_open");
            string r = $"up in {up:0} s, down and done in {Time.time - _lockT0:0} s, floor resets {_lockFalls}, 7 hidden from the player's camera {_lockHidden} of {_lockFrames} frames";
            r += $", under half of her in view in {_lockPart}; camera cuts while she had control: unplanned {_lockCuts} (must be 0), planned {_lockPlanned} (at most 3)";
            bool camOk = _lockHidden <= _lockFrames * 0.02f && _lockPart <= _lockFrames * 0.10f && _lockCuts == 0 && _lockPlanned <= 3; if (!camOk) _camBad++; r += camOk ? " - camera PASS" : " - camera FAIL (hidden over 2 %, under half of her in view over 10 %, an unplanned cut, or more than 3 planned ones)";
            _lockRuns.Add(r); Log("AIRLOCK CLIMB (QF46 7): " + r);
        }
        /// <summary>The camera of the climb: one camera from the moment she leaves the floor until she is back on it (the follow
        /// camera's own pull-in, swings and cuts fought with the angles picked for it: 18 cuts in 47 s). Its places are fixed by where
        /// she is (<see cref="BiavehLock.View"/>, checked against the chamber: AIRLOCK VIEWS), every move is eased, and there is one
        /// planned cut, from the ledge to landing 2. The right stick turns the view a little - it never moves the camera. Back on
        /// the floor it closes in to the follow camera's distance and hands over.</summary>
        bool _rigOn, _rigOut, _rigSouth; int _rigFrame = -9, _lockPlanned, _cutSkip; float _rigT, _rigD; string _cutWhy;
        Vector3 _rigH, _rigHV, _rigPV, _rigLook, _rigLV, _rigDir, _rigRaw; Vector2 _rigTurn, _rigMouse;
        Vector3 HerAt() { var b = Seven.Bone(HumanBodyBones.Hips); var h = b != null ? b.position - Vector3.up * 0.95f : P7; if (Seven.Current == ChapterSeven.Mode.Hang) h.y = P7.y + 0.15f; return h; }      // (hanging, her legs are drawn up: her hips say nothing about her height)
        Vector3 RigLookAt(Vector3 h)
        {
            var c = h + Vector3.up * 1.25f;
            return NextMarker.HasValue ? c + Vector3.ClampMagnitude(NextMarker.Value - c, 1.5f) * 0.35f : c;      // (a little toward the next hold)
        }
        bool LockRig(float dt)
        {
            bool fresh = Time.frameCount > _rigFrame + 1; _rigFrame = Time.frameCount;                // back from a shot: that was the cut
            if (Seven == null || !Seven.gameObject.activeInHierarchy) { _rigOn = false; return false; }
            var m = Seven.Current; bool wall = m == ChapterSeven.Mode.Hang || m == ChapterSeven.Mode.Climb;
            bool floor = P7.y < 0.3f && !wall && m != ChapterSeven.Mode.Air;
            var cam = Cam.transform; var h = HerAt();
            void Snap(string why)
            {
                _rigSouth = K.ViewSouth(h, _rigSouth); _rigH = h; _rigLook = RigLookAt(h); _rigHV = _rigPV = _rigLV = Vector3.zero;
                cam.position = K.View(h, _rigSouth); cam.rotation = Quaternion.LookRotation(_rigLook - cam.position);
                if (why != null) { _lockPlanned++; _cutWhy = why; }
            }
            if (!_rigOn)
            {
                if (!_lockClimb || floor || !(wall || P7.y > 2f)) return false;
                _rigOn = true; _rigOut = false; _rigSouth = K.ViewSouth(h, false); _rigRaw = h; _rigTurn = _rigMouse = Vector2.zero;
                var to = K.View(h, _rigSouth); var way = to - cam.position; float wl = way.magnitude;
                bool open = wl < 0.05f || K.CameraRoom(cam.position, 0.02f) && K.CameraRoom(cam.position + way * 0.5f, 0.1f) && !CameraOccluders.AnySphere(cam.position, 0.15f, way / wl, wl, ChapterCamera.CamMaskPublic, out _);
                if (fresh) Snap(null);
                else if (!open) Snap("planned: to the climb's camera (something in the way of a move)");
                else { _rigH = h; _rigLook = cam.position + cam.forward * Vector3.Distance(cam.position, h + Vector3.up * 1.25f); _rigHV = _rigPV = _rigLV = Vector3.zero; }
                return true;
            }
            if (fresh)
            {
                if (floor) { _rigOn = false; return false; }
                _rigOut = false; _rigRaw = h; _rigSouth = K.ViewSouth(h, false); Snap(null); return true;
            }
            if (dt < 1e-5f) return true;
            if (floor)
            {
                // down again: in to the follow camera's distance, then it takes over from exactly there
                var f = P7 + Vector3.up * Cam.LookHeight;
                if (!_rigOut) { _rigOut = true; _rigT = 0f; _rigD = Vector3.Distance(cam.position, f); _rigDir = (cam.position - f) / Mathf.Max(0.01f, _rigD); }
                _rigT += dt; _rigD = Mathf.MoveTowards(_rigD, Cam.Distance, 4f * dt); float d = _rigD;
                if (CameraOccluders.AnySphere(f, 0.2f, _rigDir, d, ChapterCamera.CamMaskPublic, out float hd)) d = Mathf.Max(0.5f, hd - 0.05f);
                cam.position = f + _rigDir * d; var want = Quaternion.LookRotation(-_rigDir);
                cam.rotation = Quaternion.RotateTowards(cam.rotation, want, 90f * dt);
                if (Mathf.Abs(_rigD - Cam.Distance) < 0.02f && Quaternion.Angle(cam.rotation, want) < 0.5f || _rigT > 2.5f)
                {
                    _rigOn = _rigOut = false;
                    float pitch = Mathf.Asin(Mathf.Clamp(_rigDir.y, -1f, 1f)) * Mathf.Rad2Deg;
                    Cam.Follow(); Cam.Pitch = Mathf.Clamp(pitch, Cam.MinPitch, Cam.MaxPitch);
                    if (!_lockClimb) Cam.Rig = null;
                }
                return true;
            }
            _rigOut = false;
            // her track changes (the one planned cut), or she was put somewhere else
            if (K.ViewSouth(h, _rigSouth) != _rigSouth) { Snap("planned: " + (_rigSouth ? "back to the wall" : "from the ledge to landing 2")); _rigRaw = h; return true; }
            if ((h - _rigRaw).magnitude > 2.5f) { Snap("planned: she was put somewhere else"); _rigRaw = h; return true; }
            _rigRaw = h;
            _rigH = Vector3.SmoothDamp(_rigH, h, ref _rigHV, 0.18f, Mathf.Infinity, dt);
            cam.position = Vector3.SmoothDamp(cam.position, K.View(_rigH, _rigSouth), ref _rigPV, 0.35f, Mathf.Infinity, dt);
            _rigLook = Vector3.SmoothDamp(_rigLook, RigLookAt(_rigH), ref _rigLV, 0.3f, Mathf.Infinity, dt);
            // the player's own look: up to 18 / 10 degrees to the side / up and down, and back by itself
            var st = Input != null && Input.Look != null ? Input.Look.ReadValue<Vector2>() : Vector2.zero; var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && DemoBoot.CaptureDir == null && !PauseMenu.IsOpen && Cursor.lockState == CursorLockMode.Locked)
            {
                var md = mouse.delta.ReadValue(); _rigMouse += new Vector2(md.x, md.y) * 0.012f;
                _rigMouse = new Vector2(Mathf.Clamp(_rigMouse.x, -1f, 1f), Mathf.Clamp(_rigMouse.y, -1f, 1f));
            }
            _rigMouse = Vector2.MoveTowards(_rigMouse, Vector2.zero, 0.5f * dt);
            var tw = new Vector2(Mathf.Clamp(st.x + _rigMouse.x, -1f, 1f) * 18f, Mathf.Clamp(-st.y - _rigMouse.y, -1f, 1f) * 10f);
            _rigTurn = Vector2.Lerp(_rigTurn, tw, 1f - Mathf.Exp(-6f * dt));
            cam.rotation = Quaternion.AngleAxis(_rigTurn.x, Vector3.up) * Quaternion.LookRotation(_rigLook - cam.position) * Quaternion.Euler(_rigTurn.y, 0f, 0f);
            return true;
        }
        /// <summary>Check runs: the whole route walked through the two tracks before she climbs - every camera place inside the
        /// chamber, and her head, chest, hips and boots in open view from it (against the level's real geometry).</summary>
        void LockViews()
        {
            if (DemoBoot.CaptureDir == null) return;
            var pts = new List<(Vector3 h, bool south)>();
            for (float y = 0f; y <= 3f; y += 0.5f) pts.Add((K.P(K.Brackets, K.R - 0.35f, y), false));
            foreach (var r in new[] { 0.2f, 0.6f, 1.0f }) pts.Add((K.P(K.Brackets, K.R + r, K.Y1), false));
            for (float a = 36f; a <= 158f; a += 3f) pts.Add((K.P(a, K.R - 0.4f, 1.9f), false));
            foreach (var r in new[] { 0.3f, 0.7f }) foreach (var a in new[] { 153f, 157f, 161f }) pts.Add((K.P(a, K.R + r, K.Y1), true));
            foreach (var x in new[] { -3.8f, -3.3f, -2.8f }) pts.Add((K.C + new Vector3(x, K.Y1 + 0.5f, 1.6f), true));
            foreach (var y in new[] { 4.3f, 5.2f, 6f }) foreach (var z in new[] { 0.9f, 1.7f, 2.3f }) pts.Add((K.C + new Vector3(K.FX0 - 0.28f, y, z), true));
            foreach (var x in new[] { -1.9f, -0.95f, -0.2f }) foreach (var z in new[] { 0.7f, 1.4f, 2.05f }) pts.Add((K.C + new Vector3(x, K.Y2, z), true));
            foreach (var y in new[] { 6f, 5.3f, 4.5f }) pts.Add((K.C + new Vector3(-1f, y, K.FZ0 - 0.28f), true));
            foreach (var x in new[] { -1.7f, -1f, -0.3f }) pts.Add((K.C + new Vector3(x, K.Y1, -0.6f), true));
            foreach (var y in new[] { 3.5f, 2.5f, 1.9f, 0.5f, 0f }) pts.Add((K.C + new Vector3(-1f, y, K.SZ0 - 0.28f), true));
            int ok = 0; string bad = "";
            foreach (var (h, south) in pts)
            {
                var c = K.View(h, south); string why = K.CameraRoom(c, 0.2f) && !RideProbe.Overlap(c, 0.2f, null, null, false) ? null : "the camera is not in the open";
                foreach (var y in new[] { 1.65f, 1.3f, 0.95f, 0.15f }) if (why == null && !ChapterCamera.ClearLine(c, h + Vector3.up * y)) why = $"her point {y:0.0} m up is behind {ChapterCamera.LastBlocker}";
                if (why == null) ok++; else if (bad.Length < 900) bad += $"; she at {h - K.C}, camera {c - K.C}: {why}";
            }
            Log($"AIRLOCK VIEWS (QF46 7): {ok} of {pts.Count} places on the route fully in view from the climb's camera (places from the apse's centre){(bad.Length > 0 ? bad : "")}");
        }
        static readonly HumanBodyBones[] ViewBones = { HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.Hips, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        /// <summary>How much of her is in open view (0 - 1), head to boots, and inside the camera's picture.</summary>
        float BodySeen(Vector3 from, Camera cam)
        {
            int n = 0, s = 0;
            foreach (var b in ViewBones)
            {
                var t = Seven.Bone(b); if (t == null) continue; n++;
                var vp = cam.WorldToViewportPoint(t.position); if (vp.z <= 0f || vp.x <= 0f || vp.x >= 1f || vp.y <= 0f || vp.y >= 1f) continue;
                if (ChapterCamera.ClearLine(from, t.position)) s++;
            }
            return n == 0 ? 1f : s / (float)n;
        }

        /// <summary>Both palms on its face; it grinds, gives, and goes home with a clunk - the light runs along the conduit and the
        /// inner door opens below.</summary>
        IEnumerator PushCoupling()
        {
            yield return Cutscene(true);
            LockLevel(true, true); Seven.Place(K.CouplingView, Vector3.forward); Seven.Lock(true);
            _lockDone = true;
            K.CouplingPose(0f, out var c0, out var r0);
            Vector3 Face() => LockCoupling.position - LockCoupling.forward * K.CouplingL * 0.5f;
            var tik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>();
            tik.enabled = true; tik.Ease = 2.6f;
            float press = 0f;
            void Hands()
            {
                var f = Face(); var n = -LockCoupling.forward;
                tik.RightPos = f + Vector3.right * 0.085f + n * (0.030f - press) - Vector3.up * 0.065f; tik.LeftPos = f - Vector3.right * 0.085f + n * (0.030f - press) - Vector3.up * 0.065f;
                tik.RightPalmN = tik.LeftPalmN = n; tik.RightFingerDir = tik.LeftFingerDir = Vector3.up; tik.RightPalmW = tik.LeftPalmW = 1f;
                tik.RightHint = P7 + new Vector3(0.42f, 1.05f, 0.05f); tik.LeftHint = P7 + new Vector3(-0.42f, 1.05f, 0.05f); tik.RightHintW = tik.LeftHintW = 0.7f;
                tik.LookPos = f;
            }
            Hands(); tik.RightW = tik.LeftW = 1f; tik.LookW = 0.7f;
            var mid = K.Socket + new Vector3(0f, 0f, -0.5f);
            Shoot(mid + new Vector3(1.9f, 0.25f, -0.65f), mid + new Vector3(0f, -0.10f, 0.05f), 46f, 0.01f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { Hands(); yield return null; }
            Vector3 Palm(HumanBodyBones h, HumanBodyBones m) { var a = Seven.Bone(h); var b = Seven.Bone(m); return a == null ? Face() : b == null ? a.position : Vector3.Lerp(a.position, b.position, 0.55f); }
            float Gap(Vector3 palm) => Vector3.Dot(palm - Face(), -LockCoupling.forward) - 0.018f;
            for (int k = 0; k < 3; k++)
            {
                float g = (Gap(Palm(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal)) + Gap(Palm(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal))) * 0.5f;
                if (Mathf.Abs(g) < 0.008f) break;
                press = Mathf.Clamp(press + Mathf.Clamp(g, -0.05f, 0.05f), -0.1f, 0.1f);
                for (float t = 0f; t < 0.25f; t += Time.deltaTime) { Hands(); yield return null; }
            }
            void PalmCheck(string when)
            {
                float gr = Gap(Palm(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal)), gl = Gap(Palm(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal));
                float off = Mathf.Max(Vector3.ProjectOnPlane(Palm(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal) - Face(), LockCoupling.forward).magnitude, Vector3.ProjectOnPlane(Palm(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal) - Face(), LockCoupling.forward).magnitude);
                float worst = Mathf.Max(Mathf.Abs(gr), Mathf.Abs(gl)); bool ok = worst <= 0.03f && off < 0.20f;
                _palmWorst = Mathf.Max(_palmWorst, worst); if (!ok) _palmBad++;
                Log($"AIRLOCK PALMS (QF46 7) {when}: right {gr * 100f:+0.0;-0.0} cm, left {gl * 100f:+0.0;-0.0} cm from the coupling's face, at most {off * 100f:0} cm from its middle (must be within 3 cm of it, 20 cm of its middle), she stands {Vector3.Dot(Face() - P7, Vector3.forward) * 100f:0} cm from it - {(ok ? "PASS" : "FAIL")}");
            }
            PalmCheck("on it");
            yield return Shot("q46_7_09_both_hands_on_the_coupling");
            AudioKit.Play("bia_coupling_home", K.Socket, 1f, 0f, AudioKit.Bus.Sfx, 40f);
            float travel = K.CouplingHome - K.CouplingLoose; var p0 = P7;
            void Step(float u) { CouplingAt(u); Seven.transform.position = p0 + Vector3.forward * travel * u; Hands(); }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.75f) { Step(0.45f * Mathf.SmoothStep(0f, 1f, t) + 0.012f * Mathf.Sin(t * 40f) * (1f - t)); yield return null; }
            for (float t = 0f; t < 0.15f; t += Time.deltaTime) { Step(0.45f); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.22f) { Step(Mathf.Lerp(0.45f, 1f, t * t)); yield return null; }
            Step(1f); for (float t = 0f; t < 0.2f; t += Time.deltaTime) { Step(1f); yield return null; }
            PalmCheck("home"); CameraShake.Quake(0.10f, 0.14f); Glow(CouplingGlow, 3f);
            BiavehState.DoStep("lockcoupling");
            yield return Shot("q46_7_10_the_coupling_home");
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { Hands(); yield return null; }
            tik.ReleaseAll("the coupling is home");
            Log($"BIA_08 (QF46 7): she pushed the coupling home by hand ({Vector3.Distance(c0, LockCoupling.position) * 100f:0} cm) - power to the inner door");
            // the light runs along the conduit, round the wall and down to the inner door - which opens
            AudioKit.Play("bia_conduit_power", K.Socket, 1f, 0f, AudioKit.Bus.Sfx, 50f);
            Shoot(new Vector3(194.3f, 2.1f, 64.0f), new Vector3(187.6f, 5.6f, 69.2f), 64f, 0.01f);
            if (ConduitLine != null)
            {
                bool s = false;
                for (float t = 0f; t < 1.5f; t += Time.deltaTime)
                {
                    float f = t / 1.5f * (ConduitLine.Length + 2);
                    for (int i = 0; i < ConduitLine.Length; i++) { float d = f - i; Glow(ConduitLine[i], d < 0f ? 0.04f : d < 2f ? Mathf.Lerp(3f, 0.9f, d * 0.5f) : 0.9f); }
                    if (!s && t > 0.95f) { s = true; ImageGate.ExpectPoint(K.P(150f, K.RUp - 0.1f, 8.35f), "the light running along the conduit", 0f, "q46_7_11a"); StartCoroutine(Shot("q46_7_11a_the_light_runs_along_the_conduit")); }
                    yield return null;
                }
            }
            LockPower(true); Glow(PanelBLamp, 2.2f);
            Cam.Shot(new Vector3(194.3f, 2.1f, 64.0f), L.LockInner + Vector3.up * 2.4f, 0.8f, false, 58f);
            yield return Wait(0.4f);
            StartCoroutine(DoorMove(LockDoorB, true, 1.6f));
            yield return Wait(0.9f);
            ImageGate.ExpectPoint(L.LockInner + Vector3.up * 3.2f, "the inner door opening", 0f, "q46_7_11b");
            yield return Shot("q46_7_11b_the_inner_door_opens_below");
            yield return Wait(1.0f);
            SetZone("LockDoorB", true); Glow(PanelBLamp, 1.4f);
            LockLevel(true, true); Seven.Release();
            yield return Cutscene(false);
        }

        /// <summary>While she climbs: the camera sits back, the move's button shows (climb, jump, climb down, let go), is she in view,
        /// and a side view of each beat for the captures.</summary>
        IEnumerator LockWatch()
        {
            bool shown = false, wasCut = false; int skip = 2; Vector3 camP = default; Quaternion camR = default;
            while (_lockClimb)
            {
                if (!_cut)
                {
                    string cx = Prompt == null && WaitingFor != "push the coupling home" ? Seven.Context : null;
                    if (cx != null)
                    {
                        int i = cx.IndexOf(':'); string b = i > 0 ? cx.Substring(0, i) : "";
                        Legend.Context(b == "jump" ? ControlsLegend.Btn.Jump : b == "crouch" ? ControlsLegend.Btn.Crouch : b == "up" ? ControlsLegend.Btn.ClimbUp : b == "letgo" ? ControlsLegend.Btn.LetGo : b == "lr" ? ControlsLegend.Btn.Shimmy : ControlsLegend.Btn.Interact, cx.Substring(i + 1)); shown = true;
                    }
                    else if (shown && Prompt == null) { Legend.Context(ControlsLegend.Btn.Interact, null); shown = false; }
                    var cam = Camera.main;
                    if (cam != null && DemoBoot.CaptureDir != null)
                    {
                        _lockFrames++; int seen = 0;
                        foreach (var b in new[] { Seven.Bone(HumanBodyBones.Head), Seven.Bone(HumanBodyBones.Chest) })
                        { if (b == null) continue; var vp = cam.WorldToViewportPoint(b.position); if (vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f && ChapterCamera.ClearLine(cam.transform.position, b.position)) seen++; }
                        if (seen == 0) _lockHidden++;
                        if (BodySeen(cam.transform.position, cam) < 0.5f) _lockPart++;
                        // every cut the player sees, whoever made it (this camera or the follow camera's own rules): one frame's jump
                        // of the place or of the view while she has control
                        var cp = cam.transform.position; var cr = cam.transform.rotation; float mv = (cp - camP).magnitude, tn = Quaternion.Angle(cr, camR);
                        if (_cutWhy != null) { Log($"AIRLOCK CAMERA {_cutWhy} ({_lockPlanned}): she is at {P7} ({Seven.Current}), camera {camP} -> {cp}"); skip = Mathf.Max(skip, 1); }
                        if (_cutSkip > 0) { _cutSkip--; skip = 2; }                       // (under the white fade of a floor reset)
                        if (wasCut) skip = 2;                    // (the first frames after a cutscene or the climb's start are its own cut)
                        if (skip <= 0 && (mv > 1.2f || tn > 25f))
                        {
                            _lockCuts++;
                            if (_lockCuts <= 24) Log($"AIRLOCK CAMERA CUT {_lockCuts} (QF46 7, unplanned): {mv:0.0} m / {tn:0} deg in one frame, she is at {P7} ({Seven.Current}), camera {camP} -> {cp} - not planned, by {(_rigOn ? "the climb's camera" : "the follow camera")}");
                        }
                        skip--; camP = cp; camR = cr; _cutWhy = null;
                    }
                    if (Shots) LockShots();
                    Cam.AutoBehind = false;
                }
                else skip = 2;
                wasCut = _cut;
                yield return new WaitForEndOfFrame();
            }
            if (shown && Prompt == null) Legend.Context(ControlsLegend.Btn.Interact, null);
        }
        void LockShots()
        {
            void Side(int bit, string n, string what, Vector3 from, Vector3 look)
            {
                if ((_lockShots & 1 << bit) != 0) return; _lockShots |= 1 << bit;
                ImageGate.ExpectSide(n, Seven.transform, what); StartCoroutine(Cap.ShotFrom(n, from, look, 56f));
            }
            var m = Seven.Current; float a = K.Deg(P7);
            if (m == ChapterSeven.Mode.Climb && Seven.State == "wall_climb" && P7.y > 0.6f) Side(0, "q46_7_03_on_the_conduit_brackets", "7 on the conduit brackets", K.P(a + 38f, 1.0f, P7.y + 2.2f), P7 + Vector3.up * 1.35f);
            if (m == ChapterSeven.Mode.Hang && Seven.HangLedge == K.Curve && a > 85f) { Side(1, "q46_7_05_the_shimmy_round_the_wall", "7 shimmying round the wall", K.P(a - 48f, 3.0f, P7.y + 2.7f), P7 + Vector3.up * 1.8f); if ((_lockShots & 4) == 0) { _lockShots |= 4; StartCoroutine(ShotSoonB("q46_7_05b_the_shimmy_the_players_view", 0.3f)); } }
            if (m == ChapterSeven.Mode.Hang && Seven.HangLedge == K.FrameWest) Side(3, "q46_7_07_on_the_hanging_frames_edge", "7 hanging on the service frame", new Vector3(188.6f, 5.4f, 65.4f), P7 + Vector3.up * 1.5f);
            if (m == ChapterSeven.Mode.Hang && Seven.HangLedge == K.FrameSouth) Side(4, "q46_7_11c_down_off_the_frame", "7 hanging off the frame above the step", new Vector3(193.8f, 5.6f, 65.6f), P7 + Vector3.up * 1.2f);
        }

        /// <summary>The climb, driven (precise in check runs, a person's timing in player-style runs): up to the frame, or down to the
        /// floor. From wherever she is - a fall only means starting again.</summary>
        IEnumerator LockBot(bool human, bool up)
        {
            ClimbSection.BotActive = true; float t0 = Time.time; int tries = 0; var s7 = Seven; var rnd = new System.Random(human ? 46 : 7);
            float Late() => human ? (float)rnd.NextDouble() * 0.4f : 0f;
            IEnumerator Walk(Vector3 to, float tol = 0.3f, float max = 12f) { for (float t = 0f; t < max && Flat(to - P7).magnitude > tol && s7.Current == ChapterSeven.Mode.Free; t += Time.deltaTime) { s7.ScriptDriven = true; s7.ScriptMove = Flat(to - P7).normalized * Mathf.Clamp01(Flat(to - P7).magnitude * 1.5f + 0.25f); yield return null; } s7.ScriptMove = Vector3.zero; }
            IEnumerator Settle(float max = 9f) { for (float t = 0f; t < max && s7.Current != ChapterSeven.Mode.Free && s7.Current != ChapterSeven.Mode.Hang; t += Time.deltaTime) { s7.ScriptMove = Vector3.zero; yield return null; } }
            bool Done() => up ? OnFrame && s7.Current == ChapterSeven.Mode.Free : OnLockFloor;
            while (_lockClimb && !Done() && tries < 12 && Time.time - t0 < 200f)
            {
                s7.ScriptDriven = true; s7.ScriptMove = Vector3.zero; tries++;
                yield return Settle();
                if (Done()) break;
                if (s7.Current == ChapterSeven.Mode.Hang)
                {
                    var l = s7.HangLedge;
                    if (l == K.Curve)
                    {
                        float goal = (K.Curve.ClimbFrom + K.Curve.ClimbTo) * 0.5f + (human ? 0.25f : 0f);
                        for (float t = 0f; t < 30f && s7.Current == ChapterSeven.Mode.Hang && Mathf.Abs(s7.HangU - goal) > 0.12f; t += Time.deltaTime) { s7.ScriptMove = K.Curve.Dir * Mathf.Sign(goal - s7.HangU); yield return null; }
                        s7.ScriptMove = Vector3.zero; yield return Wait(0.25f + Late()); s7.ScriptJump = true;
                    }
                    else if (l == K.FrameWest && up) { yield return Wait(0.4f + Late()); s7.ScriptJump = true; }
                    else { yield return Wait(0.5f + Late()); s7.ScriptLetGo = true; }
                    yield return Wait(0.6f); yield return Settle(); continue;
                }
                if (OnFrame) { yield return Walk(K.DownFrame.Spot, 0.25f, 6f); yield return Wait(0.2f + Late()); s7.ScriptCrouch = true; yield return Wait(0.7f); yield return Settle(); }
                else if (OnHigh("LockStep")) { yield return Walk(K.DownStep.Spot, 0.25f, 6f); yield return Wait(0.2f + Late()); s7.ScriptCrouch = true; yield return Wait(0.7f); yield return Settle(); }
                else if (OnHigh("LockLanding2")) { yield return Walk(K.Grab.From, 0.25f, 6f); yield return Wait(0.2f + Late()); s7.ScriptJump = true; yield return Wait(0.8f); yield return Settle(); }
                else if (OnHigh("LockLanding1")) { yield return Walk(K.Down1.Spot, 0.2f, 6f); yield return Wait(0.2f + Late()); s7.ScriptCrouch = true; yield return Wait(0.7f); yield return Settle(); }
                else if (P7.y < 0.5f)
                {
                    // round the manifold if it is in the way
                    if (P7.z > K.C.z && P7.x < K.C.x + 0.8f) yield return Walk(new Vector3(Mathf.Min(P7.x, K.C.x + K.FX0 - 0.5f), 0f, K.C.z - 0.6f), 0.5f, 6f);
                    yield return Walk(new Vector3(K.C.x + 1.6f, 0f, K.C.z - 0.4f), 0.5f); yield return Walk(K.Climb.Base, 0.35f);
                    yield return Wait(Late()); s7.ScriptJump = true; yield return Wait(0.6f); yield return Settle();
                }
                else yield return Wait(0.4f);
                yield return Wait(0.2f);
            }
            bool ok = Done(); if (!ok && _lockClimb) _lockFails++;
            Log($"CLIMB TEST (QF46 7) the airlock, {(up ? "up to the coupling" : "down to the floor")} [{(human ? "human-timed bot" : "precise bot")}]: {(ok ? "PASS" : "FAIL")} in {Time.time - t0:0} s, steps {tries} (at {P7}, {s7.Current}{(s7.HangLedge != null ? " on " + s7.HangLedge.Name : "")})");
            s7.ScriptMove = Vector3.zero; s7.ScriptJump = s7.ScriptCrouch = s7.ScriptLetGo = false; s7.ScriptDriven = Auto; ClimbSection.BotActive = false;
        }
    }
}
