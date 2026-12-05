using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ClevoControl.Core;

namespace ClevoControl.App;

/// <summary>Tiny three-language localisation: T("Deutsch", "English", "简体中文").</summary>
public static class Loc
{
    public static string Current { get; set; } = ClevoControl.Core.Settings.Language.Resolve("auto");
    public static bool German => Current == "de";
    public static bool Chinese => Current == "zh";

    public static void Init(string setting) =>
        Current = ClevoControl.Core.Settings.Language.Resolve(setting);

    public static string T(string de, string en, string zh) => Current switch
    {
        "zh" => zh,
        "de" => de,
        _ => en,
    };

    public static string T(string de, string en) => Current switch
    {
        "zh" => ZhCoreMap.TryGetValue(en, out var zh) ? zh : en,
        "de" => de,
        _ => en,
    };

    // Translations for two-argument Core callbacks such as VendorAutostart.Text.
    private static readonly Dictionary<string, string> ZhCoreMap = new(StringComparer.Ordinal)
    {
        ["Clevo background service: starts the Fn-key app and handles power events."] = "蓝天后台服务：启动 Fn 快捷键程序并处理电源事件。",
        ["Without this service, Fn keys and on-screen popups (OSD) may stop working. ClevoControl itself does not need it."] = "关闭此服务可能导致 Fn 快捷键和屏幕弹窗（OSD）失效；ClevoControl 本身不依赖它。",
        ["Fn keys and on-screen popups (caps lock, volume …)."] = "Fn 快捷键与屏幕弹窗提示（大小写锁定、音量等）。",
        ["Without it, some Fn keys and the OSD may stop working."] = "关闭后部分 Fn 快捷键和屏幕提示可能无法使用。",
        ["Clevo helper service for hotkeys."] = "蓝天快捷键辅助服务。",
        ["May affect some Clevo hotkeys."] = "可能会影响部分蓝天快捷键。",
        ["Clevo's keyboard light app; overrides ClevoControl's lighting."] = "原厂键盘背光程序，会覆盖 ClevoControl 的灯效设置。",
        ["Clevo's macro and key remapping tool."] = "原厂按键宏与键位映射工具。",
        ["Clevo's fan app; overrides the fan control."] = "原厂风扇控制程序，会覆盖风扇调速设置。",
        ["TUXEDO Control Center service: controls fans, profiles and keyboard and fights with ClevoControl."] = "TUXEDO Control Center 服务：控制风扇、性能模式与键盘，会与 ClevoControl 冲突。",
        ["TUXEDO Control Center does not work without this service."] = "关闭此服务后 TUXEDO Control Center 将无法工作。",
        ["TUXEDO's own control app (tray)."] = "TUXEDO 原厂控制程序（托盘）。",
        ["The vendor's Control Center: sets fans, light and profiles."] = "厂商原厂控制中心：会设置风扇、灯效与性能模式。",
        ["Software from the laptop vendor."] = "笔记本厂商自带软件。",
        ["Startup entry"] = "开机启动项",
        ["Startup folder"] = "启动文件夹",
        ["App startup task"] = "应用启动任务",
        ["Scheduled task"] = "计划任务",
        ["Service"] = "系统服务",
        ["systemd service"] = "systemd 服务",
        ["Autostart entry"] = "自启动项",
        ["needs admin rights"] = "需要管理员权限",
        ["TUXEDO Control Center helper for suspend and resume."] = "TUXEDO Control Center 休眠/唤醒辅助服务。",
        ["Cancelled (admin rights not granted)."] = "已取消（未授予管理员权限）。",
    };
}

/// <summary>Segoe Fluent Icons code points used across the app.</summary>
public static class Icons
{
    public const string Home = "", Settings = "", Game = "", Keyboard = "", Color = "",
        Brightness = "", Lightning = "", Battery = "", BatterySaver = "", Volume = "", Mute = "",
        Microphone = "", Speaker = "", Star = "", Music = "", Video = "", Power = "",
        Tune = "", Timer = "", Heart = "", Thermometer = "", Gauge = "", Lamp = "",
        Bulb = "", Shuffle = "", Pulse = "", Diagnostic = "", Monitor = "", Chip = "",
        Laptop = "", Swap = "", Bell = "", Layers = "", Frame = "", Fire = "",
        Chart = "", Puzzle = "", History = "", Info = "", Warning = "", Add = "",
        Delete = "", Edit = "", Up = "", Refresh = "", OpenExternal = "", Broadcast = "",
        Circle = "", Sparkle = "", Plug = "", Moon = "", Shield = "", Target = "",
        Code = "", Save = "", Fan = "", Max = "", Auto = "", Briefcase = "", Brush = "";
}

/// <summary>Helpers to build the pages in code, styled after the Windows 11 Settings app.</summary>
public static class Ui
{
    // Fluent theme resource keys
    public const string TextPrimary = "TextFillColorPrimaryBrush";
    public const string TextSecondary = "TextFillColorSecondaryBrush";
    public const string CardBg = "CardBackgroundFillColorDefaultBrush";
    public const string CardStroke = "CardStrokeColorDefaultBrush";
    public const string Accent = "AccentFillColorDefaultBrush";

    public static Brush Res(string key) => (Brush)Application.Current.FindResource(key);

    public static SolidColorBrush ToBrush(this RgbColor c) => new(System.Windows.Media.Color.FromRgb(c.R, c.G, c.B));

    public static Color ToWpf(this RgbColor c) => System.Windows.Media.Color.FromRgb(c.R, c.G, c.B);

    public static TextBlock Text(string text, double size = 14, bool bold = false, bool sub = false, double bottom = 0)
    {
        var t = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, bottom),
        };
        t.SetResourceReference(TextBlock.ForegroundProperty, sub ? TextSecondary : TextPrimary);
        return t;
    }

    public static TextBlock Icon(string glyph, double size = 16, string brush = TextPrimary)
    {
        var t = new TextBlock
        {
            Text = glyph,
            FontFamily = (FontFamily)Application.Current.FindResource("IconFont"),
            FontSize = size,
            VerticalAlignment = VerticalAlignment.Center,
        };
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public static TextBlock PageTitle(string title) => Text(title, 28, true, bottom: 20);

    public static TextBlock PageSubtitle(string text) => text.Length == 0 ? new TextBlock() : Text(text, 14, sub: true, bottom: 20);

    public static TextBlock Section(string text) => Text(text, 14, true, bottom: 8);

    /// <summary>
    /// A group of settings: optional section header above, content inside a Windows-style card.
    /// With an icon, the content is indented to line up with the title (like WinUI's SettingsExpander);
    /// pass <paramref name="indent"/> = false for content that needs the full width (charts, tile grids, color picker).
    /// </summary>
    public static Border Card(UIElement content, string? title = null, string? subtitle = null, string? icon = null, bool indent = true)
    {
        var inner = new StackPanel();
        if (title is not null)
        {
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, subtitle is null ? 14 : 2) };
            if (icon is not null)
            {
                var ic = Icon(icon, 20);
                ic.Margin = new Thickness(0, 0, 14, 0);
                DockPanel.SetDock(ic, Dock.Left);
                head.Children.Add(ic);
            }
            head.Children.Add(Text(title, 14, true));
            inner.Children.Add(head);
            if (subtitle is not null)
            {
                var st = Text(subtitle, 12, sub: true, bottom: 14);
                if (icon is not null) st.Margin = new Thickness(34, 0, 0, 14);
                inner.Children.Add(st);
            }
        }
        if (title is not null && icon is not null && indent && content is FrameworkElement fe)
        {
            var m = fe.Margin;
            fe.Margin = new Thickness(m.Left + CardIndent, m.Top, m.Right, m.Bottom);
        }
        inner.Children.Add(content);
        return CardBorder(inner, new Thickness(0, 0, 0, 8));
    }

    /// <summary>Indent of card content below a header with icon (20 px icon + 14 px gap).</summary>
    public const double CardIndent = 34;

    /// <summary>
    /// Card frame. The bottom margin of the last content element (rows, buttons, sliders all bring their own)
    /// is removed when the card is shown, so the space at the bottom equals the padding at the top.
    /// </summary>
    public static Border CardBorder(UIElement child, Thickness margin, Thickness? padding = null)
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            Padding = padding ?? new Thickness(16, 14, 16, 14),
            Margin = margin,
            Child = child,
        };
        b.SetResourceReference(Border.BackgroundProperty, CardBg);
        b.SetResourceReference(Border.BorderBrushProperty, CardStroke);
        void Trim(object s, RoutedEventArgs e)
        {
            b.Loaded -= Trim;
            TrimBottom(child);
        }
        b.Loaded += Trim;
        return b;
    }

    /// <summary>Removes the bottom margin of the last element (recursively through panels and content controls).</summary>
    public static void TrimBottom(UIElement? e)
    {
        if (e is not FrameworkElement c) return;
        var m = c.Margin;
        switch (c)
        {
            case StackPanel { Orientation: Orientation.Vertical } sp:
                if (m.Bottom > 0) c.Margin = WithBottom(m, 0);
                TrimBottom(sp.Children.Cast<UIElement>().LastOrDefault(x => x.Visibility != Visibility.Collapsed));
                break;
            case StackPanel sp:
                if (m.Bottom > 0) c.Margin = WithBottom(m, 0);
                foreach (UIElement x in sp.Children) TrimBottom(x);
                break;
            case WrapPanel wp:
                // Each wrapped element keeps its bottom margin (spacing between lines); the panel hides the last one.
                c.Margin = WithBottom(m, -wp.Children.OfType<FrameworkElement>().Where(x => x.Visibility != Visibility.Collapsed)
                    .Select(x => x.Margin.Bottom).DefaultIfEmpty(0).Max());
                break;
            case Grid g:
                if (m.Bottom > 0) c.Margin = WithBottom(m, 0);
                var last = g.RowDefinitions.Count - 1;
                foreach (UIElement x in g.Children)
                    if (last <= 0 || Grid.GetRow(x) + Grid.GetRowSpan(x) - 1 >= last) TrimBottom(x);
                break;
            case ContentControl { Content: UIElement inner }:
                if (m.Bottom > 0) c.Margin = WithBottom(m, 0);
                TrimBottom(inner);
                break;
            case Border { BorderThickness.Bottom: 0, Child: { } inner }:
                if (m.Bottom > 0) c.Margin = WithBottom(m, 0);
                TrimBottom(inner);
                break;
            default:
                if (m.Bottom > 0) c.Margin = WithBottom(m, 0);
                break;
        }
    }

    private static Thickness WithBottom(Thickness t, double bottom) => new(t.Left, t.Top, t.Right, bottom);

    /// <summary>One Windows-Settings-style row as its own card: icon, title, description, control on the right.</summary>
    public static Border SettingsCard(string icon, string title, string? description, UIElement? control)
    {
        var g = new Grid { MinHeight = 40 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ic = Icon(icon, 20);
        ic.Margin = new Thickness(2, 0, 18, 0);
        g.Children.Add(ic);
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        text.Children.Add(Text(title));
        if (description is not null) text.Children.Add(Text(description, 12, sub: true));
        Grid.SetColumn(text, 1);
        g.Children.Add(text);
        if (control is not null)
        {
            if (control is FrameworkElement fe) fe.VerticalAlignment = VerticalAlignment.Center;
            if (control is CheckBox cb) cb.Margin = new Thickness(0);
            Grid.SetColumn(control, 2);
            g.Children.Add(control);
        }
        return CardBorder(g, new Thickness(0, 0, 0, 4), new Thickness(16, 12, 16, 12));
    }

    public static StackPanel Stack(params UIElement[] children)
    {
        var s = new StackPanel();
        foreach (var c in children) s.Children.Add(c);
        return s;
    }

    public static WrapPanel Wrap(params UIElement[] children)
    {
        var w = new WrapPanel();
        foreach (var c in children) w.Children.Add(c);
        return w;
    }

    /// <summary>Label left, control right, optional description below the label. The label is also the control's accessible name.</summary>
    public static Grid Row(string label, UIElement control, string? description = null, double bottom = 14)
    {
        if (string.IsNullOrEmpty(AutomationProperties.GetName(control))) AutomationProperties.SetName(control, label);
        var g = new Grid { Margin = new Thickness(0, 0, 0, bottom) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        left.Children.Add(Text(label));
        if (description is not null) left.Children.Add(Text(description, 12, sub: true));
        g.Children.Add(left);
        Grid.SetColumn(control, 1);
        if (control is FrameworkElement fe) fe.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(control);
        return g;
    }

    /// <summary>A bare Windows 11 toggle switch with "On"/"Off" text.</summary>
    public static CheckBox Toggle(bool value, Action<bool> changed)
    {
        var cb = new CheckBox { IsChecked = value, Style = (Style)Application.Current.FindResource("ToggleSwitch") };
        void Label() => cb.Tag = cb.IsChecked == true ? Loc.T("Ein", "On", "开") : Loc.T("Aus", "Off", "关");
        Label();
        cb.Checked += (_, _) => { Label(); changed(true); };
        cb.Unchecked += (_, _) => { Label(); changed(false); };
        return cb;
    }

    /// <summary>Toggle switch with title and description (used inside cards).</summary>
    public static Grid Switch(string label, bool value, Action<bool> changed, string? description = null) =>
        Row(label, Toggle(value, changed), description);

    /// <summary>Slider with a label and live value text.</summary>
    public static FrameworkElement SliderRow(string label, double min, double max, double value, Action<double> changed,
        Func<double, string>? format = null, double step = 1, Brush? track = null, double bottom = 12)
    {
        format ??= v => v.ToString("0");
        var valueText = Text(format(value), 13, sub: true);
        valueText.HorizontalAlignment = HorizontalAlignment.Right;
        var header = new Grid();
        header.Children.Add(Text(label));
        header.Children.Add(valueText);
        var slider = new Slider
        {
            Minimum = min, Maximum = max, Value = value, SmallChange = step, LargeChange = step * 5,
            IsSnapToTickEnabled = step >= 1, TickFrequency = step, Margin = new Thickness(0, 4, 0, 0), IsMoveToPointEnabled = true,
        };
        if (track is not null)
        {
            slider.Style = (Style)Application.Current.FindResource("GradientSlider");
            slider.Background = track;
        }
        AutomationProperties.SetName(slider, label);
        slider.ValueChanged += (_, e) =>
        {
            valueText.Text = format(e.NewValue);
            changed(e.NewValue);
        };
        var s = new StackPanel { Margin = new Thickness(0, 0, 0, bottom) };
        s.Children.Add(header);
        s.Children.Add(slider);
        s.Tag = slider;
        return s;
    }

    public static ComboBox Combo<T>(IEnumerable<(T Value, string Label)> items, T selected, Action<T> changed, double width = 200)
    {
        var cb = new ComboBox { Width = width, MinHeight = 32 };
        foreach (var (v, l) in items)
        {
            var item = new ComboBoxItem { Content = l, Tag = v };
            cb.Items.Add(item);
            if (EqualityComparer<T>.Default.Equals(v, selected)) cb.SelectedItem = item;
        }
        cb.SelectionChanged += (_, _) =>
        {
            if (cb.SelectedItem is ComboBoxItem { Tag: T v }) changed(v);
        };
        return cb;
    }

    /// <summary>
    /// Button with optional icon. With empty <paramref name="text"/> it is an icon-only button (min. 40 px wide);
    /// then <paramref name="tip"/> (or a tooltip set later) is used as tooltip and accessible name.
    /// </summary>
    public static Button Button(string text, Action click, bool accent = false, string? icon = null, string? tip = null)
    {
        object content = text;
        if (icon is not null && text.Length == 0)
        {
            content = Icon(icon, 14, accent ? "TextOnAccentFillColorPrimaryBrush" : TextPrimary);
        }
        else if (icon is not null)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            var ic = Icon(icon, 14, accent ? "TextOnAccentFillColorPrimaryBrush" : TextPrimary);
            ic.Margin = new Thickness(0, 0, 8, 0);
            sp.Children.Add(ic);
            sp.Children.Add(new TextBlock { Text = text });
            content = sp;
        }
        var b = new Button { Content = content, Margin = new Thickness(0, 0, 8, 8), MinWidth = text.Length == 0 ? 40 : 32, MinHeight = 32 };
        if (accent) b.Style = (Style)Application.Current.FindResource("AccentButtonStyle");
        if (tip is not null) b.ToolTip = tip;
        AutomationProperties.SetName(b, tip ?? text);
        if (text.Length == 0 && tip is null)
        {
            // Pages often set the tooltip after creating the button: use it as the name once shown.
            void Name(object s, RoutedEventArgs e)
            {
                b.Loaded -= Name;
                if (string.IsNullOrEmpty(AutomationProperties.GetName(b)) && b.ToolTip is string t)
                    AutomationProperties.SetName(b, t.Split('\n')[0]);
            }
            b.Loaded += Name;
        }
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>Icon-only button; <paramref name="tip"/> is the tooltip and the accessible name.</summary>
    public static Button IconButton(string icon, string tip, Action click, bool accent = false) =>
        Button("", click, accent, icon, tip);

    /// <summary>
    /// Grid of equal-width cells (e.g. <see cref="Tile"/>s) whose column count follows the window width:
    /// <c>cols = max(1, floor((width + gap) / (minWidth + gap)))</c>. Children stretch; their own width and
    /// margin are ignored. Has a bottom margin of <paramref name="gap"/> (removed as last element of a card).
    /// Add more children later through <c>Children.Add</c>.
    /// </summary>
    public static Controls.TileGrid TileGrid(double minWidth = 150, double gap = 8, params UIElement[] children)
    {
        var g = new Controls.TileGrid { MinItemWidth = minWidth, Gap = gap, Margin = new Thickness(0, 0, 0, gap) };
        foreach (var c in children) g.Children.Add(c);
        return g;
    }

    /// <summary>
    /// Readable text color on a colored background: black (90 % opacity) if the relative luminance
    /// (WCAG) is above 0.179, otherwise white.
    /// </summary>
    public static Brush ContrastText(RgbColor c)
    {
        static double Lin(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        var l = 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
        return l > 0.179 ? new SolidColorBrush(Color.FromArgb(230, 0, 0, 0)) : Brushes.White;
    }

    /// <summary>
    /// Makes a clickable element (e.g. a Border used as a tile or swatch) usable with the keyboard:
    /// focusable, Enter/Space run <paramref name="click"/>, and <paramref name="name"/> is its accessible name.
    /// Mouse clicks are not wired here.
    /// </summary>
    public static T Clickable<T>(T element, string name, Action click) where T : FrameworkElement
    {
        element.Focusable = true;
        KeyboardNavigation.SetIsTabStop(element, true);
        AutomationProperties.SetName(element, name);
        element.KeyDown += (_, e) =>
        {
            if (e.Key is not (System.Windows.Input.Key.Enter or System.Windows.Input.Key.Space)) return;
            e.Handled = true;
            click();
        };
        return element;
    }

    /// <summary>
    /// Shows an undo strip (message + "Undo" button) in <paramref name="host"/> at <paramref name="index"/>
    /// (-1 = at the end, 0 = at the top). It removes itself after <paramref name="seconds"/>; clicking
    /// "Undo" removes it and calls <paramref name="undo"/>. A previous undo strip in the same host is replaced.
    /// Use after destructive actions (delete scene, rule, mapping …) instead of a confirmation dialog.
    /// </summary>
    /// <returns>The strip, e.g. to remove it early.</returns>
    public static Border ShowUndo(Panel host, string message, Action undo, int index = -1, double seconds = 8)
    {
        foreach (var old in host.Children.OfType<Border>().Where(x => x.Tag as string == UndoTag).ToList()) host.Children.Remove(old);
        var g = new DockPanel();
        var ic = Icon(Icons.Info, 16, Accent);
        ic.Margin = new Thickness(0, 0, 12, 0);
        DockPanel.SetDock(ic, Dock.Left);
        Border? bar = null;
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        var btn = Button(Loc.T("Rückgängig", "Undo", "撤销"), () =>
        {
            timer.Stop();
            host.Children.Remove(bar!);
            undo();
        }, icon: Icons.History);
        btn.Margin = new Thickness(12, 0, 0, 0);
        DockPanel.SetDock(btn, Dock.Right);
        var text = Text(message, 12.5);
        text.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(ic);
        g.Children.Add(btn);
        g.Children.Add(text);
        bar = new Border
        {
            CornerRadius = new CornerRadius(4), Padding = new Thickness(14, 6, 8, 6), Margin = new Thickness(0, 4, 0, 8),
            Child = g, BorderThickness = new Thickness(1), Tag = UndoTag,
        };
        bar.SetResourceReference(Border.BackgroundProperty, "SystemFillColorAttentionBackgroundBrush");
        bar.SetResourceReference(Border.BorderBrushProperty, CardStroke);
        AutomationProperties.SetLiveSetting(bar, AutomationLiveSetting.Polite);
        timer.Tick += (_, _) => { timer.Stop(); host.Children.Remove(bar); };
        if (index < 0 || index > host.Children.Count) host.Children.Add(bar);
        else host.Children.Insert(index, bar);
        timer.Start();
        return bar;
    }

    private const string UndoTag = "ui-undo";

    /// <summary>
    /// Implicit styles that keep the Fluent look but give buttons, text boxes and combo boxes in one row
    /// the same height (32 px, like WinUI). Called once at startup, after the Fluent theme is loaded.
    /// </summary>
    public static void InstallControlStyles(Application app)
    {
        foreach (var type in new[] { typeof(Button), typeof(TextBox), typeof(ComboBox) })
        {
            var style = new Style(type, app.TryFindResource(type) as Style);
            style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 32.0));
            app.Resources[type] = style;
        }
    }

    public static RadioButton Tile(string icon, string title, string? subtitle, bool isChecked, string group, Action select, double width = 150)
    {
        var s = new StackPanel();
        var ic = Icon(icon, 20);
        ic.HorizontalAlignment = HorizontalAlignment.Left;
        ic.Margin = new Thickness(0, 2, 0, 8);
        s.Children.Add(ic);
        s.Children.Add(Text(title, 14));
        if (subtitle is not null) s.Children.Add(Text(subtitle, 12, sub: true));
        var r = new RadioButton
        {
            Style = (Style)Application.Current.FindResource("TileRadio"),
            Content = s,
            GroupName = group,
            IsChecked = isChecked,
            Width = width,
            // Same height for every tile of a row (with or without a two-line description).
            MinHeight = subtitle is null ? 72 : 96,
            VerticalContentAlignment = VerticalAlignment.Top,
        };
        AutomationProperties.SetName(r, subtitle is null ? title : $"{title}, {subtitle}");
        r.Checked += (_, _) => select();
        return r;
    }

    public static Border Swatch(RgbColor c, double size, Action? click = null, string? tooltip = null)
    {
        var b = new Border
        {
            Width = size, Height = size, CornerRadius = new CornerRadius(size / 2),
            Background = c.ToBrush(), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 8, 8),
            Cursor = System.Windows.Input.Cursors.Hand, ToolTip = tooltip ?? c.ToHex(),
        };
        b.SetResourceReference(Border.BorderBrushProperty, "ControlStrongStrokeColorDefaultBrush");
        if (click is not null)
        {
            b.MouseLeftButtonUp += (_, _) => click();
            Clickable(b, (tooltip ?? c.ToHex()).Split(" · ")[0], click);
        }
        return b;
    }

    public static LinearGradientBrush HueBrush()
    {
        var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        for (var i = 0; i <= 6; i++) b.GradientStops.Add(new GradientStop(RgbColor.FromHsv(i * 60, 1, 1).ToWpf(), i / 6.0));
        return b;
    }

    public static LinearGradientBrush Gradient(Color a, Color b) => new(a, b, new Point(0, 0), new Point(1, 0));

    /// <summary>InfoBar like in WinUI (informational / warning).</summary>
    public static Border InfoBar(string text, bool warning = false)
    {
        var g = new DockPanel();
        var ic = Icon(warning ? Icons.Warning : Icons.Info, 16, warning ? "SystemFillColorCautionBrush" : Accent);
        ic.Margin = new Thickness(0, 1, 12, 0);
        ic.VerticalAlignment = VerticalAlignment.Top;
        DockPanel.SetDock(ic, Dock.Left);
        g.Children.Add(ic);
        g.Children.Add(Text(text, 12.5));
        var b = new Border { CornerRadius = new CornerRadius(4), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 4, 0, 8), Child = g, BorderThickness = new Thickness(1) };
        b.SetResourceReference(Border.BackgroundProperty, warning ? "SystemFillColorCautionBackgroundBrush" : "SystemFillColorAttentionBackgroundBrush");
        b.SetResourceReference(Border.BorderBrushProperty, CardStroke);
        return b;
    }
}
