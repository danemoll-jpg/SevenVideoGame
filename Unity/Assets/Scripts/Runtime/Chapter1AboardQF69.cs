using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (2): where Panther looks in a seated talk.
    /// <para>The meal (scene 10), from the crystal coming out of her pocket to the end of the marking talk: his head and eyes follow the
    /// crystal (a look-at on it every frame, ears pricked forward, the neck bending so his eyes really reach a thing on the table), a lean
    /// while she turns it over, a head tilt when he spots the marking; for his lines to her and her answers he looks up at her face (the
    /// crystal again when her hands are on it, or on "That marking"). While he eats, his head stays in the bowl (the script).</para>
    /// <para>Why he looked away before: his look-at was only set for the length of his own lines and cleared after each one (null = the
    /// head straight along his body, which at the bowl faces along the table, away from her and the crystal), it was skipped altogether
    /// while he leaned ("Turn it over", "That marking", "On something from Venus", "their marking is on it": the lean branch in Say), and
    /// its pitch was capped at 20 deg x 0.6 (the head alone), so it could never bring his eyes down to a crystal on the table.</para>
    /// <para>Checks (check runs): LINE LOOK (QF46 10) now covers Panther on every line of the meal's stretch (her face or the crystal) and
    /// on his own lines in every seated talk with him (her face; the crystal when one is in her hands and the line names it), and
    /// PANTHER GAZE (QF69 2) samples every frame of the meal's stretch between lines too.</para>
    /// </summary>
    public partial class Chapter1Aboard
    {
        bool _crystalWatch; float _markTiltOff = -1f, _gazeSince; int _gazeWant = -1; string _qf69Line;
        int _gazeN, _gazeOk, _gazeSide, _gazeCrystalN, _gazeFaceN; float _gazeSum, _gazeWorst;
        static readonly System.Collections.Generic.HashSet<string> CatLinesOnTheCrystal = new System.Collections.Generic.HashSet<string> { "s10_21_cat" };

        /// <summary>The meal's crystal stretch on / off (the look-at, the ears, the deeper neck pitch).</summary>
        void CrystalWatch(bool on)
        {
            if (_catPose == null) return;
            if (on == _crystalWatch) return;
            _crystalWatch = on;
            _catPose.LookDownMax = on ? 48f : 20f; _catPose.NeckPitch = on ? 1f : 0f;
            _catPose.EarsForward = on ? 1f : 0f; _catPose.EarsStill = on;
            if (on) { _gazeN = _gazeOk = _gazeSide = _gazeCrystalN = _gazeFaceN = 0; _gazeSum = _gazeWorst = 0f; return; }
            _catPose.LookAt = null; _catPose.LookAbsolute = false;
            if (_markTiltOff > 0f) { _catPose.Tilt = 0f; _markTiltOff = -1f; }
            if (Auto || DemoBoot.PlayerSim)
            {
                float share = _gazeN > 0 ? (float)_gazeOk / _gazeN : 0f;
                bool ok = _gazeN > 0 && share >= 0.8f && _gazeSide == 0;
                Cap?.Log($"PANTHER GAZE (QF69 2) the meal: {_gazeN} frames sampled with his head up ({_gazeCrystalN} on the crystal, {_gazeFaceN} on her face), within 30 deg of the target in {share * 100f:0} % (must be >= 80), {(_gazeN > 0 ? _gazeSum / _gazeN : -1f):0} deg on average, worst {_gazeWorst:0}; staring off to the side (over 60 deg) {_gazeSide} frames (must be 0) - {(ok ? "PASS" : "FAIL")}");
            }
        }

        /// <summary>"She rotates it" ends: he spots the marking - a small head tilt for a moment.</summary>
        void CatSpotsMarking()
        {
            if (_catPose == null) return;
            _catPose.TiltSide(1f); _catPose.Tilt = 0.75f; _markTiltOff = Time.time + 1.6f;
            if (Auto) Cap?.Log("PANTHER GAZE (QF69 2): he spots the marking - head tilt, ears forward, eyes on the crystal");
        }

        bool HandsOnCrystal()
        {
            if (Shape == null || _ik == null || !Shape.gameObject.activeInHierarchy) return false;
            if (_carry != null && (_carry.At == CarriedShape.Where.Hand || _carry.At == CarriedShape.Where.HandLeft)) return true;
            if (_ik.LeftW < 0.5f && _ik.RightW < 0.5f) return false;
            var c = Shape.transform.position;
            return Vector3.Distance(Palm(false), c) < 0.25f || Vector3.Distance(Palm(true), c) < 0.25f;
        }

        Vector3 CrystalPoint => Shape != null ? Shape.transform.position : TableCentre + Up * TableTopY;

        /// <summary>Called from LateUpdate (before CatPoseOverlay's, order 200): the meal's look-at and the seated-talk look checks.</summary>
        void LateUpdateQF69()
        {
            if (_catPose == null || Seven == null || Cat == null) return;
            var line = Dlg != null ? Dlg.Current : null;
            bool newLine = line != null && line.Id != _qf69Line;
            _qf69Line = line != null ? line.Id : null;
            if (_markTiltOff > 0f && Time.time > _markTiltOff) { _catPose.Tilt = 0f; _markTiltOff = -1f; }
            var faceT = Seven.Bone(HumanBodyBones.Head);
            if (_crystalWatch)
            {
                _catPose.LookAbsolute = true;
                bool eating = _catPose.Eat >= 0.5f;
                bool crystal;
                if (line == null) crystal = true;                                                  // between lines: the crystal
                else if (line.IsCat) crystal = CatLinesOnTheCrystal.Contains(line.Id);              // his lines to her: her face
                else crystal = HandsOnCrystal();                                                   // her answers: her face, unless she is handling it
                int want = !eating || line != null && line.IsCat ? (crystal ? 1 : 2) : 0;
                if (want != _gazeWant) { _gazeWant = want; _gazeSince = Time.time; }
                if (want != 0)
                {
                    _catPose.LookAt = crystal ? CrystalPoint : SevenEyes;
                    if (Time.time - _gazeSince > 0.8f) Sample(crystal);                            // once the turn to it has settled
                }
                else _catPose.LookAt = null;                                                       // head in the bowl
                if (newLine && !(eating && !line.IsCat)) CheckLine(line.Id, crystal ? "the crystal (Panther, the meal)" : "her face (Panther, the meal)", crystal ? Shape.transform : faceT);
                return;
            }
            // every other seated talk with Panther beside her or in her lap (his drawn, posable body - not the curled lap mesh)
            bool talk = _seated && line != null && line.IsCat && !Cat.LapMeshShown && Cat.Current != CatCompanion.Mode.OnLap && Cat.Current != CatCompanion.Mode.HopUp && Vector3.Distance(Cat.transform.position, Seven.transform.position) <= 1.6f;
            _catPose.LookAbsolute = talk;
            if (!talk) return;
            bool names = line.Text != null && (line.Text.IndexOf("crystal", System.StringComparison.OrdinalIgnoreCase) >= 0 || line.Text.IndexOf("marking", System.StringComparison.OrdinalIgnoreCase) >= 0);
            bool onCrystal = names && HandsOnCrystal();
            if (onCrystal) _catPose.LookAt = CrystalPoint;
            if (newLine) CheckLine(line.Id, onCrystal ? "the crystal in her hands (Panther, seated talk)" : "her face (Panther, seated talk)", onCrystal ? Shape.transform : faceT);
        }

        void CheckLine(string id, string what, Transform target)
        {
            if (DemoBoot.CaptureDir == null || _catPose.Head == null || target == null) return;
            LineLook.Check(id, what, _catPose.Head, _catPose.HeadFwdLocal, target);
        }

        /// <summary>His head's angle off the look target, as CatPoseOverlay drew it last frame (it runs after this, at order 200).</summary>
        void Sample(bool crystal)
        {
            if (!(Auto || DemoBoot.PlayerSim) || _catPose.LookError < 0f) return;
            float deg = _catPose.LookError;
            _gazeN++; _gazeSum += deg; _gazeWorst = Mathf.Max(_gazeWorst, deg);
            if (deg <= 30f) _gazeOk++;
            if (deg > 60f) _gazeSide++;
            if (crystal) _gazeCrystalN++; else _gazeFaceN++;
        }
    }
}
