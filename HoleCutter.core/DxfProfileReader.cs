using System;
using System.Collections.Generic;
using System.Linq;
using IxMilia.Dxf;
using IxMilia.Dxf.Entities;

namespace HoleCutter.Core;

public sealed class Profile2D
{
    public IReadOnlyList<System.Numerics.Vector2> OuterLoop { get; }
    public System.Numerics.Vector2 EstimatedCenter { get; }

    public Profile2D(IReadOnlyList<System.Numerics.Vector2> outerLoop, System.Numerics.Vector2 estimatedCenter)
    {
        OuterLoop = outerLoop;
        EstimatedCenter = estimatedCenter;
    }

    public Profile2D Translate(System.Numerics.Vector2 delta)
    {
        var moved = OuterLoop.Select(p => new System.Numerics.Vector2(p.X + delta.X, p.Y + delta.Y)).ToList();
        return new Profile2D(moved, new System.Numerics.Vector2(EstimatedCenter.X + delta.X, EstimatedCenter.Y + delta.Y));
    }
}

public sealed class DxfReadOptions
{
    // curve flattening tolerance (roughly chord length)
    public double CurveChordTol { get; set; } = 0.25; // mm-ish default; tweak later
}

public static class DxfProfileReader
{
    public static Profile2D ReadSingleClosedProfile(string dxfPath) =>
        ReadSingleClosedProfile(dxfPath, new DxfReadOptions());

    public static Profile2D ReadSingleClosedProfile(string dxfPath, DxfReadOptions options)
    {
        var doc = DxfFile.Load(dxfPath);

        // Gather polylines (points) from all supported entities
        // For MVP: we build one "best" loop by preferring closed polylines, else circles, else stitched segments later.
        var candidates = new List<List<System.Numerics.Vector2>>();

        foreach (var ent in doc.Entities)
        {
            switch (ent)
            {
                case DxfLwPolyline lw:
                    {
                        var pts = lw.Vertices
                            .Select(v => new System.Numerics.Vector2((float)v.X, (float)v.Y))
                            .ToList();
                        if (pts.Count >= 3)
                        {
                            if (lw.IsClosed && !SamePoint(pts[0], pts[^1]))
                                pts.Add(pts[0]);
                            candidates.Add(NormalizeClosedLoop(pts));
                        }
                        break;
                    }

                case DxfPolyline pl:
                    {
                        var pts = pl.Vertices
                            .Select(v => new System.Numerics.Vector2((float)v.Location.X, (float)v.Location.Y))
                            .ToList();
                        if (pts.Count >= 3)
                        {
                            if (pl.IsClosed && !SamePoint(pts[0], pts[^1]))
                                pts.Add(pts[0]);
                            candidates.Add(NormalizeClosedLoop(pts));
                        }
                        break;
                    }

                case DxfArc a:
                    candidates.Add(SampleArc(a, options.CurveChordTol));
                    break;

                case DxfCircle c:
                    candidates.Add(SampleCircle(c, segments: 128));
                    break;

                case DxfLine ln:
                    // Lines alone aren't a closed region; later we stitch chains into loops.
                    // For now, ignore lone lines for MVP.
                    break;

                    // Future: DxfEllipse, DxfSpline, etc. (sample to polyline)
            }
        }

        // Pick a usable closed loop
        var loop = candidates
            .Where(IsClosedLoop)
            .OrderByDescending(l => l.Count) // crude heuristic: most points = likely best boundary
            .FirstOrDefault();

        if (loop == null)
        {
            throw new NotSupportedException(
                "No closed profile found in DXF. " +
                "For now, include a closed polyline or a circle. " +
                "Next step: we’ll stitch line/arc chains and support splines.");
        }

        // Estimate center as average of vertices (good enough for alignment)
        var center = EstimateCenter(loop);

        // Remove duplicated last point for our downstream extruder (it assumes implicit closure)
        if (SamePoint(loop[0], loop[^1]))
            loop.RemoveAt(loop.Count - 1);

        return new Profile2D(loop, center);
    }

    private static List<System.Numerics.Vector2> SampleCircle(DxfCircle c, int segments)
    {
        var center = new System.Numerics.Vector2((float)c.Center.X, (float)c.Center.Y);
        float r = (float)c.Radius;

        var pts = new List<System.Numerics.Vector2>(segments);
        for (int i = 0; i < segments; i++)
        {
            float a = (float)(2.0 * Math.PI * i / segments);
            pts.Add(new System.Numerics.Vector2(center.X + MathF.Cos(a) * r, center.Y + MathF.Sin(a) * r));
        }
        return pts;
    }

    private static List<System.Numerics.Vector2> SampleArc(DxfArc a, double chordTol)
    {
        var center = new System.Numerics.Vector2((float)a.Center.X, (float)a.Center.Y);
        float r = (float)a.Radius;

        // IxMilia arc angles are typically degrees
        double startDeg = a.StartAngle;
        double endDeg = a.EndAngle;

        // Handle wrap
        double sweepDeg = endDeg - startDeg;
        if (sweepDeg <= 0) sweepDeg += 360.0;

        // Choose segment count by chord tolerance
        // chord ~= 2r sin(theta/2) -> theta ~= 2 asin(chord/(2r))
        double maxTheta = 2.0 * Math.Asin(Math.Min(1.0, chordTol / Math.Max(1e-9, 2.0 * r)));
        int segments = (int)Math.Ceiling((sweepDeg * Math.PI / 180.0) / Math.Max(1e-6, maxTheta));
        segments = Math.Clamp(segments, 8, 1024);

        var pts = new List<System.Numerics.Vector2>(segments + 1);
        for (int i = 0; i <= segments; i++)
        {
            double tDeg = startDeg + sweepDeg * (i / (double)segments);
            float rad = (float)(tDeg * Math.PI / 180.0);
            pts.Add(new System.Numerics.Vector2(center.X + MathF.Cos(rad) * r, center.Y + MathF.Sin(rad) * r));
        }
        return pts;
    }

    private static bool IsClosedLoop(List<System.Numerics.Vector2> pts)
    {
        if (pts.Count < 3) return false;
        // Accept either explicit closure (last==first) or implicit closure
        return true;
    }

    private static List<System.Numerics.Vector2> NormalizeClosedLoop(List<System.Numerics.Vector2> pts)
    {
        // Remove consecutive duplicates
        var outPts = new List<System.Numerics.Vector2>(pts.Count);
        foreach (var p in pts)
        {
            if (outPts.Count == 0 || !SamePoint(outPts[^1], p))
                outPts.Add(p);
        }

        // Ensure at least 3 unique points
        if (outPts.Count >= 3 && SamePoint(outPts[0], outPts[^1]) && outPts.Count > 3)
        {
            // keep closure; later we’ll handle winding (CW/CCW) when we add holes
        }

        return outPts;
    }

    private static System.Numerics.Vector2 EstimateCenter(IReadOnlyList<System.Numerics.Vector2> pts)
    {
        float x = 0, y = 0;
        foreach (var p in pts) { x += p.X; y += p.Y; }
        return new System.Numerics.Vector2(x / pts.Count, y / pts.Count);
    }

    private static bool SamePoint(System.Numerics.Vector2 a, System.Numerics.Vector2 b)
    {
        const float eps = 1e-5f;
        return MathF.Abs(a.X - b.X) < eps && MathF.Abs(a.Y - b.Y) < eps;
    }
}
