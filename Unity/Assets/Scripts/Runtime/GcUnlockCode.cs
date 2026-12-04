using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Seven
{
    /// <summary>
    /// QF53 (10) (Dan: to show Kyle the racing mode on a fresh Steam Deck save - a surprise): a hidden code on the main menu opens the
    /// Grand Circuit without the story. Controller: hold LB + RB and press Up, Up, Down, Down, Y. Keyboard: hold Shift and type RACE.
    /// Only the racing mode's unlock is saved (GcSave.Unlock - no chapter, no finished flag, no credits); "Erase saved progress" clears it.
    /// Developer notes only (Docs/RACING_MODE.md): nothing a player sees mentions it.
    /// </summary>
    public static class GcUnlockCode
    {
        static int _step; static float _last; static Gamepad _pad; static int _keys;
        public static string How = "";
        public static bool Testing => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-gcunlocktest") >= 0 && DemoBoot.CaptureDir != null;
        /// <summary>LB + RB (any pad) or Shift held: the menu ignores the presses while the code is being entered.</summary>
        public static bool Holding
        {
            get
            {
                foreach (var p in Gamepad.all) if (p.leftShoulder.isPressed && p.rightShoulder.isPressed) return true;
                var k = Keyboard.current; return k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed);
            }
        }
        /// <summary>Every frame on the main page: true on the frame the code is completed.</summary>
        public static bool Tick()
        {
            if (Time.unscaledTime - _last > 3f) { _step = 0; _keys = 0; }
            foreach (var p in Gamepad.all)
            {
                if (!(p.leftShoulder.isPressed && p.rightShoulder.isPressed)) { if (p == _pad) _step = 0; continue; }
                int got = p.dpad.up.wasPressedThisFrame ? 1 : p.dpad.down.wasPressedThisFrame ? 2 : p.buttonNorth.wasPressedThisFrame ? 3 : p.dpad.left.wasPressedThisFrame || p.dpad.right.wasPressedThisFrame || p.buttonSouth.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame || p.buttonWest.wasPressedThisFrame ? 9 : 0;
                if (got == 0) continue;
                if (p != _pad) { _pad = p; _step = 0; }
                int want = _step < 2 ? 1 : _step < 4 ? 2 : 3;
                _last = Time.unscaledTime;
                if (got == want) { _step++; if (_step == 5) { _step = 0; How = "controller: LB + RB held, Up Up Down Down Y"; return true; } }
                else _step = got == 1 ? 1 : 0;
            }
            var k = Keyboard.current;
            if (k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed))
            {
                var seq = new[] { k.rKey, k.aKey, k.cKey, k.eKey };
                foreach (var key in new[] { k.rKey, k.aKey, k.cKey, k.eKey })
                {
                    if (!key.wasPressedThisFrame) continue;
                    _last = Time.unscaledTime;
                    if (key == seq[_keys]) { _keys++; if (_keys == 4) { _keys = 0; How = "keyboard: Shift held, R A C E"; return true; } }
                    else _keys = key == k.rKey ? 1 : 0;
                }
            }
            else _keys = 0;
            return false;
        }
    }

    /// <summary>QF53 (10) check: -gcunlocktest - a brand-new save (test keys), the code entered through a virtual pad on the real main
    /// menu (a wrong try first), then the same with the keyboard on another fresh start; the row must appear, nothing else may change.</summary>
    public class GcUnlockTest : MonoBehaviour
    {
        IEnumerator Start()
        {
            var C = ChapterCapture.Ensure();
            SaveGame.EraseAll(); GcSave.Lock(); if (DemoMenu.I != null) DemoMenu.I.Reopen(); yield return null;   // a brand-new save (this run's own test keys)
            var m = DemoMenu.I; bool rowBefore = m != null && System.Array.Exists(m.Labels, l => l == "Grand Circuit");
            C.Log($"GC UNLOCK TEST (QF53 10): new save - Grand Circuit unlocked {GcSave.Unlocked}, row shown {rowBefore}, menu rows: {string.Join(" | ", m != null ? m.Labels : new string[0])}");
            var pad = InputSystem.AddDevice<Gamepad>("GcUnlockPad");
            IEnumerator Press(GamepadButton b, bool shoulders = true)
            {
                uint held = shoulders ? (1u << (int)GamepadButton.LeftShoulder) | (1u << (int)GamepadButton.RightShoulder) : 0u;
                InputSystem.QueueStateEvent(pad, new GamepadState { buttons = held }); yield return null; yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState { buttons = held | (1u << (int)b) }); yield return null; yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState { buttons = held }); yield return null; yield return null;
            }
            // a wrong try (without the shoulders: plain menu moves) - nothing unlocks
            foreach (var b in new[] { GamepadButton.DpadUp, GamepadButton.DpadUp, GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.North }) yield return Press(b, false);
            bool wrong = GcSave.Unlocked;
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return new WaitForSecondsRealtime(0.4f);
            foreach (var b in new[] { GamepadButton.DpadUp, GamepadButton.DpadUp, GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.North }) yield return Press(b);
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return new WaitForSecondsRealtime(0.5f);
            bool padOk = GcSave.Unlocked, row = DemoMenu.I != null && System.Array.Exists(DemoMenu.I.Labels, l => l == "Grand Circuit");
            if (DemoMenu.I != null && DemoMenu.I.Cam != null) C.Attach(DemoMenu.I.Cam);
            yield return C.Shot("gc_unlock_main_menu_toast");
            C.Log($"GC UNLOCK TEST (QF53 10): controller - without LB + RB unlocked {wrong} (must be False); with LB + RB held, Up Up Down Down Y -> unlocked {padOk}, the Grand Circuit row shown {row}, selected '{DemoMenu.I?.SelectedLabel}'; story untouched: chapter progress {SaveGame.AnyProgress}, finished flag {SaveGame.EverFinished}");
            // the keyboard (Shift + RACE) on a fresh start again
            GcSave.Lock(); bool keyOk = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                IEnumerator Key(Key k) { InputSystem.QueueStateEvent(kb, new KeyboardState(UnityEngine.InputSystem.Key.LeftShift)); yield return null; yield return null; InputSystem.QueueStateEvent(kb, new KeyboardState(UnityEngine.InputSystem.Key.LeftShift, k)); yield return null; yield return null; InputSystem.QueueStateEvent(kb, new KeyboardState(UnityEngine.InputSystem.Key.LeftShift)); yield return null; }
                foreach (var k in new[] { UnityEngine.InputSystem.Key.R, UnityEngine.InputSystem.Key.A, UnityEngine.InputSystem.Key.C, UnityEngine.InputSystem.Key.E }) yield return Key(k);
                InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return new WaitForSecondsRealtime(0.4f);
                keyOk = GcSave.Unlocked;
            }
            C.Log($"GC UNLOCK TEST (QF53 10): keyboard - Shift held, R A C E -> unlocked {keyOk}{(kb == null ? " (no keyboard device)" : "")}");
            // "Erase saved progress" clears it
            GcSave.EraseAll(); bool erased = !GcSave.Unlocked;
            C.Log($"GC UNLOCK TEST (QF53 10): {(padOk && keyOk && !wrong && erased ? "PASS" : "FAIL")} (erase clears it {erased})");
            InputSystem.RemoveDevice(pad);
            C.Finish("GC UNLOCK TEST (QF53 10) done");
        }
    }
}
