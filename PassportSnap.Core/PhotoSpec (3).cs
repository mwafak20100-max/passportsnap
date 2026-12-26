namespace PassportSnap.Core;

/// <summary>A photo requirement for one official document.</summary>
public sealed record PhotoSpec
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Country { get; init; }
    /// <summary>Passport, Visa, ID, Driving licence, Other.</summary>
    public required string Kind { get; init; }

    /// <summary>Printed size in millimetres.</summary>
    public required double WidthMm { get; init; }
    public required double HeightMm { get; init; }

    /// <summary>Pixel size of the digital file we produce.</summary>
    public required int TargetWidthPx { get; init; }
    public required int TargetHeightPx { get; init; }

    /// <summary>Head height (chin to top of head) as a fraction of photo height.</summary>
    public double HeadMinRatio { get; init; } = 0.50;
    public double HeadMaxRatio { get; init; } = 0.69;

    /// <summary>Eye line measured from the top of the photo, as a fraction of height.</summary>
    public double EyeMinRatio { get; init; } = 0.31;
    public double EyeMaxRatio { get; init; } = 0.44;

    public string BackgroundNote { get; init; } = "Plain light background";

    /// <summary>Maximum file size in bytes, when the authority enforces one.</summary>
    public long? MaxFileBytes { get; init; }

    public string SourceUrl { get; init; } = "";

    public bool IsCustom { get; init; }

    public double AspectRatio => WidthMm / HeightMm;

    /// <summary>Effective print resolution, dots per inch.</summary>
    public double DpiX => TargetWidthPx / (WidthMm / 25.4);
    public double DpiY => TargetHeightPx / (HeightMm / 25.4);

    public string SizeLabel => $"{WidthMm:0.#} x {HeightMm:0.#} mm";
    public string PixelLabel => $"{TargetWidthPx} x {TargetHeightPx} px";
    public string HeadLabel => $"{HeadMinRatio * 100:0}-{HeadMaxRatio * 100:0}% head height";
}
