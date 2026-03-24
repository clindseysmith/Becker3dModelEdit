namespace HoleCutter.Core;

public enum DownAxisSign
{
    PlusZ,
    MinusZ
}

public sealed class HoleCutterOptions
{
    public bool AssumePreAligned { get; set; } = false;
    public double ZMargin { get; set; } = 1.0;

    public DownAxisSign DownDirection { get; set; } = DownAxisSign.PlusZ;
    public System.Numerics.Vector2 UserOffsetXY { get; set; } = System.Numerics.Vector2.Zero;

    // New requirements
    public double SleeveWallMm { get; set; } = 1.0;     // sleeve wall thickness
    public double SleeveHeightMm { get; set; } = 18.0;  // sleeve rise from bottom’s mating face
}

