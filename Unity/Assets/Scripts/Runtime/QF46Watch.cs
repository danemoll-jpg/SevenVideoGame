using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    // QF46: the new standing checks. The signatures below are the shared API every chapter calls (filled in by the checks work).

    /// <summary>DOOR SWEEP (QF46 8): call when a door / gate / shutter starts to move; no character's body may be in its path.</summary>
    public static class DoorSweep
    {
        public static void Begin(string id, Transform leaf, float seconds) { }
    }
    /// <summary>SEAT CONTACT (QF46 9 / 12): a seated / kneeling pose has a surface under it, a prop rests ON its surface (never inside it).</summary>
    public static class SeatContact
    {
        /// <summary>The object she sits on (or null for the ground), declared when the pose starts. Undeclared poses are found by the probe.</summary>
        public static void Seat(string id, Transform body, Transform surface) { }
        /// <summary>A prop that must rest on what is under it (bottom within 2 cm of the surface, not inside it).</summary>
        public static void Prop(string id, Transform prop, Transform surface) { }
    }
    /// <summary>LINE LOOK (QF46 10): a line that names an object has the speaker's head turned to it (within ~30 degrees).</summary>
    public static class LineLook
    {
        /// <summary>Call as the line starts: samples head / its forward against the target until the line ends.</summary>
        public static void Check(string lineId, string what, Transform head, Vector3 headForwardLocal, Transform target) { }
    }
    /// <summary>BIKE PARK CLEAR (QF46 11): the parked bike's bounds do not touch level geometry at the start of a conversation.</summary>
    public static class BikePark
    {
        public static void Check(string id) { }
    }
    /// <summary>VIDEO HANDOFF (QF46 15): frames between a full-screen clip ending and the next shot showing the earlier scene (must be 0).</summary>
    public static class VideoHandoff
    {
        /// <summary>The last frame of the clip is on screen (before the video layer is hidden).</summary>
        public static void ClipEnded(string id) { }
        /// <summary>The next scene's first shot is placed (camera + characters).</summary>
        public static void NextShotReady(string id) { }
    }
    /// <summary>KIT CARRIED (QF46 21): what of her kit a fight offers, checked against what her save owns.</summary>
    public static class KitCarried
    {
        public static void Fight(string id, bool owned, bool offered) { }
    }
}
