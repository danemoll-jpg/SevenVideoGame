using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 - Dan's small fixes, Europa:
    ///  (9) his drill rig's escape bores through the dock's outer wall - ice over rock in the base's riveted frame (no longer QF40's
    ///      Strata courses, which read as brick) - and the bore is cut round the rig's real size (the rig + him at the levers, measured
    ///      after TunnelerDrillRig.Fit) plus a margin: it grows with the cone as he drives in, ice breaking out of it, and leaves a dark
    ///      ribbed tunnel. BoreFit checks the rig against the hole and the tunnel at every frame (BORE FIT).
    ///  (10) the base blows up with her well clear: she bursts out of the escape tunnel, races ~300 m out into open water, turns and
    ///      looks back; a beat of silence; a blinding flash from the core, the base breaking up in a chain of flashes, a huge shockwave
    ///      ring racing out through the water past her (the bike rocks, the light washes over her), cracks across the ice ceiling, the
    ///      boom arriving after the flash. Why it was "right up on it": QF13's staging blew the base while she sat in its access bay
    ///      (a white blast 40 m away) and then put the fireball and the pressure wave in the tunnel mouth right behind her.
    /// </summary>
    public partial class EuropaDirector
    {
        /// <summary>QF69 (9): the dock's outer wall and the bore cut in it (built by FightDemoBuilderEuropaQF69.EuropaDockWall).</summary>
        public EuropaBore DockBore;
        /// <summary>QF69 (10): the base's superstructure seen from outside + the blast's pieces (FightDemoBuilderEuropaQF69.EuropaBaseExterior).</summary>
        public EuropaBaseBlast BaseBlast;
        bool _qf69Watched;

        // ------------------------------------------------------------------------------------------ (9) the rig bores out
        IEnumerator RigBoresOut(TunnelerDrillRig drig, Vector3 camAt)
        {
            var dk = EuropaLayout.TunnelerDock; var north = Vector3.forward;
            drig.Fit(Tunneler);
            var rp = TunnelerCraft.position;
            Shoot(new Vector3(dk.x + 4.2f, dk.y + 2.4f, rp.z - 3.2f), rp + Vector3.up * 1.8f, 50f, 0.01f);   // a cut, from the dock's side
            drig.Board(Tunneler);
            ImageGate.Expect(Tunneler, "Tunneler at the levers of his drill rig", 0f, "qf64_05a");
            yield return Wait(0.5f);
            yield return Shot("qf64_05a_tunneler_boards_his_drill_rig");

            float wallZ = dk.z + EuropaLayout.TunnelerIceZ;
            var bore = DockBore;
            // the rig's real cross-section (him at the levers included), measured in the wall's plane
            var ext = BoreFit.Measure(drig, new Vector3(0f, 0f, wallZ), north, out float rNeed);
            var mid = ext.Mid;                                                  // world x / y of the cross-section's centre
            float margin = 0.35f, rFinal = rNeed + margin;
            float rear = rp.z - (wallZ + ext.A0), front = (wallZ + ext.A1) - rp.z;   // the rig's extent behind / ahead of its origin
            var end = new Vector3(rp.x, rp.y, wallZ + rear + 2.5f);              // its rear 2.5 m inside the tunnel
            float depth = end.z + front - wallZ + 3f;
            Vector3 centreW = new Vector3(mid.x, mid.y, wallZ);
            if (bore != null)
            {
                var lc = bore.transform.InverseTransformPoint(centreW);
                bore.Prepare(new Vector2(lc.x, lc.y), rFinal, depth);
                BoreFit.Next = new BoreFit.Opening
                {
                    Where = "Europa: the dock's outer wall (EUR_11)", Point = centreW, Axis = north, Round = true,
                    Open = () => bore.Radius, Tube = rFinal, TubeDepth = depth, Grow = need => bore.Grow(need),
                };
            }
            Log($"BORE FIT (QF69 9) Europa: the rig + him measured {ext.W:0.00} m wide x {ext.H:0.00} m tall x {ext.L:0.00} m long; the bore centred at ({mid.x:0.00}, {mid.y - dk.y:0.00} m up), radius {rNeed:0.00} + {margin:0.00} = {rFinal:0.00} m (rc27: a fixed 1.45 m), the tunnel {depth:0.0} m deep; {(bore == null ? "NO WALL WIRED" : "the wall is the ice-over-rock face in its riveted frame")}");

            Shoot(camAt, Vector3.Lerp(rp, centreW, 0.6f) + Vector3.up * 1.2f, 52f, 0.01f);   // back across the window: the rig, the ice ahead of it
            ImageGate.Expect(TunnelerCraft, "his drill rig boring into the ice wall", 0f, "qf64_05b");
            bool shot = false, growShot = false; float lastChunk = 0f;
            // ice chunks breaking out of the wall while the hole grows (the escape's debris pieces dressed in the wall's ice)
            var dressed = DressDebrisAsIce();
            IEnumerator Watch()
            {
                float t0 = Time.time;
                while (!shot || bore != null && bore.Radius < rFinal - 0.01f && Time.time - t0 < 8f)
                {
                    if (!shot && Time.time - t0 > 1.6f) { shot = true; StartCoroutine(Shot("qf64_05b_the_rig_bores_into_the_ice")); }
                    if (bore != null && bore.Opened && Time.time - lastChunk > 0.3f)
                    {
                        lastChunk = Time.time; float a = Random.Range(0f, Mathf.PI * 2f);
                        ThrowDebris(bore.CentreWorld + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * bore.Radius + Vector3.back * 0.8f, 6f, 2);
                    }
                    if (!growShot && bore != null && bore.Radius > rFinal * 0.6f)
                    {
                        growShot = true; ImageGate.ExpectPoint(bore.CentreWorld + Vector3.back * 0.4f, "the bore opening round his drill cone", 0f, "qf69_09a");
                        StartCoroutine(Shot("qf69_09a_the_bore_grows_round_the_cone"));
                    }
                    yield return null;
                }
            }
            StartCoroutine(Watch());
            yield return drig.Bore(rp, end, 4.6f, 0.9f, 0f, wallZ - rp.z, () => { CameraShake.Quake(0.6f, 0.8f); ThrowDebris(centreW + Vector3.back * 0.6f, 9f, 8); });
            if (bore != null) bore.Finish();
            var fit = BoreFit.Last;
            yield return Wait(0.6f);
            RestoreDebris(dressed);
            // into the tunnel it left: from the dock, low and to the side, looking down the bore
            Shoot(new Vector3(dk.x + 3.4f, dk.y + 1.9f, wallZ - 6.5f), centreW + north * 3f, 50f, 0.01f);
            ImageGate.ExpectPoint(centreW + Vector3.back * 0.3f, "the round, ribbed tunnel his rig bored, frost on its rim", 0f, "qf69_09b");
            yield return Wait(0.4f);
            yield return Shot("qf69_09b_the_bore_tunnel_rig_sized");
            Shoot(camAt, centreW + Vector3.up * 0.4f, 52f, 0.01f);
            ImageGate.ExpectPoint(centreW + Vector3.back * 0.3f, "the bore his rig left in the ice", 0f, "qf64_05c");
            yield return Wait(0.3f);
            yield return Shot("qf64_05c_the_bore_in_the_ice");
            // the shutter comes down over the empty dock
            AudioKit.Play("barrier_close", EuropaLayout.WindowSpot, 0.8f, 0f, AudioKit.Bus.Sfx, 40f);
            if (WindowShutter != null) StartCoroutine(Drop(WindowShutter));
            yield return Wait(1.2f);
            Log($"EUR_11 (QF69 9): he boarded his drill rig on screen and it bored out through the dock's outer wall (ice over rock, riveted frame) - the hole grew with the cone to {(bore != null ? bore.Radius : 0f):0.00} m (the rig needed {rNeed:0.00} m), a ribbed tunnel {depth:0.0} m deep behind it; BORE FIT {(fit == null ? "NOT MEASURED" : fit.Pass ? "PASS" : $"FAIL ({fit.Bad} frames, worst {fit.Worst:0.00} m)")}");
        }

        List<(Renderer r, Material m)> DressDebrisAsIce()
        {
            var l = new List<(Renderer, Material)>();
            var ice = DockBore != null && DockBore.Ice != null ? DockBore.Ice.GetComponent<Renderer>().sharedMaterial : null;
            if (ice == null || EscapeDebris == null) return l;
            foreach (var d in EscapeDebris) if (d != null) foreach (var r in d.GetComponentsInChildren<Renderer>(true)) { l.Add((r, r.sharedMaterial)); r.sharedMaterial = ice; }
            return l;
        }
        void RestoreDebris(List<(Renderer r, Material m)> l) { foreach (var (r, m) in l) if (r != null) r.sharedMaterial = m; }

        // ------------------------------------------------------------------------------------------ (10) clear of the base, then it blows
        /// <summary>Out of the tunnel's mouth (the chase front dies in it behind her, the entrance caves in), racing away into open water
        /// until the base is a distant shape (~300 m), slowing, turning to look back.</summary>
        IEnumerator BurstOutAndClear()
        {
            var bb = BaseBlast; Vector3 core = bb != null ? bb.CorePos : EuropaLayout.BlastCore;
            var mouth = EuropaLayout.EscapeMouth; var at = EuropaLayout.BlastWatchAt;
            // the chase front dies in the mouth behind her: a burst of rubble and bubbles, the entrance caves in
            if (EscapeBlast != null) EscapeBlast.gameObject.SetActive(false);
            if (Ruptures != null) { Ruptures.transform.position = mouth; Ruptures.Emit(220); }
            AudioKit.Play("europa_rupture", mouth, 1f, 0.05f, AudioKit.Bus.Sfx, 200f);
            ThrowDebris(mouth, 8f, 6);
            var p0 = Bike.transform.position; var t0d = Bike.transform.forward;
            var awayEnd = Flat(at - core).normalized;
            float chord = Vector3.Distance(p0, at);
            Vector3 H(float u) { float u2 = u * u, u3 = u2 * u; return (2f * u3 - 3f * u2 + 1f) * p0 + (u3 - 2f * u2 + u) * chord * t0d + (-2f * u3 + 3f * u2) * at + (u3 - u2) * chord * awayEnd; }
            var pts = new List<Vector3>(); var acc = new List<float>(); for (int i = 0; i <= 200; i++) { pts.Add(EuropaLayout.SwimClamp(H(i / 200f), 1.3f)); acc.Add(i == 0 ? 0f : acc[i - 1] + Vector3.Distance(pts[i - 1], pts[i])); }
            float total = acc[acc.Count - 1];
            Vector3 At(float s, out Vector3 dir) { int i = 1; while (i < pts.Count - 1 && acc[i] < s) i++; float u = Mathf.InverseLerp(acc[i - 1], acc[i], s); dir = (pts[i] - pts[i - 1]).normalized; return Vector3.Lerp(pts[i - 1], pts[i], u); }
            // the way out is checked clear of the level (the rail ignores collision)
            string blocked = null; for (int i = 1; i < pts.Count && blocked == null; i += 5) if (RideProbe.Crosses(pts[Mathf.Max(0, i - 5)] + Vector3.up * 0.6f, pts[i] + Vector3.up * 0.6f, HoverBike.IgnoreRoots, null, true, out var what)) blocked = what;
            float s0 = 0f, speed = Mathf.Max(14f, Bike.RailSpeed), t0 = Time.time; string frame = null; bool caved = false, outShot = false, clearShot = false;
            while (s0 < total - 0.05f && Time.time - t0 < 20f)
            {
                float left = total - s0;
                speed = Mathf.MoveTowards(speed, left > 30f ? 23f : Mathf.Lerp(3f, 23f, left / 30f), 10f * Time.deltaTime);
                s0 += speed * Time.deltaTime;
                var p = At(s0, out var dir);
                Bike.RailSpeed = speed; Bike.RailPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg, -HoverBike.MaxPitchDeg, HoverBike.MaxPitchDeg);
                var fl = Flat(dir); float yawNow = Bike.transform.eulerAngles.y, yawWant = fl.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(fl).eulerAngles.y : yawNow;
                Bike.RailLean = Mathf.Clamp(-Mathf.DeltaAngle(yawNow, yawWant) * 6f, -18f, 18f);
                Bike.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, Mathf.MoveTowardsAngle(yawNow, yawWant, 120f * Time.deltaTime), 0f));
                if (!caved && Time.time - t0 > 0.6f) { caved = true; if (EscapeCollapse != null) EscapeCollapse.gameObject.SetActive(true); }
                // the chase framing out of the mouth, then ahead of her looking back: the base falling away behind her
                string want = s0 < total * 0.45f ? "chase" : "front";
                var b = Bike.transform; Vector3 cp, lk;
                if (want == "chase") { cp = b.position - b.forward * 6.5f + Vector3.up * 1.8f; lk = b.position + b.forward * 6f + Vector3.up * 0.5f; }
                else { cp = b.position + b.forward * 9f + Vector3.up * 1.4f + b.right * 1.8f; lk = b.position + Vector3.up * 0.8f - b.forward * 2f; }
                Cam.Shot(EuropaLayout.SwimClamp(cp, 1.3f), lk, frame != want ? 0.01f : 0.15f, frame != want, 58f);
                if (frame != want) Log($"BLAST STAGING (QF69 10): {want} framing at {s0:0} m of {total:0} - {Vector3.Distance(b.position, core):0} m from the base's core");
                frame = want;
                if (!outShot && Time.time - t0 > 0.5f) { outShot = true; ImageGate.Expect(Seven.transform, "7 bursting out of the escape tunnel", 0f, "qf69_10_0"); StartCoroutine(Shot("qf69_10_00_out_of_the_tunnel")); }
                if (!clearShot && s0 > total * 0.75f) { clearShot = true; ImageGate.Expect(Seven.transform, "7 racing clear, the base a distant shape behind her", 0f, "qf69_10_0"); StartCoroutine(Shot("qf69_10_01_racing_clear_of_the_base")); }
                yield return null;
            }
            // she slows to a stop and turns to look back at the base
            Bike.RailSpeed = 0f; Bike.RailLean = 0f; Bike.RailPitch = 0f;
            float y0 = Bike.transform.eulerAngles.y, y1 = Quaternion.LookRotation(Flat(core - Bike.transform.position)).eulerAngles.y;
            var her = Bike.transform.position; var away = Flat(her - core).normalized; var side = Vector3.Cross(Vector3.up, away);
            Shoot(EuropaLayout.SwimClamp(her + away * 5.5f + Vector3.up * 1.7f + side * 1.6f, 1.3f), core + Vector3.up * 6f, 46f, 1.2f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f) { Bike.RailLean = Mathf.Sin(t * Mathf.PI) * -14f; Bike.transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(y0, y1, Mathf.SmoothStep(0f, 1f, t)), 0f); yield return null; }
            Bike.transform.rotation = Quaternion.Euler(0f, y1, 0f); Bike.RailLean = 0f;
            ImageGate.Expect(Seven.transform, "7 on the bike, looking back at the distant base", 0f, "qf69_10a");
            yield return Wait(0.5f);
            yield return Shot("qf69_10a_she_looks_back");
            Log($"BLAST STAGING (QF69 10): she burst out of the tunnel and rode {total:0} m into open water in {Time.time - t0:0.0} s, stopped and turned to look back - {Vector3.Distance(Bike.transform.position, core):0} m from the base's core ({Flat(Bike.transform.position - core).magnitude:0} m across; rc27: ~6 m from the fireball at the mouth); the way out {(blocked == null ? "clear of the level" : $"CROSSES '{blocked}'")}");
        }

        /// <summary>The base blows, seen from where she stopped: the silence, the flash, the base breaking up, the ring passing her, quiet.</summary>
        IEnumerator BaseBlows()
        {
            var bb = BaseBlast; var cam = Cam.GetComponent<Camera>();
            Vector3 core = bb != null ? bb.CorePos : EuropaLayout.BlastCore;
            var her = Bike.transform.position; float D = Flat(her - core).magnitude, D3 = Vector3.Distance(her, core);
            var away = Flat(her - core).normalized; var side = Vector3.Cross(Vector3.up, away);
            // a beat of silence
            MusicSystem.Silence("the beat before the base blows (QF69 10)", 9f);
            yield return Wait(1.5f);
            // the flash: the core, then the whole frame white for a moment
            float tf = Time.time;
            if (bb != null) StartCoroutine(bb.FlashOut(cam, 1.6f));
            StartCoroutine(UI.Fade(0.95f, 0.05f, 1f));
            ImageGate.ExpectPoint(core, "the flash from the base's core", 0f, "qf69_10b");
            yield return Wait(0.07f);
            StartCoroutine(Shot("qf69_10b_the_flash_to_white"));
            yield return Wait(0.1f);
            StartCoroutine(UI.Fade(0f, 1.1f, 1f));
            // the boom arrives after the flash (far away: sound is slower than light, even in water)
            IEnumerator Boom()
            {
                yield return Wait(0.9f);
                var s = AudioKit.Play("europa_blast_far", null, 1f);
                if (s == null) { s = AudioKit.Play("europa_demolition", null, 1f); if (s != null) s.pitch = 0.72f; }
                Log($"BLAST STAGING (QF69 10): the boom {(s != null ? $"'{s.clip.name}'" : "(no clip)")} {Time.time - tf:0.00} s after the flash");
            }
            StartCoroutine(Boom());
            // the billowing ball of bubbles + debris (the escape's blast body, grown, its halo left off), the bubbles
            var ball = EscapeBlast; Light ballLight = ball != null ? ball.GetComponentInChildren<Light>(true) : null; Renderer halo = null;
            if (ball != null) { ball.gameObject.SetActive(true); ball.position = core; ball.localScale = Vector3.one * 0.5f; var h = ball.Find("BlastHalo"); halo = h != null ? h.GetComponent<Renderer>() : null; if (halo != null) halo.enabled = false; }
            ParticleSystem.MinMaxCurve size0 = default; float rad0 = 0f;
            if (Ruptures != null) { var mn = Ruptures.main; size0 = mn.startSize; mn.startSize = new ParticleSystem.MinMaxCurve(3f, 10f); var sh = Ruptures.shape; rad0 = sh.radius; sh.radius = 22f; Ruptures.transform.position = core; Ruptures.Emit(500); }
            ThrowDebris(core, 30f, 16);
            // the ring: out through the water, past her and on; the base breaking up behind it; cracks running across the ice ceiling
            float ringSpeed = 125f, r = 15f, tR = 0f; bool mid = false, passed = false, passShot = false; float passedAt = -1f;
            int nBursts = bb != null && bb.Pieces != null ? bb.Pieces.Length : 0; int burst = 0;
            float tb = 0f; float maxR = D + 170f; float camShake = 0f;
            while (r < maxR)
            {
                float dt = Time.deltaTime; tR += dt; tb += dt;
                r = 15f + ringSpeed * tR;
                float bright = r < D + 50f ? 1f : Mathf.Clamp01(1f - (r - D - 50f) / 120f);
                if (bb != null)
                {
                    bb.RingAt(r, bright, her);
                    bb.BreakUp(Mathf.Clamp01(tb / 6f));
                    bb.CracksTo(Mathf.FloorToInt(Mathf.Clamp01((tb - 0.25f) / 2.6f) * (bb.Cracks != null ? bb.Cracks.Length : 0) + 0.001f));
                    if (burst < nBursts * 2 && tb > 0.2f + burst * 0.32f) { var pc = bb.Pieces[burst % nBursts]; if (pc != null) StartCoroutine(bb.Burst(burst, pc.position + Vector3.up * (4f + (burst % 3) * 3f), cam, 18f + (burst % 3) * 8f)); burst++; }
                }
                if (ball != null) { float u = Mathf.Clamp01(tb / 3.5f); ball.localScale = Vector3.one * Mathf.Lerp(0.5f, 6f, Mathf.Sqrt(u)); ball.position = core + Vector3.up * 22f * u; ball.rotation = Quaternion.LookRotation(ball.position - cam.transform.position); }
                if (ballLight != null) ballLight.intensity = Mathf.Lerp(40f, 8f, Mathf.Clamp01(tb / 3f));
                if (Ruptures != null && Mathf.Repeat(tb, 0.2f) < dt && tb < 3f) { Ruptures.transform.position = core + Random.insideUnitSphere * 20f + Vector3.up * 10f; Ruptures.Emit(80); }
                if (!mid && r > D * 0.55f)
                {
                    mid = true; var ringPt = new Vector3(core.x, her.y, core.z) + away * r;
                    ImageGate.ExpectPoint(ringPt, "the shockwave ring racing out through the water", 0f, "qf69_10c");
                    StartCoroutine(Shot("qf69_10c_the_ring_mid_expansion"));
                }
                if (!passed && r >= D - 4f)
                {
                    // it reaches her: the bike rocks, the camera shakes, the light washes over her
                    passed = true; passedAt = Time.time - tf;
                    AudioKit.Play("europa_pressure_wave", null, 1f); CameraShake.Quake(1.4f, 1.2f); camShake = 1f;
                    StartCoroutine(UI.Fade(0.32f, 0.08f, 1f));
                    StartCoroutine(Rock(away, 2.2f));
                }
                if (passed && !passShot && Time.time - tf - passedAt > 0.3f)
                {
                    passShot = true; StartCoroutine(UI.Fade(0f, 0.7f, 1f));
                    ImageGate.Expect(Seven.transform, "the ring passing her, the bike rocking", 0f, "qf69_10d");
                    StartCoroutine(Shot("qf69_10d_the_ring_passes_her"));
                }
                if (camShake > 0f) camShake -= dt;
                yield return null;
            }
            if (bb != null) bb.RingAt(0f, 0f, her);
            // the debris settling, the dark silhouette of what is left
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                if (bb != null) bb.BreakUp(Mathf.Clamp01((tb + t) / 6f));
                if (ball != null) { ball.localScale = Vector3.one * Mathf.Lerp(6f, 0.01f, t / 2.2f); ball.rotation = Quaternion.LookRotation(ball.position - cam.transform.position); }
                if (ballLight != null) ballLight.intensity = Mathf.Lerp(8f, 0f, t / 2.2f);
                yield return null;
            }
            if (bb != null) bb.BreakUp(1f);
            if (ball != null) { ball.gameObject.SetActive(false); if (halo != null) halo.enabled = true; }
            if (Ruptures != null) { var mn = Ruptures.main; mn.startSize = size0; var sh = Ruptures.shape; sh.radius = rad0; }
            Shoot(EuropaLayout.SwimClamp(her + away * 7f + Vector3.up * 3f - side * 2.5f, 1.3f), core + Vector3.up * 4f, 44f, 0.01f);
            ImageGate.ExpectPoint(core + Vector3.up * 4f, "the dark silhouette of what is left of the base", 0f, "qf69_10e");
            yield return Wait(0.5f);
            yield return Shot("qf69_10e_what_is_left_of_the_base");
            Bike.Rails = false;
            _qf69Watched = true;
            Log($"BLAST STAGING (QF69 10): the base blew with her {D3:0} m from its core ({D:0} m across, stopped, facing it) - the flash, {burst} secondary flashes as it broke up, cracks across the ice ceiling, the boom ~0.9 s after the flash; the shockwave ring ({ringSpeed:0} m/s) passed her {passedAt:0.0} s after the flash and died {maxR:0} m out; nobody in it (the Scree on the transports, Tunneler gone)");
        }
        /// <summary>The bike rocks as the ring passes (it stays on its rail: a roll and a short push away from the base, back again).</summary>
        IEnumerator Rock(Vector3 away, float secs)
        {
            var p0 = Bike.transform.position;
            for (float t = 0f; t < secs; t += Time.deltaTime)
            {
                float u = t / secs, k = (1f - u) * (1f - u);
                Bike.RailLean = Mathf.Sin(t * 9f) * 22f * k;
                Bike.transform.position = p0 + away * 1.6f * Mathf.Sin(Mathf.Min(1f, u * 2.5f) * Mathf.PI) * k + Vector3.up * Mathf.Sin(t * 7f) * 0.35f * k;
                yield return null;
            }
            Bike.transform.position = p0; Bike.RailLean = 0f;
        }
    }
}
