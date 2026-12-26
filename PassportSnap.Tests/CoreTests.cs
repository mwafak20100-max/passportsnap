using SkiaSharp;
using Xunit;
using PassportSnap.Core;

namespace PassportSnap.Tests;

public class CoreTests
{
    static SKBitmap Noise(int w, int h, int seed = 7)
    {
        var bmp = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        var rnd = new Random(seed);
        var span = bmp.PeekPixels().GetPixelSpan<SKColor>();
        for (int i = 0; i < span.Length; i++)
            span[i] = new SKColor((byte)rnd.Next(256), (byte)rnd.Next(256), (byte)rnd.Next(256));
        return bmp;
    }

    static SKBitmap Solid(int w, int h, SKColor color)
    {
        var bmp = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(color);
        return bmp;
    }

    [Theory]
    [InlineData(4000, 3000, 1.0)]
    [InlineData(4000, 3000, 1.7)]
    [InlineData(1200, 2400, 1.0)]
    [InlineData(1200, 2400, 3.2)]
    public void Crop_matches_aspect_and_stays_inside(int w, int h, double zoom)
    {
        var image = new SKSizeI(w, h);
        const double aspect = 35.0 / 45.0;
        var crop = CropMath.ComputeCrop(image, aspect, zoom, 0.4, -0.3);

        Assert.True(crop.Width > 0 && crop.Height > 0);
        Assert.InRange(crop.Left, 0, w - 1);
        Assert.InRange(crop.Top, 0, h - 1);
        Assert.InRange(crop.Right, 1, w);
        Assert.InRange(crop.Bottom, 1, h);
        double actual = (double)crop.Width / crop.Height;
        Assert.InRange(actual, aspect - 0.02, aspect + 0.02);
    }

    [Fact]
    public void Crop_zoom_crops_tighter()
    {
        var image = new SKSizeI(3000, 4000);
        var wide = CropMath.ComputeCrop(image, 1, 1.0, 0, 0);
        var tight = CropMath.ComputeCrop(image, 1, 2.0, 0, 0);
        Assert.True(tight.Width < wide.Width);
        Assert.InRange((double)wide.Width / tight.Width, 1.9, 2.1);
    }

    [Fact]
    public void Crop_zoom_one_uses_full_width_for_wide_source()
    {
        var image = new SKSizeI(3000, 1000);
        var crop = CropMath.ComputeCrop(image, 0.7778, 1.0, 0, 0);
        Assert.Equal(1000, crop.Height);
        Assert.InRange(crop.Width, 770, 785);
        Assert.InRange(crop.Left, 1100, 1120);
    }

    [Fact]
    public void Crop_offsets_are_clamped()
    {
        var image = new SKSizeI(2000, 2000);
        var left = CropMath.ComputeCrop(image, 1, 2, -5, 0);
        var right = CropMath.ComputeCrop(image, 1, 2, 5, 0);
        Assert.Equal(0, left.Left);
        Assert.Equal(image.Width, right.Right);
    }

    [Fact]
    public void Render_produces_exact_pixel_size_and_keeps_colour()
    {
        using var red = Solid(2000, 2000, new SKColor(200, 30, 30));
        var crop = new SKRectI(500, 500, 1500, 1500);
        using var output = ImageOps.RenderCrop(red, crop, 600, 600);
        Assert.Equal(600, output.Width);
        Assert.Equal(600, output.Height);
        var c = output.GetPixel(300, 300);
        Assert.InRange(c.Red, 190, 210);
        Assert.InRange(c.Green, 20, 40);
    }

    [Fact]
    public void Jpeg_under_target_fits_and_stays_usable()
    {
        using var photo = Noise(600, 600);
        const long limit = 240 * 1024;
        var encoded = Encoders.JpegUnder(photo, limit, 300);
        Assert.True(encoded.ByteSize <= limit, $"size {encoded.ByteSize} > {limit}");
        Assert.True(encoded.ByteSize > limit / 6, $"over-compressed: {encoded.ByteSize}");
        Assert.Equal(".jpg", encoded.Extension);
    }

    [Fact]
    public void Jpeg_under_target_returns_full_quality_when_it_already_fits()
    {
        using var photo = Solid(600, 600, new SKColor(245, 245, 245));
        var encoded = Encoders.JpegUnder(photo, 5 * 1024 * 1024, 300);
        Assert.True(encoded.ByteSize < 100 * 1024);
        Assert.Equal(300, Jfif.ReadDpi(encoded.Data));
    }

    [Fact]
    public void Jpeg_writes_print_dpi()
    {
        using var photo = Noise(600, 750);
        var encoded = Encoders.Jpeg(photo, 90, 300);
        Assert.Equal(300, Jfif.ReadDpi(encoded.Data));
        Assert.Equal(0xFF, encoded.Data[0]);
        Assert.Equal(0xD8, encoded.Data[1]);
    }

    [Fact]
    public void Jpeg_round_trips_through_decoder()
    {
        using var photo = Noise(413, 531, seed: 3);
        var encoded = Encoders.Jpeg(photo, 90, 300);
        using var decoded = SKBitmap.Decode(encoded.Data);
        Assert.NotNull(decoded);
        Assert.Equal(413, decoded!.Width);
        Assert.Equal(531, decoded.Height);
    }

    [Fact]
    public void Png_writes_print_dpi_and_valid_crc()
    {
        using var photo = Noise(600, 600, seed: 11);
        var encoded = Encoders.Png(photo, 300);
        Assert.Equal(300, PngMetadata.ReadDpi(encoded.Data));
        using var decoded = SKBitmap.Decode(encoded.Data);
        Assert.NotNull(decoded);
        Assert.Equal(600, decoded!.Width);
    }

    [Fact]
    public void Sheet_plan_fits_sheet_without_overlap()
    {
        var spec = SpecCatalog.All.First(s => s.Id == "us-passport");
        var plan = SheetLayout.Plan(SheetLayout.Formats.First(f => f.Id == "4x6"), spec, 300);
        Assert.Equal(6, plan.Count);
        Assert.Equal(1200, plan.WidthPx);
        Assert.Equal(1800, plan.HeightPx);
        foreach (var slot in plan.Slots)
        {
            Assert.InRange(slot.Left, 0, plan.WidthPx);
            Assert.InRange(slot.Right, 0, plan.WidthPx);
            Assert.InRange(slot.Top, 0, plan.HeightPx);
            Assert.InRange(slot.Bottom, 0, plan.HeightPx);
            Assert.Equal(600, slot.Width);
        }
        for (int i = 0; i < plan.Slots.Count; i++)
        for (int j = i + 1; j < plan.Slots.Count; j++)
            Assert.False(plan.Slots[i].IntersectsWith(plan.Slots[j]), $"slots {i} and {j} overlap");
    }

    [Fact]
    public void Sheet_compose_draws_every_slot()
    {
        var spec = SpecCatalog.All.First(s => s.Id == "uk-passport");
        var plan = SheetLayout.Plan(SheetLayout.Formats.First(f => f.Id == "a4"), spec, 300);
        using var photo = Solid(413, 531, new SKColor(20, 20, 20));
        using var sheet = SheetLayout.Compose(photo, plan, cutMarks: false);
        Assert.Equal(plan.WidthPx, sheet.Width);
        foreach (var slot in plan.Slots)
        {
            var c = sheet.GetPixel(slot.MidX, slot.MidY);
            Assert.InRange(c.Red, 10, 40);
        }
        var corner = sheet.GetPixel(2, 2);
        Assert.InRange(corner.Red, 245, 255);
    }

    [Fact]
    public void Background_check_separates_light_and_dark()
    {
        using var light = Solid(600, 600, new SKColor(248, 248, 246));
        using var dark = Solid(600, 600, new SKColor(40, 45, 60));
        Assert.True(ImageOps.CornerBrightness(light) > 240);
        Assert.True(ImageOps.CornerBrightness(dark) < 60);
    }

    [Fact]
    public void Whiten_background_lifts_light_pixels_and_keeps_dark_ones()
    {
        using var source = new SKBitmap(new SKImageInfo(100, 100, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(source))
        {
            canvas.Clear(new SKColor(215, 215, 212));
            using var paint = new SKPaint { Color = new SKColor(30, 30, 30) };
            canvas.DrawRect(SKRect.Create(40, 40, 20, 20), paint);
        }
        using var result = ImageOps.WhitenBackground(source, 1.0);
        Assert.True(result.GetPixel(5, 5).Red > 235);
        Assert.InRange(result.GetPixel(50, 50).Red, 20, 45);
    }

    [Fact]
    public void Tone_changes_brightness()
    {
        using var source = Solid(50, 50, new SKColor(120, 120, 120));
        using var brighter = ImageOps.Tone(source, 0.2, 0);
        Assert.True(brighter.GetPixel(10, 10).Red > 140);
    }

    [Fact]
    public void Catalog_is_sane()
    {
        Assert.True(SpecCatalog.All.Count >= 15);
        Assert.Equal(SpecCatalog.All.Count, SpecCatalog.All.Select(s => s.Id).Distinct().Count());
        foreach (var spec in SpecCatalog.All)
        {
            Assert.True(spec.WidthMm > 20 && spec.WidthMm < 90, spec.Id);
            Assert.True(spec.HeightMm > 20 && spec.HeightMm < 90, spec.Id);
            Assert.True(spec.TargetWidthPx >= 300 && spec.TargetHeightPx >= 300, spec.Id);
            Assert.True(spec.HeadMinRatio < spec.HeadMaxRatio, spec.Id);
            Assert.True(spec.EyeMinRatio < spec.EyeMaxRatio, spec.Id);
            Assert.InRange(spec.HeadMaxRatio, 0.4, 0.9);
            Assert.False(string.IsNullOrWhiteSpace(spec.SourceUrl), spec.Id);
            if (spec.MaxFileBytes is { } max) Assert.True(max >= 50 * 1024, spec.Id);
            double targetAspect = (double)spec.TargetWidthPx / spec.TargetHeightPx;
            Assert.InRange(targetAspect, spec.AspectRatio * 0.9, spec.AspectRatio * 1.1);
        }
    }

    [Fact]
    public void Search_matches_country_and_kind()
    {
        Assert.Contains(SpecCatalog.Search("canada"), s => s.Id == "canada-passport");
        Assert.All(SpecCatalog.Search("visa"), s => Assert.Equal("Visa", s.Kind));
        Assert.Equal(SpecCatalog.All.Count, SpecCatalog.Search("  ").Count());
    }

    [Fact]
    public void Custom_spec_uses_given_size()
    {
        var spec = SpecCatalog.Custom(40, 50, 472, 591, 100_000);
        Assert.True(spec.IsCustom);
        Assert.Equal(0.8, spec.AspectRatio, 3);
        Assert.Equal(100_000, spec.MaxFileBytes);
    }

    [Fact]
    public void Full_pipeline_us_dv_photo_is_valid()
    {
        using var source = Noise(4032, 3024, seed: 21);
        var spec = SpecCatalog.All.First(s => s.Id == "us-dv-lottery");
        var crop = CropMath.ComputeCrop(new SKSizeI(source.Width, source.Height), spec.AspectRatio, 1.4, 0.1, -0.2);
        using var rendered = ImageOps.RenderCrop(source, crop, spec.TargetWidthPx, spec.TargetHeightPx);
        var encoded = Encoders.Encode(rendered, "jpg", 300, spec.MaxFileBytes);

        Assert.Equal(600, rendered.Width);
        Assert.Equal(600, rendered.Height);
        Assert.True(encoded.ByteSize <= spec.MaxFileBytes);
        Assert.Equal(300, Jfif.ReadDpi(encoded.Data));
        using var decoded = SKBitmap.Decode(encoded.Data);
        Assert.Equal(600, decoded!.Width);
    }
}
