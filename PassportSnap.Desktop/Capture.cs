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

        window.Width = ShotWidth;
        window.Height = ShotHeight;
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

    // Store screenshots must be 16:9 and at least 1366x768. Capture the real
    // rendered window (not an offscreen render, which loses glyphs) after
    // sizing the window to 1920x1080.
    const int ShotWidth = 1920;
    const int ShotHeight = 1080;

    static void Save(MainWindow window, string path)
    {
        var frame = window.CaptureRenderedFrame();
        if (frame is null) return;
        frame.Save(path);
    }
}
