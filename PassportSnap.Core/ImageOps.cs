using SkiaSharp;

namespace PassportSnap.Core;

/// <summary>Pixel operations: load with EXIF rotation, crop-resize, tone, background check.</summary>
public static class ImageOps
{
    public static SKBitmap Load(string path)
    {
        using var stream = File.OpenRead(path);
        return Load(stream);
    }

    public static SKBitmap Load(Stream stream)
    {
        using var codec = SKCodec.Create(stream);
        if (codec is null) throw new InvalidDataException("Unsupported or damaged image file.");
        var origin = codec.EncodedOrigin;
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(info);
        var result = codec.GetPixels(info, bitmap.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
            throw new InvalidDataException($"Could not decode image ({result}).");
        return Orient(bitmap, origin);
    }

    /// <summary>Applies the EXIF orientation so the bitmap is upright.</summary>
    public static SKBitmap Orient(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default) return source;

        bool swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        int w = swap ? source.Height : source.Width;
        int h = swap ? source.Width : source.Height;
        var target = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(target))
        {
            canvas.Clear(SKColors.Transparent);
            switch (origin)
            {
                case SKEncodedOrigin.TopRight: canvas.Translate(w, 0); canvas.Scale(-1, 1); break;
                case SKEncodedOrigin.BottomRight: canvas.Translate(w, h); canvas.RotateDegrees(180); break;
                case SKEncodedOrigin.BottomLeft: canvas.Translate(0, h); canvas.Scale(1, -1); break;
                case SKEncodedOrigin.LeftTop: canvas.RotateDegrees(90); canvas.Scale(1, -1); break;
                case SKEncodedOrigin.RightTop: canvas.Translate(w, 0); canvas.RotateDegrees(90); break;
                case SKEncodedOrigin.RightBottom: canvas.Translate(w, 0); canvas.RotateDegrees(90); canvas.Scale(-1, 1); break;
                case SKEncodedOrigin.LeftBottom: canvas.RotateDegrees(90); canvas.Translate(0, -h); break;
            }
            canvas.DrawBitmap(source, 0, 0);
        }
        source.Dispose();
        return target;
    }

    /// <summary>Crops and scales to the exact output pixel size.</summary>
    public static SKBitmap RenderCrop(SKBitmap source, SKRectI crop, int outWidth, int outHeight)
    {
        if (outWidth <= 0 || outHeight <= 0) throw new ArgumentOutOfRangeException(nameof(outWidth));
        var info = new SKImageInfo(outWidth, outHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        var target = new SKBitmap(info);
        using var image = SKImage.FromBitmap(source);
        using var subset = image.Subset(new SKRectI(
            Math.Max(0, crop.Left), Math.Max(0, crop.Top),
            Math.Min(source.Width, crop.Right), Math.Min(source.Height, crop.Bottom)));
        if (subset is null) return target;
        using (var canvas = new SKCanvas(target))
        using (var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true })
        {
            canvas.Clear(SKColors.White);
            canvas.DrawImage(subset, SKRect.Create(outWidth, outHeight), paint);
        }
        return target;
    }

    /// <summary>Brightness (-1..1) and contrast (-1..1) in one pass, applied as a per-channel curve.</summary>
    public static SKBitmap Tone(SKBitmap source, double brightness, double contrast)
    {
        if (Math.Abs(brightness) < 0.001 && Math.Abs(contrast) < 0.001) return source;

        double c = 1.0 + Math.Clamp(contrast, -0.9, 1.5);
        double b = brightness * 255.0;
        var table = new byte[256];
        var alpha = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            alpha[v] = (byte)v;
            table[v] = (byte)Math.Clamp(Math.Round(c * (v - 128) + 128 + b), 0, 255);
        }

        var target = new SKBitmap(source.Info);
        using (var canvas = new SKCanvas(target))
        using (var paint = new SKPaint { ColorFilter = SKColorFilter.CreateTable(alpha, table, table, table) })
        {
            canvas.DrawBitmap(source, 0, 0, paint);
        }
        source.Dispose();
        return target;
    }

    /// <summary>Lifts near-white pixels towards pure white so a light wall reads as a plain background.</summary>
    public static SKBitmap WhitenBackground(SKBitmap source, double strength)
    {
        strength = Math.Clamp(strength, 0, 1);
        if (strength < 0.01) return source;

        const int threshold = 160;
        var table = new byte[256];
        var alpha = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            alpha[v] = (byte)v;
            double output = v;
            if (v >= threshold)
            {
                double k = (v - threshold) / (double)(255 - threshold) * strength;
                output = v + (255 - v) * k;
            }
            table[v] = (byte)Math.Clamp(Math.Round(output), 0, 255);
        }

        var target = new SKBitmap(source.Info);
        using (var canvas = new SKCanvas(target))
        using (var paint = new SKPaint { ColorFilter = SKColorFilter.CreateTable(alpha, table, table, table) })
        {
            canvas.DrawBitmap(source, 0, 0, paint);
        }
        source.Dispose();
        return target;
    }

    /// <summary>Average luminance (0..255) of the four corner patches, used for the background check.</summary>
    public static double CornerBrightness(SKBitmap bitmap)
    {
        int patch = Math.Max(4, Math.Min(bitmap.Width, bitmap.Height) / 12);
        var corners = new (int X, int Y)[]
        {
            (0, 0),
            (Math.Max(0, bitmap.Width - patch), 0),
            (0, Math.Max(0, bitmap.Height - patch)),
            (Math.Max(0, bitmap.Width - patch), Math.Max(0, bitmap.Height - patch)),
        };
        double total = 0;
        int count = 0;
        foreach (var (x0, y0) in corners)
        {
            for (int y = y0; y < y0 + patch && y < bitmap.Height; y++)
            for (int x = x0; x < x0 + patch && x < bitmap.Width; x++)
            {
                var c = bitmap.GetPixel(x, y);
                total += 0.299 * c.Red + 0.587 * c.Green + 0.114 * c.Blue;
                count++;
            }
        }
        return count == 0 ? 0 : total / count;
    }
}
