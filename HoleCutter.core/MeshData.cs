namespace HoleCutter.Core;

public sealed class MeshData
{
    public List<Triangle> Triangles { get; } = new();
    public Bounds3 Bounds { get; private set; } = Bounds3.Empty();

    public void RecomputeBounds()
    {
        var b = Bounds3.Empty();
        foreach (var t in Triangles)
            b = b.Encapsulate(t.A).Encapsulate(t.B).Encapsulate(t.C);
        Bounds = b;
    }
}

public readonly record struct Vec3(double X, double Y, double Z);

public readonly record struct Triangle(Vec3 A, Vec3 B, Vec3 C);

public readonly record struct Bounds3(double MinX, double MinY, double MinZ,
                                      double MaxX, double MaxY, double MaxZ)
{
    public static Bounds3 Empty() =>
        new(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity,
            double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity);

    public Bounds3 Encapsulate(Vec3 p) =>
        new(Math.Min(MinX, p.X), Math.Min(MinY, p.Y), Math.Min(MinZ, p.Z),
            Math.Max(MaxX, p.X), Math.Max(MaxY, p.Y), Math.Max(MaxZ, p.Z));

    public double CenterX => (MinX + MaxX) * 0.5;
    public double CenterY => (MinY + MaxY) * 0.5;
    public double CenterZ => (MinZ + MaxZ) * 0.5;
}