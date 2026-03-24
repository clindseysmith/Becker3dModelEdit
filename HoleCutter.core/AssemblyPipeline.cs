using System;
using System.IO;
using System.Numerics;

namespace HoleCutter.Core;

public static class AssemblyPipeline
{
    public static void Process(
        string topStlIn,
        string bottomStlIn,
        string shapeDxfIn,
        string topStlOut,
        string bottomStlOut,
        HoleCutterOptions? options = null,
        Action<string>? log = null)
    {
        options ??= new HoleCutterOptions();

        if (!File.Exists(topStlIn)) throw new FileNotFoundException("Top STL not found", topStlIn);
        if (!File.Exists(bottomStlIn)) throw new FileNotFoundException("Bottom STL not found", bottomStlIn);
        if (!File.Exists(shapeDxfIn)) throw new FileNotFoundException("Shape DXF/DCM not found", shapeDxfIn);

        var top = StlIo.ReadBinaryOrAscii(topStlIn);
        var bottom = StlIo.ReadBinaryOrAscii(bottomStlIn);

        string shapeExt = Path.GetExtension(shapeDxfIn).ToLowerInvariant();
        log?.Invoke($"Shape file type: {shapeExt}");
        // Read profile loop (already flattened polyline)
        var profile = ShapeProfileReader.ReadSingleClosedProfile(shapeDxfIn);
        log?.Invoke($"Shape profile loaded with {profile.OuterLoop.Count} points.");

        // Align centers unless pre-aligned
        if (!options.AssumePreAligned)
        {
            var topCenter = new Vector2((float)top.Bounds.CenterX, (float)top.Bounds.CenterY);
            profile = profile.Translate(topCenter - profile.EstimatedCenter);
        }

        if (options.UserOffsetXY != Vector2.Zero)
            profile = profile.Translate(options.UserOffsetXY);
        var pts = profile.OuterLoop.ToList();

        double area = SignedArea(pts);

        // Ensure outer loop is CCW
        if (area < 0)
        {
            pts.Reverse();
            profile = new Profile2D(pts, profile.EstimatedCenter);
        }

        log.Invoke($"DXF pts: {profile.OuterLoop.Count}, area: {FitChecksArea(profile.OuterLoop)}");

        // Sleeve always extends upward (+Z) from the top surface of the bottom model.
        // Use local top surface Z under the profile, not the global max (lip can be higher)
        var p = profile.EstimatedCenter; // Vector2 in your Profile2D type
        double bottomMateZ = SurfaceProbe.TopSurfaceZAtXY(bottom, p);
        log?.Invoke($"bottomMateZ: {bottomMateZ:0.###}");

        // optional: small overlap to make the union robust
        double overlap = 0.1;

        double sleeveZ0 = bottomMateZ - overlap;
        double sleeveZ1 = bottomMateZ + options.SleeveHeightMm;

        // Defensive: ensure z0 < z1 even if someone passes negative height
        if (sleeveZ1 < sleeveZ0)
        {
            var tmp = sleeveZ0;
            sleeveZ0 = sleeveZ1;
            sleeveZ1 = tmp;
        }

        // Build sleeve loops:
        // Inner = DXF shape as-is
        // Outer = offset outward by wall thickness
        var outerLoop = profile.OuterLoop;
        var innerLoop = ProfileOffset.OffsetClosedLoop(outerLoop, -options.SleeveWallMm);

        // Top hole loop:
        var topHoleLoop = innerLoop;

        // --- Fit warning: DXF shape must fit within both model XY bounds ---
        var topXY = FitChecks.ModelBoundsXY(top);
        log?.Invoke($"Top XY bounds: {topXY}");
        var topHoleXY = FitChecks.BoundsXY(topHoleLoop);
        log?.Invoke($"TopHole XY bounds: {topHoleXY}");
        var bottomXY = FitChecks.ModelBoundsXY(bottom);
        log?.Invoke($"Bottom XY bounds: {bottomXY}");
        var botSleeveXY = FitChecks.BoundsXY(outerLoop);
        log?.Invoke($"Bottom Sleeve XY bounds: {botSleeveXY}");

        // optional: let it “touch” edges by using margin=0.
        // If you want a tiny safety cushion, set margin to 0.1 or something similar.
        double margin = 0.0;

        string warnTop = FitChecks.MakeWarnIfNotContained("TOP model", topXY, topHoleXY, margin);
        string warnBottom = FitChecks.MakeWarnIfNotContained("BOTTOM model", bottomXY, botSleeveXY, margin);
        string warnings = (warnTop + "\n" + warnBottom).Trim();
        if (!string.IsNullOrWhiteSpace(warnings))
        {
            log?.Invoke("WARNING: DXF shape exceeds model XY bounds.");
            log?.Invoke(warnings.Replace("\n", Environment.NewLine));
        }

        // --- Top: subtract through-hole ---
        double topCutZ0 = top.Bounds.MinZ - options.ZMargin;
        double topCutZ1 = top.Bounds.MaxZ + options.ZMargin;
        var topCutter = CutterBuilderFromLoop.ExtrudeSolid(topHoleLoop, topCutZ0, topCutZ1);
        var topResult = MeshBooleans.Difference(top, topCutter);

        // --- Bottom: add sleeve (ring) ---
        // 1) Cut the inner void all the way through the existing bottom
        double bottomCutZ0 = bottom.Bounds.MinZ - options.ZMargin;
        double bottomCutZ1 = bottom.Bounds.MaxZ + options.ZMargin;
        if (bottomCutZ1 < bottomCutZ0) (bottomCutZ0, bottomCutZ1) = (bottomCutZ1, bottomCutZ0);

        var innerCutter = CutterBuilderFromLoop.ExtrudeSolid(innerLoop, bottomCutZ0, bottomCutZ1);
        var bottomHoled = MeshBooleans.Difference(bottom, innerCutter);

        // 2) Add the sleeve ring above the mating surface
        log?.Invoke($"Sleeve Z: {sleeveZ0:0.###} -> {sleeveZ1:0.###} (mateZ={bottomMateZ:0.###})");
        log?.Invoke($"Bottom Z bounds: {bottom.Bounds.MinZ:0.###} -> {bottom.Bounds.MaxZ:0.###}");
        log?.Invoke($"BottomHoled Z bounds: {bottomHoled.Bounds.MinZ:0.###} -> {bottomHoled.Bounds.MaxZ:0.###}");
        var sleeve = RingExtrudeBuilder.ExtrudeRing(outerLoop, innerLoop, sleeveZ0, sleeveZ1);
        var bottomResult = MeshBooleans.Union(bottomHoled, sleeve);

        StlIo.WriteBinary(topStlOut, topResult);
        StlIo.WriteBinary(bottomStlOut, bottomResult);
    }
    private static double FitChecksArea(IReadOnlyList<Vector2> pts)
    {
        double a = 0;
        for (int i = 0; i < pts.Count; i++)
        {
            var p = pts[i];
            var q = pts[(i + 1) % pts.Count];
            a += (double)p.X * q.Y - (double)q.X * p.Y;
        }
        return 0.5 * a;
    }
    private static double SignedArea(IReadOnlyList<Vector2> pts)
    {
        double a = 0;
        for (int i = 0; i < pts.Count; i++)
        {
            var p = pts[i];
            var q = pts[(i + 1) % pts.Count];
            a += (double)p.X * q.Y - (double)q.X * p.Y;
        }
        return 0.5 * a;
    }

}
