using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF75 (4) - Dan: "What is that light?" while the camera looks at a wall; the drones attack off screen. A line about a thing in the
    /// world shows the thing, for a player as much as in the walkthrough. A director names the thing beside the line (<see cref="Set"/>):
    ///  - while she has control: the camera turns toward it as the line starts, 7 still in the picture, gently, and lets go the moment the
    ///    player moves the stick (<see cref="ChapterCamera.Glance"/>);
    ///  - in a cutscene shot: if the thing is not clearly in the shot, the line plays over a shot past 7 toward it, then the shot returns.
    /// Logged per line: LINE LOOK (QF75 4), with how much of the line the thing was really in view.
    /// </summary>
    public static class SubjectLook
    {
        class Entry { public string What; public System.Func<Vector3?> At; public float Size; }
        static readonly Dictionary<string, Entry> _of = new Dictionary<string, Entry>(); static UnityEngine.SceneManagement.Scene _scene;
        static Entry _on; static string _id, _how; static int _frames, _seen; static string _voWas; static bool _voSet, _insert; static Vector3 _p0, _l0, _pI; static float _f0;
        public static int Lines, Failed; static readonly List<string> _bad = new List<string>();

        /// <summary>size = how big the thing is (m): it must fill at least about a tenth of the picture's height.</summary>
        public static void Set(string line, string what, System.Func<Vector3?> at, float size = 2f)
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (sc != _scene) { _of.Clear(); _scene = sc; _on = null; }
            _of[line] = new Entry { What = what, At = at, Size = size };
        }
        static ChapterCamera CamNow => Camera.main != null ? Camera.main.GetComponent<ChapterCamera>() : null;
        static bool InView(Camera c, Vector3 pos, Quaternion rot, float fov, Vector3 at, float size, out bool big)
        {
            var v = Quaternion.Inverse(rot) * (at - pos); float h = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); big = false;
            if (v.z < 0.3f) return false;
            float x = v.x / (v.z * h * c.aspect), y = v.y / (v.z * h); big = size / (2f * v.z * h) >= 0.09f;
            return Mathf.Abs(x) < 0.88f && Mathf.Abs(y) < 0.88f && Clear(pos, at, size);
        }
        // the thing itself may hold its own middle: a line that ends within its size counts
        static bool Clear(Vector3 a, Vector3 b, float size) { var d = b - a; float l = d.magnitude; return l < 0.5f || ChapterCamera.ClearLine(a, b - d / l * Mathf.Min(l * 0.5f, size * 0.55f + 0.1f)); }

        public static void Begin(VoiceBank.Line line)
        {
            _on = null; if (line == null || !_of.TryGetValue(line.Id, out var e) || UnityEngine.SceneManagement.SceneManager.GetActiveScene() != _scene) return;
            var at = e.At(); var cc = CamNow; if (cc == null) return;
            _on = e; _id = line.Id; _frames = _seen = 0; _insert = false; _voSet = false; _how = "not there";
            if (!at.HasValue) return;
            var cam = cc.GetComponent<Camera>();
            if (!cc.InShot)
            {
                _how = cc.Glance(e.At, (line.Clip != null ? line.Clip.length : 2f) + 0.6f) ? "the camera turns to it" : "she hangs / rides / fights: the camera stays";
                return;
            }
            cc.ShotNow(out _p0, out _l0); _f0 = cam.fieldOfView;
            _voWas = DialogueFraming.VoiceOver; _voSet = true; DialogueFraming.VoiceOver = e.What;
            if (InView(cam, _p0, Quaternion.LookRotation(_l0 - _p0), _f0, at.Value, e.Size, out bool big) && big) { _how = "already in the shot - the shot stays on it"; return; }
            // past her toward it: her in the near foreground when she is near enough, else close to the thing
            var s = ChapterSeven.Live; var her = s != null ? s.transform.position : _p0; var to = at.Value - her; to.y = 0f; float far = to.magnitude; to = far > 0.1f ? to / far : Vector3.forward; var side = Vector3.Cross(Vector3.up, to);
            var l = new List<Vector3>();
            float want = e.Size / (2f * Mathf.Tan(21f * Mathf.Deg2Rad) * 0.2f);                  // this near, it fills a fifth of the picture
            void Add(Vector3 c) { if (l.Count < 14 && Clear(c, at.Value, e.Size) && !RideProbe.Overlap(c, 0.25f, null, null, false)) l.Add(c); }
            if (far < want * 1.6f) foreach (var k in new[] { 1.7f, 2.4f }) foreach (var sd in new[] { 0.75f, -0.75f, 1.3f, -1.3f }) foreach (var up in new[] { 1.75f, 2.3f }) Add(her - to * k + side * sd + Vector3.up * up);
            bool past = l.Count > 0;
            if (!past) foreach (var k in new[] { 1f, 0.7f, 1.4f }) foreach (var a in new[] { 0f, 25f, -25f, 50f, -50f }) foreach (var up in new[] { 0.2f, 0.45f }) Add(at.Value - Quaternion.Euler(0f, a, 0f) * to * Mathf.Min(want, Mathf.Max(3f, far)) * k + Vector3.up * want * up);
            if (l.Count == 0) { _how = "no clear view of it"; return; }
            var look = past ? Vector3.Lerp(at.Value, her + Vector3.up * 1.4f, 0.12f) : at.Value;
            ViewPick.Pick(cam, l, look, 44f, out _pI, out _);
            cc.Shot(_pI, look, 0.01f, true, 44f); _insert = true; _how = past ? "a shot past her toward it" : "a shot of it";
        }
        public static void During()
        {
            if (_on == null) return; var cc = CamNow; if (cc == null) return; var at = _on.At(); if (!at.HasValue) return;
            var cam = cc.GetComponent<Camera>(); _frames++;
            if (_insert && cc.InShot) { cc.ShotNow(out var p, out _); if ((p - _pI).sqrMagnitude < 0.01f) cc.Shot(_pI, at.Value, 0.35f, false, 44f); }          // it may move (a sentry)
            if (InView(cam, cam.transform.position, cam.transform.rotation, cam.fieldOfView, at.Value, _on.Size, out _)) _seen++;
        }
        public static void End()
        {
            if (_on == null) return; var cc = CamNow;
            if (_voSet) DialogueFraming.VoiceOver = _voWas;
            if (_insert && cc != null && cc.InShot) { cc.ShotNow(out var p, out _); if ((p - _pI).sqrMagnitude < 0.01f) cc.Shot(_p0, _l0, 0.01f, true, _f0); }
            float k = _frames > 0 ? _seen / (float)_frames : 0f; bool ok = k >= 0.5f; Lines++; if (!ok) { Failed++; _bad.Add(_id); }
            string s = $"LINE LOOK (QF75 4) {_id}: {_on.What} - {_how}; in view {k * 100f:0} % of the line - {(ok ? "PASS" : "FAIL")}";
            Debug.Log("[Seven] " + s); ChapterCapture.I?.Log(s); _on = null;
        }
        public static string Summary() => $"LINE LOOK (QF75 4) SUMMARY: {Lines} lines about a thing in the world, not in view {Failed} (must be 0){(_bad.Count > 0 ? ": " + string.Join(", ", _bad) : "")}";
    }

    public partial class ChapterCamera
    {
        // QF75 (4): a gentle turn toward something being talked about while she has control
        System.Func<Vector3?> _gl; float _glUntil, _glYawVel, _glPitchVel, _glOff, _glCheck;
        public bool Glancing => _gl != null && Time.time < _glUntil;
        public void ShotNow(out Vector3 pos, out Vector3 look) { pos = _shotPos; look = _shotLook; }
        public bool Glance(System.Func<Vector3?> at, float seconds)
        {
            if (at == null || _shot || Target == null || RidingNow || Lift > 0.05f || RaceMode || BossFight.Active != null && !BossFight.Active.Over) return false;
            _gl = at; _glUntil = Time.time + seconds; _glYawVel = _glPitchVel = 0f; _glOff = 0f; _glCheck = 0f; return true;
        }
        /// <summary>One frame of it (true = it steers; the player's own stick ends it at once).</summary>
        bool GlanceStep(float dt, bool userTurn)
        {
            if (_gl == null) return false;
            if (userTurn || Time.time > _glUntil || Lift > 0.05f) { _gl = null; return false; }
            var a = _gl(); if (!a.HasValue) return false;
            var to = a.Value - (Target.position + Vector3.up * LookHeight); var fl = new Vector3(to.x, 0f, to.z); if (fl.magnitude < 0.8f) return false;
            float yaw = Quaternion.LookRotation(fl).eulerAngles.y, pitch = Mathf.Clamp(DefaultPitch * 0.6f + Mathf.Atan2(-to.y, fl.magnitude) * Mathf.Rad2Deg * 0.7f, MinPitch, 40f);
            if (Time.time >= _glCheck)
            {
                _glCheck = Time.time + 0.4f; var f = Target.position + Vector3.up * LookHeight; float best = 9e9f, off = _glOff;
                foreach (float o in new[] { 9f, -9f, 20f, -20f, 34f, -34f, 50f, -50f })            // a little to one side of her: she never covers it
                {
                    var c = f + Quaternion.Euler(pitch, yaw + o, 0f) * Vector3.back * Distance; float s = Mathf.Abs(o) + (Mathf.Sign(o) != Mathf.Sign(_glOff) ? 6f : 0f);
                    if (!ClearLine(f, c)) s += 60f; if (!ClearLine(c, a.Value)) s += 120f;
                    if (s < best) { best = s; off = o; }
                }
                _glOff = off;
            }
            Yaw = Mathf.SmoothDampAngle(Yaw, yaw + _glOff, ref _glYawVel, 0.32f, 240f); Pitch = Mathf.SmoothDamp(Pitch, pitch, ref _glPitchVel, 0.35f);
            return true;
        }
    }
}
