using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
namespace PassportSnap.Desktop;
public partial class App : Application
{
    public static bool StartupDemo { get; set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            desktop.MainWindow = window;
            window.Opened += (_, _) =>
            {
                if (Capture.Enabled) Capture.Run(window);
                else if (StartupDemo) window.LoadDemoPhoto();
            };
        }
        base.OnFrameworkInitializationCompleted();
    }
}
