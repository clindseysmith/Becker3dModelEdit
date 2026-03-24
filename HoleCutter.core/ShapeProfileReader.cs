using System;
using System.IO;

namespace HoleCutter.Core;

public static class ShapeProfileReader
{
    public static Profile2D ReadSingleClosedProfile(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();

        return ext switch
        {
            ".dxf" => DxfProfileReader.ReadSingleClosedProfile(path),
            ".dcm" => DicomRtPlanProfileReader.ReadSingleClosedProfile(path),
            _ => throw new NotSupportedException($"Unsupported shape file type: {ext}. Expected .dxf or .dcm")
        };
    }
}
