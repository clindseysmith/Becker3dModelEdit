using System;
using System.Numerics;
using g3;

namespace HoleCutter.Core;

public static class SurfaceProbe
{
    public static double TopSurfaceZAtXY(MeshData mesh, Vector2 xy)
    {
        DMesh3 dm = G3Convert.ToDMesh3(mesh);

        var spatial = new DMeshAABBTree3(dm, true);
        spatial.Build();

        // Start well ABOVE the mesh, shoot DOWN so first hit is the top surface
        double zStart = mesh.Bounds.MaxZ + 10.0;
        var ray = new Ray3d(new Vector3d(xy.X, xy.Y, zStart), -Vector3d.AxisZ);

        int hitTid = spatial.FindNearestHitTriangle(ray);
        if (hitTid < 0)
            throw new InvalidOperationException($"No surface hit at XY=({xy.X},{xy.Y}).");

        Index3i tri = dm.GetTriangle(hitTid);
        Vector3d a = dm.GetVertex(tri.a);
        Vector3d b = dm.GetVertex(tri.b);
        Vector3d c = dm.GetVertex(tri.c);

        double t;
        if (!IntrRay3Triangle3.Intersects(ref ray, ref a, ref b, ref c, out t))
            throw new InvalidOperationException("Ray did not intersect triangle after FindNearestHitTriangle.");

        // Hit point z = origin.z + t * direction.z
        return ray.Origin.z + t * ray.Direction.z; // direction.z is negative here
    }
}
