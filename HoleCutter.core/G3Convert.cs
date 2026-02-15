using g3;

namespace HoleCutter.Core;

public static class G3Convert
{
    public static DMesh3 ToDMesh3(MeshData mesh)
    {
        var dm = new DMesh3();

        foreach (var tri in mesh.Triangles)
        {
            int a = dm.AppendVertex(new Vector3d(tri.A.X, tri.A.Y, tri.A.Z));
            int b = dm.AppendVertex(new Vector3d(tri.B.X, tri.B.Y, tri.B.Z));
            int c = dm.AppendVertex(new Vector3d(tri.C.X, tri.C.Y, tri.C.Z));
            dm.AppendTriangle(a, b, c);
        }

        return dm;
    }

    public static MeshData FromDMesh3(DMesh3 dm)
    {
        var mesh = new MeshData();

        foreach (int tid in dm.TriangleIndices())
        {
            var t = dm.GetTriangle(tid);
            var a = dm.GetVertex(t.a);
            var b = dm.GetVertex(t.b);
            var c = dm.GetVertex(t.c);

            mesh.Triangles.Add(new Triangle(
                new Vec3(a.x, a.y, a.z),
                new Vec3(b.x, b.y, b.z),
                new Vec3(c.x, c.y, c.z)
            ));
        }

        mesh.RecomputeBounds();
        return mesh;
    }
}
