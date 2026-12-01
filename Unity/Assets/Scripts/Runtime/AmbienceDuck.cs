using UnityEngine;

namespace Seven
{
    /// <summary>QF48 (9): on every ambience loop (AudioKit.Loop): it drops to 40 % while anyone speaks and comes back after. On the samples
    /// themselves, so it never fights the directors' own fades of the source's volume.</summary>
    public class AmbienceDuck : MonoBehaviour
    {
        public static volatile float LevelNow = 1f;
        public static float Level { get => LevelNow; set => LevelNow = value; }
        float _g = 1f;
        void OnAudioFilterRead(float[] data, int channels)
        {
            float to = LevelNow; if (_g == 1f && to == 1f) return;
            float step = (to - _g) / Mathf.Max(1, data.Length);
            for (int i = 0; i < data.Length; i++) { _g += step; data[i] *= _g; }
            _g = to;
        }
    }
}
