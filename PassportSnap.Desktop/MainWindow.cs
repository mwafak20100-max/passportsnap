using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using PassportSnap.Core;
using SkiaSharp;

namespace PassportSnap.Desktop;

public sealed class MainWindow : Window
{
    const int OutputDpi = 300;

    readonly PhotoCanvas _canvas = new();
    readonly ListBox _specList = new();
    readonly TextBox _search = new();
    readonly ComboBox _format = new();
    readonly TextBox _maxKb = new();
    readonly Slider _whiten = new();
    readonly Slider _brightness = new();
    readonly Slider _contrast = new();
    readonly CheckBox _sheetToggle = new();
    readonly ComboBox _sheetFormat = new();
    readonly TextBlock _sheetCount = new();
    readonly Image _resultImage = new();
    readonly Image _sheetImage = new();
    readonly TextBlock _resultCaption = new();
    readonly TextBlock _sheetCaption = new();
    readonly TextBlock _specDetails = new();
    readonly TextBlock _status = new();
    readonly TextBlock _liveInfo = new();
    readonly Button _export = new();
    readonly StackPanel _tabs = new();
    readonly TextBlock _headBadge = new();
    Border? _headBadgeBox;

    PhotoSpec _spec = SpecCatalog.All[0];
    SKBitmap? _photo;
    SKBitmap? _result;
    SKBitmap? _sheet;
    EncodedImage? _encoded;
    double _whitenValue, _brightnessValue, _contrastValue;
    int _tab;

    public MainWindow()
    {
        Title = "PassportSnap";
        Width = 1366;
        Height = 768;
        MinWidth = 1180;
        MinHeight = 700;
        Background = Palette.BgBrush;
        Content = BuildLayout();

        _specList.ItemsSource = SpecCatalog.All;
        _specList.SelectedIndex = 0;
        _canvas.Spec = _spec;
        _canvas.CropChanged += (_, _) => { UpdateHeadBadge(); RenderPipeline(); };
        _specList.SelectionChanged += (_, _) => { if (_specList.SelectedItem is PhotoSpec s) ApplySpec(s); };
        _search.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) RefreshSpecList(); };
        _whiten.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) { _whitenValue = _whiten.Value / 100.0; RenderPipeline(); } };
        _brightness.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) { _brightnessValue = _brightness.Value / 100.0; RenderPipeline(); } };
        _contrast.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) { _contrastValue = _contrast.Value / 100.0; RenderPipeline(); } };
        _format.SelectionChanged += (_, _) => RenderPipeline();
        _maxKb.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) RenderPipeline(); };
        _sheetFormat.SelectionChanged += (_, _) => UpdateSheet();
        _sheetToggle.PropertyChanged += (_, e) => { if (e.Property == CheckBox.IsCheckedProperty) UpdateSheet(); };
        ShowTab(0);
        UpdateSpecDetails();
    }

    // ---------- layout ----------

    Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
        root.Children.Add(BuildHeader());
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("306,*,346") };
        body.Children.Add(BuildSpecPanel());
        var center = BuildCenter();
        Grid.SetColumn(center, 1);
        body.Children.Add(center);
        var right = BuildRightPanel();
        Grid.SetColumn(right, 2);
        body.Children.Add(right);
        Grid.SetRow(body, 1);
        root.Children.Add(body);
        var status = BuildStatusBar();
        Grid.SetRow(status, 2);
        root.Children.Add(status);
        return root;
    }

    Control BuildHeader()
    {
        var mark = new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(9),
            Background = Palette.AccentBrush,
            Child = new TextBlock
            {
                Text = "P", Foreground = Brushes.White, FontSize = 18, FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        };
        var titles = new StackPanel
        {
            Spacing = 1,
            Children =
            {
                new TextBlock { Text = "PassportSnap", FontSize = 17, FontWeight = FontWeight.SemiBold, Foreground = Palette.TextBrush },
                new TextBlock { Text = "Passport, visa and ID photos at official size", FontSize = 12, Foreground = Palette.MutedBrush },
            },
        };
        var left = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 11, VerticalAlignment = VerticalAlignment.Center,
            Children = { mark, titles },
        };
        var open = Palette.Ghost("Open photo\u2026");
        open.Click += async (_, _) => await OpenPhoto();
        var badge = new Border
        {
            Background = Palette.AccentSoftBrush, CornerRadius = new CornerRadius(999),
            Padding = new Thickness(10, 5),
            Child = new TextBlock { Text = "Works offline", FontSize = 11.5, FontWeight = FontWeight.SemiBold, Foreground = Palette.AccentBrush },
        };
        var right = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { badge, open },
        };
        var dock = new DockPanel { LastChildFill = false };
        DockPanel.SetDock(left, Dock.Left);
        DockPanel.SetDock(right, Dock.Right);
        dock.Children.Add(left);
        dock.Children.Add(right);
        return new Border
        {
            Background = Palette.SurfaceBrush,
            BorderBrush = Palette.BorderBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(18, 12),
            Child = dock,
        };
    }

    Control BuildSpecPanel()
    {
        _search.Watermark = "Search country or document";
        _search.FontSize = 13;
        _search.Padding = new Thickness(11, 9);
        _search.CornerRadius = new CornerRadius(8);
        _search.BorderBrush = Palette.BorderBrush;
        _search.BorderThickness = new Thickness(1);

        _specList.Background = Brushes.Transparent;
        _specList.BorderThickness = new Thickness(0);
        _specList.ItemTemplate = new FuncDataTemplate<PhotoSpec>((spec, _) =>
        {
            if (spec is null) return new Control();
            var title = new TextBlock { Text = spec.Title, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Palette.TextBrush };
            var meta = new TextBlock
            {
                Text = $"{spec.WidthMm:0.#} x {spec.HeightMm:0.#} mm  ·  {spec.TargetWidthPx} x {spec.TargetHeightPx} px",
                FontSize = 11.5, Foreground = Palette.MutedBrush,
            };
            return new StackPanel { Spacing = 2, Margin = new Thickness(2, 7, 2, 7), Children = { title, meta } };
        });

        var list = new ScrollViewer { Content = _specList, Padding = new Thickness(0) };
        var head = new StackPanel
        {
            Spacing = 9, Margin = new Thickness(0, 0, 0, 6),
            Children =
            {
                Palette.Label("DOCUMENT"),
                _search,
            },
        };

        _specDetails.FontSize = 11.5;
        _specDetails.Foreground = Palette.MutedBrush;
        _specDetails.TextWrapping = TextWrapping.Wrap;
        _specDetails.LineHeight = 16.5;
        var details = new Border
        {
            BorderBrush = Palette.BorderBrush,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 10, 0, 4),
            Child = new StackPanel
            {
                Spacing = 6,
                Children = { Palette.Label("SPECIFICATION"), _specDetails },
            },
        };

        var panel = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
        panel.Children.Add(head);
        Grid.SetRow(list, 1);
        panel.Children.Add(list);
        Grid.SetRow(details, 2);
        panel.Children.Add(details);

        return new Border
        {
            Background = Palette.SurfaceBrush,
            BorderBrush = Palette.BorderBrush,
            BorderThickness = new Thickness(0, 0, 1, 0),
            Padding = new Thickness(14, 14, 12, 8),
            Child = panel,
        };
    }

    Control BuildCenter()
    {
        _tabs.Orientation = Orientation.Horizontal;
        _tabs.Spacing = 4;
        var bar = new Border
        {
            Background = Palette.SurfaceBrush,
            BorderBrush = Palette.BorderBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(14, 10),
            Child = _tabs,
        };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            var names = new[] { "Crop", "Result", "Print sheet" };
            var button = new Button
            {
                Content = names[i],
                FontSize = 12.5,
                FontWeight = FontWeight.SemiBold,
                Padding = new Thickness(14, 7),
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Foreground = Palette.MutedBrush,
            };
            button.Click += (_, _) => ShowTab(index);
            _tabs.Children.Add(button);
        }

        _headBadge.FontSize = 12;
        _headBadge.FontWeight = FontWeight.SemiBold;
        _headBadge.Foreground = Brushes.White;
        var badgeBox = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(200, 20, 24, 32)),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(12, 6),
            Margin = new Thickness(18),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Child = _headBadge,
        };
        _headBadgeBox = badgeBox;
        var canvasHost = new Grid();
        canvasHost.Children.Add(new Border { Child = _canvas, Margin = new Thickness(0) });
        canvasHost.Children.Add(badgeBox);

        _resultImage.Stretch = Stretch.Uniform;
        var resultHost = new Grid
        {
            Margin = new Thickness(28),
            Children =
            {
                new Border
                {
                    Background = Palette.SurfaceBrush, CornerRadius = new CornerRadius(14),
                    BorderBrush = Palette.BorderBrush, BorderThickness = new Thickness(1),
                    Padding = new Thickness(18), Child = _resultImage,
                },
            },
        };
        _resultCaption.FontFamily = new FontFamily("avares://Avalonia.Fonts.Inter/Assets#Inter");
        _resultCaption.FontSize = 12.5;
        _resultCaption.Foreground = Palette.MutedBrush;
        _resultCaption.HorizontalAlignment = HorizontalAlignment.Center;
        _resultCaption.Margin = new Thickness(0, 12, 0, 0);
        var resultStack = new Grid { RowDefinitions = new RowDefinitions("*,Auto"), Margin = new Thickness(24) };
        resultStack.Children.Add(resultHost);
        Grid.SetRow(_resultCaption, 1);
        resultStack.Children.Add(_resultCaption);

        _sheetFormat.ItemsSource = SheetLayout.Formats.Select(f => f.Name).ToList();
        _sheetFormat.SelectedIndex = 0;
        _sheetFormat.Width = 230;
        _sheetFormat.FontSize = 12.5;
        _sheetCount.FontSize = 12;
        _sheetCount.Foreground = Palette.MutedBrush;
        _sheetCount.VerticalAlignment = VerticalAlignment.Center;
        var sheetToolbar = new Border
        {
            Background = Palette.SurfaceBrush,
            BorderBrush = Palette.BorderBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(24, 10),
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 12,
                Children = { Palette.Label("PAPER"), _sheetFormat, _sheetCount },
            },
        };

        _sheetImage.Stretch = Stretch.Uniform;
        var sheetHost = new Border
        {
            Background = Palette.SurfaceBrush, CornerRadius = new CornerRadius(14),
            BorderBrush = Palette.BorderBrush, BorderThickness = new Thickness(1),
            Padding = new Thickness(18), Margin = new Thickness(24), Child = _sheetImage,
        };
        _sheetCaption.FontFamily = new FontFamily("avares://Avalonia.Fonts.Inter/Assets#Inter");
        _sheetCaption.FontSize = 12.5;
        _sheetCaption.Foreground = Palette.MutedBrush;
        _sheetCaption.HorizontalAlignment = HorizontalAlignment.Center;
        _sheetCaption.Margin = new Thickness(0, 0, 0, 14);
        var sheetStack = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
        sheetStack.Children.Add(sheetToolbar);
        Grid.SetRow(sheetHost, 1);
        sheetStack.Children.Add(sheetHost);
        Grid.SetRow(_sheetCaption, 2);
        sheetStack.Children.Add(_sheetCaption);

        var content = new Grid();
        content.Children.Add(canvasHost);
        content.Children.Add(resultStack);
        content.Children.Add(sheetStack);
        _resultHost = resultStack;
        _sheetHost = sheetStack;

        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        layout.Children.Add(bar);
        Grid.SetRow(content, 1);
        layout.Children.Add(content);
        return layout;
    }

    Grid _resultHost = new();
    Grid _sheetHost = new();

    Control BuildRightPanel()
    {
        var stack = new StackPanel { Spacing = 10 };

        // Output
        _sheetToggle.Content = "Also save a print sheet";
        _sheetToggle.FontSize = 12.5;
        _sheetToggle.Margin = new Thickness(0, 4, 0, 0);
        _format.ItemsSource = new[] { "JPEG", "PNG" };
        _format.SelectedIndex = 0;
        _format.HorizontalAlignment = HorizontalAlignment.Stretch;
        _maxKb.Watermark = "e.g. 240";
        _maxKb.FontSize = 13;
        _maxKb.Padding = new Thickness(10, 8);
        _maxKb.CornerRadius = new CornerRadius(8);
        _maxKb.BorderBrush = Palette.BorderBrush;
        _maxKb.BorderThickness = new Thickness(1);
        var output = new StackPanel
        {
            Spacing = 9,
            Children =
            {
                Palette.H1("Output"),
                Field("Format", _format),
                Field("Max file size (KB)", _maxKb),
                Palette.Hint("Blank = best quality the format allows."),
                _sheetToggle,
            },
        };
        stack.Children.Add(Palette.Card(output, 14));

        // Adjust
        _whiten.Minimum = 0; _whiten.Maximum = 100; _whiten.Value = 0;
        _brightness.Minimum = -40; _brightness.Maximum = 40; _brightness.Value = 0;
        _contrast.Minimum = -40; _contrast.Maximum = 40; _contrast.Value = 0;
        var adjust = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                Palette.H1("Adjust"),
                SliderField("Lighten background", _whiten),
                SliderField("Brightness", _brightness),
                SliderField("Contrast", _contrast),
            },
        };
        stack.Children.Add(Palette.Card(adjust, 14));

        // Export
        _export.Content = "Export photo";
        _export.Background = Palette.AccentBrush;
        _export.Foreground = Brushes.White;
        _export.FontWeight = FontWeight.SemiBold;
        _export.FontSize = 14;
        _export.Padding = new Thickness(18, 12);
        _export.CornerRadius = new CornerRadius(10);
        _export.BorderThickness = new Thickness(0);
        _export.HorizontalAlignment = HorizontalAlignment.Stretch;
        _export.HorizontalContentAlignment = HorizontalAlignment.Center;
        _export.Click += async (_, _) => await Export();
        _status.FontSize = 12;
        _status.Foreground = Palette.MutedBrush;
        _status.TextWrapping = TextWrapping.Wrap;
        _status.Text = "Open a photo to begin.";

        var bottom = new Border
        {
            BorderBrush = Palette.BorderBrush,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 12, 0, 0),
            Child = new StackPanel { Spacing = 8, Children = { _export, _status } },
        };
        var dock = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
        dock.Children.Add(new ScrollViewer { Content = stack, Padding = new Thickness(0, 0, 4, 0) });
        Grid.SetRow(bottom, 1);
        dock.Children.Add(bottom);

        return new Border
        {
            Background = Palette.SurfaceBrush,
            BorderBrush = Palette.BorderBrush,
            BorderThickness = new Thickness(1, 0, 0, 0),
            Padding = new Thickness(14),
            Child = dock,
        };
    }

    static Control Field(string label, Control control) => new StackPanel
    {
        Spacing = 5,
        Children = { Palette.Label(label), control },
    };

    static Control SliderField(string label, Slider slider)
    {
        var value = new TextBlock
        {
            Text = "0", FontSize = 11.5, Foreground = Palette.MutedBrush,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty)
                value.Text = slider.Value.ToString("0", CultureInfo.InvariantCulture);
        };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        header.Children.Add(Palette.Label(label));
        Grid.SetColumn(value, 1);
        header.Children.Add(value);
        return new StackPanel { Spacing = 2, Children = { header, slider } };
    }

    Control BuildStatusBar()
    {
        var left = new TextBlock
        {
            Text = "Offline by design  ·  photos are processed on this PC and never uploaded",
            FontSize = 11.5, Foreground = Palette.MutedBrush, VerticalAlignment = VerticalAlignment.Center,
        };
        _liveInfo.FontSize = 11.5;
        _liveInfo.Foreground = Palette.MutedBrush;
        _liveInfo.VerticalAlignment = VerticalAlignment.Center;
        _liveInfo.HorizontalAlignment = HorizontalAlignment.Right;
        var dock = new DockPanel { LastChildFill = false };
        DockPanel.SetDock(left, Dock.Left);
        DockPanel.SetDock(_liveInfo, Dock.Right);
        dock.Children.Add(left);
        dock.Children.Add(_liveInfo);
        return new Border
        {
            Background = Palette.SurfaceBrush,
            BorderBrush = Palette.BorderBrush,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(18, 8),
            Child = dock,
        };
    }

    // ---------- behaviour ----------

    void RefreshSpecList()
    {
        var matches = SpecCatalog.Search(_search.Text).ToList();
        _specList.ItemsSource = matches;
        if (matches.Count > 0 && (_specList.SelectedItem is null || !matches.Contains((PhotoSpec)_specList.SelectedItem!)))
            _specList.SelectedIndex = 0;
    }

    void ApplySpec(PhotoSpec spec)
    {
        _spec = spec;
        _canvas.Spec = spec;
        _canvas.ResetHeadHandles(0.10, 0.10 + (spec.HeadMinRatio + spec.HeadMaxRatio) / 2);
        _maxKb.Text = spec.MaxFileBytes is { } max ? (max / 1024).ToString(CultureInfo.InvariantCulture) : "";
        UpdateSpecDetails();
        UpdateHeadBadge();
        RenderPipeline();
    }

    void UpdateSpecDetails()
    {
        _specDetails.Text = string.Join("\n", new[]
        {
            $"Print size: {_spec.WidthMm:0.#} x {_spec.HeightMm:0.#} mm ({_spec.WidthMm / 25.4:0.##} x {_spec.HeightMm / 25.4:0.##} in)",
            $"Digital file: {_spec.TargetWidthPx} x {_spec.TargetHeightPx} px at {OutputDpi} dpi",
            $"Head height: {_spec.HeadMinRatio * 100:0}-{_spec.HeadMaxRatio * 100:0}% of the photo",
            $"Background: {_spec.BackgroundNote}",
            _spec.MaxFileBytes is { } max ? $"Maximum file size: {max / 1024} KB" : "No maximum file size published",
            $"Source: {_spec.SourceUrl}",
        });
    }

    void ShowTab(int index)
    {
        _tab = index;
        _canvas.IsVisible = index == 0;
        if (_headBadgeBox is not null) _headBadgeBox.IsVisible = index == 0;
        _resultHost.IsVisible = index == 1;
        _sheetHost.IsVisible = index == 2;
        for (int i = 0; i < _tabs.Children.Count; i++)
        {
            if (_tabs.Children[i] is not Button b) continue;
            bool active = i == index;
            b.Background = active ? Palette.AccentSoftBrush : Brushes.Transparent;
            b.Foreground = active ? Palette.AccentBrush : Palette.MutedBrush;
        }
        if (index == 2) UpdateSheet();
    }

    void UpdateHeadBadge()
    {
        double ratio = _canvas.HeadRatio;
        bool inRange = ratio >= _spec.HeadMinRatio && ratio <= _spec.HeadMaxRatio;
        string mark = inRange ? "in range" : "adjust";
        _headBadge.Text = $"Head height {ratio * 100:0}%  \u00b7  target {_spec.HeadMinRatio * 100:0}-{_spec.HeadMaxRatio * 100:0}%  \u00b7  {mark}";
        _headBadge.Foreground = new SolidColorBrush(inRange ? Color.Parse("#7CE0B0") : Color.Parse("#FFC48A"));
    }

    void RenderPipeline()
    {
        if (_photo is null)
        {
            _liveInfo.Text = "";
            return;
        }
        var crop = _canvas.CurrentCrop();
        if (crop.Width < 2 || crop.Height < 2) return;

        _result?.Dispose();
        var rendered = ImageOps.RenderCrop(_photo, crop, _spec.TargetWidthPx, _spec.TargetHeightPx);
        rendered = ImageOps.Tone(rendered, _brightnessValue, _contrastValue);
        rendered = ImageOps.WhitenBackground(rendered, _whitenValue);
        _result = rendered;

        long? maxBytes = ParseMaxBytes();
        string format = (_format.SelectedItem as string ?? "JPEG").ToLowerInvariant();
        _encoded = Encoders.Encode(_result, format, OutputDpi, maxBytes);

        _resultImage.Source = ToAvalonia(_result);
        _resultCaption.Text = $"{_spec.TargetWidthPx} x {_spec.TargetHeightPx} px  ·  {OutputDpi} dpi  ·  {_encoded.ByteSize / 1024.0:0.#} KB  ·  {_encoded.Extension.TrimStart('.').ToUpperInvariant()}";
        _liveInfo.Text = $"{_spec.Title}  ·  {_spec.WidthMm:0.#} x {_spec.HeightMm:0.#} mm  ·  {_encoded.ByteSize / 1024.0:0.#} KB";
        UpdateSheet();
    }

    long? ParseMaxBytes()
    {
        var text = _maxKb.Text?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var kb) && kb > 0
            ? (long)(kb * 1024)
            : null;
    }

    void UpdateSheet()
    {
        if (_result is null) return;
        var format = SheetLayout.Formats[Math.Max(0, _sheetFormat.SelectedIndex)];
        var plan = SheetLayout.Plan(format, _spec, OutputDpi);
        _sheetCount.Text = plan.Count == 0
            ? "This photo does not fit on the selected paper."
            : $"{plan.Count} photos per sheet  ·  {plan.Columns} x {plan.Rows}  ·  {plan.WidthPx} x {plan.HeightPx} px at {plan.Dpi} dpi";
        _sheet?.Dispose();
        _sheet = SheetLayout.Compose(_result, plan);
        _sheetImage.Source = ToAvalonia(_sheet);
        _sheetCaption.Text = $"{_spec.Title}  ·  {format.Label}  ·  print at 100% / actual size";
        _sheetToggle.Content = $"Also save a print sheet ({plan.Count} per sheet)";
    }

    static Bitmap ToAvalonia(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = new MemoryStream(data.ToArray());
        return new Bitmap(stream);
    }

    public async Task OpenPhoto()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open a photo",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Photos") { Patterns = new[] { "*.jpg", "*.jpeg", "*.png", "*.webp", "*.bmp", "*.gif" } },
            },
        });
        var path = files.Count > 0 ? files[0].TryGetLocalPath() : null;
        if (path is null) return;
        LoadPhotoFile(path);
    }

    public void LoadPhotoFile(string path)
    {
        try
        {
            var bitmap = ImageOps.Load(path);
            _photo?.Dispose();
            _photo = bitmap;
            _canvas.SetPhoto(bitmap);
            _status.Text = $"Loaded {Path.GetFileName(path)} ({bitmap.Width} x {bitmap.Height} px)";
            _status.Foreground = Palette.MutedBrush;
            RenderPipeline();
        }
        catch (Exception ex)
        {
            _status.Text = $"Could not open that file: {ex.Message}";
            _status.Foreground = Palette.WarnBrush;
        }
    }

    public async Task Export()
    {
        if (_photo is null || _result is null || _encoded is null)
        {
            _status.Text = "Open a photo first.";
            _status.Foreground = Palette.WarnBrush;
            return;
        }
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Choose where to save", AllowMultiple = false,
        });
        var folder = folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
        if (folder is null) return;
        SaveTo(folder);
    }

    public IReadOnlyList<string> SaveTo(string folder)
    {
        Directory.CreateDirectory(folder);
        var written = new List<string>();
        if (_result is null || _encoded is null) return written;

        string baseName = SafeName(_spec.Title) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
        var photoPath = Path.Combine(folder, baseName + _encoded.Extension);
        File.WriteAllBytes(photoPath, _encoded.Data);
        written.Add(photoPath);

        if (_sheetToggle.IsChecked == true && _sheet is not null)
        {
            var sheetEncoded = Encoders.Jpeg(_sheet, 95, OutputDpi);
            var sheetPath = Path.Combine(folder, baseName + "-print-sheet.jpg");
            File.WriteAllBytes(sheetPath, sheetEncoded.Data);
            written.Add(sheetPath);
        }

        _status.Text = $"Saved {written.Count} file{(written.Count == 1 ? "" : "s")} to {folder}";
        _status.Foreground = Palette.GoodBrush;
        return written;
    }

    static string SafeName(string text)
    {
        var chars = text.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-').ToArray();
        var name = new string(chars);
        while (name.Contains("--")) name = name.Replace("--", "-");
        return name.Trim('-');
    }

    // ---------- demo / capture hooks ----------

    public void LoadDemoPhoto() => LoadPhotoFile(DemoAssets.EnsureDemoPhoto());

    public void SelectSpec(string id)
    {
        var spec = SpecCatalog.All.FirstOrDefault(s => s.Id == id);
        if (spec is null) return;
        RefreshSpecList();
        _specList.SelectedItem = spec;
        ApplySpec(spec);
    }

    public void SetSearch(string text)
    {
        _search.Text = text;
        RefreshSpecList();
    }

    public void SetZoom(double zoom) => _canvas.SetZoom(zoom);

    public void SetAdjust(double whiten, double brightness, double contrast)
    {
        _whiten.Value = whiten;
        _brightness.Value = brightness;
        _contrast.Value = contrast;
    }

    public void SetSheetEnabled(bool on, int formatIndex = 0)
    {
        _sheetFormat.SelectedIndex = formatIndex;
        _sheetToggle.IsChecked = on;
        UpdateSheet();
    }

    public void SetStatus(string text, bool good)
    {
        _status.Text = text;
        _status.Foreground = good ? Palette.GoodBrush : Palette.MutedBrush;
    }

    public void SetTab(int index) => ShowTab(index);

    public void SetMaxKb(string value) => _maxKb.Text = value;
}
