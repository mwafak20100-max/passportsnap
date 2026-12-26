using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace PassportSnap.Desktop;

/// <summary>One place for colours and type sizes so the UI stays consistent.</summary>
public static class Palette
{
    public static readonly Color Bg = Color.Parse("#F4F6F9");
    public static readonly Color Surface = Colors.White;
    public static readonly Color Border = Color.Parse("#E3E7EE");
    public static readonly Color Text = Color.Parse("#141A24");
    public static readonly Color Muted = Color.Parse("#6B7482");
    public static readonly Color Accent = Color.Parse("#2B59FF");
    public static readonly Color AccentSoft = Color.Parse("#EAF0FF");
    public static readonly Color Good = Color.Parse("#0E9F6E");
    public static readonly Color Warn = Color.Parse("#C2410C");
    public static readonly Color Canvas = Color.Parse("#20242C");

    public static readonly IBrush BgBrush = new SolidColorBrush(Bg);
    public static readonly IBrush SurfaceBrush = new SolidColorBrush(Surface);
    public static readonly IBrush BorderBrush = new SolidColorBrush(Border);
    public static readonly IBrush TextBrush = new SolidColorBrush(Text);
    public static readonly IBrush MutedBrush = new SolidColorBrush(Muted);
    public static readonly IBrush AccentBrush = new SolidColorBrush(Accent);
    public static readonly IBrush AccentSoftBrush = new SolidColorBrush(AccentSoft);
    public static readonly IBrush GoodBrush = new SolidColorBrush(Good);
    public static readonly IBrush WarnBrush = new SolidColorBrush(Warn);
    public static readonly IBrush CanvasBrush = new SolidColorBrush(Canvas);

    public static TextBlock H1(string text) => new()
    {
        Text = text, FontSize = 17, FontWeight = FontWeight.SemiBold, Foreground = TextBrush,
    };

    public static TextBlock Label(string text) => new()
    {
        Text = text, FontSize = 12, FontWeight = FontWeight.Medium, Foreground = MutedBrush,
    };

    public static TextBlock Body(string text, double size = 13) => new()
    {
        Text = text, FontSize = size, Foreground = TextBrush, TextWrapping = TextWrapping.Wrap,
    };

    public static TextBlock Hint(string text) => new()
    {
        Text = text, FontSize = 12, Foreground = MutedBrush, TextWrapping = TextWrapping.Wrap,
    };

    public static Border Card(Control content, double padding = 16) => new()
    {
        Background = SurfaceBrush,
        BorderBrush = BorderBrush,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(padding),
        Child = content,
    };

    public static Button Primary(string text) => new()
    {
        Content = text,
        Background = AccentBrush,
        Foreground = Brushes.White,
        FontWeight = FontWeight.SemiBold,
        FontSize = 13.5,
        Padding = new Thickness(18, 11),
        CornerRadius = new CornerRadius(9),
        BorderThickness = new Thickness(0),
        HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
    };

    public static Button Ghost(string text) => new()
    {
        Content = text,
        Background = SurfaceBrush,
        Foreground = TextBrush,
        FontWeight = FontWeight.Medium,
        FontSize = 13,
        Padding = new Thickness(14, 9),
        CornerRadius = new CornerRadius(9),
        BorderThickness = new Thickness(1),
        BorderBrush = BorderBrush,
        HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
    };
}
