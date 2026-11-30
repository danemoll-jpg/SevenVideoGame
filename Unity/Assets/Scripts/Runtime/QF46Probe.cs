using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Seven
{
    /// <summary>QF46: the per-frame side of the checks in QF46Watch.cs (check runs only; QF45Watch adds it). It runs after everything
    /// that moves or poses a body, and it finds by itself what nobody declared: doors that move, seated poses, conversations.</summary>
    [DefaultExecutionOrder(32000)]
    public class QF46Probe : MonoBehaviour
    {
        static readonly string[] DoorNames = { "Door", "Gate", "Shutter", "Leaf", "Hatch", "Grille", "Partition", "Barrier" };
        static readonly string[] NotDoors = { "Frame", "Rim", "Glow", "Light", "Lamp", "Sign", "Beam", "Halo", "Post", "Lintel", "Jamb", "Panel", "Console", "Switch", "Handle", "Cap", "Seam", "Lock", "Cable", "Feed" };
        class D { public Transform T; public Vector3 P, Mid; public Quaternion Q; public Renderer R; }
        readonly List<D> _doors = new List<D>(); float _doorsAt, _peopleAt, _seatAt; int _scene = -1;
        List<(Transform root, Animator anim)> _people = new List<(Transform, Animator)>();
        DialoguePlayer[] _dlg = new DialoguePlayer[0]; float _dlgAt, _quiet = 9f; string _line;

        void OnEnable() { RenderPipelineManager.beginCameraRendering += OnRender; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= OnRender; }
        void OnRender(ScriptableRenderContext ctx, Camera cam) { if (cam == Camera.main) VideoHandoff.Rendered(cam); }

        void LateUpdate()
        {
            int sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetHashCode();
            if (sc != _scene)
            {
                _scene = sc; DoorSweep.Flush(); LineLook.Flush(); SeatContact.Forget(); WalkFacing.Forget(); DrawnBody.Forget(); ScreenMountCheck.Forget();
                _doors.Clear(); _people.Clear(); _doorsAt = Time.unscaledTime + 1.5f; _peopleAt = 0f; _line = null; _quiet = 9f;
            }
            if (Time.unscaledTime > _peopleAt) { _peopleAt = Time.unscaledTime + 1.5f; _people = DrawnBody.Everyone(); }
            Doors(); DoorSweep.Tick(_people);
            WalkFacing.Tick(_people);
            if (Time.time > _seatAt) { _seatAt = Time.time + 0.4f; SeatContact.Tick(_people, Camera.main); }
            Conversations();
            LineLook.Tick(_line);
            ScreenMountCheck.Tick(Camera.main);
            OrbitClean.Tick(Camera.main);
        }

        void Doors()
        {
            if (Time.unscaledTime > _doorsAt)
            {
                _doorsAt = Time.unscaledTime + 4f; _doors.RemoveAll(d => d.T == null); var have = new HashSet<Transform>(); foreach (var d in _doors) have.Add(d.T);
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    // the topmost object with a door's name above this mesh (the copies of a level seen from the saucer never move)
                    Transform top = null;
                    for (var t = r.transform; t != null; t = t.parent)
                    {
                        if (t.name.StartsWith("Outside_") || t.name.StartsWith("Holo_")) { top = null; break; }
                        if (IsDoor(t.name) && (t == r.transform || t.childCount < 24)) top = t;
                    }
                    if (top != null && have.Add(top)) _doors.Add(new D { T = top, P = top.localPosition, Q = top.localRotation, R = r, Mid = r.bounds.center });
                }
            }
            foreach (var d in _doors)
            {
                if (d.T == null) continue;
                var p = d.T.localPosition; var q = d.T.localRotation;
                float dp = d.T.parent != null ? d.T.parent.TransformVector(p - d.P).magnitude : (p - d.P).magnitude, dq = Quaternion.Angle(q, d.Q);
                // turning on the spot (a hand wheel, a dial): its own middle stays where it is - it sweeps nothing. A hinged leaf's moves.
                bool spot = dp < 0.0015f && d.R != null && (d.R.bounds.center - d.Mid).magnitude < 0.07f * dq * Mathf.Deg2Rad * d.R.bounds.size.magnitude;
                if (d.R != null) d.Mid = d.R.bounds.center;
                d.P = p; d.Q = q;
                if (spot) continue;
                if (dp < 0.0015f && dq < 0.1f || dp > 1.2f || dq > 40f) continue;            // still, or placed
                if (!d.T.gameObject.activeInHierarchy || DoorSweep.Watching(d.T) || d.T.GetComponentInParent<Animator>() != null || d.T.GetComponentInParent<HoverBike>() != null) continue;
                DoorSweep.Start(d.T.name, d.T, 4f, true);
            }
        }
        static bool IsDoor(string n)
        {
            bool yes = false; foreach (var s in DoorNames) if (n.Contains(s)) { yes = true; break; }
            if (!yes) return false;
            foreach (var s in NotDoors) if (n.Contains(s)) return false;
            return true;
        }

        /// <summary>The start of every conversation (a line after 2 s without one): the parked bike.</summary>
        void Conversations()
        {
            if (Time.unscaledTime > _dlgAt) { _dlgAt = Time.unscaledTime + 1f; _dlg = FindObjectsByType<DialoguePlayer>(FindObjectsSortMode.None); }
            string line = null; foreach (var d in _dlg) if (d != null && d.Current != null) { line = d.Current.Id; break; }
            if (line != null && line != _line && _quiet > 2f) BikePark.Check(line);
            _quiet = line != null ? 0f : _quiet + Time.deltaTime; _line = line;
        }

        /// <summary>The summaries (QF45Watch.Report: every chapter check run and every whole-game run).</summary>
        public static void Report()
        {
            DoorSweep.Flush(); LineLook.Flush(); VideoHandoff.Flush();
            QF45Watch.Log(DoorSweep.Summary());
            QF45Watch.Log(SeatContact.Summary());
            QF45Watch.Log(WalkFacing.Summary());
            QF45Watch.Log(LineLook.Summary());
            QF45Watch.Log(BikePark.Summary());
            QF45Watch.Log(VideoHandoff.Summary());
            QF45Watch.Log(OrbitClean.Summary());
            QF45Watch.Log(KitCarried.Summary());
            QF45Watch.Log(CatVocals.Summary());
        }
    }
}
