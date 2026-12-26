using SkiaSharp;

namespace PassportSnap.Core;

/// <summary>Maps a photo plus zoom/pan to the crop rectangle that fills a target aspect ratio.</summary>
public static class CropMath
{
    public const double MinZoom = 1.0;
    public const double MaxZoom = 8.0;

    /// <param name="aspect">Target width / height.</param>
    /// <param name="zoom">1 = widest crop that still fills the frame; larger crops tighter.</param>
    /// <param name="offsetX">-1 (left edge) .. 1 (right edge); 0 centres.</param>
    /// <param name="offsetY">-1 (top edge) .. 1 (bottom edge); 0 centres.</param>
    public static SKRectI ComputeCrop(SKSizeI image, double aspect, double zoom, double offsetX, double offsetY)
    {
        if (image.Width <= 0 || image.Height <= 0) return SKRectI.Empty;
        if (aspect <= 0 || double.IsNaN(aspect)) aspect = 1;

        double iw = image.Width, ih = image.Height;
        double baseW = iw, baseH = iw / aspect;
        if (baseH > ih) { baseH = ih; baseW = ih * aspect; }

        zoom = Math.Clamp(zoom, MinZoom, MaxZoom);
        double w = baseW / zoom;
        double h = baseH / zoom;

        double slackX = Math.Max(0, iw - w);
        double slackY = Math.Max(0, ih - h);
        double left = slackX / 2.0 + Math.Clamp(offsetX, -1, 1) * slackX / 2.0;
        double top = slackY / 2.0 + Math.Clamp(offsetY, -1, 1) * slackY / 2.0;

        var rect = SKRect.Create((float)left, (float)top, (float)w, (float)h);
        return ClampToImage(rect, image);
    }

    public static SKRectI ClampToImage(SKRect rect, SKSizeI image)
    {
        float left = Math.Clamp(rect.Left, 0, Math.Max(0, image.Width - 1));
        float top = Math.Clamp(rect.Top, 0, Math.Max(0, image.Height - 1));
        float right = Math.Clamp(rect.Right, left + 1, image.Width);
        float bottom = Math.Clamp(rect.Bottom, top + 1, image.Height);
        int l = (int)Math.Round(left), t = (int)Math.Round(top);
        int r = Math.Min(image.Width, (int)Math.Round(right));
        int b = Math.Min(image.Height, (int)Math.Round(bottom));
        if (r - l < 1) r = Math.Min(image.Width, l + 1);
        if (b - t < 1) b = Math.Min(image.Height, t + 1);
        return new SKRectI(l, t, r, b);
    }

    /// <summary>Zoom needed to crop a square head box of the given ratio out of a portrait photo.</summary>
    public static double SuggestZoom(double headRatio, double currentEstimate = 0.45) =>
        Math.Clamp(currentEstimate / Math.Max(0.05, headRatio), MinZoom, MaxZoom);
}
