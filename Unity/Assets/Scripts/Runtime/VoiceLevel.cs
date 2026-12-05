using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF48 (9) - Dan: the whales speak very quietly. What hid them: almost all of the Keeper's voice is below 300 Hz (15 dB less than
    /// 7 in the 300 Hz - 1 kHz range that carries words), and on every line a deep whale call in that same range played over it, on
    /// top of an underwater ambience that never ducked. (The line itself is 2D: distance never mattered.)
    /// Now: the whales' lines play with a clearer middle range; every line of every speaker plays with its own measured gain
    /// (Resources/Voice/voice_levels.json, made by Tools/Voice/make_voice_levels.py), so all land within 2 LU of one target; the call
    /// is a soft one before the line; and the ambience ducks under dialogue (AudioKit). The recorded takes are never changed.
    /// Runs on the voice source's own samples, after its other filters; peaks are rounded off, never clipped.
    /// </summary>
    public class VoiceLevel : MonoBehaviour
    {
        [System.Serializable] class Row { public string id = ""; public float gain = 0f; }
        [System.Serializable] class Table { public float target = 0f; public List<Row> lines = new List<Row>(); }
        static Dictionary<string, float> _db;
        public static int Set, Missing; static readonly List<string> _missing = new List<string>();

        static void Load()
        {
            if (_db != null) return; _db = new Dictionary<string, float>();
            var ta = Resources.Load<TextAsset>("Voice/voice_levels"); if (ta == null) return;
            var t = JsonUtility.FromJson<Table>(ta.text); if (t != null) foreach (var r in t.lines) _db[r.id] = r.gain;
        }
        /// <summary>Called as a line starts on this source.</summary>
        public static void For(AudioSource src, VoiceBank.Line line)
        {
            if (src == null || line == null) return; Load();
            var v = src.GetComponent<VoiceLevel>(); if (v == null) v = src.gameObject.AddComponent<VoiceLevel>();
            float db = 0f; bool has = line.Id != null && _db.TryGetValue(line.Id, out db); Set++;
            if (!has && line.Clip != null) { Missing++; if (_missing.Count < 12) _missing.Add(line.Id); }
            v._gain = Mathf.Pow(10f, db / 20f); v._whale = line.Speaker == "keeper";
        }
        public static string Summary() => Set == 0 ? null : $"VOICE LEVELS (QF48 9): {Set} lines played with their measured gain; voiced lines without one: {Missing}{(_missing.Count > 0 ? " (" + string.Join(", ", _missing) + ") - run Tools/Voice/make_voice_levels.py" : "")} - {(Missing == 0 ? "PASS" : "FAIL")}";

        // ---------------------------------------------------------------- on the audio thread
        volatile float _gain = 1f; volatile bool _whale; int _rate = 48000;
        float[,,] _cb; int[,] _ci; float[,] _clp;   // QF55 (16): the Keeper's comb reverb (audio thread)
        struct Biquad { public float B0, B1, B2, A1, A2; }
        Biquad[] _eq; float[,,] _z;
        void Awake()
        {
            _rate = AudioSettings.outputSampleRate;
            _eq = new[] { Shelf(160f, -3f), Peak(900f, 0.7f, 9f), Peak(2500f, 0.8f, 4f) };      // = make_voice_levels.py's WHALE
            _z = new float[8, 3, 2];
        }
        Biquad Peak(float f, float q, float db)
        {
            double a = System.Math.Pow(10.0, db / 40.0), w = 2.0 * System.Math.PI * f / _rate, al = System.Math.Sin(w) / (2.0 * q), c = System.Math.Cos(w), a0 = 1.0 + al / a;
            return new Biquad { B0 = (float)((1.0 + al * a) / a0), B1 = (float)(-2.0 * c / a0), B2 = (float)((1.0 - al * a) / a0), A1 = (float)(-2.0 * c / a0), A2 = (float)((1.0 - al / a) / a0) };
        }
        Biquad Shelf(float f, float db)
        {
            double a = System.Math.Pow(10.0, db / 40.0), w = 2.0 * System.Math.PI * f / _rate, c = System.Math.Cos(w), s = System.Math.Sin(w), be = System.Math.Sqrt(a) * s * System.Math.Sqrt(2.0), a0 = (a + 1.0) + (a - 1.0) * c + be;
            return new Biquad
            {
                B0 = (float)(a * ((a + 1.0) - (a - 1.0) * c + be) / a0), B1 = (float)(2.0 * a * ((a - 1.0) - (a + 1.0) * c) / a0), B2 = (float)(a * ((a + 1.0) - (a - 1.0) * c - be) / a0),
                A1 = (float)(-2.0 * ((a - 1.0) + (a + 1.0) * c) / a0), A2 = (float)(((a + 1.0) + (a - 1.0) * c - be) / a0)
            };
        }
        void OnAudioFilterRead(float[] data, int channels)
        {
            float g = _gain; bool whale = _whale && _eq != null && channels <= 8; if (!whale && Mathf.Approximately(g, 1f)) return;
            for (int i = 0; i < data.Length; i++)
            {
                float x = data[i];
                if (whale)
                {
                    int ch = i % channels;
                    for (int k = 0; k < 3; k++)
                    {
                        var b = _eq[k]; float y = b.B0 * x + _z[ch, k, 0];
                        _z[ch, k, 0] = b.B1 * x - b.A1 * y + _z[ch, k, 1]; _z[ch, k, 1] = b.B2 * x - b.A2 * y; x = y;
                    }
                }
                if (whale)
                {
                    // QF55 (16, Dan): a little underwater reverb under the booming Keeper - two short damped combs (43 / 67 ms), ~18 % wet
                    int ch = i % channels; if (_cb == null || _cb.GetLength(0) < channels) { _cb = new float[channels, 2, 4096]; _ci = new int[channels, 2]; _clp = new float[channels, 2]; }
                    float wet = 0f;
                    for (int k = 0; k < 2; k++)
                    {
                        int len = Mathf.Min(4095, (int)(_rate * (k == 0 ? 0.043f : 0.067f))); int idx = _ci[ch, k];
                        float d = _cb[ch, k, idx]; _clp[ch, k] += 0.35f * (d - _clp[ch, k]);
                        _cb[ch, k, idx] = x + _clp[ch, k] * 0.55f; _ci[ch, k] = (idx + 1) % len; wet += _clp[ch, k];
                    }
                    x = x * 0.92f + wet * 0.18f;
                }
                x *= g; float m = x < 0f ? -x : x;
                if (m > 0.8f) { float over = (m - 0.8f) / 0.2f; m = 0.8f + 0.18f * over / (1f + over); x = x < 0f ? -m : m; }      // rounded off, never clipped
                data[i] = x;
            }
        }
    }
}
