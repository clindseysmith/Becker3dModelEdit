using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HoleCutter.Core;

public static class FitChecks
{
    public readonly struct Rect2
    {
        public readonly double MinX, MinY, MaxX, MaxY;
        public Rect2(double minX, double minY, double maxX, double maxY)
        {
            MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY;
        }

        public override string ToString() => $"X[{MinX:0.###}, {MaxX:0.###}]  Y[{MinY:0.###}, {MaxY:0.###}]";
    }

    public static Rect2 BoundsXY(IReadOnlyList<Vector2> pts)
    {
        if (pts == null || pts.Count == 0) throw new ArgumentException("No points to bound.");
        double minX = pts[0].X, maxX = pts[0].X;
        double minY = pts[0].Y, maxY = pts[0].Y;

        for (int i = 1; i < pts.Count; i++)
        {
            var p = pts[i];
            if (p.X < minX) minX = p.X;
            if (p.X > maxX) maxX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.Y > maxY) maxY = p.Y;
        }

        return new Rect2(minX, minY, maxX, maxY);
    }


    public static bool ContainsRect(Rect2 container, Rect2 inner, double margin = 0)
    {
        // margin > 0 makes the container effectively smaller by margin on each side
        return inner.MinX >= container.MinX + margin &&
               inner.MaxX <= container.MaxX - margin &&
               inner.MinY >= container.MinY + margin &&
               inner.MaxY <= container.MaxY - margin;
    }

    public static Rect2 ModelBoundsXY(MeshData mesh)
        => new Rect2(mesh.Bounds.MinX, mesh.Bounds.MinY, mesh.Bounds.MaxX, mesh.Bounds.MaxY);

    public static string MakeWarnIfNotContained(string label, Rect2 model, Rect2 shape, double margin = 0)
    {
        if (ContainsRect(model, shape, margin)) return string.Empty;

        return $"{label} may not fully contain the DXF shape in XY.\n" +
               $"  Model XY: {model}\n" +
               $"  Shape XY: {shape}\n" +
               (margin != 0 ? $"  Margin: {margin:0.###}\n" : "");
    }

}
