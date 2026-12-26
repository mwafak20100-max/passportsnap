using SkiaSharp;

namespace PassportSnap.Core;

public sealed record SheetFormat(string Id, string Name, double WidthMm, double HeightMm, double MarginMm = 5, double GapMm = 2)
{
    public int WidthPx(int dpi) => (int)Math.Round(WidthMm / 25.4 * dpi);
    public int HeightPx(int dpi) => (int)Math.Round(HeightMm / 25.4 * dpi);
    public string Label => $"{Name} ({WidthMm:0.#} x {HeightMm:0.#} mm)";
}

public sealed record SheetPlan(
    SheetFormat Format, int Dpi, int WidthPx, int HeightPx,
    int Columns, int Rows, IReadOnlyList<SKRectI> Slots)
{
    public int Count => Slots.Count;
}

/// <summary>Arranges copies of one photo on a printable sheet with cut guides.</summary>
public static class SheetLayout
{
    public static IReadOnlyList<SheetFormat> Formats { get; } = new[]
    {
        new SheetFormat("4x6", "4 x 6 in photo paper", 101.6, 152.4, 0, 0),
        new SheetFormat("10x15", "10 x 15 cm photo paper", 100, 150, 0, 0),
        new SheetFormat("5x7", "5 x 7 in photo paper", 127, 177.8, 0, 0),
        new SheetFormat("a4", "A4 paper", 210, 297, 5, 2),
        new SheetFormat("letter", "US Letter paper", 215.9, 279.4, 5, 2),
    };

    public static SheetPlan Plan(SheetFormat format, PhotoSpec spec, int dpi = 300, double? marginMm = null, double? gapMm = null)
    {
        double marginMmValue = marginMm ?? format.MarginMm;
        double gapMmValue = gapMm ?? format.GapMm;
        int sheetW = format.WidthPx(dpi), sheetH = format.HeightPx(dpi);
        int photoW = Math.Max(1, (int)Math.Round(spec.WidthMm / 25.4 * dpi));
        int photoH = Math.Max(1, (int)Math.Round(spec.HeightMm / 25.4 * dpi));
        int margin = (int)Math.Round(marginMmValue / 25.4 * dpi);
        int gap = (int)Math.Round(gapMmValue / 25.4 * dpi);

        int usableW = sheetW - 2 * margin;
        int usableH = sheetH - 2 * margin;
        int cols = Math.Max(0, (usableW + gap) / (photoW + gap));
        int rows = Math.Max(0, (usableH + gap) / (photoH + gap));
        if (cols == 0 || rows == 0)
            return new SheetPlan(format, dpi, sheetW, sheetH, 0, 0, Array.Empty<SKRectI>());

        int gridW = cols * photoW + (cols - 1) * gap;
        int gridH = rows * photoH + (rows - 1) * gap;
        int originX = (sheetW - gridW) / 2;
        int originY = (sheetH - gridH) / 2;

        var slots = new List<SKRectI>(cols * rows);
        for (int row = 0; row < rows; row++)
        for (int col = 0; col < cols; col++)
            slots.Add(new SKRectI(
                originX + col * (photoW + gap),
                originY + row * (photoH + gap),
                originX + col * (photoW + gap) + photoW,
                originY + row * (photoH + gap) + photoH));

        return new SheetPlan(format, dpi, sheetW, sheetH, cols, rows, slots);
    }

    public static SKBitmap Compose(SKBitmap photo, SheetPlan plan, bool cutMarks = true)
    {
        var sheet = new SKBitmap(new SKImageInfo(plan.WidthPx, plan.HeightPx, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(sheet))
        {
            canvas.Clear(SKColors.White);
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
            foreach (var slot in plan.Slots)
                canvas.DrawBitmap(photo, slot, paint);

            if (cutMarks && plan.Slots.Count > 0)
            {
                using var mark = new SKPaint { Color = new SKColor(190, 190, 190), StrokeWidth = 1, IsAntialias = false };
                int tick = Math.Max(6, plan.Slots[0].Width / 14);
                foreach (var slot in plan.Slots)
                {
                    canvas.DrawLine(slot.Left, slot.Top - tick / 2f, slot.Left, slot.Top, mark);
                    canvas.DrawLine(slot.Left - tick / 2f, slot.Top, slot.Left, slot.Top, mark);
                    canvas.DrawLine(slot.Right, slot.Bottom, slot.Right, slot.Bottom + tick / 2f, mark);
                    canvas.DrawLine(slot.Right, slot.Bottom, slot.Right + tick / 2f, slot.Bottom, mark);
                }
            }
        }
        return sheet;
    }
}
