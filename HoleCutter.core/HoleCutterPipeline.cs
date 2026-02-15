using System;
using System.IO;
using System.Numerics;

namespace HoleCutter.Core;

public static class HoleCutterPipeline
{
    public static void CutHole(string inputStlPath, string inputDxfPath, string outputStlPath, HoleCutterOptions? options = null)
    {
        options ??= new HoleCutterOptions();

        if (!File.Exists(inputStlPath)) throw new FileNotFoundException("STL not found", inputStlPath);
        if (!File.Exists(inputDxfPath)) throw new FileNotFoundException("DXF not found", inputDxfPath);

        var model = StlIo.ReadBinaryOrAscii(inputStlPath);

        var profile = DxfProfileReader.ReadSingleClosedProfile(inputDxfPath);

        // Align centers unless the user says files are pre-aligned
        if (!options.AssumePreAligned)
        {
            Vector2 modelCenter = new((float)model.Bounds.CenterX, (float)model.Bounds.CenterY);
            Vector2 profileCenter = profile.EstimatedCenter;
            profile = profile.Translate(modelCenter - profileCenter);
        }

        // Future manual offset
        if (options.UserOffsetXY != Vector2.Zero)
            profile = profile.Translate(options.UserOffsetXY);

        // Through-all cut: span beyond full Z range
        double z0 = model.Bounds.MinZ - options.ZMargin;
        double z1 = model.Bounds.MaxZ + options.ZMargin;

        var cutter = CutterBuilder.ExtrudeProfile(profile, z0, z1);

        var result = MeshBooleans.Difference(model, cutter);

        StlIo.WriteBinary(outputStlPath, result);
    }
}
