using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Clipper2Lib;

namespace HoleCutter.Core;

public static class ProfileOffset
{
    // Clipper works best with integer coordinates. Scale up, offset, scale back.
    private const double Scale = 1000.0; // 0.001 units resolution (mm-friendly)

    public static List<Vector2> OffsetClosedLoop(IReadOnlyList<Vector2> loop, double delta)
    {
        if (loop.Count < 3) throw new ArgumentException("Loop must have at least 3 points.");

        // Convert to Clipper path (integers)
        var path = new Path64(loop.Count);
        foreach (var p in loop)
            path.Add(new Point64((long)Math.Round(p.X * Scale), (long)Math.Round(p.Y * Scale)));

        // Ensure no duplicate last point; Clipper expects open path representing closed polygon
        if (path.Count > 1 && path[0].Equals(path[^1])) path.RemoveAt(path.Count - 1);

        var sol = new Paths64();
        var co = new ClipperOffset();
        co.AddPath(path, JoinType.Miter, EndType.Polygon);
        co.Execute(delta * Scale, sol);

        if (sol.Count == 0)
            throw new InvalidOperationException($"Offset produced no result (delta={delta}). Shape may be too small or self-intersecting.");

        // For “one profile”, take the largest area result
        Path64 best = sol.OrderByDescending(AreaAbs).First();

        var outPts = best.Select(pt => new Vector2((float)(pt.X / Scale), (float)(pt.Y / Scale))).ToList();
        return outPts;
    }

    private static double AreaAbs(Path64 p)
    {
        // signed area * 0.5; just compare magnitude
        long sum = 0;
        for (int i = 0; i < p.Count; i++)
        {
            var a = p[i];
            var b = p[(i + 1) % p.Count];
            sum += (a.X * b.Y - b.X * a.Y);
        }
        return Math.Abs(sum);
    }
}
