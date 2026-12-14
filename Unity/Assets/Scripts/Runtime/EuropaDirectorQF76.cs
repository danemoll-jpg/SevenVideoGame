using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF76 (3) - Dan: "make the explosion chase her out of the tunnel", action-movie style. The fireball (<see cref="EscapeFireball"/>)
    /// fills the escape tunnel 3-6 m behind her the whole way - gaining on her, falling back a little, never lost - and the camera looks
    /// back past her at it: a low chase framing ahead of the bike, quick cuts to her face lit by it, one shot from the side. She bursts out
    /// of the mouth, it blasts out right behind her, the shove throws the bike forward, and it falls behind as she rides clear.
    /// Until QF75 the blast trailed 13-18 m behind and half the framings looked ahead (it was in 95 of 345 frames).
    /// Check: BLAST CHASE - its distance behind her every second (3-6 m, never over ~8) and the share of frames it is in view (>= 80 %).
    /// </summary>
    public partial class EuropaDirector
    {
        public EscapeFireball Fire;
        float _fireFront, _fireTotal; string _fireCam; float _fireSide = 1f;
        static readonly bool EscapeSeq = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-escapeseq") >= 0;

        /// <summary>How much of the fire front is in the picture: its middle and four points round it (3 of 5 = in view).</summary>
        bool FireInView(Vector3 at, Vector3 dir)
        {
            var cam = Cam.GetComponent<Camera>(); var r = Vector3.Cross(Vector3.up, dir).normalized; var u = Vector3.Cross(dir, r); int n = 0;
            foreach (var p in new[] { at, at + r * 3f, at - r * 3f, at + u * 3f, at - u * 3f }) { var v = cam.WorldToViewportPoint(p); if (v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f) n++; }
            return n >= 3;
        }
        Vector3 FaceLightAt(Transform head, Vector3 dir) => head.position + dir * 1.5f + Vector3.Cross(Vector3.up, dir).normalized * (1.1f * _fireSide) + Vector3.up * 0.35f;

        delegate Vector3 RailFn(float s, out Vector3 dir);

        IEnumerator FireChase(RailFn railAt, float railLen, System.Func<float, Vector3> onPath, System.Func<Vector3, float> along, float total)
        {
            Bike.Rails = true; _fireTotal = total;
            Log($"BLAST CHASE (QF76 3): the fireball {(Fire != null ? $"on, {Fire.Strips.Length} wall lamps ahead of it" : "MISSING - not wired")}");
            if (Fire == null) yield break;
            var pts = EuropaLayout.Escape; var endDir = (pts[pts.Length - 1] - pts[pts.Length - 2]).normalized;
            Vector3 Path(float s) => s <= total ? onPath(s) : pts[pts.Length - 1] + endDir * (s - total);
            Vector3 Rail(float s, out Vector3 d) { if (s <= railLen) return railAt(s, out d); var p = railAt(railLen, out d); return p + d * (s - railLen); }
            Fire.Begin(Path, along);
            if (EscapeBlast != null) EscapeBlast.gameObject.SetActive(false);
            AudioKit.Play("europa_fireball_burst", Path(-6f), 0.9f, 0.05f, AudioKit.Bus.Sfx, 120f);
            var fell = new bool[EscapeSupports != null ? EscapeSupports.Length : 0];
            if (EscapeSupports != null) foreach (var s in EscapeSupports) if (s != null) s.gameObject.SetActive(false);   // they fall in during the ride
            bool saidJunction = false, saidNext = false, saidKeep = false, shotBack = false, shotFace = false, shotSide = false;
            float railS = 0f, speed = Mathf.Max(13f, Bike.Speed), t0 = Time.time, gap = 7.4f, shake = 0f, rupture = 0f, sec = 1f; string frame = null; float frameAt = 0f;
            float minGap = 99f, maxGap = 0f; int inView = 0, frames = 0; var each = new System.Text.StringBuilder(); var head = Seven.Bone(HumanBodyBones.Head);
            while (railS < railLen - 0.5f && Time.time - t0 < 60f)
            {
                float dt = Time.deltaTime, t = Time.time - t0;
                speed = Mathf.MoveTowards(speed, Mathf.Lerp(18f, 23.5f, railS / railLen) + 1.2f * Mathf.Sin(t * 1.7f), 12f * dt);
                railS = Mathf.Min(railLen, railS + speed * dt);
                var rp = railAt(railS, out var rdir);
                Bike.RailSpeed = speed;
                Bike.RailPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(rdir.y, -1f, 1f)) * Mathf.Rad2Deg, -HoverBike.MaxPitchDeg, HoverBike.MaxPitchDeg);
                var fl = Flat(rdir); float yawNow = Bike.transform.eulerAngles.y, yawWant = fl.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(fl).eulerAngles.y : yawNow;
                Bike.RailLean = Mathf.Clamp(-Mathf.DeltaAngle(yawNow, yawWant) * 6f, -18f, 18f) + 3f * Mathf.Sin(t * 13f) * (0.4f + 0.6f * railS / railLen);
                Bike.transform.SetPositionAndRotation(rp, Quaternion.Euler(0f, Mathf.MoveTowardsAngle(yawNow, yawWant, 160f * dt), 0f)); Seven.RideSeat(Bike);   // she was seated before this step: move her with it, or she trails the saddle by a frame (0.4 m at 20 m/s)
                // the fire: it closes to a bike's length or two and stays there, surging and dropping back
                float me = along(rp); gap = Mathf.MoveTowards(gap, 4.6f + 0.85f * Mathf.Sin(t * 1.9f) + 0.35f * Mathf.Sin(t * 4.3f + 1f), 5f * dt);
                _fireFront = me - gap; minGap = Mathf.Min(minGap, gap); maxGap = Mathf.Max(maxGap, gap);
                // the framing: back past her at the fire / her face / one from the side
                string want = railS < 40f ? "back" : railS < 60f ? "face" : railS < 100f ? "back2" : railS < 124f ? "side" : railS < 156f ? "back" : railS < 174f ? "face" : "back2";
                if (want != frame) { frameAt = Time.time; _fireSide = want == "back2" ? -1f : 1f; Log($"escape (QF76 3): cut to the {want} framing at {railS:0} m, the fire {gap:0.0} m behind her"); }
                {
                    var b = Bike.transform; Vector3 cp, lk; float fov; var right = Vector3.Cross(Vector3.up, rdir).normalized;
                    if (want == "face") { var h = head != null ? head.position : b.position + Vector3.up * 1.4f; cp = h + rdir * 0.95f + right * 1.3f * _fireSide + Vector3.up * 0.28f; lk = h - rdir * 0.42f + Vector3.up * 0.02f; fov = 46f; }
                    else if (want == "side") { cp = b.position + rdir * 2.4f + right * 2.9f * _fireSide + Vector3.up * 0.9f; lk = b.position - rdir * 2.2f + Vector3.up * 0.6f; fov = 64f; }
                    else { var c = Rail(railS + 4.6f, out var cd); var cr = Vector3.Cross(Vector3.up, cd).normalized; cp = c + cr * 1.35f * _fireSide + Vector3.down * 0.25f; lk = b.position + Vector3.up * 0.95f - rdir * 2.5f; fov = 58f; }
                    if (want != "face") cp = EuropaLayout.SwimClamp(cp, 1.3f);
                    _fireCam = want; Cam.Shot(cp, lk, 0.01f, want != frame, fov);
                    frame = want;
                    Fire.Chase(_fireFront, me, rp + Vector3.up * 0.7f, cp, head != null ? FaceLightAt(head, rdir) : rp, railS / railLen);
                }
                if (Time.time > shake) { shake = Time.time + 0.7f; CameraShake.Quake(1.1f, Mathf.Lerp(0.18f, 0.42f, railS / railLen)); }
                if (Time.time > rupture && Ruptures != null) { rupture = Time.time + 0.2f; Ruptures.transform.position = Path(_fireFront + 1f); Ruptures.Emit(3); AudioKit.Play("europa_rupture", Path(_fireFront), 0.5f, 0.2f, AudioKit.Bus.Sfx, 80f); }
                frames++; if (FireInView(Path(_fireFront), (Path(_fireFront + 1f) - Path(_fireFront - 1f)).normalized)) inView++;
                if (t >= sec) { each.Append($"{(each.Length > 0 ? ", " : "")}{sec:0} s {gap:0.0} m"); Log($"BLAST CHASE (QF76 3): {sec:0} s - the fire front {gap:0.0} m behind her, {railS:0} of {railLen:0} m, {speed:0} m/s, framing '{want}'"); sec += 1f; }
                for (int i = 0; i < fell.Length; i++) if (!fell[i] && EscapeSupports[i] != null && Vector3.Distance(rp, EuropaLayout.EscapeSupports[i]) < 48f) { fell[i] = true; StartCoroutine(SupportFalls(EscapeSupports[i])); }
                if (!saidJunction && Vector3.Distance(rp, EuropaLayout.EscapeJunction) < 22f) { saidJunction = true; StartCoroutine(Say("EUR_12", 5, 6)); }   // Left at the junction / I see it.
                if (!saidNext && me > total * 0.45f) { saidNext = true; StartCoroutine(Say("EUR_12", 7, 8)); }                                                // The next opening- / I see it!
                if (!saidKeep && me > total * 0.8f) { saidKeep = true; StartCoroutine(Say("EUR_12", 9, 9)); }                                                // Keep going.
                if (Shots)
                {
                    float held = Time.time - frameAt;
                    if (!shotBack && want == "back2" && held > 0.5f) { shotBack = true; ImageGate.Expect(Seven.transform, "7 at full speed, the fireball filling the tunnel right behind her", 0f, "qf76_3a"); StartCoroutine(Shot("qf76_3a_the_fire_close_behind_her")); }
                    if (!shotFace && want == "face" && held > 0.35f) { shotFace = true; ImageGate.Expect(Seven.transform, "her face lit by the fire behind her", 0f, "qf76_3b"); StartCoroutine(Shot("qf76_3b_her_face_lit_by_the_fire")); }
                    if (!shotSide && want == "side" && held > 0.4f) { shotSide = true; ImageGate.Expect(Seven.transform, "7 from the side, the fire at her back", 0f, "qf76_3c"); StartCoroutine(Shot("qf76_3c_from_the_side")); }
                    if (EscapeSeq && Time.time > _seqAt) { _seqAt = Time.time + 0.2f; StartCoroutine(Shot($"qf76_seq_{_seqN++:000}_{want}")); }
                }
                yield return null;
            }
            HideGuide();
            float share = frames > 0 ? 100f * inView / frames : 0f;
            Log($"BLAST CHASE (QF76 3): the front behind her every second: {each}; {minGap:0.0}..{maxGap:0.0} m (3-6 m once it has caught up, never over ~8); in view in {share:0} % of {frames} frames (>= 80 %); {Fire.Popped} of {Fire.Strips.Length} lamps burst; {railLen:0} m in {Time.time - t0:0.0} s - {(share >= 80f && maxGap <= 8f && minGap >= 3f ? "PASS" : "FAIL")}");
        }

        /// <summary>QF69 (10) / QF76 (3): out of the mouth - the fireball blasts out of it a split second after her, the shove throws the bike
        /// forward, the plume swells, cools and falls behind - and on into open water, where she stops and turns to look back.</summary>
        IEnumerator BurstOutAndClear()
        {
            var bb = BaseBlast; Vector3 core = bb != null ? bb.CorePos : EuropaLayout.BlastCore;
            var pl = EuropaLayout.Escape; var at = EuropaLayout.BlastWatchAt; var end = pl[pl.Length - 1]; var outDir = (end - pl[pl.Length - 2]).normalized;
            var p0 = Bike.transform.position; var t0d = Bike.transform.forward;
            var awayEnd = Flat(at - core).normalized;
            float chord = Vector3.Distance(p0, at);
            Vector3 H(float u) { float u2 = u * u, u3 = u2 * u; return (2f * u3 - 3f * u2 + 1f) * p0 + (u3 - 2f * u2 + u) * chord * t0d + (-2f * u3 + 3f * u2) * at + (u3 - u2) * chord * awayEnd; }
            var pts = new System.Collections.Generic.List<Vector3>(); var acc = new System.Collections.Generic.List<float>(); for (int i = 0; i <= 200; i++) { pts.Add(EuropaLayout.SwimClamp(H(i / 200f), 1.3f)); acc.Add(i == 0 ? 0f : acc[i - 1] + Vector3.Distance(pts[i - 1], pts[i])); }
            float total = acc[acc.Count - 1];
            Vector3 At(float s, out Vector3 dir) { int i = 1; while (i < pts.Count - 1 && acc[i] < s) i++; float u = Mathf.InverseLerp(acc[i - 1], acc[i], s); dir = (pts[i] - pts[i - 1]).normalized; return Vector3.Lerp(pts[i - 1], pts[i], u); }
            // the way out is checked clear of the level (the rail ignores collision)
            string blocked = null; for (int i = 1; i < pts.Count && blocked == null; i += 5) if (RideProbe.Crosses(pts[Mathf.Max(0, i - 5)] + Vector3.up * 0.6f, pts[i] + Vector3.up * 0.6f, HoverBike.IgnoreRoots, null, true, out var what)) blocked = what;
            float s0 = 0f, speed = Mathf.Max(14f, Bike.RailSpeed), t0 = Time.time, tb = -1f, outAt = -1f; string frame = null; bool caved = false, outShot = false, wideShot = false, clearShot = false;
            float near = 99f, far1 = 0f, jolt = 0f; var side = Vector3.Cross(Vector3.up, outDir).normalized; if (Vector3.Dot(side, at - end) < 0f) side = -side; var head = Seven.Bone(HumanBodyBones.Head);
            while (s0 < total - 0.05f && Time.time - t0 < 20f)
            {
                float dt = Time.deltaTime, left = total - s0, b = tb < 0f ? -1f : Time.time - tb;
                // the shove: the burst throws her forward, then she is riding again
                float cruise = b >= 0f && b < 0.9f ? 35f : 24f;
                speed = Mathf.MoveTowards(speed, left > 30f ? cruise : Mathf.Lerp(3f, 24f, left / 30f), (b >= 0f && b < 0.25f ? 70f : 11f) * dt);
                jolt = Mathf.Max(jolt, speed); s0 += speed * dt;
                var p = At(s0, out var dir); float rock = b >= 0f ? Mathf.Exp(-1.7f * b) : 0f;
                Bike.RailSpeed = speed; Bike.RailPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg + Mathf.Sin(b * 9f) * 13f * rock, -HoverBike.MaxPitchDeg, HoverBike.MaxPitchDeg);
                var fl = Flat(dir); float yawNow = Bike.transform.eulerAngles.y, yawWant = fl.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(fl).eulerAngles.y : yawNow;
                Bike.RailLean = Mathf.Clamp(-Mathf.DeltaAngle(yawNow, yawWant) * 6f, -18f, 18f) + Mathf.Sin(b * 12f) * 17f * rock;
                Bike.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, Mathf.MoveTowardsAngle(yawNow, yawWant, 120f * dt), 0f)); Seven.RideSeat(Bike);
                float herOut = Vector3.Dot(p - end, outDir);
                if (outAt < 0f && herOut > 0f) outAt = Time.time;
                // one take out through the mouth, ahead of her and looking back; a wide from the side; then ahead of her, the cloud falling behind
                string want = b < 1.4f ? "out" : b < 2.9f ? "wide" : "front";
                var bk = Bike.transform; Vector3 cp, lk; float fov = 58f;
                if (want == "out") { float g = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(b)); var c = At(s0 + 5.0f + 1.2f * g, out var cd); cp = c + Vector3.Cross(Vector3.up, cd).normalized * 1.35f * _fireSide + Vector3.down * (0.25f + 0.5f * g); lk = bk.position + Vector3.up * (0.95f + 0.7f * g) - dir * (2.5f + 2f * g); fov = 58f + 12f * g; }
                else if (want == "wide") { cp = bk.position + dir * 9f - side * 5.5f + Vector3.up * 2.2f; lk = Vector3.Lerp(bk.position, end + outDir * 10f, 0.3f) + Vector3.up * 0.8f; fov = 62f; }
                else { cp = bk.position + bk.forward * 6.5f + Vector3.up * 1.2f + bk.right * 1.8f; lk = bk.position + Vector3.up * 0.8f - bk.forward * 2f; }
                cp = EuropaLayout.SwimClamp(cp, 1.3f);
                Cam.Shot(cp, lk, want == "front" && want == frame ? 0.15f : 0.01f, frame != want && frame != null, fov);
                if (frame != want) Log($"BLAST STAGING (QF76 3): {want} framing at {s0:0} m of {total:0} - {Vector3.Distance(bk.position, core):0} m from the base's core");
                frame = want;
                if (Fire != null && tb < 0f)
                {
                    _fireFront += speed * 1.04f * dt;                   // it comes on down the last of the tunnel
                    Fire.Chase(Mathf.Min(_fireFront, _fireTotal), _fireTotal + herOut, p + Vector3.up * 0.7f, cp, head != null ? FaceLightAt(head, dir) : p, 1f);
                    if (_fireFront >= _fireTotal - 0.4f && herOut > 2.5f)
                    {
                        tb = Time.time; Fire.Erupt(end, outDir); StartCoroutine(PlumeRuns(end, outDir));
                        AudioKit.Play("europa_fireball_burst", null, 1f); AudioKit.Play("europa_pressure_wave", null, 0.7f); CameraShake.Quake(1.9f, 1.25f);
                        if (Ruptures != null) { Ruptures.transform.position = end + outDir * 5f; Ruptures.Emit(160); }
                        Log($"BLAST CHASE (QF76 3): the fireball blasts out of the mouth {Time.time - outAt:0.00} s after her, {herOut:0.0} m behind her");
                    }
                }
                else if (Fire != null && b < 1.2f) { near = Mathf.Min(near, herOut - Fire.Reach); far1 = Mathf.Max(far1, herOut - Fire.Reach); }
                if (!caved && b > 1.7f) { caved = true; if (EscapeCollapse != null) EscapeCollapse.gameObject.SetActive(true); }        // the mouth has caved in, under the cloud
                if (Shots)
                {
                    if (!outShot && b > 0.42f) { outShot = true; ImageGate.Expect(Seven.transform, "the fireball bursting out of the tunnel's mouth right behind her", 0f, "qf76_3d"); StartCoroutine(Shot("qf76_3d_the_fireball_bursts_out_behind_her")); }
                    if (!wideShot && b > 1.75f) { wideShot = true; ImageGate.Expect(Seven.transform, "7 riding clear of the great plume at the tunnel's mouth", 0f, "qf76_3e"); StartCoroutine(Shot("qf76_3e_wide_she_outruns_it")); }
                    if (!clearShot && s0 > total * 0.85f) { clearShot = true; ImageGate.Expect(Seven.transform, "7 racing clear, the base a distant shape behind her", 0f, "qf69_10_0"); StartCoroutine(Shot("qf69_10_01_racing_clear_of_the_base")); }
                    if (EscapeSeq && Time.time > _seqAt) { _seqAt = Time.time + 0.2f; StartCoroutine(Shot($"qf76_seq_{_seqN++:000}_{want}")); }
                }
                yield return null;
            }
            Log($"BLAST CHASE (QF76 3) at the mouth: {(tb < 0f ? "NO FIREBALL - FAIL" : $"it stayed {near:0.0}..{far1:0.0} m behind her for the first second outside, then fell behind; the shove took the bike to {jolt:0} m/s")}");
            // she slows to a stop and turns to look back at the base
            Bike.RailSpeed = 0f; Bike.RailLean = 0f; Bike.RailPitch = 0f;
            float y0 = Bike.transform.eulerAngles.y, y1 = Quaternion.LookRotation(Flat(core - Bike.transform.position)).eulerAngles.y;
            var her = Bike.transform.position; var away = Flat(her - core).normalized; var sd = Vector3.Cross(Vector3.up, away);
            Shoot(EuropaLayout.SwimClamp(her + away * 5.5f + Vector3.up * 1.7f + sd * 1.6f, 1.3f), core + Vector3.up * 6f, 46f, 1.2f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f) { Bike.RailLean = Mathf.Sin(t * Mathf.PI) * -14f; Bike.transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(y0, y1, Mathf.SmoothStep(0f, 1f, t)), 0f); Seven.RideSeat(Bike); yield return null; }
            Bike.transform.rotation = Quaternion.Euler(0f, y1, 0f); Bike.RailLean = 0f;
            ImageGate.Expect(Seven.transform, "7 on the bike, looking back at the distant base", 0f, "qf69_10a");
            yield return Wait(0.5f);
            yield return Shot("qf69_10a_she_looks_back");
            Log($"BLAST STAGING (QF69 10): she burst out of the tunnel and rode {total:0} m into open water in {Time.time - t0:0.0} s, stopped and turned to look back - {Vector3.Distance(Bike.transform.position, core):0} m from the base's core ({Flat(Bike.transform.position - core).magnitude:0} m across); the way out {(blocked == null ? "clear of the level" : $"CROSSES '{blocked}'")}");
        }
        IEnumerator PlumeRuns(Vector3 end, Vector3 outDir)
        {
            while (Fire != null)
            {
                var p = Bike.transform.position;
                if (!Fire.Plume(Mathf.Max(2f, Vector3.Dot(p - end, outDir) - 3.2f), p + Vector3.up * 0.7f, Cam.transform.position)) yield break;
                yield return null;
            }
        }
    }
}
