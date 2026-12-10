using System.Collections;
using UnityEngine;
using L = Seven.MarsLayout;

namespace Seven
{
    /// <summary>
    /// QF69 (13) - the hold on the old bridge (Dan: "the worker says 'Holding.' and then turns the wheel at once"). The cause: right
    /// after MAR_06_H3 the code turned WheelW for 0.6 s (the power surge's "start") - so the worker seemed to ignore "Hold until I say".
    /// Now after "Holding." the worker grips his wheel and keeps still, eyes on 7; the surge that moves the sections and jams one comes
    /// from the far bank - the caretaker's control comes live (his lamp flares, a short turn of WheelE, the control's glow, a power
    /// hum through the span) - and the camera shows the worker still holding as it starts. WheelW turns only after "Now!" (MAR_06_H6:
    /// Align's full turn). Logged HOLD KEPT (QF69 13): WheelW's angle between H3 and H6 (must be 0).
    /// QF69 (14) - where she stands at the tetrahedron: from its pedestal's real shape (RuneTake.StandSpot), not a fixed 0.62 m.
    /// </summary>
    public partial class MarsDirector
    {
        Quaternion _holdW0; bool _holdW0Set;

        /// <summary>Right after "Holding.": the worker grips the wheel and keeps still; the far control comes live (the surge's source).</summary>
        IEnumerator FarControlLiveQF69(Light lamp)
        {
            _holdW0 = WheelW != null ? WheelW.localRotation : Quaternion.identity; _holdW0Set = WheelW != null;
            if (Worker != null) Worker.Play("idle");                               // he stays at his wheel (facing it since H2), not turning it
            // the far bank: the caretaker's lamp flares and his control comes live - a short turn of WheelE, its glow, the hum
            Shoot(L.EastControl + new Vector3(-6.5f, 2.6f, -4.5f), L.EastControl + new Vector3(1.0f, 1.5f, 0f), 40f, 0.01f);
            AudioKit.Play("mars_control_on", L.EastControl, 0.9f, 0.03f, AudioKit.Bus.Sfx, 80f);
            bool shot = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                if (WheelE != null) WheelE.localRotation = WheelE.localRotation * Quaternion.Euler(0f, 0f, 70f * Time.deltaTime);
                if (lamp != null) lamp.intensity = Mathf.Lerp(4f, 7f, Mathf.Sin(t * Mathf.PI));
                Glow(ControlE, Mathf.Lerp(0.2f, 1.4f, t));
                if (!shot && t > 0.6f) { shot = true; StartCoroutine(Shot("qf69_13_the_far_control_comes_live")); }
                yield return null;
            }
            // the worker still holding as the power comes through (her "Hold" kept)
            var w = Worker != null ? Worker.transform.position : L.WestControl;
            ShotClear(Vector3.Lerp(w, L.WestControl, 0.5f) + Vector3.up * 1.2f, new[] { L.WestControl + new Vector3(-3.2f, 1.8f, 2.8f), L.WestControl + new Vector3(-3.2f, 1.8f, -2.8f), L.WestControl + new Vector3(2.6f, 2.2f, -3.2f) }, 42f, 0.01f);
            if (Worker != null) ImageGate.Expect(Worker.transform, "the worker holding still at his wheel", 0f, "qf69_13b");
            CameraShake.Quake(0.25f, 0.12f);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) yield return null;
            yield return Shot("qf69_13b_the_worker_holds_still_as_the_power_comes");
            Log("HOLD (QF69 13): after 'Holding.' the worker grips his wheel and keeps still; the power comes from the caretaker's far control (lamp, WheelE, glow, hum)");
        }

        /// <summary>At "Now!": did the worker's wheel stay still since "Holding."?</summary>
        void HoldKeptQF69()
        {
            if (!_holdW0Set || WheelW == null) { Log("HOLD KEPT (QF69 13): the worker's wheel not found - FAIL"); return; }
            float a = Quaternion.Angle(_holdW0, WheelW.localRotation);
            Log($"HOLD KEPT (QF69 13): the worker's wheel turned {a:0.0} deg between MAR_06_H3 'Holding.' and MAR_06_H6 'Now!' (must be 0) - {(a < 0.5f ? "PASS" : "FAIL")}");
            _holdW0Set = false;
        }

        /// <summary>QF69 (14): she stands facing the tetrahedron, just outside its pedestal's real shape.</summary>
        void StandAtRuneQF69(string what)
        {
            var rf = new Vector3(L.RuneAt.x, 0f, L.RuneAt.z);
            Vector3 at = rf - Vector3.forward * 0.62f; float need = 0.62f; string why = "no rune object";
            if (Rune != null) at = RuneTake.StandSpot(Rune, RuneHolder, Vector3.forward, Ground.Height(rf.x, rf.z - 0.6f), out need, out why);
            Seven.Place(at, Vector3.forward); Seven.Lock(true);                     // Place frees her: locked after it
            Log($"STAND SPOT (QF69 14) Mars, {what}: {need:0.00} m from the tetrahedron's axis ({why}) - was a fixed 0.62 m");
        }
    }
}
