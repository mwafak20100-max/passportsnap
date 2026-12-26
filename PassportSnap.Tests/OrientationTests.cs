using SkiaSharp;
using Xunit;
using PassportSnap.Core;

namespace PassportSnap.Tests;

/// <summary>Phone photos carry an EXIF orientation; the loader must turn them upright.</summary>
public class OrientationTests
{
    /// <summary>Inserts a minimal EXIF APP1 segment carrying only the orientation tag.</summary>
    static byte[] WithExifOrientation(byte[] jpeg, short orientation)
    {
        // TIFF header (little endian) + one IFD entry: tag 0x0112, type SHORT, count 1, value orientation.
        var tiff = new List<byte>();
        tiff.AddRange(new byte[] { 0x49, 0x49, 0x2A, 0x00 });          // "II*\0"
        tiff.AddRange(new byte[] { 0x08, 0x00, 0x00, 0x00 });          // IFD offset 8
        tiff.AddRange(new byte[] { 0x01, 0x00 });                      // one entry
        tiff.AddRange(new byte[] { 0x12, 0x01 });                      // tag 0x0112
        tiff.AddRange(new byte[] { 0x03, 0x00 });                      // type 3 = SHORT
        tiff.AddRange(new byte[] { 0x01, 0x00, 0x00, 0x00 });          // count 1
        tiff.AddRange(new byte[] { (byte)orientation, 0x00, 0x00, 0x00 });
        tiff.AddRange(new byte[] { 0x00, 0x00, 0x00, 0x00 });          // next IFD offset 0

        var payload = new List<byte>();
        payload.AddRange(System.Text.Encoding.ASCII.GetBytes("Exif\0\0"));
        payload.AddRange(tiff);

        int length = payload.Count + 2;
        var segment = new List<byte> { 0xFF, 0xE1, (byte)(length >> 8), (byte)(length & 0xFF) };
        segment.AddRange(payload);

        var result = new List<byte> { jpeg[0], jpeg[1] };              // SOI
        result.AddRange(segment);
        result.AddRange(jpeg.Skip(2));
        return result.ToArray();
    }

    static SKBitmap TwoHalves(int width, int height)
    {
        var bmp = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bmp);
        using var red = new SKPaint { Color = new SKColor(220, 30, 30) };
        using var blue = new SKPaint { Color = new SKColor(30, 30, 220) };
        canvas.DrawRect(SKRect.Create(0, 0, width / 2f, height), red);
        canvas.DrawRect(SKRect.Create(width / 2f, 0, width / 2f, height), blue);
        return bmp;
    }

    [Fact]
    public void Exif_orientation_six_rotates_the_photo_upright()
    {
        using var source = TwoHalves(400, 200);
        using var image = SKImage.FromBitmap(source);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 95);
        var tagged = WithExifOrientation(data.ToArray(), 6);

        using var stream = new MemoryStream(tagged);
        using var loaded = ImageOps.Load(stream);

        Assert.Equal(200, loaded.Width);
        Assert.Equal(400, loaded.Height);
        // Rotating 90 degrees clockwise puts the source's left (red) half at the top.
        var top = loaded.GetPixel(100, 40);
        var bottom = loaded.GetPixel(100, 360);
        Assert.True(top.Red > top.Blue, $"top should be red, got {top}");
        Assert.True(bottom.Blue > bottom.Red, $"bottom should be blue, got {bottom}");
    }

    [Fact]
    public void Untagged_photo_is_left_as_it_is()
    {
        using var source = TwoHalves(400, 200);
        using var image = SKImage.FromBitmap(source);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 95);
        using var stream = new MemoryStream(data.ToArray());
        using var loaded = ImageOps.Load(stream);
        Assert.Equal(400, loaded.Width);
        Assert.Equal(200, loaded.Height);
        Assert.True(loaded.GetPixel(50, 100).Red > loaded.GetPixel(50, 100).Blue);
    }

    [Fact]
    public void Damaged_file_is_rejected_cleanly()
    {
        using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
        Assert.ThrowsAny<Exception>(() => ImageOps.Load(stream));
    }
}
