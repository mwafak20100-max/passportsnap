using PassportSnap.Core;
using SkiaSharp;

namespace PassportSnap.Desktop;

/// <summary>Creates the built-in sample portrait so the app has something to show before a photo is opened.</summary>
public static class DemoAssets
{
    public static string DemoFolder => Path.Combine(Path.GetTempPath(), "PassportSnapDemo");

    public static string EnsureDemoPhoto()
    {
        Directory.CreateDirectory(DemoFolder);
        var path = Path.Combine(DemoFolder, "sample-portrait.jpg");
        if (File.Exists(path)) return path;
        using var bitmap = DemoPortrait.Create();
        var encoded = Encoders.Jpeg(bitmap, 92, 72);
        File.WriteAllBytes(path, encoded.Data);
        return path;
    }
}
