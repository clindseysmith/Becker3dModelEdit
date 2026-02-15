using System.Globalization;
using System.IO;
using System.Text;

namespace HoleCutter.Core;

public static class StlIo
{
    public static MeshData ReadBinaryOrAscii(string path)
    {
        using var fs = File.OpenRead(path);

        byte[] head = new byte[Math.Min(512, (int)fs.Length)];
        int totalRead = 0;
        while (totalRead < head.Length)
        {
            int read = fs.Read(head, totalRead, head.Length - totalRead);
            if (read == 0)
                break;
            totalRead += read;
        }
        fs.Position = 0;

        string headText = Encoding.ASCII.GetString(head);
        bool looksAscii = headText.StartsWith("solid", StringComparison.OrdinalIgnoreCase) &&
                          headText.Contains("facet", StringComparison.OrdinalIgnoreCase);

        return looksAscii ? ReadAscii(path) : ReadBinary(path);
    }

    public static MeshData ReadBinary(string path)
    {
        var mesh = new MeshData();
        using var br = new BinaryReader(File.OpenRead(path));

        _ = br.ReadBytes(80);           // header
        uint triCount = br.ReadUInt32();

        for (uint i = 0; i < triCount; i++)
        {
            _ = ReadVec3F(br);          // normal (ignored)
            var a = ReadVec3F(br);
            var b = ReadVec3F(br);
            var c = ReadVec3F(br);
            _ = br.ReadUInt16();        // attribute

            mesh.Triangles.Add(new Triangle(
                new Vec3(a.X, a.Y, a.Z),
                new Vec3(b.X, b.Y, b.Z),
                new Vec3(c.X, c.Y, c.Z)
            ));
        }

        mesh.RecomputeBounds();
        return mesh;
    }

    public static MeshData ReadAscii(string path)
    {
        var mesh = new MeshData();
        using var sr = new StreamReader(path);

        string? line;
        Vec3[] v = new Vec3[3];
        int vi = 0;

        while ((line = sr.ReadLine()) != null)
        {
            line = line.Trim();
            if (!line.StartsWith("vertex", StringComparison.OrdinalIgnoreCase)) continue;

            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            double x = double.Parse(parts[1], CultureInfo.InvariantCulture);
            double y = double.Parse(parts[2], CultureInfo.InvariantCulture);
            double z = double.Parse(parts[3], CultureInfo.InvariantCulture);
            v[vi++] = new Vec3(x, y, z);

            if (vi == 3)
            {
                mesh.Triangles.Add(new Triangle(v[0], v[1], v[2]));
                vi = 0;
            }
        }

        mesh.RecomputeBounds();
        return mesh;
    }

    public static void WriteBinary(string path, MeshData mesh)
    {
        using var bw = new BinaryWriter(File.Create(path));

        bw.Write(new byte[80]);
        bw.Write((uint)mesh.Triangles.Count);

        foreach (var t in mesh.Triangles)
        {
            WriteVec3F(bw, 0f, 0f, 0f); // normal (0,0,0) is fine; many tools recompute
            WriteVec3F(bw, (float)t.A.X, (float)t.A.Y, (float)t.A.Z);
            WriteVec3F(bw, (float)t.B.X, (float)t.B.Y, (float)t.B.Z);
            WriteVec3F(bw, (float)t.C.X, (float)t.C.Y, (float)t.C.Z);
            bw.Write((ushort)0);
        }
    }

    private static (float X, float Y, float Z) ReadVec3F(BinaryReader br)
    {
        float x = br.ReadSingle();
        float y = br.ReadSingle();
        float z = br.ReadSingle();
        return (x, y, z);
    }

    private static void WriteVec3F(BinaryWriter bw, float x, float y, float z)
    {
        bw.Write(x); bw.Write(y); bw.Write(z);
    }
}
