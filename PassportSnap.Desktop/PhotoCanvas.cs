using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using PassportSnap.Core;
using SkiaSharp;

namespace PassportSnap.Desktop;

/// <summary>Crop surface: shows the photo, the crop frame and the head/eye guides.</summary>
public sealed class PhotoCanvas : Control
{
    SKBitmap? _source;
    Bitmap? _display;
    SKSizeI _imageSize;
    Rect _imageRect;

    public PhotoSpec? Spec { get; set; }
    public double Zoom { get; private set; } = 1;

    /// <summary>Crown and chin positions as a fraction of the crop height, set by the user's drag.</summary>
    public double CrownRatio { get; private set; } = 0.10;
    public double ChinRatio { get; private set; } = 0.72;
    public double HeadRatio => Math.Max(0, ChinRatio - CrownRatio);
    public double OffsetX { get; private set; }
    public double OffsetY { get; private set; }
    public event EventHandler? CropChanged;

    public bool HasPhoto => _source is not null;
    public SKBitmap? Source => _source;

    public void SetPhoto(SKBitmap? bitmap)
    {
        _display?.Dispose();
        _display = null;
        _source = bitmap;
        _imageSize = bitmap is null ? default : new SKSizeI(bitmap.Width, bitmap.Height);
        if (bitmap is not null)
        {
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            using var stream = new MemoryStream(data.ToArray());
            _display = new Bitmap(stream);
        }
        Zoom = 1; OffsetX = 0; OffsetY = 0;
        InvalidateVisual();
        CropChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ResetHeadHandles(double crown, double chin)
    {
        CrownRatio = Math.Clamp(crown, 0, 0.5);
        ChinRatio = Math.Clamp(chin, CrownRatio + 0.15, 1.0);
        InvalidateVisual();
        CropChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ResetView()
    {
        Zoom = 1; OffsetX = 0; OffsetY = 0;
        InvalidateVisual();
        CropChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetZoom(double zoom)
    {
        Zoom = Math.Clamp(zoom, CropMath.MinZoom, CropMath.MaxZoom);
        InvalidateVisual();
        CropChanged?.Invoke(this, EventArgs.Empty);
    }

    public SKRectI CurrentCrop()
    {
        if (_source is null || Spec is null) return SKRectI.Empty;
        return CropMath.ComputeCrop(_imageSize, Spec.AspectRatio, Zoom, OffsetX, OffsetY);
    }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        context.FillRectangle(Palette.CanvasBrush, bounds);
        if (_display is null || Spec is null)
        {
            var hint = new FormattedText("Open a photo to begin  ·  drag to reposition  ·  scroll to zoom",
                System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                Typeface.Default, 13, new SolidColorBrush(Color.FromArgb(170, 255, 255, 255)));
            context.DrawText(hint, new Point((bounds.Width - hint.Width) / 2, (bounds.Height - hint.Height) / 2));
            return;
        }

        double pad = 22;
        double availW = Math.Max(10, bounds.Width - pad * 2);
        double availH = Math.Max(10, bounds.Height - pad * 2);
        double scale = Math.Min(availW / _imageSize.Width, availH / _imageSize.Height);
        double dw = _imageSize.Width * scale, dh = _imageSize.Height * scale;
        _imageRect = new Rect((bounds.Width - dw) / 2, (bounds.Height - dh) / 2, dw, dh);
        context.DrawImage(_display, _imageRect);

        var crop = CurrentCrop();
        if (crop.Width <= 0) return;
        var cropRect = new Rect(
            _imageRect.X + crop.Left * scale,
            _imageRect.Y + crop.Top * scale,
            crop.Width * scale,
            crop.Height * scale);

        // Dim everything outside the crop.
        var shade = new SolidColorBrush(Color.FromArgb(150, 12, 14, 18));
        context.FillRectangle(shade, new Rect(_imageRect.X, _imageRect.Y, _imageRect.Width, cropRect.Y - _imageRect.Y));
        context.FillRectangle(shade, new Rect(_imageRect.X, cropRect.Bottom, _imageRect.Width, _imageRect.Bottom - cropRect.Bottom));
        context.FillRectangle(shade, new Rect(_imageRect.X, cropRect.Y, cropRect.X - _imageRect.X, cropRect.Height));
        context.FillRectangle(shade, new Rect(cropRect.Right, cropRect.Y, _imageRect.Right - cropRect.Right, cropRect.Height));

        // Eye line band.
        var eyePen = new Pen(new SolidColorBrush(Color.FromArgb(235, 255, 214, 102)), 1.2, new DashStyle(new double[] { 6, 4 }, 0));
        DrawGuide(context, cropRect, Spec.EyeMinRatio, eyePen, "eyes");
        DrawGuide(context, cropRect, Spec.EyeMaxRatio, eyePen, null);

        // Crown and chin handles: the user lines them up with the head to measure it.
        var headPen = new Pen(new SolidColorBrush(Color.FromArgb(240, 255, 255, 255)), 1.4, new DashStyle(new double[] { 7, 4 }, 0));
        var handleFill = new SolidColorBrush(Color.Parse("#7FA8FF"));
        foreach (var (ratio, handleLabel) in new[] { (CrownRatio, "crown"), (ChinRatio, "chin") })
        {
            double y = cropRect.Y + cropRect.Height * ratio;
            context.DrawLine(headPen, new Point(cropRect.X, y), new Point(cropRect.Right, y));
            context.DrawEllipse(handleFill, null, new Point(cropRect.X, y), 7, 7);
            context.DrawEllipse(handleFill, null, new Point(cropRect.Right, y), 7, 7);
            var text = new FormattedText(handleLabel, System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, Typeface.Default, 10.5,
                new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)));
            context.DrawText(text, new Point(cropRect.X + 12, y - 16));
        }

        // Frame + corner brackets.
        var frame = new Pen(Brushes.White, 1.6);
        context.DrawRectangle(null, frame, cropRect);
        var bracket = new Pen(new SolidColorBrush(Color.Parse("#7FA8FF")), 3, lineCap: PenLineCap.Round);
        double b = Math.Min(26, cropRect.Width / 6);
        foreach (var (x, y, dx, dy) in new (double, double, double, double)[]
                 {
                     (cropRect.X, cropRect.Y, 1, 1), (cropRect.Right, cropRect.Y, -1, 1),
                     (cropRect.X, cropRect.Bottom, 1, -1), (cropRect.Right, cropRect.Bottom, -1, -1),
                 })
        {
            context.DrawLine(bracket, new Point(x, y), new Point(x + b * dx, y));
            context.DrawLine(bracket, new Point(x, y), new Point(x, y + b * dy));
        }

        var label = new FormattedText($"{crop.Width} x {crop.Height} px crop", System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, Typeface.Default, 11.5, new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)));
        context.DrawText(label, new Point(cropRect.X, cropRect.Y - 20));
    }

    static void DrawGuide(DrawingContext context, Rect crop, double ratio, Pen pen, string? label)
    {
        double y = crop.Y + crop.Height * ratio;
        context.DrawLine(pen, new Point(crop.X, y), new Point(crop.Right, y));
        if (label is null) return;
        var text = new FormattedText(label, System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, Typeface.Default, 10, new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)));
        context.DrawText(text, new Point(crop.X + 6, y + 2));
    }

    Point _last;
    bool _dragging;

    int _handle; // 0 none, 1 crown, 2 chin

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_source is null || Spec is null) return;
        var p = e.GetPosition(this);
        var crop = CurrentCrop();
        if (crop.Width > 0 && _imageRect.Width > 0)
        {
            double scale = _imageRect.Width / _imageSize.Width;
            var rect = CropRectDisplay(crop, scale);
            if (Math.Abs(p.Y - (rect.Y + rect.Height * CrownRatio)) <= 12) { _handle = 1; _dragging = true; _last = p; e.Pointer.Capture(this); return; }
            if (Math.Abs(p.Y - (rect.Y + rect.Height * ChinRatio)) <= 12) { _handle = 2; _dragging = true; _last = p; e.Pointer.Capture(this); return; }
        }
        _handle = 0;
        _dragging = true;
        _last = p;
        e.Pointer.Capture(this);
    }

    Rect CropRectDisplay(SKRectI crop, double scale) => new(
        _imageRect.X + crop.Left * scale,
        _imageRect.Y + crop.Top * scale,
        crop.Width * scale,
        crop.Height * scale);

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragging = false;
        _handle = 0;
        e.Pointer.Capture(null);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging || _source is null || Spec is null) return;
        var p = e.GetPosition(this);
        double dx = p.X - _last.X, dy = p.Y - _last.Y;
        _last = p;

        if (_handle != 0)
        {
            var cropNow = CurrentCrop();
            if (cropNow.Width > 0 && _imageRect.Width > 0)
            {
                double s = _imageRect.Width / _imageSize.Width;
                var rect = CropRectDisplay(cropNow, s);
                double ratio = Math.Clamp((p.Y - rect.Y) / rect.Height, 0, 1);
                if (_handle == 1) CrownRatio = Math.Min(ratio, ChinRatio - 0.15);
                else ChinRatio = Math.Max(ratio, CrownRatio + 0.15);
                InvalidateVisual();
                CropChanged?.Invoke(this, EventArgs.Empty);
            }
            return;
        }

        var crop = CurrentCrop();
        if (crop.Width <= 0) return;
        double scale = _imageRect.Width / _imageSize.Width;
        double slackX = (_imageSize.Width - crop.Width) * scale;
        double slackY = (_imageSize.Height - crop.Height) * scale;
        if (slackX > 0.5) OffsetX = Math.Clamp(OffsetX + 2 * dx / slackX, -1, 1);
        if (slackY > 0.5) OffsetY = Math.Clamp(OffsetY + 2 * dy / slackY, -1, 1);
        InvalidateVisual();
        CropChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (_source is null) return;
        SetZoom(Zoom * (e.Delta.Y > 0 ? 1.08 : 1 / 1.08));
        e.Handled = true;
    }
}
