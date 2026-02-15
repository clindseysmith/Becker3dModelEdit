using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using LibTessDotNet;
using TessVec3 = LibTessDotNet.Vec3;

namespace HoleCutter.Core;

public static class RingExtrudeBuilder
{
    public static MeshData ExtrudeRing(
        IReadOnlyList<Vector2> outer,
        IReadOnlyList<Vector2> inner,
        double z0,
        double z1)
    {
        if (z1 <= z0) throw new ArgumentException("z1 must be > z0");
        if (outer.Count < 3 || inner.Count < 3) throw new ArgumentException("Loops must have at least 3 points");

        // Tessellate (outer boundary + inner hole)
        var tess = new Tess();

        tess.AddContour(ToContour(outer), ContourOrientation.Original);
        tess.AddContour(ToContour(inner), ContourOrientation.Original);

        tess.Tessellate(WindingRule.EvenOdd, ElementType.Polygons, 3);

        var mesh = new MeshData();

        // Caps from tess triangles
        for (int i = 0; i < tess.ElementCount; i++)
        {
            int ia = tess.Elements[i * 3 + 0];
            int ib = tess.Elements[i * 3 + 1];
            int ic = tess.Elements[i * 3 + 2];

            var a2 = ToV2(tess.Vertices[ia]);
            var b2 = ToV2(tess.Vertices[ib]);
            var c2 = ToV2(tess.Vertices[ic]);

            // bottom cap (facing down)
            mesh.Triangles.Add(new Triangle(
                new Vec3(a2.X, a2.Y, z0),
                new Vec3(c2.X, c2.Y, z0),
                new Vec3(b2.X, b2.Y, z0)));

            // top cap (facing up)
            mesh.Triangles.Add(new Triangle(
                new Vec3(a2.X, a2.Y, z1),
                new Vec3(b2.X, b2.Y, z1),
                new Vec3(c2.X, c2.Y, z1)));
        }

        // Side walls (outer)
        AddLoopWalls(mesh, outer, z0, z1, outward: true);

        // Side walls (inner hole) - opposite winding
        AddLoopWalls(mesh, inner, z0, z1, outward: false);

        mesh.RecomputeBounds();
        return mesh;
    }

    private static ContourVertex[] ToContour(IReadOnlyList<Vector2> loop)
    {
        // LibTess wants its own vertex struct
        var c = new ContourVertex[loop.Count];
        for (int i = 0; i < loop.Count; i++)
        {
            c[i].Position = new TessVec3
            {
                X = loop[i].X,
                Y = loop[i].Y,
                Z = 0
            };
        }
        return c;
    }

    private static Vector2 ToV2(LibTessDotNet.ContourVertex v) => new((float)v.Position.X, (float)v.Position.Y);

    private static void AddLoopWalls(MeshData mesh, IReadOnlyList<Vector2> loop, double z0, double z1, bool outward)
    {
        int n = loop.Count;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            var p0 = loop[i];
            var p1 = loop[j];

            var a0 = new Vec3(p0.X, p0.Y, z0);
            var b0 = new Vec3(p1.X, p1.Y, z0);
            var a1 = new Vec3(p0.X, p0.Y, z1);
            var b1 = new Vec3(p1.X, p1.Y, z1);

            if (outward)
            {
                mesh.Triangles.Add(new Triangle(a0, b0, b1));
                mesh.Triangles.Add(new Triangle(a0, b1, a1));
            }
            else
            {
                // flip
                mesh.Triangles.Add(new Triangle(a0, b1, b0));
                mesh.Triangles.Add(new Triangle(a0, a1, b1));
            }
        }
    }
}
