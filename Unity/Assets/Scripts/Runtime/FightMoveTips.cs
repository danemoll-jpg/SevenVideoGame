using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF55 (36): a short tip the FIRST time each new fight move is available (once per save, no tutorial screens): a small line at
    /// the bottom of the screen (ChapterUI.Hint), controller buttons only, one at a time with a gap between them, each at the moment
    /// it is useful (the dash strike after her first side-dash, the air moves after her first jump, the spinning slash once the arc
    /// blades are drawn). Check runs keep the "shown" list per run (never the player's save) and log <c>MOVE TIP (QF55 36)</c>.
    /// The full list stays on the pause menu's Controls page.
    /// </summary>
    public static class FightMoveTips
    {
        const string Key = "seven_move_tips";
        const float Gap = 7f, Show = 4.2f;
        static HashSet<string> _seen;
        static float _begin, _last = -99f, _firstDash = -1f, _firstHop = -1f;
        static int _dash0;
        static string _boss;

        static HashSet<string> Seen
        {
            get
            {
                if (_seen != null) return _seen;
                _seen = new HashSet<string>();
                if (DemoBoot.CaptureDir == null) foreach (var k in PlayerPrefs.GetString(Key, "").Split(',')) if (k.Length > 0) _seen.Add(k);
                return _seen;
            }
        }
        static void Mark(string k)
        {
            Seen.Add(k);
            if (DemoBoot.CaptureDir == null) { PlayerPrefs.SetString(Key, string.Join(",", Seen)); PlayerPrefs.Save(); }
        }

        public static void Begin(BossFight f, ChapterSeven s)
        {
            _begin = Time.time; _last = Time.time - Gap + 3f; _firstDash = _firstHop = -1f; _boss = f.Def != null ? f.Def.id : "?";
            _dash0 = s != null ? s.SideDashes : 0; _hops = 0;
            if (s != null) { s.FightEvent -= OnEvent; s.FightEvent += OnEvent; }
        }
        static int _hops;
        static void OnEvent(string e) { if (e == "hop") { _hops++; if (_firstHop < 0f) _firstHop = Time.time; } }

        public static void Tick(BossFight f, ChapterSeven s)
        {
            if (f == null || s == null || f.UI == null || f.Over || PauseMenu.IsOpen || !ControlsLegend.HintsOn) return;
            if (Time.time - _last < Gap) return;
            if (s.SideDashes > _dash0 && _firstDash < 0f) _firstDash = Time.time;
            float t = Time.time - _begin;
            // in the order they become useful
            if (Try(f, "dash", t > 3f, "New move - side-dash: B with the stick to his side. B again chains up to three")) return;
            if (Try(f, "dash_strike", _firstDash > 0f && Time.time - _firstDash > 1.2f, "New move - dash strike: X straight out of a side-dash")) return;
            if (s.BladesDrawn && Try(f, "blades", true, "Arc blades: every clean cut drains him. X, X, then Y = the spinning slash")) return;
            if (Try(f, "heavy", t > 18f && s.HitsLanded > 0, "New move - heavy blow: X, X, then Y (or keep Y held after a kick)")) return;
            if (Try(f, "air", _firstHop > 0f && Time.time - _firstHop > 1f, "New moves in the air: X = jump attack, B = air dash")) return;
            if (Try(f, "lock", t > 45f && !ChapterSeven.LockOn, "R3 locks on: the camera keeps him in view and the stick circles him")) return;
        }
        static bool Try(BossFight f, string key, bool when, string text)
        {
            if (!when || Seen.Contains(key)) return false;
            Mark(key); _last = Time.time;
            f.UI.Hint(text, Show);
            if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log($"MOVE TIP (QF55 36) {_boss}: '{text}' (first time this move is available; once per save)");
            return true;
        }
    }
}
