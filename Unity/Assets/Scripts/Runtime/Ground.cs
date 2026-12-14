using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// Where the ground is and where characters may go. Each scene's <see cref="WorldGround"/> sets this up in Awake
    /// (the training room is flat; the outdoor world is an analytic hill; the saucer deck is a flat round floor with
    /// nooks and furniture), so height and collision queries need no physics.
    /// </summary>
    public static class Ground
    {
        public enum Shape { Flat, Hill, Deck, Zones }
        public static Shape Current = Shape.Flat;
        public static Vector2 ArenaHalf = new Vector2(8.5f, 5.5f);   // flat room: rectangle
        public static Vector3 ArenaCenter = Vector3.zero;              // hill: circle
        public static float ArenaRadius = 6.5f;

        // ---- Deck (saucer): round floor, wider in the nooks and narrower where built-in sofas stand.
        public struct Sector { public float A0, A1, MaxR; public Sector(float a0, float a1, float r) { A0 = a0; A1 = a1; MaxR = r; } }
        public struct Circle { public Vector2 C; public float R; public Circle(Vector2 c, float r) { C = c; R = r; } }
        public static float DeckRadius = 7.5f;                         // walkable radius along the curved wall
        public static readonly List<Sector> DeckSectors = new List<Sector>();   // angle range (deg, atan2(z,x)) -> max radius
        public static readonly List<Circle> Obstacles = new List<Circle>();    // furniture footprints
        /// <summary>QF75 (2): solid boxes (walls, bars) in world X / Z. Every way of moving goes through <see cref="ClampToArena"/> (walk, run,
        /// dodge, jump, a fight step), so nothing that uses it can be inside one; out again by the side she came from.</summary>
        public struct Box { public string Name; public float X0, X1, Z0, Z1; public Box(string n, float x0, float x1, float z0, float z1) { Name = n; X0 = x0; X1 = x1; Z0 = z0; Z1 = z1; } public bool Has(Vector3 p, float pad = 0f) => p.x > X0 - pad && p.x < X1 + pad && p.z > Z0 - pad && p.z < Z1 + pad; }
        public static readonly List<Box> Boxes = new List<Box>();
        /// <summary>The same for a body in the air (a jump has no floor to be clamped to).</summary>
        public static Vector3 OutOfBoxes(Vector3 p, float r) { if (Boxes.Count == 0) return p; var q = OutOfBoxes(new Vector2(p.x, p.z), r); return new Vector3(q.x, p.y, q.y); }
        static Vector2 OutOfBoxes(Vector2 q, float r)
        {
            for (int pass = 0; pass < 2; pass++)
                foreach (var b in Boxes)
                {
                    float x0 = b.X0 - r, x1 = b.X1 + r, z0 = b.Z0 - r, z1 = b.Z1 + r;
                    if (q.x <= x0 || q.x >= x1 || q.y <= z0 || q.y >= z1) continue;
                    float l = q.x - x0, rr = x1 - q.x, d = q.y - z0, u = z1 - q.y, m = Mathf.Min(Mathf.Min(l, rr), Mathf.Min(d, u));
                    if (m == l) q.x = x0; else if (m == rr) q.x = x1; else if (m == d) q.y = z0; else q.y = z1;
                }
            return q;
        }
        /// <summary>Temporarily ignored obstacle (7's chair while she walks into it to sit).</summary>
        public static int IgnoreObstacle = -1;

        // ---- Zones (Chapter 1 level): union of walkable rectangles, each flat or sloped along X or Z (ramps).
        public class Zone
        {
            public string Name; public Vector2 Min, Max; public float Y0, Y1; public int SlopeAxis; public bool Enabled = true;
            /// <summary>Round 9: low clearance (the pipe run) - 7 may only be here crouched (see <see cref="BlockLow"/>).</summary>
            public bool Low;
            public bool Usable => Enabled && !(Low && BlockLow);
            /// <summary>QF10 (Venus's natural ground): a height field and a walkable mask instead of a flat / sloped rectangle.</summary>
            public System.Func<float, float, float> Field;
            public System.Func<float, float, bool> Mask;
            public float HeightAt(float x, float z)
            {
                if (Field != null) return Field(x, z);
                if (Mathf.Approximately(Y0, Y1)) return Y0;
                float u = SlopeAxis == 0 ? Mathf.InverseLerp(Min.x, Max.x, x) : Mathf.InverseLerp(Min.y, Max.y, z);
                return Mathf.Lerp(Y0, Y1, u);
            }
            public bool Contains(float x, float z, float pad = 0f)
            {
                if (!(x >= Min.x + pad && x <= Max.x - pad && z >= Min.y + pad && z <= Max.y - pad)) return false;
                if (Mask == null) return true;
                if (!Mask(x, z)) return false;
                return pad <= 0f || Mask(x + pad, z) && Mask(x - pad, z) && Mask(x, z + pad) && Mask(x, z - pad);
            }
            /// <summary>QF10: nearest point of a masked zone (ring search), or null.</summary>
            public Vector2? Nearest(Vector2 q, float pad)
            {
                for (float r = 0.05f; r <= 3f; r += 0.05f)
                {
                    float best = float.MaxValue; Vector2 bq = q; bool any = false;
                    for (int k = 0; k < 24; k++)
                    {
                        float a = k * Mathf.PI * 2f / 24f; var c = q + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        if (!Contains(c.x, c.y, pad)) continue;
                        float d = (c - q).sqrMagnitude; if (d < best) { best = d; bq = c; any = true; }
                    }
                    if (any) return bq;
                }
                return null;
            }
        }
        public static readonly List<Zone> Zones = new List<Zone>();
        public static Zone FindZone(string name) => Zones.Find(z => z.Name == name);
        /// <summary>Round 9: set by 7 around her own moves while standing: low zones do not take her then.</summary>
        public static bool BlockLow;

        static Zone ZoneAt(float x, float z)
        {
            // First enabled zone in list order wins (special zones such as the saucer ramp come first).
            foreach (var zn in Zones) if (zn.Enabled && zn.Contains(x, z)) return zn;
            return null;
        }

        /// <summary>Name of the walkable zone at a point (footstep surfaces), or null.</summary>
        public static string ZoneName(float x, float z) { var zn = ZoneAt(x, z); return zn != null ? zn.Name : null; }

        public static float Height(float x, float z)
        {
            if (Current == Shape.Hill) return WorldGround.HillHeight(x, z);
            if (Current == Shape.Zones)
            {
                var zn = ZoneAt(x, z);
                if (zn == null) { float best = float.MaxValue; foreach (var q in Zones) { if (!q.Enabled) continue; if (q.Field != null && x >= q.Min.x && x <= q.Max.x && z >= q.Min.y && z <= q.Max.y) return q.Field(x, z); var c = new Vector2(Mathf.Clamp(x, q.Min.x, q.Max.x), Mathf.Clamp(z, q.Min.y, q.Max.y)); float d = (c - new Vector2(x, z)).sqrMagnitude; if (d < best) { best = d; zn = q; } } }
                return zn != null ? zn.HeightAt(Mathf.Clamp(x, zn.Min.x, zn.Max.x), Mathf.Clamp(z, zn.Min.y, zn.Max.y)) : 0f;
            }
            return 0f;
        }
        public static float Height(Vector3 p) => Height(p.x, p.z);

        static bool InSector(float a, Sector s)
        {
            float d0 = Mathf.DeltaAngle(s.A0, a), span = Mathf.DeltaAngle(s.A0, s.A1);
            if (span < 0f) span += 360f;
            if (d0 < 0f) d0 += 360f;
            return d0 <= span;
        }

        /// <summary>Walkable radius at this angle on the deck.</summary>
        public static float DeckMaxRadius(float angleDeg)
        {
            float r = DeckRadius;
            foreach (var s in DeckSectors)
                if (InSector(angleDeg, s)) r = s.MaxR;
            return r;
        }

        public static Vector3 ClampToArena(Vector3 p, float bodyRadius = 0.25f)
        {
            if (Current == Shape.Hill)
            {
                var d = new Vector2(p.x - ArenaCenter.x, p.z - ArenaCenter.z);
                if (d.magnitude > ArenaRadius) d = d.normalized * ArenaRadius;
                p.x = ArenaCenter.x + d.x; p.z = ArenaCenter.z + d.y;
            }
            else if (Current == Shape.Zones)
            {
                var q = new Vector2(p.x, p.z);
                for (int i = 0; i < Obstacles.Count; i++)
                {
                    if (i == IgnoreObstacle) continue;
                    var o = Obstacles[i];
                    var d = q - o.C;
                    float min = o.R + bodyRadius;
                    if (d.sqrMagnitude < min * min) q = o.C + (d.sqrMagnitude > 1e-8f ? d.normalized : Vector2.right) * min;
                }
                if (Boxes.Count > 0) q = OutOfBoxes(q, bodyRadius);
                bool inside = false;
                foreach (var zn in Zones) if (zn.Usable && zn.Contains(q.x, q.y, bodyRadius)) { inside = true; break; }
                if (!inside)
                {
                    float best = float.MaxValue; Vector2 bq = q;
                    foreach (var zn in Zones)
                    {
                        if (!zn.Usable) continue;
                        if (zn.Mask != null)
                        {
                            if (q.x < zn.Min.x - 3f || q.x > zn.Max.x + 3f || q.y < zn.Min.y - 3f || q.y > zn.Max.y + 3f) continue;
                            var nq = zn.Nearest(q, bodyRadius); if (nq.HasValue && (nq.Value - q).sqrMagnitude < best) { best = (nq.Value - q).sqrMagnitude; bq = nq.Value; }
                            continue;
                        }
                        float pad = Mathf.Min(bodyRadius, (zn.Max.x - zn.Min.x) * 0.45f, (zn.Max.y - zn.Min.y) * 0.45f);
                        var c = new Vector2(Mathf.Clamp(q.x, zn.Min.x + pad, zn.Max.x - pad), Mathf.Clamp(q.y, zn.Min.y + pad, zn.Max.y - pad));
                        float d = (c - q).sqrMagnitude;
                        if (d < best) { best = d; bq = c; }
                    }
                    q = bq;
                    if (Boxes.Count > 0) q = OutOfBoxes(q, bodyRadius);
                }
                p.x = q.x; p.z = q.y;
            }
            else if (Current == Shape.Deck)
            {
                var q = new Vector2(p.x, p.z);
                for (int i = 0; i < Obstacles.Count; i++)
                {
                    if (i == IgnoreObstacle) continue;
                    var o = Obstacles[i];
                    var d = q - o.C;
                    float min = o.R + bodyRadius;
                    if (d.sqrMagnitude < min * min) q = o.C + (d.sqrMagnitude > 1e-8f ? d.normalized : Vector2.right) * min;
                }
                float a = Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg;
                float r = q.magnitude;
                float maxR = DeckMaxRadius(a) - bodyRadius;
                if (r > maxR)
                {
                    // Inside a nook's mouth but past its side wall: slide along the side wall instead of jumping
                    // back to the main wall radius.
                    bool slid = false;
                    if (r > DeckRadius - bodyRadius)
                        foreach (var s in DeckSectors)
                        {
                            if (s.MaxR <= DeckRadius || r > s.MaxR - bodyRadius) continue;
                            float margin = bodyRadius / Mathf.Max(r, 0.1f) * Mathf.Rad2Deg;
                            float e0 = s.A0 + margin, e1 = s.A1 - margin;
                            float d0 = Mathf.Abs(Mathf.DeltaAngle(a, e0)), d1 = Mathf.Abs(Mathf.DeltaAngle(a, e1));
                            float edge = d0 < d1 ? e0 : e1;
                            if (Mathf.Min(d0, d1) * Mathf.Deg2Rad * r < 1.0f)
                            {
                                q = new Vector2(Mathf.Cos(edge * Mathf.Deg2Rad), Mathf.Sin(edge * Mathf.Deg2Rad)) * r;
                                slid = true;
                                break;
                            }
                        }
                    if (!slid) q = q.normalized * maxR;
                }
                p.x = q.x; p.z = q.y;
            }
            else
            {
                p.x = Mathf.Clamp(p.x, -ArenaHalf.x, ArenaHalf.x);
                p.z = Mathf.Clamp(p.z, -ArenaHalf.y, ArenaHalf.y);
            }
            return p;
        }
    }
}
