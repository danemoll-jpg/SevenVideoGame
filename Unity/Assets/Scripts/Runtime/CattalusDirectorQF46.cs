using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using L = Seven.CattalusLayout;

namespace Seven
{
    /// <summary>
    /// QF46 (8-13) - Cattalus: the sliding gate, the crate talk, the parked bike, the prizes resting on what they stand on, Duchess at
    /// the box (she looks at what she talks about, leaps in and settles with only her head showing), and the cats' voices.
    /// </summary>
    public partial class CattalusDirector
    {
        [Header("QF46")]
        public Transform SitCrate, CatBox, PrizeStands, QuietPlanters;

        // ------------------------------------------------------------------------------------------ small helpers
        Vector3 _gateHome; bool _gateHomeSet; readonly List<Transform> _gateWheels = new List<Transform>();
        Transform _her7Head; Vector3 _her7Fwd, _catFwd; Transform _catHead;
        /// <summary>She / Panther sit at the crate (its obstacle is lifted: she stands right in front of it).</summary>
        bool _atCrate;
        CatVocals _vocals;

        void StartQF46()
        {
            if (GateLeaf != null)
            {
                _gateHome = GateLeaf.localPosition; _gateHomeSet = true;
                foreach (Transform c in GateLeaf) if (c.name.StartsWith("GateWheel")) _gateWheels.Add(c);
            }
            _her7Head = Seven.Bone(HumanBodyBones.Head); if (_her7Head != null) _her7Fwd = _her7Head.InverseTransformDirection(Seven.transform.forward).normalized;
            if (Cat != null) foreach (var t in Cat.GetComponentsInChildren<Transform>(true)) if (t.name == "head") { _catHead = t; _catFwd = t.InverseTransformDirection(Cat.transform.forward).normalized; break; }
            _vocals = gameObject.AddComponent<CatVocals>(); _vocals.Dlg = Dlg;
            foreach (var arr in new[] { Citizens, VignetteCats, Spectators }) if (arr != null) _vocals.Cats.AddRange(arr);
            _vocals.Cats.Add(GateCat); _vocals.Cats.Add(Attendant);
            _vocals.Scene = () => _cut; _vocals.OldBed = () => P7.x > L.MeadowX1;
            _vocals.Quiet = () => _race || _noVocals || (ChapterUI.Live != null && ChapterUI.Live.FadeAlpha > 0.8f);
        }
        /// <summary>The vision, the way to the meadow and the meadow: no city cats to hear.</summary>
        bool _noVocals;

        /// <summary>The gate at u (0 = closed, 1 = open): it only ever moves along its track, and its wheels turn with it.</summary>
        void GateTo(float u)
        {
            if (GateLeaf == null || !_gateHomeSet) return;
            float d = L.GateSlide * u;
            GateLeaf.localPosition = _gateHome + Vector3.right * d;
            foreach (var w in _gateWheels) if (w != null) w.localRotation = Quaternion.Euler(0f, 0f, -d / 0.1f * Mathf.Rad2Deg);
        }

        /// <summary>The top of whatever stands under a point (a ray down from <paramref name="from"/>), or the known height.</summary>
        static float TopAt(Vector3 at, float from, float known)
        {
            if (!CameraOccluders.Ready || !CameraOccluders.AnyRay(new Vector3(at.x, from, at.z), Vector3.down, from + 0.5f, CameraOccluders.AllMask, out float d)) return known;
            float y = from - d; return Mathf.Abs(y - known) < 0.12f ? y : known;
        }
        static float BottomOf(Transform t)
        {
            float y = float.MaxValue;
            foreach (var f in t.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<MeshRenderer>(); if (r == null || !r.enabled || f.sharedMesh == null) continue;
                var b = f.sharedMesh.bounds; var m = f.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++) y = Mathf.Min(y, m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, ((i >> 1) & 1) * 2 - 1, ((i >> 2) & 1) * 2 - 1))).y);
            }
            return y < float.MaxValue ? y : t.position.y;
        }
        /// <summary>QF46 (12): put a prop down ON a surface: its drawn underside on the measured top (never a fixed height that lets it
        /// sink). Why they sank: the box went to y 0 at the podium (both steps ran through it) and at its display (a 20 cm platform), the
        /// trophy to 0.9 m over a step whose top is at 1.10 m.</summary>
        void PutDown(string id, Transform prop, Vector3 at, float from, float known, Transform surface)
        {
            if (prop == null) return;
            float top = TopAt(at, from, known);
            prop.position = new Vector3(at.x, top, at.z);
            float off = top + 0.002f - BottomOf(prop); prop.position += Vector3.up * off;
            Log($"PUT DOWN (QF46 12) {id}: top {top:0.000} m (known {known:0.000}), its underside now {BottomOf(prop):0.000} m");
            if (prop.gameObject.activeInHierarchy) SeatContact.Prop(id, prop, surface);
        }

        /// <summary>An eased turn on the spot (never a snap).</summary>
        IEnumerator Turn7(Vector3 toward, float secs = 0.7f)
        {
            var d = Flat(toward - P7); if (d.sqrMagnitude < 1e-4f) yield break;
            var q0 = Seven.transform.rotation; var q1 = Quaternion.LookRotation(d); if (Quaternion.Angle(q0, q1) < 2f) yield break;
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { Seven.transform.rotation = Quaternion.Slerp(q0, q1, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            Seven.transform.rotation = q1;
        }
        SevenTableIK Ik7 { get { var ik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>(); ik.enabled = true; return ik; } }
        Transform _look7; Vector3 _look7Off;
        /// <summary>7's head and eyes on something (null = let go).</summary>
        void Look7(Transform t, Vector3 off = default) { _look7 = t; _look7Off = off; if (t == null) Ik7.LookW = 0f; }
        void TickLook7() { if (_look7 == null) return; var ik = Ik7; ik.LookPos = _look7.TransformPoint(_look7Off); ik.LookW = 1f; }

        Transform BoxPoint(string n) { if (Retreat == null) return null; var t = Retreat.Find(n); return t != null ? t : Retreat; }
        CatPoseOverlay CatPose => Cat != null ? Cat.GetComponent<CatPoseOverlay>() : null;

        /// <summary>QF46 (10): who looks at what on the lines that name a thing: set as the line starts and checked while it plays
        /// (LINE LOOK). Called from OnLine.</summary>
        void LookOnLine(string id)
        {
            switch (id)
            {
                case "CAT_05_11": case "CAT_05_13": case "CAT_08L_07": DuchessLooks(id, "the little shelf", BoxPoint("ShelfPoint")); break;
                case "CAT_08L_09": DuchessLooks(id, "the packing paper", BoxPoint("PaperPoint")); break;
                case "CAT_08L_11": DuchessLooks(id, "7 (the exchange)", Seven.Bone(HumanBodyBones.Head)); break;
                case "CAT_08L_13": DuchessLooks(id, "the box", BoxPoint("BoxPoint")); break;
                case "CAT_08L_03": Look7(BoxPoint("BoxPoint")); LineLook.Check(id, "the box at the presentation (7)", _her7Head, _her7Fwd, BoxPoint("BoxPoint")); break;
                case "CAT_08L_04": PantherLooks(id, "the box", BoxPoint("BoxPoint")); break;
                case "CAT_08L_12": Look7(Trophy, Vector3.up * 0.5f); LineLook.Check(id, "the trophy (7)", _her7Head, _her7Fwd, Trophy); break;
                case "CAT_08W_07": PantherLooks(id, "the box", BoxPoint("RimPoint")); break;
                case "CAT_08W_P1": StewardLooks(id, "the trophy", Trophy); break;
                case "CAT_08W_P2": case "CAT_08L_P1": StewardLooks(id, "the Deluxe Retreat", BoxPoint("BoxPoint")); break;
                default: if (id.StartsWith("CAT_08") && Steward != null) Steward.Gaze = null; break;
            }
        }
        void DuchessLooks(string id, string what, Transform at)
        {
            if (Duchess == null || at == null) return;
            Duchess.Gaze = at; Duchess.GazeOffset = Vector3.zero;
            LineLook.Check(id, $"{what} (Duchess)", Duchess.Head, Duchess.HeadForward, at);
        }
        void StewardLooks(string id, string what, Transform at)
        {
            if (Steward == null || at == null) return;
            Steward.Gaze = at; Steward.GazeOffset = at == Trophy ? Vector3.up * 0.5f : Vector3.zero;
            LineLook.Check(id, $"{what} (the steward)", Steward.Head, Steward.HeadForward, at);
        }
        void PantherLooks(string id, string what, Transform at)
        {
            var p = CatPose; if (p == null || at == null) return;
            p.LookAt = at.position;
            LineLook.Check(id, $"{what} (Panther)", _catHead, _catFwd, at);
        }

        // ------------------------------------------------------------------------------------------ item 8: the gate opens
        IEnumerator GateOpens()
        {
            Log($"GATE (QF46 8): a sliding gate - its panel moves only along its track (z {L.GateAt.z + L.GateTrack:0.00}), {L.GateSlide:0.0} m into its sleeve; from the track: the waiting cat {Mathf.Abs(L.GateCatAt.z - L.GateAt.z - L.GateTrack):0.0} m, 7 {Mathf.Abs(P7.z - L.GateAt.z - L.GateTrack):0.0} m, Panther {(Cat != null ? Mathf.Abs(Cat.transform.position.z - L.GateAt.z - L.GateTrack) : 0f):0.0} m, the attendant {Mathf.Abs(L.AttendantAt.z - L.GateAt.z - L.GateTrack):0.0} m");
            const float secs = 2.2f;
            DoorSweep.Begin("CAT_02 public gate", GateLeaf, secs);
            AudioKit.Play("cardboard_rustle", L.GateAt + Vector3.up, 0.7f); AudioKit.Play("cat_gate_open", L.GateAt + Vector3.up, 0.9f);
            bool mid = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs)
            {
                GateTo(Mathf.SmoothStep(0f, 1f, t));
                if (!mid && t > 0.5f) { mid = true; if (Shots) { if (GateCat != null) ImageGate.Expect(GateCat.transform, "the waiting cat, the gate half open", 0f, "q46_08_2"); StartCoroutine(Shot("q46_08_2_the_gate_half_open")); } }
                yield return null;
            }
            GateTo(1f);
        }

        // ------------------------------------------------------------------------------------------ item 9: the crate
        /// <summary>CAT_03 from line 04: she walks to the crate and sits; Juniper stays a moment in front of them, Panther hops onto the
        /// smaller box beside her knee; the quiet talk; his head against her hand; she stands up.
        /// Why she sat on nothing: "the low step" was only a position in CattalusLayout (QuietStep) - no builder ever made a step
        /// there - and the pose put on her was the aboard FLOOR pose, whose hips are dropped by a fixed 0.80 m of her height, which
        /// on her legs leaves them ~15 cm up with the knees high. (And the "kneels" before it never showed at all: a Locked 7 is
        /// put back to idle every frame, so PlayAnim did nothing.) Why nothing caught it: STAGING MARKS only
        /// runs on the finale's marks (a standing body), POSE DRIFT only checks that the root stays where it is, STROKE REACH only
        /// aboard's seated talks; nothing compared the hips with a surface. SEAT CONTACT does now, on the drawn body.</summary>
        IEnumerator CrateTalk()
        {
            _atCrate = true;
            float top = L.CrateAt.y + L.CrateSize.y; if (SitCrate != null) top = TopAt(L.CrateAt + new Vector3(0.06f, 0f, 0.1f), 1.2f, top);
            var f = Vector3.right; var right = Vector3.back;
            // she walks over to it (~1.5 s), turns her back to it and sits down
            Shoot(L.CrateAt + f * 3.3f + right * 2.6f + Vector3.up * 1.25f, L.CrateAt + f * 0.6f + Vector3.up * 0.75f, 46f, 0.01f);
            if (Juniper != null) Juniper.WalkTo(L.CrateAt + f * 1.55f - right * 0.55f, 0.55f, "sit");
            if (Cat != null) Cat.GoTo(L.CatBoxAt + f * 0.75f + right * 0.1f, 1.2f, L.CatBoxAt);
            yield return WalkSeven(L.CrateStand, 4f);
            Seven.Lock(true);
            {
                var p0 = P7; var p1 = new Vector3(L.CrateStand.x, P7.y, L.CrateStand.z); var q0 = Seven.transform.rotation; var q1 = Quaternion.LookRotation(f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { float u = Mathf.SmoothStep(0f, 1f, t); Seven.transform.SetPositionAndRotation(Vector3.Lerp(p0, p1, u), Quaternion.Slerp(q0, q1, u)); yield return null; }
                Seven.transform.SetPositionAndRotation(p1, q1);
            }
            if (Juniper != null) { Juniper.Gaze = Seven.Bone(HumanBodyBones.Head); }
            yield return Wait(0.2f);
            SeatContact.Seat("CAT_03 the crate", Seven.transform, SitCrate);
            var rest = SevenRestPose.SitOn(Seven.gameObject, L.CrateAt + f * 0.02f, top);
            Seven.Lock(true);
            while (rest.Weight < 0.5f) yield return null;
            ImageGate.Expect(Seven.transform, "7 sitting down on the crate", 0f, "q46_09_1");
            yield return Shot("q46_09_1_sitting_down_on_the_crate");
            Look7(Juniper != null ? Juniper.Head : null);
            // Panther hops up onto the smaller box beside her knee (closer to eye level) while she settles
            if (Cat != null) StartCoroutine(PantherOntoBox(f));
            for (float t = 0f; t < 3.5f && !rest.Settled; t += Time.deltaTime) yield return null;
            Log("CRATE (QF46 9): seated - " + rest.FitReport);
            yield return Say("CAT_03", 4, 4);                     // You knew about me?
            // low, across them: Juniper's back to the left, the two of them seated
            Shoot(L.CrateAt + f * 2.7f + right * 1.9f + Vector3.up * 0.85f, L.CrateAt + f * 0.45f + right * 0.1f + Vector3.up * 0.62f, 44f, 0.4f);
            yield return Say("CAT_03", 5, 7);                     // Only that he wouldn't leave the assignment alone... / Ahem. / What? You did.
            Look7(_catHead);
            yield return Say("CAT_03", 8, 9);                     // You volunteered? / There was an opening.
            yield return Say("CAT_03", 10, 10);                   // Mm-hmm.
            if (Juniper != null) ImageGate.Expect(Seven.transform, "7 on the crate with Juniper and Panther", 0f, "q46_09_2");
            yield return Shot("q46_09_2_on_the_crate_with_juniper_and_panther");
            // the acquaintance welcomes them and moves on (she walks out of frame; the camera stays with the two of them)
            if (Juniper != null) { Juniper.Gaze = null; Juniper.LookTarget = null; Juniper.WalkTo(L.CrateAt + f * 9f - right * 9f, 0.7f); }
            if (_amb != null) StartCoroutine(AudioKit.Fade(_amb, 0.12f, 1.5f));
            // the low, quiet two-shot: street activity recedes
            var mid = L.CrateAt + f * 0.30f + right * 0.20f;
            Shoot(mid + f * 1.75f + right * 1.45f + Vector3.up * 0.80f, mid + Vector3.up * 0.78f, 36f, 0.01f);
            if (Focus != null) Focus.Set(true, 2.2f);
            yield return Wait(0.6f);
            yield return Shot("c07_low_quiet_two_shot");
            yield return Say("CAT_03", 11, 15);                   // You told me you were sent. ... / Why?
            if (Shots) StartCoroutine(CrateShots(mid, f, right));
            yield return Say("CAT_03", 16, 16);                   // Someone needed help. I thought I could help.
            // 17: her hand comes to rest on his shoulder (on his fur: FurPalm)
            bool touch = true; StartCoroutine(HandOnPanther(rest, () => touch));
            yield return Say("CAT_03", 17, 19);                   // And afterward? Nobody asked you to stay. / No. / I'm glad you did.
            // 20: he leans against her hand
            var pose = CatPose;
            if (pose != null) { pose.Lean = 0.6f; pose.LookAt = HerHead(); }
            yield return Say("CAT_03", 20, 20);                   // So am I.
            yield return Wait(2.2f);                             // hold the moment
            yield return Shot("c08_he_leans_against_her_hand_hold_the_moment");
            touch = false; rest.ReachRight = null;
            if (pose != null) { pose.Lean = 0f; pose.LookAt = null; }
            Log("CRATE (QF46 9): at the end of the talk - " + rest.FitReport + $"; POSE: still on the crate {(rest.Pose == SevenRestPose.Kind.SitSeat ? "yes" : "NO")}");
            yield return Wait(0.9f);
            if (Focus != null) Focus.Set(false);
            // she gets up
            Shoot(L.CrateAt + f * 3.1f + right * 2.3f + Vector3.up * 1.15f, L.CrateAt + f * 0.4f + Vector3.up * 0.8f, 46f, 0.3f);
            Look7(null); Ik7.ReleaseAll("CAT_03 the crate talk");
            rest.Rise();
            bool up = false;
            for (float t = 0f; t < 3f && rest.Pose != SevenRestPose.Kind.None; t += Time.deltaTime)
            {
                if (!up && rest.Weight < 0.5f) { up = true; ImageGate.Expect(Seven.transform, "7 standing up from the crate", 0f, "q46_09_5"); StartCoroutine(Shot("q46_09_5_standing_up")); }
                yield return null;
            }
            rest.EaseIn = false;
            if (_amb != null) StartCoroutine(AudioKit.Fade(_amb, 0.35f, 2f));
            if (Juniper != null) Juniper.gameObject.SetActive(false);
            if (Cat != null) { Cat.Hop(new Vector3(L.CatBoxAt.x + 0.75f, 0f, L.CatBoxAt.z - 0.1f), 0.6f, 0.15f); yield return Wait(0.65f); Cat.Follow(); }
            // a step clear of the crate before its obstacle counts again
            yield return WalkSeven(L.CrateStand + f * 0.7f, 2f);
            Seven.Lock(true);
            _atCrate = false;
        }
        /// <summary>He hops up, turns toward her (a little toward the street, so his nose stays clear of her arm) and sits.</summary>
        IEnumerator PantherOntoBox(Vector3 f)
        {
            float bt = TopAt(L.CatBoxAt + new Vector3(0.1f, 0f, 0.1f), 1.1f, L.CatBoxAt.y + L.CatBoxSize.y);
            if (Flat(Cat.transform.position - L.CatBoxAt).magnitude > 1.3f) Cat.Place(L.CatBoxAt + f * 0.8f, -f);
            Cat.Hop(new Vector3(L.CatBoxAt.x, bt, L.CatBoxAt.z), 0.6f, 0.25f);
            while (Cat.Current == ChapterCat.Mode.Hop) yield return null;
            var to = Quaternion.LookRotation(Flat(L.CrateAt + f * 0.55f - L.CatBoxAt));
            while (Cat.Current == ChapterCat.Mode.Perched && Quaternion.Angle(Cat.transform.rotation, to) > 1f) { Cat.transform.rotation = Quaternion.RotateTowards(Cat.transform.rotation, to, 170f * Time.deltaTime); yield return null; }
            if (Cat.Current == ChapterCat.Mode.Perched) { Cat.Scripted("sit"); var p = CatPose; if (p != null) p.LookAt = HerHead(); }
            Log($"CRATE (QF46 9): Panther sits on the smaller box (top {bt:0.00} m), his paws at {Cat.transform.position.y:0.00} m");
        }
        IEnumerator CrateShots(Vector3 mid, Vector3 f, Vector3 right)
        {
            yield return Wait(0.5f);
            ImageGate.Expect(Seven.transform, "7 seated on the crate (from her side)", 0f, "q46_09_3");
            yield return Cap.ShotFrom("q46_09_3_from_her_side_hips_on_the_crate_boots_down", L.CrateAt + f * 0.35f - right * 2.4f + Vector3.up * 0.75f, L.CrateAt + f * 0.2f + Vector3.up * 0.55f, 40f);
            var k = Seven.Bone(HumanBodyBones.LeftHand); if (k == null) yield break;
            ImageGate.Expect(Seven.transform, "her hands on top of her thighs", 0f, "q46_09_4_insert");
            yield return Cap.ShotFrom("q46_09_4_insert_hands_on_her_thighs", k.position + f * 0.45f - right * 0.35f + Vector3.up * 0.35f, k.position + right * 0.08f, 40f);
        }
        /// <summary>Her right palm onto Panther's near shoulder while the moment lasts (his drawn fur; FurPalm closes the last gap).</summary>
        IEnumerator HandOnPanther(SevenRestPose rest, System.Func<bool> on)
        {
            if (Cat == null) yield break;
            var ik = Ik7; var fp = FurPalm.On(Seven.gameObject); float w = 0f;
            while (on() && rest != null && rest.Pose == SevenRestPose.Kind.SitSeat)
            {
                var sh = Seven.Bone(HumanBodyBones.RightUpperArm); if (sh == null) break;
                var c = Cat.transform; var from = c.position + c.forward * 0.10f + Vector3.up * 0.24f + (sh.position - c.position).normalized * 0.12f;
                if (FurContact.Nearest(c, from, out var surf, out var n, out _))
                {
                    // the wrist a hand's length short of the point, the palm facing his fur
                    var toward = Vector3.ProjectOnPlane(surf - sh.position, n).normalized;
                    rest.ReachNormal = n; rest.ReachRight = surf + n * 0.03f - toward * 0.07f;
                    ik.RightPos = rest.ReachRight.Value; ik.RightW = 1f; ik.RightPalmW = 0f;
                }
                w = Mathf.MoveTowards(w, 1f, Time.deltaTime / 0.8f);
                fp.Set(true, c, "CAT_03 her hand on his shoulder", w);
                yield return null;
            }
            fp.Off(); ik.RightW = 0f;
        }

        // ------------------------------------------------------------------------------------------ item 11: the bike's marked spot
        /// <summary>The bike on its marked spot beside the start, whatever she was doing with it.</summary>
        void ParkForCat06()
        {
            if (Riding && !Bike.Dismount()) Bike.Dismount(true);
            Bike.gameObject.SetActive(true); Bike.Place(L.BikeCheck, 180f);
            float face = Vector3.Angle(Flat(Bike.transform.forward), CattalusCourse.Dir(CattalusCourse.IndexAtDist(-8f)));
            float nearest = float.MaxValue; string what = "-";
            foreach (var (n, d) in new[] { ("the rail's line (x 43.75)", 43.59f - L.BikeCheck.x - 0.7f), ("the low wall", L.BikeCheck.x - 0.7f - (L.LowWall.x + 0.4f)) }) if (d < nearest) { nearest = d; what = n; }
            Log($"BIKE SPOT (QF46 11): parked at {L.BikeCheck}, nose {face:0} deg from the course's direction; nearest thing by the layout: {what} {nearest:0.00} m off its side (at least 0.5)");
            BikePark.Check("CAT_06 before the start");
        }

        // ------------------------------------------------------------------------------------------ items 10 / 12: the presentation
        float BoxX(bool won) => L.PodiumAt.x + (won ? 1.35f : -1.35f);
        float TrophyX(bool won) => L.PodiumAt.x + (won ? -0.75f : 0.65f);
        Vector3 Front(float x, float outBy) => new Vector3(x, _podTop, L.PodiumAt.z + L.PrizeZ - L.RetreatHalf - outBy);
        float _podTop = L.PodiumLow;
        /// <summary>The prizes on the podium's lower step (the box's entry toward the square), the steward on its upper one.</summary>
        void PlacePrizes(bool won)
        {
            if (Retreat != null) { Retreat.rotation = Quaternion.LookRotation(Vector3.back); PutDown("CAT_08 the Deluxe Retreat on the podium", Retreat, new Vector3(BoxX(won), 0f, L.PodiumAt.z + L.PrizeZ), 0.85f, L.PodiumLow, Podium); }
            if (Trophy != null) { Trophy.gameObject.SetActive(true); PutDown("CAT_08 the trophy on the podium", Trophy, new Vector3(TrophyX(won), 0f, L.PodiumAt.z + L.PrizeZ - 0.35f), 0.85f, L.PodiumLow, Podium); }
            _podTop = TopAt(Front(BoxX(won), 0.5f), 0.85f, L.PodiumLow);
        }
        /// <summary>Duchess in the nest, at once (a save loaded after the race).</summary>
        void DuchessInNest(bool won)
        {
            PlacePrizes(won);
            if (Trophy != null) Trophy.gameObject.SetActive(false);
            if (Duchess == null || Retreat == null) return;
            var n = BoxPoint("NestPoint").position;
            Duchess.Place(n, Vector3.back); Duchess.Play("idle", 0f); Duchess.Gaze = null; Duchess.LookTarget = null;
            if (Duchess.Pose != null) { Duchess.Pose.Ride = 1f; Duchess.Pose.RideNow(); }
            StartCoroutine(SettleInNest(0f));
        }
        /// <summary>Her head just over the rim, the rest of her down in the paper (measured from her own head bone).</summary>
        IEnumerator SettleInNest(float secs)
        {
            if (Duchess == null || Retreat == null) yield break;
            var pose = Duchess.Pose; float rim = BoxPoint("RimPoint").position.y, nest = BoxPoint("NestPoint").position.y;
            yield return null; yield return null;
            float t0 = Time.time, drop = pose != null ? pose.RideDrop : 0.2f, y = Duchess.transform.position.y;
            const float HeadOver = 0.015f;
            while (Time.time - t0 < Mathf.Max(secs, 0.1f) + 0.8f)
            {
                float want = nest - drop;
                // the head joint sits HeadOver above the rim; at most 12 cm away from lying on the nest's floor
                if (Duchess.Head != null) want = Mathf.Clamp(Duchess.transform.position.y + (rim + HeadOver - Duchess.Head.position.y), nest - drop - 0.12f, nest - drop + 0.12f);
                y = secs <= 0f ? want : Mathf.MoveTowards(y, want, 0.45f * Time.deltaTime);
                var p = Duchess.transform.position; p.y = y; Duchess.transform.position = p;
                yield return null;
            }
            Log($"DUCHESS IN THE BOX (QF46 10): settled in the nest - her head joint {(Duchess.Head != null ? (Duchess.Head.position.y - rim) * 100f : 0f):0} cm over the rim, the rest of her below it (crouched {drop * 100f:0} cm)");
        }

        /// <summary>The presentation: everyone and everything in place behind a cut (Duchess's racer parked beside the podium), she walks
        /// in forwards and hops up beside the box, the steward presents.</summary>
        IEnumerator Presentation(bool won)
        {
            PlacePrizes(won);
            var P = L.PodiumAt;
            if (Steward != null)
            {
                float st = TopAt(P + new Vector3(0f, 0f, 0.55f), 1.5f, L.PodiumHigh);
                Steward.Place(new Vector3(P.x, st, P.z + 0.55f), Vector3.back); Steward.Play("sit"); Steward.LookTarget = null; Steward.Gaze = null;
            }
            Seven.Place(P + new Vector3(-2.1f, 0f, -3.6f), Vector3.forward); Seven.Lock(true);
            if (Cat != null) { Cat.Place(P + new Vector3(-3.0f, 0f, -3.8f), Vector3.forward); Cat.Hold(BoxPoint("BoxPoint").position, "sit"); }
            if (Race != null)
            {
                Log($"DUCHESS STOPS (QF46 12): between stopping and the presentation her racer moved {Race.DuchessMovedSinceStop:0.0} m along the course (must be 0)");
                Race.ParkDuchess(P + new Vector3(6.4f, 0f, -4.6f), new Vector3(-1f, 0f, 0.35f));
            }
            // her entrance: from her racer, forwards, where the camera sees her come
            var from = P + new Vector3(4.6f, 0f, -3.9f); var edge = P + new Vector3(2.75f, 0f, -3.25f); var up = new Vector3(P.x + 2.25f, _podTop, P.z - 2.0f);
            var beside = Front(BoxX(won) + (won ? 0.1f : 0.25f), 0.42f);
            if (Duchess != null)
            {
                Duchess.transform.localScale = Vector3.one * Mathf.Max(0.1f, Duchess.transform.localScale.x);
                Duchess.Place(from, edge - from); Duchess.LookTarget = null; Duchess.Gaze = BoxPoint("BoxPoint"); Duchess.GazeOffset = Vector3.zero;
                if (Duchess.Pose != null) { Duchess.Pose.Ride = 0f; Duchess.Pose.RideNow(); Duchess.Pose.Lean = 0f; Duchess.Pose.Eat = 0f; Duchess.Pose.PawW = 0f; }
            }
            Log("WALK CUT (QF23 9): CAT_08 - a cut to the podium (everyone in place; Duchess walks the last ~2 m in on screen)");
            if (Duchess != null)
            {
                Shoot(P + new Vector3(1.5f, 1.05f, -6.9f), P + new Vector3(3.0f, 0.5f, -2.9f), 40f, 0.01f);
                Duchess.WalkTo(edge, 0.75f);
                yield return Wait(1.0f);
                ImageGate.Expect(Duchess.transform, "Duchess walks in, her head first", 0f, "q46_10_1");
                if (Shots) StartCoroutine(Cap.ShotFrom("q46_10_1_duchess_walks_in_forwards_side", Duchess.transform.position + new Vector3(-0.5f, 0.6f, -2.4f), Duchess.transform.position + Vector3.up * 0.25f, 38f));
                yield return null;
                Log($"DUCHESS WALKS (QF46 10): her head bone {Vector3.Dot(Duchess.Head != null ? Duchess.Head.position - Duchess.transform.position : Vector3.zero, Duchess.transform.forward) * 100f:0} cm ahead of her middle along the way she walks (must be ahead); {Vector3.Angle(Flat(Duchess.transform.forward), Flat(edge - from)):0} deg off her direction");
                for (float t = 0f; t < 4f && Duchess.Busy; t += Time.deltaTime) yield return null;
                yield return Duchess.Leap(up, _podTop + 0.28f, 0.65f);
                AudioKit.Play("paw_1", up, 0.5f);
                Duchess.Path(new List<Vector3> { new Vector3(P.x + 2.0f, 0f, beside.z - 0.05f), beside }, 0.7f);
            }
            // the podium, everyone, the trophy and the box side by side
            Shoot(P + new Vector3(0.2f, 1.75f, -7.4f), P + new Vector3(0f, 0.95f, -0.8f), 46f, 0.01f);
            CatVocals.Cheer(P, 0.7f);
            yield return Wait(0.5f);
            if (Retreat != null) ImageGate.Expect(Retreat, "the prizes on the podium", 0f, "c31");
            yield return Shot(won ? "c31w_the_presentation" : "c31l_the_presentation");
            if (Shots && Retreat != null)
            {
                ImageGate.Expect(Retreat, "the Deluxe Retreat resting on the podium beside the trophy", 0f, "q46_12_1");
                yield return Cap.ShotFrom("q46_12_1_the_box_on_the_podium_beside_the_trophy", new Vector3((BoxX(won) + TrophyX(won)) * 0.5f + (won ? -1.0f : 1.0f), _podTop + 0.85f, P.z - 5.1f), new Vector3((BoxX(won) + TrophyX(won)) * 0.5f, _podTop + 0.4f, P.z + L.PrizeZ), 42f);
            }
            if (won)
            {
                yield return SayIds("CAT_08W_P1");                  // The Grand Circuit trophy. Congratulations, champion.
                Shoot(new Vector3(TrophyX(true) - 0.5f, _podTop + 0.75f, P.z - 4.4f), Trophy != null ? Trophy.position + Vector3.up * 0.5f : P, 36f, 0.4f);
                yield return Shot("c32w_the_trophy_with_its_sphere");
                yield return SayIds("CAT_08W_P2");                  // And for our runner-up, the Deluxe Retreat.
                // she gazes at the box she has just been given
                yield return AtTheEntry(false);
                ImageGate.Expect(Duchess != null ? Duchess.transform : Retreat, "Duchess gazes at the box she is given", 0f, "q46_10_2w");
                yield return Shot("q46_10_2w_duchess_gazes_at_her_box");
                yield return Wait(0.6f);
                yield return DuchessClimbsIn();
            }
            else yield return SayIds("CAT_08L_P1");                 // Our champion, Duchess! And our runner-up takes home the Deluxe Retreat.
        }
        /// <summary>Duchess in front of the box's entry, facing in (a cut: at most a couple of steps on screen); deep = her face right at it.</summary>
        IEnumerator AtTheEntry(bool deep)
        {
            if (Duchess == null || Retreat == null) yield break;
            var bx = Retreat.position.x; var spot = Front(bx, deep ? 0.17f : 0.40f);
            if (Flat(Duchess.transform.position - spot).magnitude > 0.9f) Duchess.Place(Front(bx, 0.75f), Vector3.forward);
            ShootEntry();
            Duchess.Gaze = BoxPoint(deep ? "ShelfPoint" : "BoxPoint"); Duchess.GazeOffset = Vector3.zero;
            Duchess.WalkTo(spot, 0.45f);
            for (float t = 0f; t < 2.6f && Duchess.Busy; t += Time.deltaTime) yield return null;
            yield return Duchess.TurnTo(Retreat.position);
        }
        /// <summary>The entry from the front quarter, low: her face in profile, the box and the way into it.</summary>
        void ShootEntry(float side = 1f)
        {
            if (Retreat == null) return;
            var e = Front(Retreat.position.x, 0f);
            foreach (var s in new[] { side, -side })
            {
                var c = e + new Vector3(1.45f * s, 0.62f, -1.75f);
                if (RideProbe.Overlap(c, 0.2f, HoverBike.IgnoreRoots, null, false) || !ChapterCamera.ClearLine(c, e + new Vector3(0f, 0.35f, -0.2f))) continue;
                Shoot(c, e + new Vector3(0f, 0.34f, -0.12f), 38f, 0.01f); return;
            }
            Shoot(e + new Vector3(1.45f * side, 1.0f, -1.9f), e + new Vector3(0f, 0.34f, -0.12f), 38f, 0.01f);
        }

        /// <summary>CAT_08L_07 - 13: the shelf, the paper, the exchange.
        /// Why she walked in backwards: her rig was back to front. cleanup_cat.py got her model facing the wrong way (CAT_PRE_ROTZ
        /// -90 instead of 90), so its "front" legs, pelvis and head bone were fitted to her hind legs, neck and tail plume. Everything
        /// that faces a cat along head-minus-pelvis, the NPC GLIDE check (a walk clip plays while she moves) and VEHICLE FRONT (the
        /// racer's own nose) agree with such a rig; she even rode her racer facing its fans. And why she never looked at the box:
        /// see CatFolk.Gaze, and each line turned her LookTarget to 7.</summary>
        IEnumerator DuchessAtTheBox()
        {
            // 07: she peers through the entry at the little shelf
            yield return AtTheEntry(true);
            if (Duchess != null) Duchess.Pose.Lean = 0.55f;
            yield return Wait(0.5f);
            if (Shots) StartCoroutine(DuchessShot("q46_10_2_the_little_shelf_she_peers_in", "Duchess peers in at the shelf", new Vector3(1.25f, 0.55f, -1.35f)));
            yield return Say("CAT_08L", 7, 7);                    // Does yours have the little shelf inside?
            HerFaceCloseUp();
            Look7(BoxPoint("EntryPoint"));
            yield return Say("CAT_08L", 8, 8);                    // Um... yes.
            // 09: the paper beside the entry: she turns to it and sniffs
            if (Duchess != null)
            {
                Duchess.Pose.Lean = 0f; Duchess.Gaze = BoxPoint("PaperPoint");
                ShootEntry(-1f);
                yield return Duchess.TurnTo(BoxPoint("PaperPoint").position, 140f);
                Duchess.Pose.EatGain = 1f; Duchess.Pose.Eat = 0.75f;
                AudioKit.Play("paper_crinkle", BoxPoint("PaperPoint").position, 0.5f);
                yield return Wait(0.6f);
                if (Shots) StartCoroutine(DuchessShot("q46_10_3_and_the_paper_she_sniffs_it", "Duchess sniffs the packing paper", new Vector3(-1.1f, 0.5f, -1.3f)));
            }
            yield return Say("CAT_08L", 9, 9);                    // And the paper?
            if (Duchess != null) { Duchess.Pose.Eat = 0f; }
            HerFaceCloseUp();
            yield return Say("CAT_08L", 10, 10);                  // That's included.
            // 11: the trophy: a cut - she comes round behind it (it stands between her and 7), then looks at 7
            if (Duchess != null && Trophy != null)
            {
                var away = Flat(Trophy.position - P7).normalized; var spot = Trophy.position + away * 0.52f; spot.y = _podTop;
                var start = spot + (away + Vector3.right * 0.8f).normalized * 0.42f; start.y = _podTop;
                Duchess.Place(start, spot - start); Duchess.Gaze = Trophy; Duchess.GazeOffset = Vector3.up * 0.2f;
                var tp = Trophy.position; var sd = Vector3.Cross(Vector3.up, away);
                Shoot(tp - away * 1.5f + sd * 1.5f + Vector3.up * 0.75f, tp + away * 0.2f + Vector3.up * 0.4f, 42f, 0.01f);
                Duchess.WalkTo(spot, 0.45f);
                for (float t = 0f; t < 1.8f && Duchess.Busy; t += Time.deltaTime) yield return null;
                yield return Duchess.TurnTo(P7);
                Duchess.Gaze = Seven.Bone(HumanBodyBones.Head); Duchess.GazeOffset = Vector3.zero;
                Look7(Duchess.Head);
                yield return Wait(0.5f);
            }
            if (Shots) StartCoroutine(DuchessShot("q46_10_4_would_you_consider_an_exchange", "Duchess asks 7", new Vector3(1.3f, 0.6f, -1.4f)));
            yield return Say("CAT_08L", 11, 11);                  // Would you consider an exchange?
            yield return NudgeTrophy();
            yield return Shot("c33l_would_you_consider_an_exchange");
            if (Trophy != null) yield return Turn7(Trophy.position);
            HerFaceCloseUp();
            yield return Say("CAT_08L", 12, 12);                  // The trophy for the box?
            // 13: back to the box
            if (Duchess != null && Trophy != null)
            {
                var d = Duchess.transform.position; var sd = Vector3.Cross(Vector3.up, Flat(Retreat.position - d).normalized);
                Duchess.Gaze = BoxPoint("BoxPoint"); Duchess.GazeOffset = Vector3.zero;
                var c = d + sd * (Vector3.Dot(sd, Vector3.back) > 0f ? 1.9f : -1.9f) + Vector3.up * 0.55f; Shoot(c, d + Flat(Retreat.position - d).normalized * 0.25f + Vector3.up * 0.3f, 42f, 0.01f);
                yield return Duchess.TurnTo(Retreat.position);
            }
            yield return Say("CAT_08L", 13, 13);                  // I have trophies.
            Look7(null);
            yield return Wait(0.3f);
        }
        IEnumerator DuchessShot(string name, string what, Vector3 off)
        {
            yield return Wait(0.35f);
            if (Duchess == null) yield break;
            ImageGate.Expect(Duchess.transform, what, 0f, name.Substring(0, 8));
            yield return Cap.ShotFrom(name, Duchess.transform.position + off, Duchess.transform.position + Vector3.up * 0.3f, 40f);
        }
        /// <summary>Two pushes of her paw: the trophy slides toward 7 on the step (it stays standing on it).</summary>
        IEnumerator NudgeTrophy()
        {
            if (Duchess == null || Trophy == null) yield break;
            var dir = Flat(P7 - Trophy.position).normalized; var p0 = Trophy.position; float moved = 0f;
            for (int push = 0; push < 2; push++)
            {
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
                {
                    Duchess.Pose.PawTo = Trophy.position - dir * 0.24f + Vector3.up * 0.16f; Duchess.Pose.PawW = 1f;
                    float k = Mathf.Clamp01((t - 0.35f) / 0.65f); Trophy.position = p0 + dir * (moved + 0.07f * Mathf.SmoothStep(0f, 1f, k));
                    yield return null;
                }
                moved += 0.07f; AudioKit.Play("climb_scuff", Trophy.position, 0.35f, 0.08f);
                if (push == 0 && Shots) StartCoroutine(DuchessShot("q46_10_5_she_pushes_the_trophy_toward_her", "Duchess pushes the trophy", new Vector3(1.2f, 0.55f, -1.3f)));
                Duchess.Pose.PawW = 0f; yield return Wait(0.3f);
            }
            Duchess.Pose.PawTo = null;
            Log($"NUDGE (QF46 10): the trophy pushed {Flat(Trophy.position - p0).magnitude * 100f:0} cm toward 7, its underside {BottomOf(Trophy):0.000} m (the step {_podTop:0.000} m)");
            SeatContact.Prop("CAT_08L the trophy after her push", Trophy, Podium);
        }

        /// <summary>She jumps in over the folded-down front flap, lands in the nest, turns round in the paper and settles: only her head
        /// shows. (Before: placed INSIDE the solid box facing away, walked out of it to the threshold, dropped back into it.)</summary>
        IEnumerator DuchessClimbsIn()
        {
            if (Duchess == null || Retreat == null) yield break;
            var bx = Retreat.position.x; var start = Front(bx, 0.50f); var nest = BoxPoint("NestPoint").position; float rim = BoxPoint("RimPoint").position.y;
            Duchess.Pose.Lean = 0f; Duchess.Pose.Eat = 0f; Duchess.Pose.PawW = 0f;
            if (Flat(Duchess.transform.position - start).magnitude > 0.35f) Duchess.Place(Front(bx, 0.80f), Vector3.forward);
            Duchess.Gaze = BoxPoint("RimPoint"); Duchess.GazeOffset = Vector3.zero;
            var e = Front(bx, 0f);
            Shoot(e + new Vector3(2.3f, 0.95f, -1.7f), e + new Vector3(0f, 0.62f, 0.15f), 44f, 0.01f);
            if (Flat(Duchess.transform.position - start).magnitude > 0.12f) { Duchess.WalkTo(start, 0.45f); for (float t = 0f; t < 2f && Duchess.Busy; t += Time.deltaTime) yield return null; }
            yield return Duchess.TurnTo(Retreat.position);
            ImageGate.Expect(Duchess.transform, "Duchess looks up at the box's rim", 0f, "c35_");
            yield return Shot("c35_duchess_climbs_into_the_box");
            // gathers herself, and up
            Duchess.Pose.Crouch = 0f; Duchess.Pose.Lean = 0.5f; yield return Wait(0.35f); Duchess.Pose.Lean = 0f;
            AudioKit.Play("paw_2", start, 0.5f);
            if (Shots) StartCoroutine(LeapShot(e, rim));
            yield return Duchess.Leap(nest + Vector3.forward * 0.02f, rim + 0.27f, 0.9f);
            AudioKit.Play("cardboard_rustle", Retreat.position, 0.9f); AudioKit.Play("paper_crinkle", Retreat.position, 0.8f);
            if (RetreatPaper != null) StartCoroutine(Crinkle());
            Duchess.Gaze = null;
            // she turns round in the paper as she folds down, to face them
            Duchess.Pose.Ride = 1f;
            var q0 = Duchess.transform.rotation; var q1 = Quaternion.LookRotation(Vector3.back);
            var settle = StartCoroutine(SettleInNest(0.9f));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { Duchess.transform.rotation = Quaternion.Slerp(q0, q1, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            Duchess.transform.rotation = q1;
            yield return settle;
            Duchess.Gaze = Seven.Bone(HumanBodyBones.Head); Duchess.GazeOffset = Vector3.zero;
            Shoot(e + new Vector3(0.9f, 1.15f, -2.3f), e + new Vector3(0f, 0.8f, 0.3f), 38f, 0.3f);
            yield return Wait(0.7f);
            ImageGate.Expect(Duchess.transform, "Duchess settled in the box, only her head showing", 0f, "q46_10_7");
            yield return Shot("q46_10_7_settled_only_her_head_showing");
            SeatContact.Prop("CAT_08 the Deluxe Retreat with her in it", Retreat, Podium);
            Log("CAT_08: Duchess leaps into the Deluxe Retreat and settles in its paper (only her head shows)");
        }
        IEnumerator LeapShot(Vector3 e, float rim)
        {
            yield return Wait(0.42f);
            ImageGate.Expect(Duchess.transform, "Duchess in mid-leap over the rim", 0f, "q46_10_6");
            yield return Cap.ShotFrom("q46_10_6_duchess_leaps_over_the_rim", e + new Vector3(2.4f, 0.8f, -1.2f), new Vector3(e.x, rim + 0.1f, e.z + 0.05f), 42f);
        }
    }
}
