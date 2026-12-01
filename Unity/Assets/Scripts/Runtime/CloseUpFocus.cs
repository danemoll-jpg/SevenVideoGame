using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Seven
{
    /// <summary>
    /// Round 10 galley camera: a shallow depth of field for the over-the-shoulder shots and the eye close-ups
    /// (a high-priority global Volume with a Bokeh DepthOfField; weight 0 = off). Monochrome by construction.
    /// </summary>
    public class CloseUpFocus : MonoBehaviour
    {
        Volume _v;
        DepthOfField _dof;
        float _target;

        void Awake()
        {
            // The builder puts a Volume with a DepthOfField profile asset here, so the DOF shaders ship with the build
            // (URP strips post-processing shaders no profile in the build uses).
            _v = GetComponent<Volume>();
            if (_v != null && _v.sharedProfile != null && _v.profile.TryGet(out _dof)) { _v.weight = 0f; return; }
            if (_v == null) _v = gameObject.AddComponent<Volume>();
            _v.isGlobal = true; _v.priority = 100f; _v.weight = 0f;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            _dof = prof.Add<DepthOfField>(true);
            _dof.mode.Override(DepthOfFieldMode.Bokeh);
            _dof.focusDistance.Override(1f);
            _dof.focalLength.Override(70f);
            _dof.aperture.Override(2.2f);
            _v.sharedProfile = prof;
        }

        /// <summary>Focus at a distance (m) with a given lens; off = sharp everywhere again.</summary>
        public void Set(bool on, float focus = 1f, float focalLength = 70f, float aperture = 2.2f)
        {
            _target = on ? 1f : 0f;
            if (on) { _dof.focusDistance.Override(focus); _dof.focalLength.Override(focalLength); _dof.aperture.Override(aperture); }
            if (!on) _v.weight = 0f;
        }
        public void Focus(float focus) => _dof.focusDistance.Override(focus);
        public bool On => _target > 0.5f;
        /// <summary>QF48 (19): a scene has its own close-up focus on: the shot it was set for was composed on purpose.</summary>
        public static bool AnyOn { get { if (_all == null || _allAt != Time.frameCount) { _allAt = Time.frameCount; _all = FindObjectsByType<CloseUpFocus>(FindObjectsInactive.Exclude); } foreach (var f in _all) if (f != null && f.On) return true; return false; } }
        static CloseUpFocus[] _all; static int _allAt;
        /// <summary>QF46: a journey starts sharp - the last close-up's focus stayed on for the whole trip to Cattalus (rc9 too).</summary>
        public static void AllOff() { foreach (var f in FindObjectsByType<CloseUpFocus>(FindObjectsInactive.Exclude)) f.Set(false); }

        /// <summary>QF24 (24) - Dan's blurry "Set course" screen: a talk's close-up depth of field (the lap / objects inserts)
        /// stayed on after the talk ended, so free play aboard was soft. ReleaseOnControl: whenever the player has control (no
        /// cutscene shot, no camera hold, no talk) the focus is forced off within a frame - every talk, skipped or interrupted,
        /// game-wide. Check runs log POST FX (QF24 24) for every release.</summary>
        public static int Releases; public static float LongestOnWithControl;
        float _onWithControl;
        void Update()
        {
            if (_target > 0f) _v.weight = Mathf.MoveTowards(_v.weight, _target, Time.deltaTime * 6f);
            bool control = false; try { control = MusicSystem.HasControl != null && MusicSystem.HasControl(); } catch { }
            if (control && (_v.weight > 0f || _target > 0f))
            {
                _onWithControl += Time.deltaTime;
                LongestOnWithControl = Mathf.Max(LongestOnWithControl, _onWithControl);
                _target = 0f; _v.weight = 0f; Releases++;
                if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log($"POST FX (QF24 24): control returned with the close-up depth of field still on - released ({_onWithControl * 1000f:0} ms after control came back; must be within a frame)");
                _onWithControl = 0f;
            }
            else if (!control) _onWithControl = 0f;
        }
    }
}
