using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using FellowOakDicom;

namespace HoleCutter.Core;

public static class DicomRtPlanProfileReader
{
    // Numeric tags used directly so we don't depend on tag-name variants.
    private static readonly DicomTag ModalityTag = new DicomTag(0x0008, 0x0060);
    private static readonly DicomTag BeamSequenceTag = new DicomTag(0x300A, 0x00B0);
    private static readonly DicomTag RadiationTypeTag = new DicomTag(0x300A, 0x00C6);
    private static readonly DicomTag BlockSequenceTag = new DicomTag(0x300A, 0x00F4);
    private static readonly DicomTag BlockNameTag = new DicomTag(0x300A, 0x00FE);
    private static readonly DicomTag AccessoryCodeTag = new DicomTag(0x300A, 0x00F9);
    private static readonly DicomTag BlockNumberOfPointsTag = new DicomTag(0x300A, 0x0104);
    private static readonly DicomTag BlockDataTag = new DicomTag(0x300A, 0x0106);

    public static Profile2D ReadSingleClosedProfile(string dcmPath)
    {
        var file = DicomFile.Open(dcmPath);
        var ds = file.Dataset;

        string modality = ds.GetSingleValueOrDefault(ModalityTag, string.Empty);
        if (!string.Equals(modality, "RTPLAN", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                $"DICOM modality '{modality}' is not supported. " +
                "This feature currently supports RTPLAN files with aperture/block contour data.");
        }

        if (!ds.Contains(BeamSequenceTag))
            throw new InvalidOperationException("RTPLAN does not contain Beam Sequence (300A,00B0).");

        var beamSeq = ds.GetSequence(BeamSequenceTag);

        // Prefer ELECTRON beam items.
        foreach (var beamItem in beamSeq.Items)
        {
            string radiationType = beamItem.GetSingleValueOrDefault(RadiationTypeTag, string.Empty);
            if (!string.Equals(radiationType, "ELECTRON", StringComparison.OrdinalIgnoreCase))
                continue;

            var profile = TryReadBlockProfileFromBeam(beamItem);
            if (profile != null)
                return profile;
        }

        // Fallback: any beam with block data.
        foreach (var beamItem in beamSeq.Items)
        {
            var profile = TryReadBlockProfileFromBeam(beamItem);
            if (profile != null)
                return profile;
        }

        throw new InvalidOperationException(
            "Could not find a supported aperture/block contour in the RTPLAN file.");
    }

    private static Profile2D? TryReadBlockProfileFromBeam(DicomDataset beamItem)
    {
        if (!beamItem.Contains(BlockSequenceTag))
            return null;

        var blockSeq = beamItem.GetSequence(BlockSequenceTag);

        foreach (var blockItem in blockSeq.Items)
        {
            if (!blockItem.Contains(BlockDataTag))
                continue;

            var pts = ParseBlockDataPoints(blockItem);
            if (pts.Count < 3)
                continue;

            pts = CleanLoop(pts);

            if (pts.Count < 3)
                continue;

            // Force CCW winding for outer loop
            if (SignedArea(pts) < 0)
                pts.Reverse();

            var center = EstimateCenter(pts);
            return new Profile2D(pts, center);
        }

        return null;
    }

    private static List<Vector2> ParseBlockDataPoints(DicomDataset blockItem)
    {
        // Block Data is a multi-valued DS of alternating X,Y values.
        // Example from your sample:
        // -41.59233\2.977158\-41.59233\-1.272842\...
        string raw = blockItem.GetSingleValueOrDefault(BlockDataTag, string.Empty);

        if (string.IsNullOrWhiteSpace(raw))
        {
            // Some libraries expose multi-valued DS differently; try string values.
            string[] vals = blockItem.GetValues<string>(BlockDataTag);
            raw = string.Join("\\", vals);
        }

        var parts = raw.Split('\\', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 6 || parts.Length % 2 != 0)
            throw new InvalidOperationException(
                $"Block Data does not contain a valid even-length X/Y list. Count={parts.Length}");

        var pts = new List<Vector2>(parts.Length / 2);

        for (int i = 0; i < parts.Length; i += 2)
        {
            float x = float.Parse(parts[i], CultureInfo.InvariantCulture);
            float y = float.Parse(parts[i + 1], CultureInfo.InvariantCulture);
            pts.Add(new Vector2(x, y));
        }

        return pts;
    }

    private static List<Vector2> CleanLoop(List<Vector2> pts, float eps = 1e-5f)
    {
        var cleaned = new List<Vector2>(pts.Count);

        foreach (var p in pts)
        {
            if (cleaned.Count == 0 || Vector2.Distance(cleaned[^1], p) > eps)
                cleaned.Add(p);
        }

        if (cleaned.Count > 1 && Vector2.Distance(cleaned[0], cleaned[^1]) <= eps)
            cleaned.RemoveAt(cleaned.Count - 1);

        return cleaned;
    }

    private static float SignedArea(IReadOnlyList<Vector2> pts)
    {
        double a = 0;
        for (int i = 0; i < pts.Count; i++)
        {
            var p = pts[i];
            var q = pts[(i + 1) % pts.Count];
            a += (double)p.X * q.Y - (double)q.X * p.Y;
        }
        return (float)(0.5 * a);
    }

    private static Vector2 EstimateCenter(IReadOnlyList<Vector2> pts)
    {
        float x = 0, y = 0;
        foreach (var p in pts)
        {
            x += p.X;
            y += p.Y;
        }
        return new Vector2(x / pts.Count, y / pts.Count);
    }
}