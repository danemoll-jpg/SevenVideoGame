using System.Collections.Generic;

namespace Seven
{
    /// <summary>QF48's checks, one place: every check run ends with their lines.</summary>
    public static class QF48Watch
    {
        public static void Log(string s) { UnityEngine.Debug.Log("[Seven] " + s); ChapterCapture.I?.Log(s); }
        public static readonly List<System.Func<string>> Extra = new List<System.Func<string>>();
        public static void Report()
        {
            if (ChoiceView.Choices + ChoiceView.ConsoleSets > 0) Log(ChoiceView.Summary());
            if (AboardCutView.Views > 0) Log(AboardCutView.Summary());
            Log(TestSaveGuard.Summary());
            if (VoiceLevel.Set > 0) Log(VoiceLevel.Summary());
            foreach (var e in Extra) { var s = e?.Invoke(); if (!string.IsNullOrEmpty(s)) Log(s); }
        }
    }
}
