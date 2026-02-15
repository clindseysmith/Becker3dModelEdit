using System;
using System.IO;

namespace HoleCutter.Core;

public static class MeshBooleans
{
    public static MeshData Difference(MeshData a, MeshData b) => Apply(a, b, MR.BooleanOperation.DifferenceAB);
    public static MeshData Union(MeshData a, MeshData b) => Apply(a, b, MR.BooleanOperation.Union);

    private static MeshData Apply(MeshData a, MeshData b, MR.BooleanOperation op)
    {
        string tmpDir = Path.Combine(Path.GetTempPath(), "HoleCutter");
        Directory.CreateDirectory(tmpDir);

        string aPath = Path.Combine(tmpDir, $"a_{Guid.NewGuid():N}.stl");
        string bPath = Path.Combine(tmpDir, $"b_{Guid.NewGuid():N}.stl");
        string outPath = Path.Combine(tmpDir, $"out_{Guid.NewGuid():N}.stl");

        try
        {
            StlIo.WriteBinary(aPath, a);
            StlIo.WriteBinary(bPath, b);

            var meshA = MR.MeshLoad.fromAnySupportedFormat(aPath);
            var meshB = MR.MeshLoad.fromAnySupportedFormat(bPath);

            var res = MR.boolean(meshA, meshB, op);
            if (!res.valid())
                throw new InvalidOperationException("MeshLib boolean failed: " + res.errorString);

            MR.MeshSave.toAnySupportedFormat(res.mesh, outPath);

            return StlIo.ReadBinaryOrAscii(outPath);
        }
        finally
        {
            SafeDelete(aPath);
            SafeDelete(bPath);
            SafeDelete(outPath);
        }
    }

    private static void SafeDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}
