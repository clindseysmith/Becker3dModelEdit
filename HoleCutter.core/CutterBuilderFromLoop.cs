using System.Numerics;

namespace HoleCutter.Core;

public static class CutterBuilderFromLoop
{
    public static MeshData ExtrudeSolid(IReadOnlyList<Vector2> loop, double z0, double z1)
    {
        // Reuse your existing cutter builder by wrapping in Profile2D
        var prof = new Profile2D(loop, new Vector2(0, 0));
        return CutterBuilder.ExtrudeProfile(prof, z0, z1);
    }
}
