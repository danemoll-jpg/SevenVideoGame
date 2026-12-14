using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF45 - Dan's Europa list:
    ///  (2 / 8) the keeper's conversations as staged conversations. What went wrong before: every shot was placed from fixed
    ///  points of the level or from the keeper's PIVOT - the middle of a 16 m body, its head 7 m further on - while the keeper kept
    ///  swimming its loop; DialogueFraming measured the speaker's "head" 1.6 m above that pivot (inside its back) and, when a wall
    ///  hid it, reframed 2.6 m in front of the pivot - inside the body. The body itself was not a wall (it is left out of the
    ///  occluders) and not a person (People() = humanoids), so nothing objected. Now the keeper first takes its place
    ///  (<see cref="Cetacean.TalkTo"/>: its face in front of hers at her eye level, hovering), every camera is placed from its
    ///  measured head and her head, and DialogueFraming refuses a camera inside a body or outside the water.
    /// </summary>
    public partial class EuropaDirector
    {
        Vector3 HerEyes() { var h = Seven.Bone(HumanBodyBones.Head); return h != null ? h.position + Vector3.up * 0.05f : P7 + Vector3.up * 1.6f; }
        float _kSide = 1f;

        /// <summary>The playable volume for the dialogue cameras (DialogueFraming.Volume): the same medium as her - the open water, the
        /// base's rooms, or the air over the ice.</summary>
        bool CameraVolume(Vector3 p)
        {
            var me = P7;
            if (InBase(me) && !Bike.Riding) return p.y > EuropaLayout.BaseY + 0.1f && p.y < EuropaLayout.BaseY + 3.55f;
            if (me.y > EuropaLayout.WaterY) return p.y > EuropaLayout.IceTop + 0.15f || EuropaLayout.InSwim(p, 0.2f);
            if (p.y >= EuropaLayout.WaterY - 0.3f) return false;
            // open water a few metres from her with nothing between them is fine too (the swim volume's edge there is only a steering limit)
            return EuropaLayout.InSwim(p, 0.4f) || (p - me).magnitude < 8f && ChapterCamera.ClearLine(p, me + Vector3.up * 1.2f);
        }

        /// <summary>Put the keeper face to face with her: the first direction (preferred one first) with open water for its whole body.
        /// cut = the camera cuts now (it may already be close, half turned); otherwise it swims over and banks round on screen. On the
        /// bike she turns to it too.</summary>
        IEnumerator StageKeeper(Vector3 prefer, bool cut, float gap = 4.6f, Vector3? noseAt = null, bool noShot = false)
        {
            if (Keeper == null) yield break;
            bool noAt = noseAt.HasValue || noShot;
            var eyes = HerEyes(); prefer = Flat(prefer).normalized; if (prefer.sqrMagnitude < 0.01f) prefer = Flat(Bike.transform.forward).normalized;
            var nose = noseAt ?? eyes + prefer * gap; float r = Keeper.HeadRadius * 1.25f, len = Keeper.Length;
            string why = "its given place";
            if (!noseAt.HasValue)
            {
                float best = -1f;
                foreach (var a in new[] { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 110f, -110f, 145f, -145f, 180f })
                {
                    var d = Quaternion.Euler(0f, a, 0f) * prefer; var n = eyes + d * gap;
                    bool blocked = CameraOccluders.SphereCast(eyes, r, d, out var hit, gap + len); float free = blocked ? hit.distance : gap + len;
                    if (!EuropaLayout.InSwim(n, 1f)) continue;
                    if (free > best + 0.5f) { best = free; nose = n; why = $"{a:0} deg off the preferred way, {free:0} m of open water"; }
                    if (free >= gap + len - 0.5f) break;
                }
            }
            var dir = Flat(nose - eyes).normalized;
            if (cut) { Keeper.StageTalk(HerEyes, nose, 30f); } else Keeper.TalkTo(HerEyes, nose);
            // the camera side with the more open water
            var side = Vector3.Cross(Vector3.up, dir); var mid = (eyes + nose) * 0.5f;
            float Free(float s) => CameraOccluders.SphereCast(mid, 0.4f, side * s, out var h, 9f) ? h.distance : 9f;
            _kSide = Free(1f) >= Free(-1f) ? 1f : -1f;
            Log($"keeper staged (QF45 2/8): its nose {Vector3.Distance(nose, eyes):0.0} m in front of her eyes ({why}); {Keeper.BodyReport()}; the cameras on her {(_kSide > 0f ? "right" : "left")}");
            if (cut && !noAt) KeeperFrame("two", 0.3f);              // the cut itself (never a keeper that jumps in a held shot)
            if (Bike.Riding)
            {
                float y0 = Bike.transform.eulerAngles.y, y1 = Quaternion.LookRotation(dir).eulerAngles.y;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { Bike.transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(y0, y1, Mathf.SmoothStep(0f, 1f, t)), 0f); yield return null; }
            }
            else for (float t = 0f; t < 0.8f && Vector3.Angle(Flat(Seven.transform.forward), dir) > 1f; t += Time.deltaTime) { Seven.transform.rotation = Quaternion.RotateTowards(Seven.transform.rotation, Quaternion.LookRotation(dir), 260f * Time.deltaTime); yield return null; }
            if (!cut) for (float t = 0f; t < 6f && (Keeper.MarkError > 2.2f || Keeper.FacingError > 30f); t += Time.deltaTime) yield return null;
        }

        /// <summary>A camera for the conversation, from her head and the keeper's head: "two" (side two-shot), "keeper" (over her
        /// shoulder: its eye and face), "her" (from beside its head: her face), "close" (her eyes through the helmet). The first spot
        /// with open water, no body round it and a clear view.</summary>
        void KeeperFrame(string kind, float push = 0f)
        {
            var eyes = HerEyes(); var nose = Keeper.Nose; var head = Keeper.HeadPoint; var d = Flat(nose - eyes).normalized; var side = Vector3.Cross(Vector3.up, d) * _kSide; float r = Keeper.HeadRadius, gap = Flat(nose - eyes).magnitude;
            var l = new List<(Vector3 p, Vector3 look, float f)>();
            if (kind == "two")
            {
                var mid = Vector3.Lerp(eyes, Vector3.Lerp(nose, head, 0.5f), 0.52f);
                foreach (var s in new[] { 1f, -1f }) foreach (var k in new[] { 1f, 0.8f, 1.25f }) l.Add((mid + side * s * (gap * 0.85f + r * 2.2f) * k - d * 0.8f + Vector3.up * 0.3f, mid + Vector3.down * 0.1f, 50f));
            }
            else if (kind == "keeper")
                foreach (var s in new[] { 1f, -1f }) foreach (var (b, o, u) in new[] { (1.15f, 0.95f, 0.22f), (1.6f, 1.5f, 0.4f), (1.0f, 2.2f, 0.5f), (2.2f, 1.2f, 0.9f) })
                    l.Add((eyes - d * b + side * s * o + Vector3.up * u, Vector3.Lerp(nose, head, 0.55f), 46f));
            else
            {
                float far = kind == "close" ? 1.05f : Mathf.Clamp(gap * 0.6f, 1.5f, 2.3f);
                foreach (var s in new[] { 1f, -1f }) foreach (var (o, u) in Bike.Riding || kind != "close" ? new[] { (1.6f, 0.5f), (1.35f, 0.55f), (1.9f, 0.4f), (1.1f, 0.6f), (1.3f, 0.3f), (0.8f, 0.5f) } : new[] { (0.9f, 0.08f), (1.2f, 0.1f), (1.5f, 0.12f), (0.6f, 0.2f) })
                    l.Add((eyes + d * far + side * s * o * (kind == "close" ? 0.7f : 1f) + Vector3.up * u, eyes + Vector3.down * (kind == "close" ? 0.02f : 0.14f), kind == "close" ? 34f : 38f));
            }
            var pick = l[0]; bool found = false;
            foreach (var c in l)
            {
                if (!CameraVolume(c.p) || DialogueFraming.BodyAt(c.p, 0.3f, out _) || RideProbe.Overlap(c.p, 0.25f, null, null, false)) continue;
                var cam0 = Camera.main; if (cam0 != null && !DialogueFraming.Sees(cam0, c.p, c.look, c.f, kind == "keeper" ? Keeper.transform : Seven.transform, null)) continue;
                var target = kind == "keeper" ? nose : eyes;
                if (!ChapterCamera.ClearLine(c.p, target) || (kind != "keeper" && Keeper.Blocks(c.p, eyes, 0.05f))) continue;
                pick = c; found = true; break;
            }
            if (!found) Log($"keeper framing (QF45 8): no fully clear '{kind}' spot - the first one is used");
            Shoot(pick.p, pick.look, pick.f, 0.01f);
            TalkLight(kind == "keeper" ? nose : eyes, pick.p, kind);
            if (push > 0f) StartCoroutine(PushIn(pick.p, pick.look, pick.f, push));
        }
        Light _talkLight;
        /// <summary>A soft white key from beside the camera on whoever the shot is about (her face in the dome was a dark shape
        /// against the bright haze); it goes out with the scene.</summary>
        void TalkLight(Vector3 at, Vector3 cam, string kind)
        {
            if (_talkLight == null) { _talkLight = new GameObject("KeeperTalkLight").AddComponent<Light>(); _talkLight.type = LightType.Point; _talkLight.shadows = LightShadows.None; StartCoroutine(TalkLightOff()); }
            var d = (cam - at).normalized; bool her = kind == "her" || kind == "close";
            _talkLight.transform.position = at + d * (her ? 1.1f : 3.2f) + Vector3.up * (her ? 0.35f : 1.2f); _talkLight.range = her ? 3f : 9f; _talkLight.intensity = kind == "two" ? 0.6f : her ? 1.5f : 2.0f;
        }
        IEnumerator TalkLightOff() { while (_talkLight != null && _cut) yield return null; if (_talkLight != null) Destroy(_talkLight.gameObject); _talkLight = null; }
        int _pushId;
        /// <summary>A slow move in toward what the shot looks at (never snapping; a new shot ends it).</summary>
        IEnumerator PushIn(Vector3 p, Vector3 look, float fov, float metres)
        {
            int id = ++_pushId; var to = p + (look - p).normalized * metres;
            for (float t = 0f; t < 1f && id == _pushId && _cut; t += Time.deltaTime / 6f)
            {
                if ((Cam.ShotPos - p).magnitude > metres + 0.5f) yield break;               // another shot has taken over
                Cam.Shot(Vector3.Lerp(p, to, Mathf.SmoothStep(0f, 1f, t)), look, 0.2f, false, fov); yield return null;
            }
        }
        /// <summary>The conversation, shot by shot: (line number, framing); each cut comes with the line, one capture per line.</summary>
        IEnumerator TalkWithKeeper(string scene, string tag, params (int n, string kind)[] plan)
        {
            foreach (var (n, kind) in plan)
            {
                if (kind != "-") KeeperFrame(kind, kind == "two" ? 0.5f : kind == "close" ? 0.12f : 0.25f);
                if (Shots) StartCoroutine(LineShot($"{tag}_{scene}_{n:00}_{kind.Replace("-", "held")}", kind));
                yield return Say(scene, n, n);
            }
            _pushId++;
        }
        IEnumerator LineShot(string name, string kind)
        {
            yield return Wait(0.45f);
            if (kind == "keeper" || kind == "two") ImageGate.ExpectPoint(Keeper.HeadPoint, "the keeper's face", 0f, name); else ImageGate.Expect(Seven.transform, "7's face", 0f, name);
            yield return Shot(name);
        }

        // ---- (2) the check: its face toward her on every one of its lines
        public static int KeeperLines, KeeperAway;
        IEnumerator KeeperFacing(VoiceBank.Line l)
        {
            yield return Wait(0.7f);
            if (Keeper == null || Dlg.Current != l) { if (Keeper == null) yield break; }
            KeeperLines++;
            var eyes = HerEyes(); float ang = Vector3.Angle(Keeper.transform.forward, eyes - Keeper.HeadPoint), dist = Vector3.Distance(Keeper.Nose, eyes), dy = Keeper.Nose.y - eyes.y;
            bool ok = ang < 35f && dist < 12f && Mathf.Abs(dy) < 3f; if (!ok) KeeperAway++;
            Log($"KEEPER FACING (QF45 2) {l.Id}: its face {ang:0} deg off her eyes, its nose {dist:0.0} m away, {dy:+0.0;-0.0} m from her eye level - {(ok ? "PASS" : "FAIL")}");
        }

        // ---------------------------------------------------------------- (1) Panther, warm and dry
        IEnumerator PantherWarmAndDry()
        {
            var ac = AboardCut.I;
            if (ac == null) { yield return Say("EUR_03", 9, 9); yield break; }
            ac.AutoFirstLook = false; ac.Follow = Seven.transform;
            ac.Begin(AboardCut.Mood.Purr);
            ac.View.Show(Cam, "him");                             // QF48 (7): held until the cut ends
            yield return Wait(0.5f);
            ImageGate.Expect(ac.Cat, "Panther curled up, warm and dry aboard", 0f, "qf45_01a");
            StartCoroutine(ShotLater45("qf45_01a_panther_curled_up_warm_and_dry_aboard", 0.8f));
            yield return Say("EUR_03", 9, 9);                    // I'm sure it's lovely. I'm also sure it's wet. ...
            yield return Wait(0.5f);
            ac.End();
            // back under the ice: her face in the dome, a small smile (a soft chuckle - reactions.json)
            var hd = Seven.Bone(HumanBodyBones.Head); var f = Bike.Riding ? Bike.transform.forward : Seven.transform.forward; var rr = Vector3.Cross(Vector3.up, f);
            if (hd != null)
            {
                Shoot(hd.position + f * 1.0f + rr * 0.35f + Vector3.up * 0.05f, hd.position + Vector3.up * 0.02f, 34f, 0.01f);
                ImageGate.Expect(Seven.transform, "7 under the ice, a small smile", 0f, "qf45_01b");
                yield return Wait(0.7f); yield return Shot("qf45_01b_back_to_her_under_the_ice"); yield return Wait(1.3f);
            }
        }
        IEnumerator ShotLater45(string n, float s) { yield return Wait(s); yield return Shot(n); }

        // ---------------------------------------------------------------- (4) the keeper leads her to the old service tunnel
        /// <summary>"Follow me.": it leads along the route (waiting when she falls behind), the guide light with it; at the tunnel's mouth
        /// it turns back to her beside it and the camera shows the mouth.</summary>
        IEnumerator KeeperLeadsToTheTunnel()
        {
            Objective("Follow the keeper to the old service tunnel");
            var mouth = EuropaLayout.Approach[2]; var into = (EuropaLayout.Approach[3] - mouth).normalized; var side = Vector3.Cross(Vector3.up, into).normalized;
            var pts = new[] { EuropaLayout.Approach[0], EuropaLayout.Approach[1], mouth - into * 12f };
            bool there = false;
            IEnumerator Lead()
            {
                var lift = Vector3.up * 5.5f;
                foreach (var p in new[] { pts[0] + lift, pts[1] + lift, pts[2] + side * 10f + lift })
                {
                    Keeper.GlideTo(p, 9f);
                    while (!there && Vector3.Distance(Keeper.transform.position, p) > 5f)
                    {
                        float ahead = Vector3.Distance(Keeper.transform.position, Bike.transform.position);
                        Keeper.GlideTo(p, ahead > 34f ? 2f : 10f); yield return null;
                    }
                    if (there) break;
                }
                Keeper.TalkTo(HerEyes, mouth - into * 9f + side * 9f + Vector3.up * 2f);       // beside the mouth, its face back to her
            }
            StopAutoSwim(); yield return null; yield return null;          // (a check run's earlier target still steered the bike away)
            if (Keeper != null) StartCoroutine(Lead());
            yield return RideRoute(pts, "to the old service tunnel", 9f);
            there = true;
            yield return StopBike(1.2f);
            yield return Cutscene(true);
            // the spot that sees the most of the mouth's ring (its middle and eight points on it), the pipes and the keeper considered
            var b = Bike.transform.position; var cam = mouth - into * 24f + Vector3.up * 5f; int most = -1; var mup = Vector3.Cross(into, side);
            foreach (var back in new[] { 24f, 20f, 28f }) foreach (var (o, u) in new[] { (0f, 5f), (4f, 6f), (-4f, 6f), (7f, 2f), (-7f, 2f), (0f, 8f), (0f, -2f), (9f, 8f), (-9f, 8f) })
            {
                var c = mouth - into * back + side * o + Vector3.up * u; if (!CameraVolume(c) || DialogueFraming.BodyAt(c, 0.6f, out _) || RideProbe.Overlap(c, 0.4f, null, null, false)) continue;
                int n = 0; for (int i = 0; i < 9; i++) { float a = i * Mathf.PI / 4f; var q = mouth - into * 1.6f + (i == 8 ? Vector3.zero : (side * Mathf.Cos(a) + mup * Mathf.Sin(a)) * 9.6f); if (ChapterCamera.ClearLine(c, q) && (Keeper == null || !Keeper.Blocks(c, q))) n++; }
                if (n > most) { most = n; cam = c; }
            }
            Log($"the tunnel mouth's shot: {most} of 9 points of its ring in clear view");
            Shoot(cam, mouth, 58f, 0.01f);
            ImageGate.ExpectPoint(mouth - into * 1f, "the old service tunnel's mouth", 0f, "qf45_04");
            yield return Wait(1.0f);
            yield return Shot("qf45_04_the_old_service_tunnels_mouth");
            yield return Wait(1.6f);
            yield return Cutscene(false);
            Log($"EUR_06_13 (QF45 4): the keeper led her to the old service tunnel's mouth ({Vector3.Distance(Bike.transform.position, mouth):0} m ahead) and turned its face back to her there ({(Keeper != null ? Keeper.FacingError : 0f):0} deg off); the tunnel is the real way in (the service entrance of EUR_07_03)");
        }

        // ---------------------------------------------------------------- (7) his ship, hidden until the confrontation
        public Transform RuneHolder; Light _dockLight;
        void ShipHidden(bool hidden)
        {
            if (TunnelerCraft != null) TunnelerCraft.gameObject.SetActive(!hidden);
            if (_dockLight == null) { var g = GameObject.Find("TunnelerDockLight"); if (g != null) _dockLight = g.GetComponent<Light>(); }
            if (_dockLight != null) _dockLight.enabled = !hidden;
            if (WindowShutter != null && hidden) WindowShutter.SetActive(true);
            Log($"ESCAPE SHIP (QF45 7): {(hidden ? "hidden - not in the scene, the dock dark, the shutter closed, solid bulkheads round it" : "in its dock for the confrontation")}");
        }
        /// <summary>Section 11: he faces her across the window; then the blast shutter comes down between them BEFORE he goes aboard
        /// (his body has no walk - so he is never seen to leave his place), and his ship powers up and leaves down its passage.</summary>
        IEnumerator Confrontation()
        {
            ShipHidden(false);
            if (Tunneler != null) { Tunneler.gameObject.SetActive(true); Tunneler.position = EuropaLayout.TunnelerDock + new Vector3(-1.6f, 0f, -4.4f); Tunneler.rotation = Quaternion.LookRotation(Vector3.back); }
            Seven.Place(EuropaLayout.WindowSpot - Vector3.forward * 1.2f, Vector3.forward); Seven.Lock(true);
            var camAt = new Vector3(-182.2f, EuropaLayout.BaseY + 1.7f, 499.5f); var look = EuropaLayout.TunnelerDock + Vector3.up * 1.6f;
            Shoot(camAt, look, 48f, 0.01f);
            ImageGate.Expect(Seven.transform, "7 before the closed shutter", 0f, "qf45_07a");
            yield return Wait(0.6f);
            yield return Shot("qf45_07a_the_shutter_still_closed");
            if (WindowShutter != null) yield return Drop(WindowShutter, true);          // it lifts: his dock, the ship, him
            if (Tunneler != null) ImageGate.Expect(Tunneler, "Tunneler across the sealed window, his ship behind him", 0f, "e21_");
            yield return Wait(0.5f);
            yield return Shot("e21_tunneler_across_the_window");
            yield return Say("EUR_11", 1, 4);
            var drig = TunnelerCraft != null ? TunnelerCraft.GetComponent<TunnelerDrillRig>() : null;
            if (drig != null && Tunneler != null && DockBore != null) yield return RigBoresOut(drig, camAt);   // QF69 (9): the ice wall, a bore the rig's size (EuropaDirectorQF69)
            else if (drig != null && Tunneler != null)
            {
                // QF64 (5, Dan): he boards his drill rig on screen and it bores away into the ice wall (never vanishing: QF45 7).
                // A cut: he is at its levers (the window still open between them), then the cone spins up, the ice sprays, it drives in.
                var dk = EuropaLayout.TunnelerDock; drig.Fit(Tunneler);
                var rp = TunnelerCraft.position; var north = Vector3.forward;
                Shoot(new Vector3(dk.x + 4.2f, dk.y + 2.4f, rp.z - 3.2f), rp + Vector3.up * 1.8f, 50f, 0.01f);   // a cut, from the dock's side
                drig.Board(Tunneler);
                ImageGate.Expect(Tunneler, "Tunneler at the levers of his drill rig", 0f, "qf64_05a");
                yield return Wait(0.5f);
                yield return Shot("qf64_05a_tunneler_boards_his_drill_rig");
                // the wall it bores into: the ice across the dock's north end; the bore appears at the nose's height as it reaches it
                float wallZ = dk.z + EuropaLayout.TunnelerIceZ; var nose = drig.Nose != null ? drig.Nose.position : rp + north * drig.Length * 0.5f;
                var boreAt = new Vector3(nose.x, nose.y, wallZ);
                // QF65: the bore (and the wall round its opening) moves to the nose's height; the whole wall stays put
                if (TunnelerBore != null) TunnelerBore.position = boreAt + Vector3.back * 0.02f;
                var intactWall = TunnelerIceWall;   // (its cracks are its child)
                var end = rp + north * (wallZ - rp.z + drig.Length * 1.05f);
                Shoot(camAt, Vector3.Lerp(rp, boreAt, 0.6f) + Vector3.up * 1.2f, 52f, 0.01f);   // back across the window: the rig, the ice ahead of it
                ImageGate.Expect(TunnelerCraft, "his drill rig boring into the ice wall", 0f, "qf64_05b");
                bool shot = false;
                IEnumerator ShotMid() { yield return Wait(1.6f); if (!shot) { shot = true; yield return Shot("qf64_05b_the_rig_bores_into_the_ice"); } }
                StartCoroutine(ShotMid());
                yield return drig.Bore(rp, end, 4.2f, 0.9f, 0f, wallZ - rp.z, () => { if (TunnelerBore != null) TunnelerBore.gameObject.SetActive(true); if (intactWall != null) intactWall.SetActive(false); ThrowDebris(boreAt, 9f, 10); });
                yield return Wait(0.6f);
                ImageGate.ExpectPoint(boreAt + Vector3.back * 0.3f, "the bore his rig left in the ice", 0f, "qf64_05c");
                yield return Shot("qf64_05c_the_bore_in_the_ice");
                // the shutter comes down over the empty dock
                AudioKit.Play("barrier_close", EuropaLayout.WindowSpot, 0.8f, 0f, AudioKit.Bus.Sfx, 40f);
                if (WindowShutter != null) StartCoroutine(Drop(WindowShutter));
                yield return Wait(1.2f);
                Log($"EUR_11 (QF64 5): he boarded his drill rig on screen and it bored away into the dock's ice wall ({drig.Length:0.0} m rig, the bore at the nose's height); the dock empty; QF65: the intact wall {(intactWall == null ? "NOT WIRED" : intactWall.activeSelf ? "STILL SHOWN" : "swapped for the bored one")}");
            }
            else
            {
                // the blast shutter comes down between them, with him still standing there
                Shoot(camAt, look, 48f, 0.01f);
                AudioKit.Play("barrier_close", EuropaLayout.WindowSpot, 0.8f, 0f, AudioKit.Bus.Sfx, 40f);
                if (WindowShutter != null) StartCoroutine(Drop(WindowShutter));
                yield return Wait(0.3f);
                yield return Shot("qf45_07b_the_shutter_comes_down_he_is_still_there");
                yield return Wait(0.9f);
                if (Tunneler != null) Tunneler.gameObject.SetActive(false);                  // only now - behind the closed shutter
                yield return Wait(0.4f);
                if (TunnelerCraft != null)
                {
                    // in his docking passage: the ship wakes, its thruster flares, and it goes by
                    var craft = TunnelerCraft; var dk = EuropaLayout.TunnelerDock;
                    Shoot(new Vector3(dk.x - 2.6f, dk.y + 1.1f, dk.z + 21f), craft.position + Vector3.up * 0.4f, 46f, 0.01f);
                    AudioKit.Play("bike_liftoff", dk, 0.9f, 0f, AudioKit.Bus.Sfx, 60f);
                    var cl = craft.GetComponentInChildren<Light>(); float l0 = cl != null ? cl.intensity : 0f; var p0 = craft.position;
                    ImageGate.Expect(craft, "his ship powering up", 0f, "qf45_07c");
                    for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f) { if (cl != null) cl.intensity = Mathf.Lerp(l0, 5f, t) * (0.85f + 0.15f * Mathf.Sin(Time.time * 40f)); craft.position = p0 + Vector3.up * (0.25f * t) + UnityEngine.Random.insideUnitSphere * 0.008f; yield return null; }
                    yield return Shot("qf45_07c_his_ship_powers_up");
                    AudioKit.Play("bike_whoosh", dk + Vector3.forward * 15f, 0.9f, 0f, AudioKit.Bus.Sfx, 80f);
                    p0 = craft.position; bool shot = false;
                    for (float t = 0f; t < 1f; t += Time.deltaTime / 2.6f)
                    {
                        craft.position = p0 + Vector3.forward * 62f * t * t + Vector3.up * 1.2f * t;
                        Cam.Shot(Cam.ShotPos, craft.position + Vector3.up * 0.3f, 0.12f, false, 46f);
                        if (!shot && t > 0.3f) { shot = true; ImageGate.Expect(craft, "his ship leaving down its passage", 0f, "e22_"); StartCoroutine(Shot("e22_the_craft_departs")); }
                        yield return null;
                    }
                }
            }
            var eyes = HerEyes(); Shoot(eyes + new Vector3(0.9f, 0.05f, -1.9f), eyes + new Vector3(0f, -0.1f, 0.2f), 42f, 0.01f);   // she stands before the closed shutter
            if (TunnelerCraft != null) { if (drig != null) { TunnelerCraft.gameObject.SetActive(false); Log("EUR_11 (QF64 5): the rig out of the scene behind the cut (inside the ice)"); } else ShipHidden(true); }
            yield return Say("EUR_11", 5, 5);                    // Let him go. Your exit is the other way.
            if (drig == null) Log("EUR_11 (QF45 7): the shutter closed with him still in view; he went aboard behind it; his ship left down its own passage; the dock empty");
        }

        // ---------------------------------------------------------------- (8 / 9) the ruin, the vision, the conversation, the rune
        IEnumerator RuneAndConversation()
        {
            // she leaves the bike at the dais and stands before the rune (a cut: never a snap on screen)
            var runeAt = Rune != null ? Rune.position : EuropaLayout.RuneAt;
            Shoot(EuropaLayout.DaisRune + new Vector3(2.6f, 1.9f, 2.4f), runeAt + Vector3.up * 0.1f, 46f, 0.01f);
            Bike.DismountTo(EuropaLayout.DaisLand, Vector3.back); Seven.Place(EuropaLayout.DaisLand, Vector3.back); Seven.Lock(true);
            Bike.Place(EuropaLayout.DaisBike, 200f);
            yield return WalkSeven(Rune != null ? VisionTouch.TouchSpot("europa", Rune, RuneHolder, Vector3.forward, EuropaLayout.DaisY, RuneSizes.R) : EuropaLayout.DaisRune + Vector3.forward * 0.25f, 5f);
            Seven.Lock(true);
            ImageGate.Expect(Rune != null ? Rune : Seven.transform, "the rune on its pedestal", 0f, "e31_");
            yield return Shot("e31_the_rune_icosahedron");
            Action<float> eGlow = k => { if (Rune != null) foreach (var rr in Rune.GetComponentsInChildren<Renderer>()) if (rr.name == "Edges") { var m = rr.material; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.white * 0.6f * k); } };
            yield return VisionTouch.Rise("europa", Seven, Cam, Rune, RuneHolder, RuneSizes.R, 0.22f);
            yield return VisionTouch.Into("europa", Seven, Cam, UI, Rune != null ? Rune.position : runeAt, RuneSizes.IcoR * 0.83f, eGlow);
            // while the vision plays the keeper comes to its place across the rune, facing her
            StartCoroutine(StageKeeper(Vector3.back, true, 0f, EuropaLayout.KeeperRuneNose));
            yield return Vision3Play();
            yield return VisionTouch.Back("europa", Seven, Cam, runeAt, RuneSizes.IcoR * 0.83f, eGlow);
            // the conversation: both held still, face to face, the rune between them
            yield return Wait(0.2f);
            yield return TalkWithKeeper("EUR_15", "qf45_08",
                (1, "two"),                 // What did you hear?
                (2, "her"),                 // Someone learning.
                (3, "keeper"),              // That is how much of our history travelled. ...
                (4, "close"),               // I knew what came next.
                (5, "keeper"),              // In the record?
                (6, "her"),                 // Before they answered.
                (7, "two"));                // Then you have brought a question we cannot answer for you.
            // she takes the rune itself, out of the ruin, into her case beside the others
            yield return RuneTake.Take("Europa", 2, Seven, Cam, Rune, RuneHolder, "qf45_09", EuropaState.AwardRecord, 0.34f);
            Log($"Europa's record: awards {EuropaState.RecordAwards} (must be 1); the socket is empty from now on");
            yield return TalkWithKeeper("EUR_15", "qf45_08", (8, "keeper"));       // Carry it somewhere it can be heard.
            yield return Wait(0.4f);
            // she mounts for the ride home (a cut)
            Shoot(EuropaLayout.DaisCentre + new Vector3(9f, 4f, 10f), EuropaLayout.DaisCentre + Vector3.up * 1.4f, 50f, 0.01f);
            Bike.Place(EuropaLayout.RuneView + Vector3.forward * 0.6f, 30f); Bike.Mount();
            yield return Wait(0.9f);
            if (Keeper != null) Keeper.TalkTo(HerEyes, Keeper.Nose);
        }

        // ---------------------------------------------------------------- (9) home: up out of the water to the saucer
        /// <summary>Section 16. Before: a fade under water, then she already stood on the shelf beside an empty bike (the ride out, the
        /// surface and getting off were never shown). Now she rides up the passage, out through the hole in the ice (spray, the nose
        /// up), levels out and settles below the saucer facing the way she rides; she gets off at a cut.</summary>
        IEnumerator RideOutOfTheWater()
        {
            var d = EuropaLayout.Dive; var land = EuropaLayout.SaucerAt; var stop = EuropaLayout.BikeDown + Vector3.up * 0.6f;
            var ctrl = new List<Vector3> { d[3], d[2], d[1], d[0] + new Vector3(0.4f, 0.5f, 0f), new Vector3(3.6f, 0.9f, 4.6f), stop };
            var rail = new List<Vector3>();
            for (int i = 0; i < ctrl.Count - 1; i++)
            {
                var p0 = ctrl[Mathf.Max(0, i - 1)]; var p1 = ctrl[i]; var p2 = ctrl[i + 1]; var p3 = ctrl[Mathf.Min(ctrl.Count - 1, i + 2)]; int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.4f));
                for (int k = 0; k < n; k++) { float u = k / (float)n, u2 = u * u, u3 = u2 * u; rail.Add(0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (3f * p1 - p0 - 3f * p2 + p3) * u3)); }
            }
            rail.Add(stop);
            var acc = new float[rail.Count]; for (int i = 1; i < rail.Count; i++) acc[i] = acc[i - 1] + Vector3.Distance(rail[i - 1], rail[i]);
            float len = acc[rail.Count - 1];
            Vector3 At(float s, out Vector3 dir) { int i = 1; while (i < rail.Count - 1 && acc[i] < s) i++; dir = (rail[i] - rail[i - 1]).normalized; return Vector3.Lerp(rail[i - 1], rail[i], Mathf.InverseLerp(acc[i - 1], acc[i], s)); }
            StopAutoSwim(); Bike.ScriptDriven = true; Bike.Rails = true;
            var clamp0 = Bike.SwimClamp; Bike.SwimClamp = p => p;                     // (the swim volume ends at the hole: it held the bike 3.7 m short)
            At(0.1f, out var dir0); Bike.Place(rail[0], Quaternion.LookRotation(Flat(dir0)).eulerAngles.y);
            if (!Bike.Riding) Bike.Mount();
            // from the shelf, looking at the hole with the saucer's rim above
            var camAt = new Vector3(9.5f, 2.3f, -3.5f);
            Shoot(camAt, EuropaLayout.OpeningAt + Vector3.up * 0.3f, 52f, 0.01f);
            StartCoroutine(UI.Fade(0f, 0.8f));
            float s0 = 0f, speed = 9f, worst = 0f, worstTurn = 0f; bool splash = false, sh1 = false, sh2 = false, sh3 = false; var last = rail[0];
            while (s0 < len - 0.02f)
            {
                float left = len - s0; speed = Mathf.MoveTowards(speed, Mathf.Clamp(left * 1.1f, 0.35f, 10f), 9f * Time.deltaTime);
                s0 = Mathf.Min(len, s0 + speed * Time.deltaTime);
                var p = At(s0, out var dir); var fl = Flat(dir);
                float y = Bike.transform.eulerAngles.y, want = fl.sqrMagnitude > 0.02f ? Quaternion.LookRotation(fl).eulerAngles.y : y, ny = Mathf.MoveTowardsAngle(y, want, 110f * Time.deltaTime);
                worstTurn = Mathf.Max(worstTurn, Mathf.Abs(Mathf.DeltaAngle(y, ny)) / Mathf.Max(1e-3f, Time.deltaTime)); worst = Mathf.Max(worst, (p - last).magnitude); last = p;
                Bike.RailSpeed = speed; Bike.RailPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg, -HoverBike.MaxPitchDeg, HoverBike.MaxPitchDeg) * Mathf.Clamp01(left / 4f); Bike.RailLean = Mathf.Clamp(-Mathf.DeltaAngle(y, want) * 0.5f, -12f, 12f);
                Bike.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, ny, 0f));
                if (!splash && p.y > EuropaLayout.WaterY - 0.4f) { splash = true; AudioKit.Play("water_slosh", p, 1f, 0f, AudioKit.Bus.Sfx, 60f); if (Ruptures != null) { Ruptures.transform.position = new Vector3(p.x, EuropaLayout.WaterY, p.z); Ruptures.Emit(140); } }
                Cam.Shot(camAt, Vector3.Lerp(EuropaLayout.OpeningAt + Vector3.up * 0.3f, p + Vector3.up * 0.5f, Mathf.Clamp01((p.y + 4f) / 4f)), 0.35f, false, 52f);
                if (!sh1 && p.y > -1.2f) { sh1 = true; ImageGate.Expect(Bike.transform, "the bike coming up through the hole in the ice", 0f, "qf45_09d"); StartCoroutine(Shot("qf45_09d_up_through_the_ice")); }
                if (!sh2 && s0 > len - 7f) { sh2 = true; ImageGate.Expect(Bike.transform, "the bike over the ice", 0f, "qf45_09e"); StartCoroutine(Shot("qf45_09e_over_the_ice_to_the_saucer")); }
                yield return null;
            }
            Bike.RailPitch = 0f; Bike.RailLean = 0f; Bike.RailSpeed = 0f;
            yield return Wait(0.5f);
            if (!sh3) { ImageGate.Expect(Bike.transform, "the bike settled below the saucer", 0f, "e33_"); Shoot(land + new Vector3(17f, 3.4f, 11f), land + new Vector3(3f, 2.0f, 0f), 50f, 0.01f); yield return Wait(0.6f); yield return Shot("e33_wide_saucer_above_the_ice"); }
            float yaw = Bike.transform.eulerAngles.y;
            Log($"EUROPA EXIT (QF45 9): ridden up out of the water ({len:0} m, largest step {worst:0.00} m a frame, fastest turn {worstTurn:0} deg/s), settled at {Bike.transform.position} facing {yaw:0} deg the way she rode");
            // she gets off at the cut to the hold
            Bike.Rails = false; Bike.SwimClamp = clamp0; Bike.ScriptDriven = Auto;
            Bike.DismountTo(EuropaLayout.SevenDown + new Vector3(1.9f, 0f, 1.3f), Vector3.left);
            Bike.Place(EuropaLayout.BikeDown, yaw);
            Seven.Place(EuropaLayout.SevenDown + new Vector3(1.9f, 0f, 1.3f), Vector3.left); Seven.Lock(true);
        }
    }
}
