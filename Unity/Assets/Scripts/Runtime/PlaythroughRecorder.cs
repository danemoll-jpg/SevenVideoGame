using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace Seven
{
    /// <summary>
    /// QF48 (24): a whole playthrough as video, to watch instead of playing it all again (-record &lt;dir&gt; with -wholegame). The same
    /// player-style run through the virtual pad, with nothing skipped: what the player's camera shows (subtitles and menus too), 1920x1080
    /// at 30 frames a second of GAME time, and the game's own sound. Time steps 1/30 s per frame and the sound is rendered for exactly
    /// that step (AudioRenderer), so picture and sound always match however long a frame takes - and nothing comes out of the speakers.
    /// No captures, staged check views, overlays or logs on screen (<see cref="On"/> turns them off). One file pair per chapter
    /// (&lt;name&gt;_video.mp4 + &lt;name&gt;.wav; Tools/Video/finish_playthrough.py joins them) and marks.txt: what happened when.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public class PlaythroughRecorder : MonoBehaviour
    {
        public const int W = 1920, H = 1080, Fps = 30;
        public static bool On => DemoBoot.RecordDir != null;
        static PlaythroughRecorder _i;
        RenderTexture _src, _rgb; Process _ff; Stream _in; byte[] _row; FileStream _wav; long _wavBytes; int _rate, _channels; string _name; long _frame; StreamWriter _marks; bool _audio; int _total;

        public static void Begin()
        {
            if (!On || _i != null) return;
            var g = new GameObject("PlaythroughRecorder"); DontDestroyOnLoad(g); _i = g.AddComponent<PlaythroughRecorder>(); _i.Open();
        }
        void Open()
        {
            Directory.CreateDirectory(DemoBoot.RecordDir);
            Time.captureDeltaTime = 1f / Fps; Time.timeScale = 1f;
            _rgb = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "PlaythroughFrame" }; _rgb.Create();
            _row = new byte[W * H * 4];
            _marks = new StreamWriter(Path.Combine(DemoBoot.RecordDir, "marks.txt"), false) { AutoFlush = true };
            AudioListener.pause = false; AudioListener.volume = 1f;
            _rate = AudioSettings.outputSampleRate; _channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            _audio = AudioRenderer.Start();
            Debug.Log($"[Seven] PLAYTHROUGH (QF48 24): recording {W}x{H} at {Fps} fps of game time, sound {(_audio ? $"{_rate} Hz x {_channels} rendered with the frames (silent on the speakers)" : "NOT AVAILABLE")}, to {DemoBoot.RecordDir}");
            StartCoroutine(Frames());
            if (DemoBoot.WholeGame == null) OpenFile("00_test");        // (a short test of the recorder itself)
        }
        /// <summary>A new file starts (a chapter).</summary>
        public static void File(string name) { if (_i != null && _i._name != name) { _i.CloseFile(); _i.OpenFile(name); } }
        /// <summary>Something happened now (a line, an objective, a log entry).</summary>
        public static void Mark(string what)
        {
            if (_i == null || _i._marks == null || _i._name == null) return;
            float t = _i._frame / (float)Fps; _i._marks.WriteLine($"{_i._name}\t{(int)(t / 60f):00}:{t % 60f:00.0}\t{what.Replace('\n', ' ').Replace('\t', ' ')}");
        }
        void OpenFile(string name)
        {
            _name = name; _frame = 0;
            var psi = new ProcessStartInfo("ffmpeg", $"-hide_banner -loglevel error -y -f rawvideo -pixel_format rgba -video_size {W}x{H} -framerate {Fps} -i - -vf vflip,format=yuv420p -c:v libx264 -preset veryfast -crf 23 -movflags +faststart \"{Path.Combine(DemoBoot.RecordDir, name + "_video.mp4")}\"")
            { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
            try { _ff = Process.Start(psi); _ff.PriorityClass = ProcessPriorityClass.BelowNormal; _in = _ff.StandardInput.BaseStream; }
            catch (System.Exception e) { Debug.LogError("[Seven] PLAYTHROUGH: ffmpeg did not start: " + e.Message); _ff = null; _in = null; }
            _wav = new FileStream(Path.Combine(DemoBoot.RecordDir, name + ".wav"), FileMode.Create); _wav.Write(new byte[44], 0, 44); _wavBytes = 0;
            Debug.Log("[Seven] PLAYTHROUGH (QF48 24): file " + name);
        }
        void CloseFile()
        {
            if (_name == null) return;
            try { if (_in != null) { _in.Flush(); _in.Close(); } if (_ff != null) _ff.WaitForExit(120000); } catch (System.Exception e) { Debug.LogError("[Seven] PLAYTHROUGH: " + e.Message); }
            _ff = null; _in = null;
            if (_wav != null)
            {
                var w = new BinaryWriter(_wav); _wav.Position = 0;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write((uint)(36 + _wavBytes)); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)_channels);
                w.Write(_rate); w.Write(_rate * _channels * 2); w.Write((short)(_channels * 2)); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write((uint)_wavBytes);
                w.Flush(); _wav.Close(); _wav = null;
            }
            Mark($"END of the file ({_frame / (float)Fps / 60f:0.0} min)"); Debug.Log($"[Seven] PLAYTHROUGH (QF48 24): {_name} closed - {_frame} frames, {_frame / (float)Fps / 60f:0.0} min"); _name = null;
        }
        public static void End() { if (_i == null) return; _i.CloseFile(); if (_i._audio) AudioRenderer.Stop(); _i._audio = false; _i._marks?.Close(); _i._marks = null; }
        void OnApplicationQuit() => End();

        /// <summary>The camera's target (ChapterCapture's, at the recording's size).</summary>
        public static void Source(RenderTexture rt) { if (_i != null) _i._src = rt; }
        /// <summary>QF65: the recording's frame, for a second camera that draws a window over the player's view (the Grand Circuit's boss beat).</summary>
        public static RenderTexture Target => _i != null ? _i._src : null;

        IEnumerator Frames()
        {
            var end = new WaitForEndOfFrame();
            while (true)
            {
                yield return end;
                Time.captureDeltaTime = 1f / Fps;                                  // (nothing else may set the clock)
                if (Time.timeScale > 1f) Time.timeScale = 1f;
                if (Time.frameCount % 15 == 0) foreach (var vp in FindObjectsByType<UnityEngine.Video.VideoPlayer>(FindObjectsSortMode.None)) if (vp.timeUpdateMode != UnityEngine.Video.VideoTimeUpdateMode.GameTime) vp.timeUpdateMode = UnityEngine.Video.VideoTimeUpdateMode.GameTime;
                if (_audio) Sound();
                if (_name == null) continue;
                _frame++; _total++;
                if (_src != null && _in != null)
                {
                    Graphics.Blit(_src, _rgb);
                    var req = AsyncGPUReadback.Request(_rgb, 0, TextureFormat.RGBA32); req.WaitForCompletion();
                    if (!req.hasError) { var d = req.GetData<byte>(); if (d.Length == _row.Length) d.CopyTo(_row); }
                }
                try { _in?.Write(_row, 0, _row.Length); }
                catch (System.Exception e) { Debug.LogError($"[Seven] PLAYTHROUGH: ffmpeg stopped taking frames in {_name} at frame {_frame}: {e.Message}"); _in = null; }
            }
        }
        byte[] _pcm = new byte[0];
        void Sound()
        {
            int n = AudioRenderer.GetSampleCountForCaptureFrame(); if (n <= 0) return;
            var buf = new NativeArray<float>(n * _channels, Allocator.Temp);
            if (AudioRenderer.Render(buf) && _wav != null)
            {
                if (_pcm.Length < buf.Length * 2) _pcm = new byte[buf.Length * 2];
                for (int i = 0; i < buf.Length; i++) { short s = (short)(Mathf.Clamp(buf[i], -1f, 1f) * 32767f); _pcm[i * 2] = (byte)s; _pcm[i * 2 + 1] = (byte)(s >> 8); }
                _wav.Write(_pcm, 0, buf.Length * 2); _wavBytes += buf.Length * 2;
            }
            buf.Dispose();
        }
    }
}
