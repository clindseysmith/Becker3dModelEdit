using System.Numerics;

namespace HoleCutter.Core;

public static class CutterBuilder
{
    public static MeshData ExtrudeProfile(Profile2D profile, double z0, double z1)
    {
        if (z1 <= z0) throw new ArgumentException("z1 must be > z0");

        var loop = profile.OuterLoop;
        if (loop.Count < 3) throw new ArgumentException("Profile must have at least 3 points");

        var mesh = new MeshData();

        // Side walls
        for (int i = 0; i < loop.Count; i++)
        {
            int j = (i + 1) % loop.Count;

            var p0 = loop[i];
            var p1 = loop[j];

            var a0 = new Vec3(p0.X, p0.Y, z0);
            var b0 = new Vec3(p1.X, p1.Y, z0);
            var a1 = new Vec3(p0.X, p0.Y, z1);
            var b1 = new Vec3(p1.X, p1.Y, z1);

            mesh.Triangles.Add(new Triangle(a0, b0, b1));
            mesh.Triangles.Add(new Triangle(a0, b1, a1));
        }

        // Caps (fan triangulation; OK for convex loops like circles)
        Vector2 c2 = EstimateCentroid(loop);
        var c0 = new Vec3(c2.X, c2.Y, z0);
        var c1 = new Vec3(c2.X, c2.Y, z1);

        for (int i = 0; i < loop.Count; i++)
        {
            int j = (i + 1) % loop.Count;
            var pi = loop[i];
            var pj = loop[j];

            // Bottom cap
            mesh.Triangles.Add(new Triangle(
                c0,
                new Vec3(pj.X, pj.Y, z0),
                new Vec3(pi.X, pi.Y, z0)));

            // Top cap
            mesh.Triangles.Add(new Triangle(
                c1,
                new Vec3(pi.X, pi.Y, z1),
                new Vec3(pj.X, pj.Y, z1)));
        }

        mesh.RecomputeBounds();
        return mesh;
    }

    private static Vector2 EstimateCentroid(IReadOnlyList<Vector2> pts)
    {
        float x = 0, y = 0;
        foreach (var p in pts) { x += p.X; y += p.Y; }
        return new Vector2(x / pts.Count, y / pts.Count);
    }
}
