using UnityEngine;

namespace Seven
{
    /// <summary>QF65 (Dan): every Grand Circuit vehicle has its own engine. One loop per kind of vehicle (gc_engine_light / heavy / drill / jet /
    /// aquarium, 7's bike = the story bike's bike_hum), pitched per vehicle (big and heavy = lower) and rising with its speed; the player's own
    /// engine is closer and louder, the rest are heard as they pass. Under the music and the voices (the SFX bus). Silent in the showroom.</summary>
    public class GcEngineAudio : MonoBehaviour
    {
        //                                         7          Duchess    Tunneler   Nela       Viper     Scree     Ratwing   Panther    Wormmaster Bridge     Elarim     Cetacean      Machinist
        static readonly string[] Loop = { "bike_hum", "gc_engine_light", "gc_engine_drill", "gc_engine_light", "gc_engine_jet", "gc_engine_jet", "gc_engine_jet", "gc_engine_light", "gc_engine_heavy", "gc_engine_heavy", "gc_engine_light", "gc_engine_aquarium", "gc_engine_heavy" };
        static readonly float[] Pitch = { 1.00f, 1.12f, 0.80f, 1.00f, 0.95f, 1.08f, 1.15f, 1.25f, 0.78f, 0.92f, 0.90f, 0.95f, 0.72f };
        public int Racer;
        GcRacer _r; AudioSource _src; float _p;
        public static int Made;

        void Start()
        {
            _r = GetComponentInParent<GcRacer>();
            if (_r == null) { enabled = false; return; }                 // the showroom's turntable: no engine
            int i = Mathf.Clamp(Racer, 0, Loop.Length - 1);
            _src = AudioKit.Loop(Loop[i], transform, null, _r.Human ? 0.34f : 0.26f, AudioKit.Bus.Sfx, _r.Human ? 6f : 4f, 70f);
            if (_src == null) { enabled = false; return; }
            _src.spatialBlend = _r.Human ? 0.55f : 1f; _src.dopplerLevel = 0.4f; _src.priority = _r.Human ? 40 : 110;
            _p = Pitch[i]; Made++;
        }

        void Update()
        {
            if (_src == null) return;
            float top = _r.Stats != null && _r.Stats.Top > 1f ? _r.Stats.Top : 50f;
            float k = Mathf.Clamp01(_r.V / top);
            // idle at the grid, up with speed, a little extra while boosting; paused with the game (the pause menu stops time)
            float want = _p * (0.72f + 0.55f * k + (_r.BoostT > 0f ? 0.08f : 0f));
            _src.pitch = Mathf.Lerp(_src.pitch, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
            if (Time.timeScale < 0.01f) { if (_src.isPlaying) _src.Pause(); } else if (!_src.isPlaying) _src.UnPause();
        }
    }
}
