using UnityEngine;
using T = Seven.MoonTraversal;

namespace Seven
{
    /// <summary>
    /// QF46 (7): the airlock of the quiet passage is a tall shielded chamber with a round apse in its north wall; the climb to the
    /// loose coupling runs round that wall. The numbers the builder and the game share:
    ///  - the floor: the lock's rectangle plus the apse (a half disc), less the conduit manifold's plinth under the service frame;
    ///  - the conduit brackets up to landing 1 (a vent alcove, <see cref="Y1"/>), the curved ledge along the wall at the same height,
    ///    landing 2 (an alcove at its other end), the jump to the hanging service frame (<see cref="Y2"/>), the coupling in its
    ///    housing beside the frame, and the way down: hang off the frame's south edge, drop to the step, hang off the step, drop.
    /// Angles are degrees round the apse's centre (0 = east, 90 = north, 180 = west).
    /// </summary>
    public static class BiavehLock
    {
        public static readonly Vector3 C = new Vector3(191f, 0f, 68.6f);
        public const float R = 4.2f, RUp = 4.5f, RNiche = 5.75f, Y1 = 4.0f, Y2 = 6.4f, Ceiling = 9.8f, NicheTop = 6.6f;
        public const float A0 = 30f, N1A = 32f, N1B = 50f, N2A = 148f, N2B = 168f, A1 = 169.5f, Brackets = 41f;
        public const float LedgeA = 33.5f, LedgeB = 167f;
        // the frame (relative to C: x0, x1, z0, z1), the step under its south edge, the manifold's plinth under it
        public const float FX0 = -2.25f, FX1 = 0.25f, FZ0 = 0.45f, FZ1 = 2.65f, SX0 = -2.0f, SX1 = 0.0f, SZ0 = -1.25f, SZ1 = 0.40f;
        public const float FrameBottom = 4.2f, DeckT = 0.12f, PlinthH = 1.15f;
        /// <summary>The coupling: its socket's face on the housing, and how deep its inner end sits in it (knocked loose / home).</summary>
        public static readonly Vector3 Socket = C + new Vector3(-0.95f, 7.72f, 3.02f);
        public const float CouplingL = 0.62f, CouplingLoose = 0.05f, CouplingHome = 0.26f;
        /// <summary>The coupling's middle and tilt: 0 = knocked loose, 1 = home.</summary>
        public static void CouplingPose(float k, out Vector3 at, out Quaternion rot)
        {
            at = Socket + new Vector3(0f, Mathf.Lerp(-0.035f, 0f, k), Mathf.Lerp(CouplingLoose, CouplingHome, k) - CouplingL * 0.5f);
            rot = Quaternion.Euler(Mathf.Lerp(-13f, 0f, k), Mathf.Lerp(7f, 0f, k), 0f);
        }
        /// <summary>Her spot: 0.40 m from its face (as at the relays' plates). The first build had her 0.63 m away - past her reach (0.55 m),
        /// so the hand IK's safety net let both hands go.</summary>
        public static readonly Vector3 CouplingView = C + new Vector3(-0.95f, Y2, 2.05f);
        /// <summary>Is a camera here inside the chamber and out of everything solid in it (the rack, the step, the housing, the plinth)?</summary>
        public static bool CameraRoom(Vector3 p, float pad)
        {
            float u = p.x - C.x, w = p.z - C.z, y = p.y;
            if (y < 0.35f || y > Ceiling - 0.45f) return false;
            if (w <= 0f ? Mathf.Abs(u) > R - 0.1f - pad || p.z < 63.6f + pad : u * u + w * w > (R - 0.08f - pad) * (R - 0.08f - pad)) return false;
            bool In(float x0, float x1, float y0, float y1, float z0, float z1) => u > x0 - pad && u < x1 + pad && y > y0 - pad && y < y1 + pad && w > z0 - pad && w < z1 + pad;
            return !In(FX0, FX1, FrameBottom, Y2, FZ0, FZ1) && !In(SX0, SX1, Y1 - 0.1f, Y1, SZ0, SZ1) && !In(FX0, FX1, 0f, PlinthH, FZ0, FZ1) && !In(-1.65f, -0.25f, 6.5f, Ceiling, 3f, 4.6f);
        }

        // ---- the climb's camera (QF46 7). Two tracks, each inside its own empty block of the chamber, so any eased move between two
        // of a track's places stays clear of everything:
        //  - the inner track (the brackets, landing 1, the whole ledge): east of the rack and the step, looking out at the wall she is
        //    on - under the rack while she is on the ledge - and turning with her (left on the stick is always left along the ledge);
        //  - the south track (landing 2, the jump, the frame, the way down): along the south wall.
        // <h> = her standing height and place, taken from her hips (her root jumps at the end of a climb, her hips do not).
        static float Key(float t, params float[] k)
        {
            if (t <= k[0]) return k[1];
            for (int i = 2; i < k.Length; i += 2) if (t <= k[i]) return Mathf.Lerp(k[i - 1], k[i + 1], Mathf.SmoothStep(0f, 1f, (t - k[i - 2]) / (k[i] - k[i - 2])));
            return k[k.Length - 1];
        }
        public static Vector3 View(Vector3 h, bool south)
        {
            float u = h.x - C.x, w = h.z - C.z, y = h.y;
            if (!south)
            {
                float a = Deg(h);
                float cy = Key(y, 0f, 2.3f, 1.6f, 3.1f) + Key(y, 2.4f, 0f, 3.9f, 2.8f) * (1f - Key(a, 60f, 0f, 100f, 1f));
                return C + new Vector3(Key(a, 41f, 1f, 90f, 0.6f, 130f, 0.85f, 155f, 0.95f), cy, Key(a, 41f, -1.7f, 90f, -1.4f, 130f, -0.6f, 155f, 0.15f));
            }
            float top = Key(y, 5.6f, 0f, 6.2f, 1f), down = Key(w, 0.6f, 1f, 1f, 0f) * Key(u, -2.4f, 0f, -2f, 1f);
            float x = Key(u, -5f, 2.6f, -4.2f, 0.6f, -3.6f, -0.9f, -2.6f, -2.9f);
            x = Mathf.Lerp(x, 0.4f, down); x = Mathf.Lerp(x, -3.5f, top * (1f - down));
            return C + new Vector3(x, Key(y, 0f, 2.2f, 1.9f, 3f, 4f, 6f, 4.5f, 6.4f, 6.4f, 8.4f), -4.6f + 0.9f * top * (1f - down));
        }
        /// <summary>Which track: the south one from the moment she is coming up onto landing 2; the inner one again only if she is
        /// back on the first half of the wall.</summary>
        public static bool ViewSouth(Vector3 h, bool now)
        {
            float a = Deg(h), r = Rad(h);
            if (!now) return a > 140f && r > 3.2f && h.y > 3f || r <= 3.2f && h.y > 3.3f && (a > 75f || a < 10f);
            return !(a > 20f && a < 140f && r > 3.3f && h.y < 5.7f);
        }

        public static Vector3 P(float deg, float r, float y = 0f) => C + new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad) * r, y, Mathf.Sin(deg * Mathf.Deg2Rad) * r);
        public static Vector3 Out(float deg) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));
        public static float Deg(Vector3 p) => Mathf.Atan2(p.z - C.z, p.x - C.x) * Mathf.Rad2Deg;
        public static float Rad(Vector3 p) => new Vector2(p.x - C.x, p.z - C.z).magnitude;

        // ---- the moves
        /// <summary>A ledge round the curved wall. The traversal code knows straight ledges only (A, B, Fwd): this one is kept equal to
        /// the wall's tangent at the spot she is at (<see cref="At"/> every frame, before her own update), so the hang, the shimmy,
        /// the hands and the camera all follow the curve.</summary>
        public class CurvedLedge : T.Ledge
        {
            public float Len => (LedgeB - LedgeA) * Mathf.Deg2Rad * R;
            public float UOf(Vector3 p) => Mathf.Clamp((Deg(p) - LedgeA) * Mathf.Deg2Rad * R, 0f, Len);
            public void At(float u, bool tangent)
            {
                float a = LedgeA + u / R * Mathf.Rad2Deg; var o = Out(a); var dir = new Vector3(-o.z, 0f, o.x); var p = P(a, R, Y1);
                A = p - dir * u; B = A + dir * Len; Fwd = o;
            }
        }
        static float Uof(float deg) => (deg - LedgeA) * Mathf.Deg2Rad * R;
        public static readonly CurvedLedge Curve = MakeCurve();
        static CurvedLedge MakeCurve()
        {
            var c = new CurvedLedge { Name = "airlock ledge (curved)", ClimbFrom = Uof(N2A + 5f), ClimbTo = Uof(LedgeB) - 0.3f, ClimbFrom2 = 0.3f, ClimbTo2 = Uof(N1B - 5f) };
            c.At(1f, true); return c;
        }
        static T.Ledge Tangent(string n, float deg, float half, float y) { var o = Out(deg); var d = new Vector3(-o.z, 0f, o.x); return new T.Ledge { Name = n, A = P(deg, R, y) - d * half, B = P(deg, R, y) + d * half, Fwd = o }; }
        public static readonly T.Ledge Lip1 = Tangent("airlock brackets' landing", Brackets, 0.62f, Y1);
        public static readonly T.Ledge FrameWest = new T.Ledge { Name = "service frame edge", A = C + new Vector3(FX0, Y2, FZ0 + 0.1f), B = C + new Vector3(FX0, Y2, FZ1 - 0.1f), Fwd = Vector3.right };
        public static readonly T.Ledge FrameSouth = new T.Ledge { Name = "service frame south edge", A = C + new Vector3(FX0 + 0.25f, Y2, FZ0), B = C + new Vector3(FX1 - 0.25f, Y2, FZ0), Fwd = Vector3.forward };
        public static readonly T.Ledge StepLip = new T.Ledge { Name = "airlock step edge", A = C + new Vector3(SX0, Y1, SZ0), B = C + new Vector3(SX1, Y1, SZ0), Fwd = Vector3.forward };
        public static readonly T.WallClimb Climb = new T.WallClimb { Name = "conduit brackets", Base = P(Brackets, R - 0.62f), Radius = 1.1f, Ledge = Lip1, Cycles = 2 };
        public static readonly T.HangDown Down1 = new T.HangDown { Name = "down onto the airlock ledge", Spot = P(Brackets, R + 0.4f, Y1), Radius = 0.85f, Ledge = Curve };
        public static readonly T.HangDown DownFrame = new T.HangDown { Name = "down off the service frame", Spot = C + new Vector3(-1f, Y2, FZ0 + 0.4f), Radius = 0.8f, Ledge = FrameSouth };
        public static readonly T.HangDown DownStep = new T.HangDown { Name = "down off the airlock step", Spot = C + new Vector3(-1f, Y1, SZ0 + 0.4f), Radius = 0.8f, Ledge = StepLip };
        public static readonly T.JumpGrab Grab = new T.JumpGrab { Name = "the jump to the service frame", From = P(160f, R + 0.30f, Y1), Radius = 0.8f, Ledge = FrameWest };
        public static void UseTraversal()
        {
            Curve.At(1f, true);
            T.Use(new[] { (T.Ledge)Curve, Lip1, FrameWest, FrameSouth, StepLip }, null, new[] { Grab }, new[] { Climb }, null, new[] { Down1, DownFrame, DownStep });
        }

        // ---- the walkable places up there (runtime zones: alcoves with a round front edge can't be rectangles)
        public static bool Sector(float x, float z, float a0, float a1) { var p = new Vector3(x, 0f, z); float r = Rad(p), a = Deg(p); return r >= R && r <= RNiche - 0.1f && a >= a0 && a <= a1; }
        public static bool ApseFloor(float x, float z)
        {
            float u = x - C.x, w = z - C.z;
            if (u > FX0 + 0.05f && u < FX1 - 0.05f && w > FZ0 && w < FZ1 - 0.05f) return false;
            return w < 0f ? Mathf.Abs(u) < R : u * u + w * w < (R - 0.02f) * (R - 0.02f);
        }
        static Ground.Zone Z(string n, float x0, float z0, float x1, float z1, float y, System.Func<float, float, bool> mask = null) => new Ground.Zone { Name = n, Min = new Vector2(x0, z0), Max = new Vector2(x1, z1), Y0 = y, Y1 = y, Mask = mask, Enabled = false };
        /// <summary>The floor of the apse first, then the raised places (each only on while she is up there).</summary>
        public static Ground.Zone[] MakeZones() => new[]
        {
            Z("LockApse", C.x - R, C.z - 0.7f, C.x + R, C.z + R, 0f, ApseFloor),
            Z("LockLanding1", C.x, C.z, C.x + RNiche, C.z + RNiche, Y1, (x, z) => Sector(x, z, N1A + 0.5f, N1B - 0.5f)),
            Z("LockLanding2", C.x - RNiche, C.z, C.x, C.z + RNiche, Y1, (x, z) => Sector(x, z, N2A + 0.5f, N2B - 0.5f)),
            Z("LockFrame", C.x + FX0, C.z + FZ0, C.x + FX1, C.z + FZ1, Y2),
            Z("LockStep", C.x + SX0, C.z + SZ0, C.x + SX1, C.z + SZ1, Y1),
        };
        public static readonly string[] FloorNames = { "Lock", "LockApse", "Relay3Room" };       // (the floors beside or under a raised place; the doors' own zones belong to the story)
        public static readonly string[] HighNames = { "LockLanding1", "LockLanding2", "LockFrame", "LockStep" };
        /// <summary>The light along the conduit: from the housing, round the wall above the landings, down to door B.</summary>
        public static Vector3[] ConduitPath()
        {
            var l = new System.Collections.Generic.List<Vector3> { C + new Vector3(-1.62f, 8.35f, 3.35f) };
            for (float a = 115f; a <= 178f; a += 7f) l.Add(P(a, RUp - 0.10f, 8.35f));
            l.Add(new Vector3(C.x - R + 0.08f, 8.35f, C.z - 0.6f)); l.Add(new Vector3(C.x - R + 0.08f, 8.35f, 66f)); l.Add(new Vector3(C.x - R + 0.08f, 4.55f, 66f));
            return l.ToArray();
        }
    }
}
