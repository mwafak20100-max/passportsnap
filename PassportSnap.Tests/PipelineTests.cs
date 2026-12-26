using SkiaSharp;
using Xunit;
using PassportSnap.Core;

namespace PassportSnap.Tests;

public class PipelineTests
{
    static SKBitmap Portraitish(int w, int h)
    {
        var bmp = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(new SKColor(232, 235, 239));
        using var skin = new SKPaint { IsAntialias = true, Color = new SKColor(220, 180, 150) };
        canvas.DrawOval(new SKRect(w * 0.33f, h * 0.16f, w * 0.67f, h * 0.62f), skin);
        using var suit = new SKPaint { IsAntialias = true, Color = new SKColor(40, 50, 70) };
        canvas.DrawRect(new SKRect(0, h * 0.78f, w, h), suit);
        return bmp;
    }

    [Theory]
    [InlineData("uk-passport", 1.24, 0.35, 0.06, 0.04)]
    [InlineData("us-passport", 1.32, 0.0, 0.0, 0.0)]
    [InlineData("us-dv-lottery", 1.28, 0.5, -0.1, 0.2)]
    public void Pipeline_produces_a_real_image(string specId, double zoom, double whiten, double brightness, double contrast)
    {
        var spec = SpecCatalog.All.First(s => s.Id == specId);
        using var source = Portraitish(1500, 2000);
        var crop = CropMath.ComputeCrop(new SKSizeI(source.Width, source.Height), spec.AspectRatio, zoom, 0, 0);
        var rendered = ImageOps.RenderCrop(source, crop, spec.TargetWidthPx, spec.TargetHeightPx);
        rendered = ImageOps.Tone(rendered, brightness, contrast);
        using var final = ImageOps.WhitenBackground(rendered, whiten);

        Assert.Equal(spec.TargetWidthPx, final.Width);
        Assert.Equal(spec.TargetHeightPx, final.Height);
        var centre = final.GetPixel(final.Width / 2, (int)(final.Height * 0.4));
        Assert.True(centre.Red > 100, $"centre pixel looks blank: {centre}");
        var encoded = Encoders.Jpeg(final, 92, 300);
        Assert.True(encoded.ByteSize > 4000, $"suspiciously small jpeg: {encoded.ByteSize} bytes");
    }
}
