using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF45 (9) - the bike goes home: ONE sequence for every world (it was five copies of the same code, all with the same
    /// faults). What looked wrong in Europa's playback:
    ///  - the turn toward the hold used LerpAngle from the bike's CURRENT angle every frame, so it snapped round at the start
    ///    instead of turning evenly;
    ///  - the camera was aimed once at a point half-way and never followed: the bike sat cut off at the bottom of the frame,
    ///    left it, and the hold's opening was at its edge;
    ///  - nothing lifted it: the bike floated up on its own.
    /// Now the hold's own beam (a soft white shaft from the opening) takes hold of the bike, it turns evenly nose-first, rises
    /// into the opening and settles in its cradles inside the beam, the camera keeps the bike and the hold in frame together,
    /// and the hull closes seamlessly. (7 still boards through the belly beam.)
    /// </summary>
    public static class BikeExit
    {
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log(s); }
        static IEnumerator Shot(string n) { if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) yield return ChapterCapture.I.Shot(n); }
        static Mesh _cone;
        static Mesh Cone()
        {
            if (_cone != null) return _cone;
            // a unit shaft along +z: radius 1 at z 0 (the hold) to 1 at z 1, fading toward the far end (scaled per frame)
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); const int N = 32;
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v.Add(d); c.Add(new Color(1f, 1f, 1f, 0.75f)); v.Add(d + Vector3.forward); c.Add(new Color(1f, 1f, 1f, 0.12f));
            }
            for (int i = 0; i < N; i++) { int b = i * 2; t.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 }); }
            _cone = new Mesh(); _cone.SetVertices(v); _cone.SetColors(c); _cone.SetTriangles(t, 0); _cone.RecalculateNormals(); _cone.RecalculateBounds();
            return _cone;
        }

        /// <summary>The bike from where it stands into the hold; it ends inactive, the hull closed.</summary>
        public static IEnumerator IntoHold(string chapter, SaucerHold hold, HoverBike bike, ChapterCamera cam, Action<bool> showBike, string prefix)
        {
            if (hold == null) { bike.gameObject.SetActive(false); yield break; }
            var dir = hold.Dir; var tan = Vector3.Cross(Vector3.up, dir); var mouth = hold.Mouth;
            float yawIn = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg, bottomIn = hold.transform.position.y + hold.BottomIn;
            // parked far off: at this cut she has brought it round below its hold (one framing for every world)
            {
                var near = hold.transform.position + dir * (SaucerHold.OutsideR + 1.6f) + tan * 1.2f; near.y = Ground.Height(near.x, near.z);
                if (!float.IsNaN(near.y) && Mathf.Abs(near.y - hold.transform.position.y) < 1.5f) { var d0 = bike.transform.position - hold.Outside; d0.y = 0f; if (d0.magnitude > 6.5f && !RideProbe.Overlap(near + Vector3.up * 1.0f, 0.8f, new[] { bike.transform }, null, false)) bike.Place(near, yawIn + 60f); }
            }
            var settle = bike.transform.position; float settleBottom = settle.y + bike.HoverHeight - 0.12f, yaw0 = bike.transform.eulerAngles.y;
            // the camera beside the line from the bike to the hold, far enough back for both
            Vector3 BikeMid() => new Vector3(bike.transform.position.x, (float.IsNaN(bike.GlideBottom) ? settleBottom : bike.GlideBottom) + 0.45f, bike.transform.position.z);
            var mid0 = (BikeMid() + mouth) * 0.5f; float span = Vector3.Distance(BikeMid(), mouth) + 3.2f;
            Vector3 Spot(float s) => mid0 + tan * s * (span * 0.62f + 1f) + dir * (span * 0.75f + 1f) + Vector3.up * 0.2f;      // (from in front of the opening: the bay shows as the bike goes in)
            var spot = Spot(1f);
            foreach (var s in new[] { 1f, -1f }) { var c = Spot(s); if (c.y < hold.transform.position.y + 0.8f) c.y = hold.transform.position.y + 0.8f; if (!RideProbe.Overlap(c, 0.3f, null, null, false) && ChapterCamera.ClearLine(c, mouth)) { spot = c; break; } }
            if (spot.y < hold.transform.position.y + 0.8f) spot.y = hold.transform.position.y + 0.8f;
            cam.Subjects.Clear(); cam.Shot(spot, mid0, 0.01f, true, 48f);
            ImageGate.Expect(bike.transform, "the bike below its hold", 0f, prefix + "_1");
            yield return new WaitForSeconds(0.5f);
            yield return Shot(prefix + "_1_the_bike_below_its_hold");
            yield return hold.Open();
            var beam = new GameObject("HoldBeam"); beam.AddComponent<MeshFilter>().sharedMesh = Cone();
            var br = beam.AddComponent<MeshRenderer>(); br.sharedMaterial = Markers.Additive(0.5f); br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bl = new GameObject("HoldBeamLight").AddComponent<Light>(); bl.type = LightType.Point; bl.range = 5f; bl.color = Color.white; bl.shadows = LightShadows.None; bl.intensity = 0f;
            var src = mouth - dir * 1.2f;
            void Beam(float k)
            {
                var to = BikeMid(); var d = to - src; float len = d.magnitude;
                beam.SetActive(len > 1.2f && k > 0.01f);
                if (beam.activeSelf) { beam.transform.SetPositionAndRotation(src, Quaternion.LookRotation(d / len)); beam.transform.localScale = new Vector3(0.85f * k, 0.6f * k, len + 1.0f); }
                bl.transform.position = to + Vector3.up * 0.9f; bl.intensity = 1.8f * k;
            }
            AudioKit.Play("tractor_beam", mouth, 0.7f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { Beam(Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            // lifted out: an even turn nose-first while it rises to the opening's height
            float worstStep = 0f, lastYaw = yaw0; bool shot2 = false, shot3 = false;
            void Follow() => cam.Shot(spot, Vector3.Lerp(BikeMid(), mouth, 0.45f), 0.25f, false, 48f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.4f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t), y = Mathf.LerpAngle(yaw0, yawIn, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.3f)));
                worstStep = Mathf.Max(worstStep, Mathf.Abs(Mathf.DeltaAngle(lastYaw, y)) / Mathf.Max(0.001f, Time.deltaTime)); lastYaw = y;
                bike.Glide(Vector3.Lerp(settle, hold.Outside, u), y, Mathf.Lerp(settleBottom, bottomIn, u));
                Beam(1f); Follow();
                if (!shot2 && t > 0.5f) { shot2 = true; ImageGate.Expect(bike.transform, "the bike rising in the hold's beam", 0f, prefix + "_2"); yield return Shot(prefix + "_2_the_beam_lifts_the_bike"); }
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.6f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                bike.Glide(Vector3.Lerp(hold.Outside, hold.Inside, u), yawIn, bottomIn);
                Beam(1f - Mathf.Clamp01((t - 0.45f) / 0.4f)); Follow();
                if (!shot3 && t > 0.45f) { shot3 = true; ImageGate.Expect(bike.transform, "the bike going into the hold", 0f, prefix + "_3"); yield return Shot(prefix + "_3_nose_first_into_the_hold"); }
                yield return null;
            }
            bike.Glide(hold.Inside, yawIn, bottomIn);
            UnityEngine.Object.Destroy(beam); UnityEngine.Object.Destroy(bl.gameObject);
            cam.Shot(spot, mouth, 0.6f, false, 48f);
            yield return hold.Close();                          // QF14 (3): the bike stays in its cradles until the hull is shut
            showBike?.Invoke(false); bike.EndGlide();
            bike.gameObject.SetActive(false);
            ImageGate.ExpectPoint(mouth, "the hull seamless again, the bike aboard", 0f, prefix + "_4");
            yield return Shot(prefix + "_4_the_hull_seamless_bike_aboard");
            Log($"BIKE EXIT (QF45 9) {chapter}: lifted by the hold's beam from {settle}, turned evenly nose-first (fastest {worstStep:0} deg/s), into its cradles, the hull closed seamlessly; the camera at {spot} followed it (7 boards in the belly beam)");
        }
    }
}
