using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF75 (1) - Dan, for the third time (QF69 14, QF70 4): at Mars's vision touch her arm went through the pedestal. Both earlier fixes
    /// changed and measured only the TAKE; the touch before the vision still stood her against the stone and reached over its rim, and
    /// HAND CLEAR neither ran there nor looked at her forearms. Now, in every chapter: she stands outside the holder's whole visible
    /// footprint, and the crystal rises in its own glow and comes out past the holder's edge to meet her hand in open air (it answers her).
    /// After the vision her fingers leave it and it settles back (the take later lifts it as before). Watched from the rise until her hand
    /// has left: both hands, all fingers, both forearms and elbows against the footprint's vertical volume.
    /// </summary>
    public static partial class VisionTouch
    {
        const float EdgeGap = 0.05f;                                   // the crystal's near side stays this far outside the holder's edge
        const float Reach = 0.58f;                                     // from the crystal's middle to her body's axis: an easy reach
        class Lift
        {
            public string Tag; public ChapterSeven S; public ChapterCamera Cam; public Transform Rune; public Vector3 Home; public Quaternion Rot; public Footprint Foot; public HandClearCheck Hands;
            public System.Action<Vector3> Move; public System.Action<float> Open; public Halo Glow; public Light Lamp; public float D, Edge;
            public void Shine(float k) { if (Glow != null) Glow.Strength = k; if (Lamp != null) { Lamp.transform.position = Rune.position + Vector3.up * 0.14f; Lamp.intensity = 0.7f * k; } }
        }
        static Lift _lift;
        static string _spotTag; static Footprint _spotFoot;            // the footprint she was placed by (a holder that opens for her - Venus's cage - reads wider once open)
        static Footprint FootOf(Transform rune, Transform holder, Vector3 toHer, float floorY, float radius, out float edge, out float d)
        {
            var f = Footprint.Of(rune, holder, floorY); edge = f.Support(rune.position, toHer); d = edge + EdgeGap + radius; return f;
        }
        /// <summary>Where she stands to touch it (feet), on the side <paramref name="toHer"/> of the crystal.</summary>
        public static Vector3 TouchSpot(string tag, Transform rune, Transform holder, Vector3 toHer, float floorY, float radius)
        {
            toHer = Flat(toHer).normalized; _spotFoot = FootOf(rune, holder, toHer, floorY, radius, out float edge, out float d); _spotTag = tag;
            var at = new Vector3(rune.position.x, floorY, rune.position.z) + toHer * (d + Reach);
            Log($"TOUCH SPOT (QF75 1) {tag}: the holder's footprint reaches {edge:0.00} m toward her; she stands {d + Reach:0.00} m from the crystal's axis, {d + Reach - edge:0.00} m outside it");
            return at;
        }

        /// <summary>Her hand clear watch from here until her hand has left; then the crystal rises and comes out to her. She already stands at
        /// <see cref="TouchSpot"/>. <paramref name="move"/> = a chapter that drives the crystal itself (the Moon); <paramref name="open"/> =
        /// its holder lets it go (Cattalus's prongs, 0..1).</summary>
        public static IEnumerator Rise(string tag, ChapterSeven s, ChapterCamera cam, Transform rune, Transform holder, float radius, float up = 0.25f, System.Action<Vector3> move = null, System.Action<float> open = null)
        {
            EndLift(true);
            if (rune == null) yield break;
            var toHer = Flat(s.transform.position - rune.position).normalized; var fwd = -toHer; var side = Vector3.Cross(Vector3.up, fwd);
            var l = new Lift { Tag = tag, S = s, Cam = cam, Rune = rune, Home = rune.position, Rot = rune.rotation, Move = move ?? (p => rune.position = p), Open = open };
            if (_spotTag == tag && _spotFoot != null && _spotFoot.Count >= 3) { l.Foot = _spotFoot; l.Edge = l.Foot.Support(rune.position, toHer); l.D = l.Edge + EdgeGap + radius; }
            else l.Foot = FootOf(rune, holder, toHer, s.transform.position.y, radius, out l.Edge, out l.D);
            _spotTag = null; _lift = l;
            l.Hands = HandClearCheck.Watch(tag, s.GetComponentInChildren<Animator>(), rune, holder, "the vision touch (QF75 1)", l.Foot, true);
            CrystalWatch.Carry(rune, true);
            l.Glow = QF45Fx.HaloOn(rune, 0.36f); l.Lamp = new GameObject("QF75_RiseGlow").AddComponent<Light>();
            l.Lamp.type = LightType.Point; l.Lamp.color = Color.white; l.Lamp.range = 1.3f; l.Lamp.intensity = 0f; l.Lamp.shadows = LightShadows.None;
            var top = l.Home + Vector3.up * up; var at = top + toHer * l.D;
            var tik = s.GetComponent<SevenTableIK>() ?? s.gameObject.AddComponent<SevenTableIK>(); tik.enabled = true;
            // her, the holder and the crystal rising out of it, from the side
            var look = Vector3.Lerp(new Vector3(at.x, l.Home.y, at.z), s.transform.position + Vector3.up * 1.35f, 0.4f);
            cam.Subjects.Clear();
            cam.Shot(SideView(tag + " the rise", cam, s, at, look, fwd, side, 46f), look, 0.01f, true, 46f);
            AudioKit.Play("energy_point", l.Home, 0.6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { l.Shine(t); tik.LookPos = rune.position; tik.LookW = 0.85f; yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.95f) { float k = Mathf.SmoothStep(0f, 1f, t); open?.Invoke(Mathf.Clamp01(t * 3f)); l.Move(Vector3.Lerp(l.Home, top, k)); l.Shine(1f); tik.LookPos = rune.position; yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { l.Move(Vector3.Lerp(top, at, Mathf.SmoothStep(0f, 1f, t))); l.Shine(1f); tik.LookPos = rune.position; yield return null; }
            l.Move(at); yield return null;
            ImageGate.Expect(s.transform, "7, the crystal come up off its holder to her", 2f);
            yield return Shot($"vision_{tag}_0_the_crystal_rises_to_her");
            Log($"TOUCH RISE (QF75 1) {tag}: the crystal rose {up * 100f:0} cm in its own glow and came {l.D:0.00} m out (the holder's edge at {l.Edge:0.00} m); she stands {Flat(s.transform.position - l.Home).magnitude:0.00} m from its axis");
        }

        /// <summary>The holder as it is now (an opened cage: the camera world only knows it shut).</summary>
        static bool HolderBetween(Vector3 a, Vector3 b) => _lift != null && _lift.Hands != null && _lift.Hands.Blocks(a, b);
        /// <summary>The whole touch from the side - her arm, the crystal, the holder under it - for the gate and for Dan.</summary>
        static IEnumerator SideFrame(string tag, ChapterSeven s, Vector3 fwd, Vector3 side)
        {
            if (_lift == null || DemoBoot.CaptureDir == null || Cap == null || PlaythroughRecorder.On) yield break;
            var head = s.Bone(HumanBodyBones.Head); var a = head != null ? head.position : s.transform.position + Vector3.up * 1.6f;
            var look = Vector3.Lerp(Flat(s.transform.position), Flat(_lift.Home), 0.55f) + Vector3.up * (_lift.Home.y + 0.08f);
            var l = new System.Collections.Generic.List<Vector3>();
            foreach (var r in new[] { 1.9f, 2.3f, 1.5f }) foreach (var ang in new[] { 0f, 14f, -14f, 28f, -28f, 42f }) foreach (var sg in new[] { 1f, -1f }) foreach (var h in new[] { 0.15f, 0.45f })
            {
                var c = look + Quaternion.AngleAxis(ang * sg, Vector3.up) * side * sg * r + Vector3.up * h;
                if (ChapterCamera.ClearLine(c, a) && ChapterCamera.ClearLine(c, _lift.Rune.position) && !HolderBetween(c, a) && !HolderBetween(c, _lift.Rune.position)) l.Add(c);
            }
            if (l.Count == 0) { Log($"TOUCH SIDE FRAME (QF75 1) {tag}: no clear side view"); yield break; }
            if (l.Count > 12) l.RemoveRange(12, l.Count - 12);
            ViewPick.Pick(_lift.Cam.GetComponent<Camera>(), l, look, 48f, out var pos, out _);
            string n = $"qf75_01_{tag}_the_touch_from_the_side";
            ImageGate.ExpectSide(n, s.transform, "7 touching the crystal in open air, its holder in view");
            yield return Cap.ShotFrom(n, pos, look, 48f);
        }

        /// <summary>After the touch: her hand is off it; it goes back over its holder and settles where it was.</summary>
        static IEnumerator SettleBack(Vector3 fwd, Vector3 side)
        {
            var l = _lift; if (l == null) yield break;
            if (l.Hands != null) { l.Hands.Stop(); l.Hands = null; }
            var at = l.Rune.position; var top = new Vector3(l.Home.x, at.y, l.Home.z); var rot = l.Rune.rotation;
            var look = l.Home + Vector3.up * 0.12f - fwd * 0.15f;
            l.Cam.Shot(ClearCam(look, look + side * 1.5f - fwd * 0.5f + Vector3.up * 0.35f, look - side * 1.5f - fwd * 0.5f + Vector3.up * 0.35f, look + side * 1.0f - fwd * 1.1f + Vector3.up * 0.5f, look - side * 1.0f - fwd * 1.1f + Vector3.up * 0.5f), look, 0.01f, true, 40f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { l.Move(Vector3.Lerp(at, top, Mathf.SmoothStep(0f, 1f, t))); l.Shine(1f); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { float k = Mathf.SmoothStep(0f, 1f, t); l.Move(Vector3.Lerp(top, l.Home, k)); l.Rune.rotation = Quaternion.Slerp(rot, l.Rot, k); l.Shine(1f - t); l.Open?.Invoke(1f - Mathf.Clamp01((t - 0.6f) * 2.5f)); yield return null; }
            EndLift(true);
        }

        /// <summary>The end of the rise. home = the crystal is back on its holder (false: she keeps it - the Moon).</summary>
        public static void EndLift(bool home)
        {
            var l = _lift; _lift = null; if (l == null) return;
            if (l.Hands != null) l.Hands.Stop();
            if (home && l.Rune != null) { l.Move(l.Home); l.Rune.rotation = l.Rot; l.Open?.Invoke(0f); }
            if (l.Rune != null) CrystalWatch.Carry(l.Rune, false);
            if (l.Glow != null) Object.Destroy(l.Glow.gameObject); if (l.Lamp != null) Object.Destroy(l.Lamp.gameObject);
        }
    }
}
