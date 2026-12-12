using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using L = Seven.FinaleLayout;

namespace Seven
{
    /// <summary>
    /// QF73 (3 / 4, Dan): the finale's crystals handled once. They stay in her pocket all the way in; the seven shapes carved on the old
    /// wall at the junction (FIN_03_07); at the door the Moon crystal answers from inside her pocket and it surprises her (FIN_04); at the
    /// pedestals they work it out, and each comes out once, to its place (FIN_05). Check: CRYSTAL HANDLING.
    /// </summary>
    public partial class FinaleDirector
    {
        // ---------------------------------------------------------------- CRYSTAL HANDLING
        public static string HandlingLine; int _early; string _earlyAt = "-"; bool _placing; readonly int[] _out0 = new int[7], _stow0 = new int[7]; int _placed0;
        void QF73Start()
        {
            HandlingLine = null; _placing = false; _early = 0; _placed0 = FinaleState.RunesPlaced;
            for (int i = 0; i < 7; i++) { _out0[i] = Satchel.OutOf[i]; _stow0[i] = Satchel.StowedOf[i]; }
            CarveShapes(); StartCoroutine(HandlingWatch());
        }
        IEnumerator HandlingWatch()
        {
            while (!_placing && FinaleState.RunesPlaced < 7)
            {
                bool any = Dodecahedron != null && Dodecahedron.gameObject.activeInHierarchy;
                for (int i = FinaleState.RunesPlaced; i < _runes.Count; i++) if (_runes[i] != null && _runes[i].gameObject.activeInHierarchy) any = true;
                if (any) { _early++; if (_early == 1) _earlyAt = "after " + FinaleState.LastDone; }
                yield return null;
            }
        }
        void PlacingStarted() { _placing = true; }
        void CrystalHandling()
        {
            bool ok = _early == 0; string each = "";
            for (int i = 0; i < 7; i++) { int o = Satchel.OutOf[i] - _out0[i], b = Satchel.StowedOf[i] - _stow0[i], want = i < _placed0 ? 0 : 1; if (o != want || b != 0) ok = false; each += $" {L.SocketRunes[i]} {o}{(b > 0 ? $" (back in {b}!)" : "")}"; }
            HandlingLine = $"CRYSTAL HANDLING (QF73 3): a crystal out of her pocket before the first placement in {_early} frames (must be 0{(_early > 0 ? ", first " + _earlyAt : "")}); out of the pocket, times:{each} (each once{(_placed0 > 0 ? $", {_placed0} placed before this start" : "")}), never back in - {(ok ? "PASS" : "FAIL")}";
            Log(HandlingLine);
        }

        // ---------------------------------------------------------------- FIN_03_07: the seven shapes on the old wall
        static readonly Vector3 ShapesC = L.ShapesAt;
        void CarveShapes()
        {
            var tex = Resources.Load<Texture2D>("Finale/WallShapes/seven_shapes"); var sh = Shader.Find("Seven/CarvedText");
            if (tex == null || sh == null) { Log("WALL SHAPES (QF73 4): MISSING " + (tex == null ? "Resources/Finale/WallShapes/seven_shapes (python Tools/Model/make_wall_shapes.py)" : "Seven/CarvedText")); return; }
            tex.wrapMode = TextureWrapMode.Clamp; tex.anisoLevel = 8; float w = L.ShapesW * 0.5f, h = w / 7f;
            // (facing +z, into the junction; clockwise seen from there)
            var m = new Mesh { name = "QF73_SevenShapes" };
            m.vertices = new[] { new Vector3(w, -h, 0f), new Vector3(w, h, 0f), new Vector3(-w, h, 0f), new Vector3(-w, -h, 0f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            m.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateBounds();
            var g = new GameObject("QF73_SevenShapes"); g.transform.position = ShapesC + Vector3.forward * 0.012f; g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); var mat = new Material(sh) { name = "Fin_seven_shapes" }; mat.SetTexture("_BaseMap", tex); mat.SetFloat("_Glow", 0.3f); mat.SetColor("_BaseColor", new Color(0.9f, 0.9f, 0.9f)); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _shapesR = r;
            var l = new GameObject("QF73_ShapesLight").AddComponent<Light>(); l.transform.position = ShapesC + new Vector3(-1.2f, 1.9f, 1.7f); l.type = LightType.Point; l.color = Color.white; l.range = 6f; l.intensity = 1.3f; l.shadows = LightShadows.None;
            Log($"WALL SHAPES (QF73 4): the seven shapes carved on the old stone at the junction ({L.ShapesW:0.0} m wide, {ShapesC})");
        }
        Renderer _shapesR;
        /// <summary>The worker turns to the old wall; the shapes fill the shot under their line; then her: she glances at them, a flicker of
        /// recognition (her energy point answers for a moment) - she says nothing.</summary>
        IEnumerator TheSevenShapesOnTheWall()
        {
            var c0 = ShapesC + new Vector3(-2.2f, 0.35f, 5.4f); var c1 = ShapesC + new Vector3(-1.4f, 0.15f, 4.5f);
            Shoot(c0, ShapesC + new Vector3(0f, -0.05f, 0f), 50f, 0.01f); yield return null; Shoot(c1, ShapesC, 50f, 5f);
            if (_shapesR != null) ImageGate.Expect(_shapesR.transform, "the seven shapes carved on the old wall", 0f, "f05b");
            StartCoroutine(ShapesShot());
            yield return DialogueFraming.Over("the seven shapes carved on the wall (QF73 4, FIN_03_07)", Say("FIN_03", 7, 7));   // This passage is older than the mine. There are shapes carved on the walls. Nobody here can read them.
            // she turns to it: over her shoulder, the wall beyond her
            var ik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>(); ik.enabled = true; ik.Alive = true;
            var h = HerHead; var toW = Flat(ShapesC - h).normalized; var rt = Vector3.Cross(Vector3.up, toW); var back = Flat(L.WorkerAt - P7);
            ik.LookPos = ShapesC; ik.LookW = 0.7f;
            Shoot(h + rt * 0.62f - toW * 0.95f + Vector3.up * 0.1f, h + toW * 6f - rt * 0.1f + Vector3.up * 0.05f, 40f, 0.01f);
            StartCoroutine(TurnTo(toW, 0.6f));
            yield return Wait(1.0f);
            ImageGate.Expect(Seven.transform, "7 turned to the carved shapes on the wall", 0f, "f05c");
            yield return Shot("f05c_she_turns_to_the_shapes_on_the_wall");
            yield return Wait(0.35f);
            // and her face: a flicker of recognition (her energy point answers for a moment)
            h = HerHead; Shoot(h + toW * 1.15f + rt * 0.62f, h + Vector3.down * 0.03f, 34f, 0.01f);
            yield return Wait(0.35f);
            AudioKit.Play("energy_point", P7 + Vector3.up * 1.6f, 0.25f); Seven.SetEnergyPoint(1.5f, 0.25f);
            yield return Wait(0.35f);
            ImageGate.Expect(Seven.transform, "7's flicker of recognition", 0f, "f05d");
            yield return Shot("f05d_a_flicker_of_recognition");
            Seven.SetEnergyPoint(0.6f, 0.5f);
            yield return Wait(0.6f);
            ik.LookW = 0f; yield return TurnTo(back, 0.35f);
            Log("FIN_03_07 (QF73 4): the seven shapes on the wall under the worker's line; she glanced at them, a flicker of recognition; no look into her pocket");
        }
        IEnumerator ShapesShot() { yield return Wait(0.45f); yield return Shot("f05b_the_seven_shapes_carved_on_the_wall"); }

        // ---------------------------------------------------------------- FIN_04: the Moon crystal answers from inside her pocket
        IEnumerator TheCrystalAnswersFromHerPocket()
        {
            var sat = Satchel.Of(Seven.gameObject); for (float t = 0f; t < 1.5f && !sat.Ready; t += Time.deltaTime) yield return null;
            var ik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>(); ik.enabled = true; ik.Alive = true;
            var fw = Flat(Seven.transform.forward).normalized; var rt = Vector3.Cross(Vector3.up, fw);
            // her from her right side, the hip and her face in one frame
            var look = P7 + Vector3.up * 1.27f + fw * 0.05f;
            Shoot(Satchel.ClearCam(look, look + rt * 1.35f + fw * 0.95f + Vector3.up * 0.05f, look + rt * 1.6f + fw * 0.6f + Vector3.up * 0.05f, look + rt * 1.75f + fw * 0.35f + Vector3.up * 0.05f, look + rt * 1.6f - fw * 0.1f + Vector3.up * 0.1f, look + rt * 1.35f - fw * 0.7f + Vector3.up * 0.12f, look + rt * 1.2f + fw * 0.3f), look, 42f, 0.01f);
            yield return Wait(0.35f);
            Log("DOOR GLOW (QF73 3): the light comes up inside her pocket");
            AudioKit.Play("tk_gather", sat.Opening, 0.6f); sat.PocketGlow(1f, 0.9f); Glow(DoorSymbol, 1.6f);
            yield return Wait(0.75f);
            ik.LookPos = sat.Opening; ik.LookW = 0.62f;                                                    // what is that? - down at the light at her hip
            for (float t = 0f; t < 0.9f; t += Time.deltaTime) { ik.LookPos = sat.Opening; yield return null; }
            ImageGate.Expect(Seven.transform, "7 looking down at the light glowing through her pocket", 0f, "f12a");
            yield return Shot("f12a_the_moon_crystal_answers_from_her_pocket");
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { ik.LookPos = sat.Opening; yield return null; }
            ik.LookPos = L.DoorAt + Vector3.up * 2.2f; ik.LookW = 0.7f;                                 // and up at the door
            yield return Wait(0.7f);
            Log($"FIN_04 (QF73 3): the Moon crystal answered from inside her pocket (light at her hip {sat.GlowLevel:0.0}); she glanced down at it, puzzled, then up at the door; nothing in her hands");
        }
        void PocketQuiet() { Satchel.Of(Seven.gameObject).PocketGlow(0f, 1.2f); var ik = Seven.GetComponent<SevenTableIK>(); if (ik != null) ik.LookW = 0f; }

        // ---------------------------------------------------------------- FIN_05_A6: they belong here
        IEnumerator TheyBelongHere()
        {
            var sat = Satchel.Of(Seven.gameObject); var ik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>(); ik.enabled = true; ik.Alive = true;
            var fw = Flat(Seven.transform.forward).normalized; var rt = Vector3.Cross(Vector3.up, fw); var look = HerHead + Vector3.down * 0.3f;                 // (her head and the pocket both in it)
            Shoot(Satchel.ClearCam(look, look + fw * 1.1f + rt * 1.0f, look + fw * 0.8f + rt * 1.3f, look + fw * 1.5f + rt * 0.4f + Vector3.up * 0.05f), look, 40f, 0.01f);
            sat.PocketGlow(0.8f, 0.8f); ik.LookPos = sat.Opening; ik.LookW = 0.5f;
            yield return Wait(0.9f);
            ImageGate.Expect(Seven.transform, "7, the crystals' light through her pocket", 0f, "q46_19_d");
            yield return Shot("q46_19_d_the_crystals_answer_in_her_pocket");
            ik.LookPos = L.Socket(1) + Vector3.up * 1.1f; ik.LookW = 0.6f;
            yield return SayIds("FIN_05_A6");                        // They're the same places we found them. Every one.
            ik.LookW = 0f;
        }
    }
}
