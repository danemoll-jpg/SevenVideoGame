using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (6): what the player SEES happen to each chapter's crystal, measured every frame (Dan, Venus: "she has it, puts it back,
    /// takes it again, then drops both crystals on the floor" - and RUNE TAKES said 1, because it counted calls to RuneTake.Note,
    /// not what was on screen).
    ///  - a TAKE = the crystal comes into her hands: HoldPose holds it (or what it sits in) at weight &gt; 0.5, and it is not lying
    ///    in her rune case (the case is "put away", not a take). Rising edges are counted: RUNE TAKES (QF69 6) must be 1 a chapter.
    ///  - a DROP = the crystal is drawn and nothing holds it: not on its holder (within 3 cm of where it was), not in her hands, not
    ///    within 15 cm of a hand, not in / over her case, not being moved up by a script - left hanging for 0.2 s, falling for 0.1 s,
    ///    or below its holder. CRYSTAL DROP (QF69 6) must be 0 in every chapter.
    /// No physics body is involved anywhere (no crystal has a Rigidbody): a "drop" on screen is a crystal left where her hands were.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class CrystalWatch : MonoBehaviour
    {
        class Item { public string Chapter; public Transform T; public Vector3 Home, Last; public bool Held, Seen; public float Loose; public int Takes, Drops; public float WorstDrop; public string DropWhy; }
        static readonly List<Item> _items = new List<Item>();
        static CrystalWatch _me;
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }

        /// <summary>Start watching <paramref name="crystal"/> for <paramref name="chapter"/> (where it rests now = its holder).
        /// Calling it again for the same crystal keeps the counts.</summary>
        public static void Track(string chapter, Transform crystal)
        {
            if (crystal == null) return;
            foreach (var it in _items) if (it.T == crystal) { it.Chapter = chapter; return; }
            _items.Add(new Item { Chapter = chapter, T = crystal, Home = crystal.position, Last = crystal.position });
            if (_me == null) { var go = new GameObject("QF69_CrystalWatch"); _me = go.AddComponent<CrystalWatch>(); }
        }
        static readonly HashSet<Transform> _carried = new HashSet<Transform>();
        /// <summary>A script is moving the crystal (RuneTake's lift into the case): supported, never a drop.</summary>
        public static void Carry(Transform t, bool on) { if (t == null) return; if (on) _carried.Add(t); else _carried.Remove(t); }
        public static bool Tracked(string chapter) { foreach (var it in _items) if (it.Chapter == chapter) return true; return false; }
        /// <summary>The counts for a chapter (all its crystals); forgets them.</summary>
        public static void Report(string chapter, out int takes, out int drops, out string why)
        {
            takes = 0; drops = 0; why = "";
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var it = _items[i]; if (it.Chapter != chapter) continue;
                takes += it.Takes; drops += it.Drops; if (it.Drops > 0) why += it.DropWhy + " ";
                _items.RemoveAt(i);
            }
        }

        static bool InCase(Transform t)
        {
            for (var p = t; p != null; p = p.parent) if (p.name == "RuneCase") return true;
            foreach (var c in RuneCase.Live) if (c != null && c.gameObject.activeInHierarchy && Vector3.Distance(c.position, t.position) < RuneCase.R + 0.25f) return true;
            return false;
        }

        void LateUpdate()
        {
            if (_items.Count == 0) return;
            var seven = ChapterSeven.Live; var hp = seven != null ? seven.GetComponent<HoldPose>() : null;
            var an = seven != null ? seven.GetComponentInChildren<Animator>() : null;
            var lh = an != null ? an.GetBoneTransform(HumanBodyBones.LeftHand) : null; var rh = an != null ? an.GetBoneTransform(HumanBodyBones.RightHand) : null;
            float dt = Mathf.Max(1e-4f, Time.deltaTime);
            foreach (var it in _items)
            {
                if (it.T == null) continue;
                bool drawn = it.T.gameObject.activeInHierarchy; if (drawn) { drawn = false; foreach (var r in it.T.GetComponentsInChildren<Renderer>()) if (r.enabled) { drawn = true; break; } }
                var p = it.T.position; var move = p - it.Last; it.Last = p;
                if (!drawn) { it.Held = false; it.Loose = 0f; continue; }
                bool inCase = InCase(it.T);
                bool aimed = hp != null && hp.Target != null && (hp.Target == it.T || it.T.IsChildOf(hp.Target) || hp.Target.IsChildOf(it.T)) && !inCase;
                bool held = aimed && hp.Weight > 0.5f;
                bool reaching = aimed && hp.Weight > 0.02f;                       // her hands on their way to it / easing off it
                if (held && !it.Held) { it.Takes++; Log($"CRYSTAL TAKE (QF69 6) {it.Chapter}: '{it.T.name}' comes into her hands (take {it.Takes}) at {p}"); }
                it.Held = held;
                float hand = 9f; if (lh != null) hand = Mathf.Min(hand, Vector3.Distance(lh.position, p)); if (rh != null) hand = Mathf.Min(hand, Vector3.Distance(rh.position, p));
                bool home = Vector3.Distance(p, it.Home) < 0.03f;
                float side = new Vector2(move.x, move.z).magnitude;
                bool rising = move.y > 0.0004f || (side > 0.0004f && -move.y < side * 2f);   // carried by a script (up, or across) - a drop falls straight down
                bool supported = _carried.Contains(it.T) || held || reaching || home || inCase || hand < 0.15f || rising;
                bool below = !held && !inCase && !_carried.Contains(it.T) && p.y < it.Home.y - 0.1f && hand > 0.15f;
                bool falling = !supported && move.y < -0.0004f;
                it.Loose = supported ? 0f : it.Loose + dt;
                if (below || (falling && it.Loose > 0.1f) || it.Loose > 0.2f)
                {
                    if (!it.Seen)
                    {
                        it.Seen = true; it.Drops++;
                        it.DropWhy = $"'{it.T.name}' {(below ? "below its holder" : falling ? "falling" : "left hanging")} at {p} ({hand * 100f:0} cm from her nearest hand)";
                        Log($"CRYSTAL DROP (QF69 6) {it.Chapter}: {it.DropWhy}");
                    }
                }
                else if (supported) it.Seen = false;
            }
        }
    }
}
