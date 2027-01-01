using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace PassportSnap.Desktop;

/// <summary>Developer mode: renders the real window to PNG files for store screenshots.</summary>
public static class Capture
{
    public static string? Folder { get; set; }
    public static bool Enabled => !string.IsNullOrEmpty(Folder);

    public static void Run(MainWindow window)
    {
        if (!Enabled) return;
        Directory.CreateDirectory(Folder!);
        var outDir = Folder!;

        var scenarios = new (string Name, Action<MainWindow> Setup)[]
        {
            ("01-crop.png", w =>
            {
                w.SelectSpec("us-passport");
                w.SetZoom(1.32);
                w.SetStatus("Loaded sample-portrait.jpg  ·  1500 x 2000 px", false);
                w.SetTab(0);
            }),
            ("02-documents.png", w =>
            {
                w.SelectSpec("schengen-visa");
                w.SetSearch("visa");
                w.SetZoom(1.12);
                w.SetTab(0);
            }),
            ("03-result.png", w =>
            {
                w.SetSearch("");
                w.SelectSpec("us-dv-lottery");
                w.SetMaxKb("240");
                w.SetZoom(1.28);
                w.SetTab(1);
            }),
            ("04-print-sheet.png", w =>
            {
                w.SelectSpec("us-passport");
                w.SetMaxKb("");
                w.SetZoom(1.3);
                w.SetSheetEnabled(true, 0);
                w.SetTab(2);
            }),
            ("05-export.png", w =>
            {
                w.SelectSpec("uk-passport");
                w.SetAdjust(35, 6, 4);
                w.SetSheetEnabled(true, 0);
                w.SetZoom(1.24);
                var saved = w.SaveTo(Path.Combine(outDir, "exported"));
                w.SetStatus("Saved 2 files to Pictures\\PassportSnap", true);
                w.SetTab(1);
            }),
        };

        window.LoadDemoPhoto();

        int index = -1;
        string? pending = null;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        timer.Tick += (_, _) =>
        {
            if (pending is not null)
            {
                Save(window, Path.Combine(outDir, pending));
                pending = null;
            }
            index++;
            if (index >= scenarios.Length)
            {
                timer.Stop();
                (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
                return;
            }
            scenarios[index].Setup(window);
            pending = scenarios[index].Name;
        };
        timer.Start();
    }

    // Store screenshots must be 16:9 and at least 1366x768. The runner's virtual
    // screen is smaller than that, so render the window content offscreen at a
    // fixed size instead of using whatever size the OS gave the window.
    const int ShotWidth = 1920;
    const int ShotHeight = 1080;

    static void Save(MainWindow window, string path)
    {
        if (window.Content is not Control root) return;
        root.Measure(new Size(ShotWidth, ShotHeight));
        root.Arrange(new Rect(0, 0, ShotWidth, ShotHeight));
        root.UpdateLayout();
        // First pass warms the text layout and glyph caches; without it some
        // captions render as empty boxes in the offscreen pass.
        using (var warm = new RenderTargetBitmap(new PixelSize(ShotWidth, ShotHeight), new Vector(96, 96)))
        {
            warm.Render(root);
        }
        using var target = new RenderTargetBitmap(new PixelSize(ShotWidth, ShotHeight), new Vector(96, 96));
        target.Render(root);
        target.Save(path);
    }
}
