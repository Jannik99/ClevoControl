using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ClevoControl.App.Controls;
using ClevoControl.Core;
using ClevoControl.Core.Lighting;
using ClevoControl.Core.Settings;

namespace ClevoControl.App.Pages;

public sealed class LightingPage(ControlCenter cc) : AppPage(cc)
{
    private KeyboardSettings Kb => Cc.Settings.Keyboard;
    private ContentControl? _options, _color;
    private readonly Dictionary<LightingEffectKind, RadioButton> _tiles = [];
    private Border? _preview;
    private System.Windows.Media.Effects.DropShadowEffect? _glow;
    private DispatcherTimer? _timer;
    private bool _syncingTile;

    public static string EffectName(LightingEffectKind e) => e switch
    {
        LightingEffectKind.Static => Loc.T("Statisch", "Static", "常亮"),
        LightingEffectKind.Breathing => Loc.T("Atmen", "Breathing", "呼吸"),
        LightingEffectKind.Spectrum => Loc.T("Regenbogen", "Rainbow", "彩虹光谱"),
        LightingEffectKind.Gradient => Loc.T("Farbverlauf", "Gradient", "双色渐变"),
        LightingEffectKind.Candle => Loc.T("Kerze", "Candle", "烛光摇曳"),
        LightingEffectKind.Daylight => Loc.T("Tageslicht", "Daylight", "昼夜色温"),
        LightingEffectKind.Ambient => Loc.T("Bildschirmfarbe", "Screen color", "屏幕同步"),
        LightingEffectKind.Music => Loc.T("Musik", "Music", "音乐律动"),
        LightingEffectKind.Temperature => Loc.T("Temperatur", "Temperature", "温度映射"),
        LightingEffectKind.Battery => Loc.T("Akkustand", "Battery level", "电量指示"),
        LightingEffectKind.ScreenRegion => Loc.T("Lebensleiste", "Health bar", "游戏血条"),
        LightingEffectKind.GameCs2 => "Counter-Strike 2",
        LightingEffectKind.Reactive => Loc.T("Tastendruck", "Key press", "按键响应"),
        LightingEffectKind.CpuLoad => Loc.T("CPU-Last", "CPU load", "CPU 占用"),
        LightingEffectKind.OnAir => Loc.T("On Air", "On Air", "麦克风提示"),
        LightingEffectKind.Pomodoro => Loc.T("Pomodoro", "Pomodoro", "番茄钟"),
        LightingEffectKind.Heartbeat => Loc.T("Herzschlag", "Heartbeat", "心跳脉动"),
        LightingEffectKind.Lava => Loc.T("Lavalampe", "Lava lamp", "熔岩流动"),
        LightingEffectKind.Fire => Loc.T("Feuer", "Fire", "烈焰跃动"),
        LightingEffectKind.Police => Loc.T("Polizei", "Police", "红蓝警灯"),
        LightingEffectKind.Hardware => Loc.T("Eingebaute Effekte", "Built-in effects", "硬件内置灯效"),
        LightingEffectKind.Off => Loc.T("Aus", "Off", "关闭"),
        LightingEffectKind.PerKey => Loc.T("Pro Taste", "Per key", "单键自定义"),
        _ => e.ToString(),
    };

    private static (string Icon, string Desc) EffectInfo(LightingEffectKind e) => e switch
    {
        LightingEffectKind.Static => (Icons.Color, Loc.T("Eine feste Farbe", "One fixed color", "单一固定颜色")),
        LightingEffectKind.Breathing => (Icons.Circle, Loc.T("Sanftes Pulsieren", "Smooth pulsing", "柔和明暗呼吸")),
        LightingEffectKind.Spectrum => (Icons.Sparkle, Loc.T("Alle Farben", "All colors", "全光谱循环")),
        LightingEffectKind.Gradient => (Icons.Swap, Loc.T("Zwischen 2 Farben", "Between 2 colors", "两色之间平滑过渡")),
        LightingEffectKind.Candle => (Icons.Lamp, Loc.T("Flackerndes Licht", "Flickering light", "模拟暖光闪烁")),
        LightingEffectKind.Daylight => (Icons.Brightness, Loc.T("Warm am Abend", "Warm in the evening", "随昼夜自动变暖")),
        LightingEffectKind.Ambient => (Icons.Monitor, Loc.T("Folgt dem Bildschirm", "Follows the screen", "跟随屏幕主色调")),
        LightingEffectKind.Music => (Icons.Music, Loc.T("Reagiert auf Sound", "Reacts to sound", "随系统音频律动")),
        LightingEffectKind.Temperature => (Icons.Thermometer, Loc.T("Grün → Rot", "Green → red", "低温绿 → 高温红")),
        LightingEffectKind.Battery => (Icons.Battery, Loc.T("Zeigt Ladestand", "Shows charge", "用颜色显示电量")),
        LightingEffectKind.ScreenRegion => (Icons.Heart, Loc.T("Für jedes Spiel", "For any game", "支持任意游戏")),
        LightingEffectKind.GameCs2 => (Icons.Target, Loc.T("Leben, Flash, Bombe", "Health, flash, bomb", "血量/闪光/C4 联动")),
        LightingEffectKind.Reactive => (Icons.Keyboard, Loc.T("Leuchtet beim Drücken auf", "Lights up on key press", "打字时触发闪光")),
        LightingEffectKind.CpuLoad => (Icons.Diagnostic, Loc.T("Blau → Rot", "Blue → red", "低载蓝 → 满载红")),
        LightingEffectKind.OnAir => (Icons.Broadcast, Loc.T("Rot bei Mikrofon", "Red when mic in use", "麦克风占用时亮红灯")),
        LightingEffectKind.Pomodoro => (Icons.Timer, Loc.T("Fokus-Timer", "Focus timer", "专注计时提醒")),
        LightingEffectKind.Heartbeat => (Icons.Pulse, Loc.T("Doppelter Puls", "Double pulse", "双拍心跳律动")),
        LightingEffectKind.Lava => (Icons.Layers, Loc.T("Langsames Wabern", "Slow drift", "缓慢柔和流转")),
        LightingEffectKind.Fire => (Icons.Fire, Loc.T("Lodernde Flammen", "Blazing flames", "模拟火焰跳动")),
        LightingEffectKind.Police => (Icons.Bell, Loc.T("Rot/Blau-Blitzer", "Red/blue strobe", "红蓝交替爆闪")),
        LightingEffectKind.Hardware => (Icons.Chip, Loc.T("Läuft auch ohne App", "Runs without the app", "退出程序也可运行")),
        LightingEffectKind.Off => (Icons.Power, Loc.T("Beleuchtung aus", "Light off", "关闭键盘背光")),
        LightingEffectKind.PerKey => (Icons.Keyboard, Loc.T("Jede Taste eigene Farbe", "Own color per key", "逐键独立配色")),
        _ => (Icons.Circle, ""),
    };

    public override UIElement Build()
    {
        var root = new StackPanel();
        root.Children.Add(Ui.PageTitle(Loc.T("Beleuchtung", "Lighting", "键盘灯效")));
        root.Children.Add(Ui.PageSubtitle(Loc.T("Farbe, Helligkeit und Effekte deiner Tastaturbeleuchtung.", "Color, brightness and effects of your keyboard light.", "调节键盘背光的颜色、亮度与动态灯效。")
            + (Cc.Hardware.KeyboardType == KeyboardType.SingleZoneRgb ? Loc.T(" Deine Tastatur hat eine Zone – alle Tasten leuchten in derselben Farbe.", " Your keyboard has one zone – all keys share one color.", " 当前键盘为单区背光，所有按键同步显示同一颜色。") : "")
            + (Cc.Hardware.PerKey is not null ? Loc.T(" Deine Tastatur hat RGB pro Taste – unter „Tasten einfärben“ bekommt jede Taste ihre eigene Farbe.", " Your keyboard has per-key RGB – under “Paint keys” every key gets its own color.", " 当前键盘支持单键 RGB，可在下方「逐键涂色」中自定义每个按键的颜色。") : "")));

        // Preview
        _preview = new Border { Height = 70, CornerRadius = new CornerRadius(14), Margin = new Thickness(0, 0, 0, 18) };
        _glow = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 40, ShadowDepth = 0, Opacity = 0.9 };
        _preview.Effect = _glow;
        root.Children.Add(_preview);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
        _timer.Tick += (_, _) =>
        {
            var c = Cc.Lighting.KeyboardIsOn ? Cc.Lighting.CurrentColor : RgbColor.Black;
            _preview.Background = c.ToBrush();
            _glow.Color = c.ToWpf();
        };
        _timer.Start();

        // Effects gallery
        var gallery = new StackPanel();
        void AddGroup(string title, params LightingEffectKind[] kinds)
        {
            var header = Ui.Section(title);
            if (gallery.Children.Count > 0) header.Margin = new Thickness(0, 12, 0, 8);
            gallery.Children.Add(header);
            var wrap = Ui.TileGrid(150, 8);
            foreach (var e in kinds)
            {
                var effect = e;
                var (icon, desc) = EffectInfo(e);
                var tile = Ui.Tile(icon, EffectName(e), desc, Kb.Effect == e, "effect", () =>
                {
                    if (_syncingTile) return; // only the tile's look follows a change applied elsewhere
                    Kb.Effect = effect;
                    Kb.Enabled = true;
                    Cc.ApplyKeyboard();
                    _options!.Content = BuildOptions();
                    _color!.Content = BuildColorCard();
                }, 150);
                _tiles[effect] = tile;
                wrap.Children.Add(tile);
            }
            gallery.Children.Add(wrap);
        }
        // "Per key" only exists when a per-key controller was really detected.
        var basics = new List<LightingEffectKind> { LightingEffectKind.Static };
        if (Cc.Hardware.PerKey is not null) basics.Add(LightingEffectKind.PerKey);
        basics.AddRange([LightingEffectKind.Breathing, LightingEffectKind.Spectrum, LightingEffectKind.Gradient, LightingEffectKind.Hardware]);
        AddGroup(Loc.T("Grundlagen", "Basics", "基础灯效"), [.. basics]);
        AddGroup(Loc.T("Stimmung", "Ambience", "氛围灯效"), LightingEffectKind.Candle, LightingEffectKind.Daylight, LightingEffectKind.Lava, LightingEffectKind.Fire, LightingEffectKind.Heartbeat, LightingEffectKind.Police);
        AddGroup(Loc.T("Reagiert auf …", "Reacts to …", "智能联动"), LightingEffectKind.Ambient, LightingEffectKind.Music, LightingEffectKind.Reactive, LightingEffectKind.Temperature, LightingEffectKind.CpuLoad, LightingEffectKind.Battery, LightingEffectKind.OnAir, LightingEffectKind.Pomodoro);
        AddGroup(Loc.T("Spiele", "Games", "游戏联动"), LightingEffectKind.ScreenRegion, LightingEffectKind.GameCs2);
        root.Children.Add(Ui.Card(gallery, Loc.T("Effekt", "Effect", "灯效模式"), icon: Icons.Sparkle, indent: false));

        // One column in the order of use: effect → its options → color → general.
        _options = new ContentControl { Content = BuildOptions() };
        root.Children.Add(_options);
        _color = new ContentControl { Content = BuildColorCard() };
        root.Children.Add(_color);
        if (Cc.Hardware.PerKey is { } perKey) root.Children.Add(BuildPerKeyCard(perKey));
        root.Children.Add(Ui.Card(Ui.Stack(
            Ui.Switch(Loc.T("Beleuchtung an", "Light on", "开启背光"), Kb.Enabled, on => { Kb.Enabled = on; Cc.ApplyKeyboard(); }),
            Ui.SliderRow(Loc.T("Helligkeit", "Brightness", "背光亮度"), 0, 100, Kb.Brightness, v => { Kb.Brightness = (int)v; Cc.ApplyKeyboard(); }, v => $"{v:0} %"),
            Ui.Row(Loc.T("Aus bei Inaktivität", "Off when idle", "闲置自动熄灯"),
                Ui.Combo(new[] { 0, 1, 2, 5, 10, 15, 30, 60 }.Select(m => (m, m == 0 ? Loc.T("nie", "never", "永不") : Loc.T($"{m} min", $"{m} min", $"{m} 分钟"))), Kb.IdleTimeoutMinutes,
                    m => { Kb.IdleTimeoutMinutes = m; Cc.ApplyKeyboard(); }, 120),
                Loc.T("Geht beim nächsten Tastendruck wieder an", "Turns back on with the next key press", "再次按键时自动重新点亮"), 0)
        ), Loc.T("Allgemein", "General", "基础开关"), icon: Icons.Brightness));

        root.Children.Add(BuildWhiteBalance());
        return root;
    }

    public override void OnLeave() => _timer?.Stop();

    /// <summary>
    /// False for effects whose colors are computed by the engine (see LightingEngine.Render): the color picker has no effect there.
    /// Music (pulse mode), health bar and CS2 (brightness display / waiting) and On Air (idle) still use the color.
    /// </summary>
    public static bool UsesColor(LightingEffectKind e) => e is not (LightingEffectKind.Spectrum or LightingEffectKind.Daylight
        or LightingEffectKind.Ambient or LightingEffectKind.Temperature or LightingEffectKind.Battery or LightingEffectKind.CpuLoad
        or LightingEffectKind.Pomodoro or LightingEffectKind.Lava or LightingEffectKind.Fire or LightingEffectKind.Police);

    /// <summary>Only these effects read <see cref="KeyboardSettings.SecondaryColor"/>.</summary>
    public static bool UsesSecondColor(LightingEffectKind e) => e is LightingEffectKind.Gradient or LightingEffectKind.Reactive;

    private Border BuildColorCard()
    {
        if (!UsesColor(Kb.Effect))
            return Ui.Card(Ui.Text(Loc.T("Dieser Effekt bestimmt die Farben selbst.", "This effect chooses its own colours.", "当前灯效会自动控制颜色，无需手动取色。"), 13, sub: true),
                Loc.T("Farbe", "Color", "颜色"), icon: Icons.Color);

        var picker = new ColorPicker(Kb.Color);
        picker.ColorChanged += c =>
        {
            Kb.Color = c;
            if (Kb.Effect == LightingEffectKind.Off) Kb.Effect = LightingEffectKind.Static;
            Cc.ApplyKeyboard();
        };

        var left = new StackPanel();
        var favorites = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        void FillFavorites(int focus = -1)
        {
            favorites.Children.Clear();
            foreach (var f in Kb.Favorites.ToList())
            {
                var col = f;
                var sw = Ui.Swatch(col, 30, () => { picker.SetColor(col); Kb.Color = col; Cc.ApplyKeyboard(); },
                    col.ToHex() + Loc.T(" · Entf oder Rechtsklick: entfernen", " · Delete or right-click: remove", " · 按 Delete 或右键移除"));
                var item = new MenuItem { Header = Loc.T("Aus Favoriten entfernen", "Remove from favourites", "从收藏中移除"), Icon = Ui.Icon(Icons.Delete, 14) };
                item.Click += (_, _) => RemoveFavorite(col);
                sw.ContextMenu = new ContextMenu { Items = { item } };
                sw.KeyDown += (_, e) =>
                {
                    if (e.Key != System.Windows.Input.Key.Delete) return;
                    e.Handled = true;
                    RemoveFavorite(col);
                };
                favorites.Children.Add(sw);
            }
            var add = Ui.IconButton(Icons.Add, Loc.T("Aktuelle Farbe merken", "Save current color", "收藏当前颜色"), () =>
            {
                if (!Kb.Favorites.Contains(Kb.Color)) Kb.Favorites.Add(Kb.Color);
                Cc.ApplyKeyboard();
                FillFavorites(Kb.Favorites.Count);
            });
            add.Width = add.Height = 30;
            add.MinWidth = add.MinHeight = 0;
            add.Padding = new Thickness(0);
            add.SetValue(Border.CornerRadiusProperty, new CornerRadius(15));
            favorites.Children.Add(add);
            if (focus >= 0 && favorites.Children.Count > 0)
            {
                var target = (FrameworkElement)favorites.Children[Math.Min(focus, favorites.Children.Count - 1)];
                target.Dispatcher.BeginInvoke(() => target.Focus(), DispatcherPriority.Loaded);
            }
        }
        void RemoveFavorite(RgbColor col)
        {
            var index = Kb.Favorites.IndexOf(col);
            if (index < 0) return;
            Kb.Favorites.RemoveAt(index);
            Cc.ApplyKeyboard();
            FillFavorites(index);
            Ui.ShowUndo(left, Loc.T($"{col.ToHex()} aus den Favoriten entfernt.", $"{col.ToHex()} removed from favourites.", $"已将 {col.ToHex()} 从收藏移除。"), () =>
            {
                if (!Kb.Favorites.Contains(col)) Kb.Favorites.Insert(Math.Min(index, Kb.Favorites.Count), col);
                Cc.ApplyKeyboard();
                FillFavorites(index);
            });
        }
        FillFavorites();
        left.Children.Add(picker);
        left.Children.Add(favorites);

        // Primary color left, second color (only for effects that use it) right.
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(left);
        if (UsesSecondColor(Kb.Effect))
        {
            var secondary = new ColorPicker(Kb.SecondaryColor);
            secondary.ColorChanged += c => { Kb.SecondaryColor = c; Cc.ApplyKeyboard(); };
            var expander = new Expander
            {
                Header = Ui.Text(Kb.Effect == LightingEffectKind.Reactive ? Loc.T("Zweite Farbe (Aufleuchten)", "Second color (flash)", "第二颜色（按键触发色）") : Loc.T("Zweite Farbe", "Second color", "第二颜色"), 13, sub: true),
                Content = secondary,
                IsExpanded = true,
                VerticalAlignment = VerticalAlignment.Top,
            };
            Grid.SetColumn(expander, 2);
            grid.Children.Add(expander);
        }
        return Ui.Card(grid, Loc.T("Farbe", "Color", "颜色"), icon: Icons.Color, indent: false);
    }

    /// <summary>Per-key editor: paint keys in the color of the color card. Only built when a per-key controller was detected.</summary>
    private Border BuildPerKeyCard(Core.Hardware.PerKey.IPerKeyKeyboard perKey)
    {
        var s = new StackPanel();
        s.Children.Add(Ui.Text(Loc.T("Klicke auf Tasten oder ziehe darüber, um sie in der gewählten Farbe einzufärben. Rechte Maustaste oder Entf löscht. Nicht eingefärbte Tasten bleiben dunkel.",
            "Click or drag over keys to paint them in the chosen color. Right mouse button or Delete erases. Keys without a color stay dark.",
            "点击或拖动按键即可涂上所选颜色，右键或按 Delete 擦除，未涂色的按键保持熄灭。"), 12.5, sub: true, bottom: 12));
        var keyboard = new PerKeyKeyboard(perKey.HasLed) { Margin = new Thickness(0, 0, 0, 12) };
        keyboard.SetColors(Kb.PerKeyColors);
        s.Children.Add(keyboard);

        void Changed()
        {
            // Always the current settings: a scene may have replaced Settings.Keyboard while the page was open.
            keyboard.SetColors(Kb.PerKeyColors);
            // Painting switches to the "per key" effect – set here directly, a tile that is already checked
            // (but out of date) would not raise Checked.
            var switched = Kb.Effect != LightingEffectKind.PerKey;
            if (switched)
            {
                Kb.Effect = LightingEffectKind.PerKey;
                Kb.Enabled = true;
            }
            Cc.ApplyKeyboard(); // applies and saves
            if (!switched) return;
            if (_tiles.TryGetValue(LightingEffectKind.PerKey, out var tile))
            {
                _syncingTile = true;
                try { tile.IsChecked = true; } finally { _syncingTile = false; }
            }
            _options!.Content = BuildOptions();
            _color!.Content = BuildColorCard();
        }

        keyboard.Painted += (id, erase) =>
        {
            var colors = Kb.PerKeyColors;
            if (erase ? !colors.Remove(id) : colors.TryGetValue(id, out var old) && old == Kb.Color)
            {
                keyboard.SetColors(colors); // nothing changed, but show the current colors
                return;
            }
            if (!erase) colors[id] = Kb.Color;
            Changed();
        };
        s.Children.Add(Ui.Wrap(
            Ui.Button(Loc.T("Alle", "All", "全选填充"), () =>
            {
                foreach (var id in keyboard.PaintableKeys) Kb.PerKeyColors[id] = Kb.Color;
                Changed();
            }, icon: Icons.Brush, tip: Loc.T("Alle Tasten in der gewählten Farbe", "All keys in the chosen color", "将所有按键设为当前颜色")),
            Ui.Button(Loc.T("Zurücksetzen", "Reset", "清空"), () =>
            {
                if (Kb.PerKeyColors.Count == 0) return;
                var before = new Dictionary<int, RgbColor>(Kb.PerKeyColors);
                Kb.PerKeyColors.Clear();
                Changed();
                Ui.ShowUndo(s, Loc.T("Alle Tastenfarben gelöscht.", "All key colors cleared.", "已清空所有按键配色。"), () =>
                {
                    Kb.PerKeyColors = new Dictionary<int, RgbColor>(before);
                    Changed();
                });
            }, icon: Icons.Delete, tip: Loc.T("Alle Tastenfarben löschen", "Clear all key colors", "清除全部按键颜色"))));
        return Ui.Card(s, Loc.T("Tasten einfärben", "Paint keys", "逐键涂色"), perKey.Description, Icons.Keyboard, indent: false);
    }

    private UIElement BuildOptions()
    {
        var s = new StackPanel();
        FrameworkElement Speed() => Ui.SliderRow(Loc.T("Geschwindigkeit", "Speed", "动画速度"), 0.1, 5, Kb.Speed, v => { Kb.Speed = v; Cc.ApplyKeyboard(); }, v => $"{v:0.0}×", 0.1);

        switch (Kb.Effect)
        {
            case LightingEffectKind.Breathing:
            case LightingEffectKind.Spectrum:
            case LightingEffectKind.Gradient:
            case LightingEffectKind.Candle:
            case LightingEffectKind.Heartbeat:
            case LightingEffectKind.Lava:
            case LightingEffectKind.Fire:
            case LightingEffectKind.Police:
            case LightingEffectKind.Reactive:
                s.Children.Add(Speed());
                if (Kb.Effect == LightingEffectKind.Reactive)
                    s.Children.Add(Ui.Text(Loc.T("Grundfarbe = deine Farbe (gedimmt), Aufleuchten = zweite Farbe. Sind beide gleich, wechselt die Farbe bei jedem Tastendruck. Gedrückt halten löst nur einmal aus.",
                        "Base = your color (dimmed), flash = second color. If both are equal, the color changes with every key press. Holding a key only triggers once.",
                        "底色 = 主颜色（较暗），按下闪光 = 第二颜色；若两者相同，每次按键将随机换色。长按仅触发一次。"), 12, sub: true));
                break;

            case LightingEffectKind.Ambient:
            {
                var monitors = ScreenSampler.GetMonitors();
                s.Children.Add(Ui.Row(Loc.T("Bildschirm", "Monitor", "采样显示器"), Ui.Combo(monitors.Select(m => (m.Index, $"{m.Index + 1}: {m.Width}×{m.Height}{(m.Primary ? " ★" : "")}")),
                    Kb.AmbientMonitor, i => { Kb.AmbientMonitor = i; Cc.ApplyKeyboard(); }, 180)));
                s.Children.Add(Ui.SliderRow(Loc.T("Farbverstärkung", "Saturation boost", "色彩饱和度增强"), 0.5, 3, Kb.AmbientSaturationBoost, v => { Kb.AmbientSaturationBoost = v; Cc.ApplyKeyboard(); }, v => $"{v:0.0}×", 0.1));
                s.Children.Add(Ui.SliderRow(Loc.T("Glättung", "Smoothing", "过渡平滑度"), 0, 0.95, Kb.AmbientSmoothing, v => { Kb.AmbientSmoothing = v; Cc.ApplyKeyboard(); }, v => $"{v * 100:0} %", 0.05));
                s.Children.Add(Ui.SliderRow(Loc.T("Bildrate", "Frame rate", "采样帧率"), 5, 60, Kb.AmbientFps, v => { Kb.AmbientFps = (int)v; Cc.ApplyKeyboard(); }));
                s.Children.Add(Ui.Text(Loc.T("Hinweis: Kopiergeschützte Streams (z. B. Netflix in Edge) zeigen der Bildschirmaufnahme oft nur Schwarz.",
                    "Note: copy-protected streams (e.g. Netflix in Edge) often appear black to screen capture.",
                    "提示：受 DRM 版权保护的视频流（例如 Edge 播放 Netflix）在屏幕采集中可能会显示为纯黑。"), 12, sub: true));
                break;
            }

            case LightingEffectKind.Music:
                s.Children.Add(Ui.Row(Loc.T("Modus", "Mode", "律动模式"), Ui.Combo(new[]
                {
                    (MusicColorMode.Spectrum, Loc.T("Bass/Mitten/Höhen = R/G/B", "Bass/mid/treble = R/G/B", "低/中/高频对应 R/G/B")),
                    (MusicColorMode.Pulse, Loc.T("Puls in deiner Farbe", "Pulse in your color", "按主颜色随音量脉动")),
                    (MusicColorMode.HueBeat, Loc.T("Farbwechsel im Takt", "Hue follows the beat", "随节拍切换色相")),
                }, Kb.MusicMode, m => { Kb.MusicMode = m; Cc.ApplyKeyboard(); }, 230)));
                s.Children.Add(Ui.SliderRow(Loc.T("Empfindlichkeit", "Sensitivity", "音频灵敏度"), 0.3, 3, Kb.MusicSensitivity, v => { Kb.MusicSensitivity = v; Cc.ApplyKeyboard(); }, v => $"{v:0.0}×", 0.1));
                s.Children.Add(Speed());
                break;

            case LightingEffectKind.Temperature:
                s.Children.Add(Ui.SliderRow(Loc.T("Grün bis", "Green up to", "绿色低温上限"), 30, 80, Kb.TemperatureCool, v => { Kb.TemperatureCool = (int)v; Cc.ApplyKeyboard(); }, v => $"{v:0} °C"));
                s.Children.Add(Ui.SliderRow(Loc.T("Rot ab", "Red from", "红色高温起点"), 60, 100, Kb.TemperatureHot, v => { Kb.TemperatureHot = (int)v; Cc.ApplyKeyboard(); }, v => $"{v:0} °C"));
                break;

            case LightingEffectKind.Daylight:
                s.Children.Add(Ui.SliderRow(Loc.T("Farbtemperatur Tag", "Day color temperature", "白天色温"), 3000, 9000, Kb.DaylightDayKelvin, v => { Kb.DaylightDayKelvin = (int)v; Cc.ApplyKeyboard(); }, v => $"{v:0} K", 100));
                s.Children.Add(Ui.SliderRow(Loc.T("Farbtemperatur Nacht", "Night color temperature", "夜间色温"), 1200, 4000, Kb.DaylightNightKelvin, v => { Kb.DaylightNightKelvin = (int)v; Cc.ApplyKeyboard(); }, v => $"{v:0} K", 100));
                s.Children.Add(Ui.SliderRow(Loc.T("Helligkeit nachts", "Brightness at night", "夜间亮度"), 5, 100, Kb.DaylightNightBrightness, v => { Kb.DaylightNightBrightness = (int)v; Cc.ApplyKeyboard(); }, v => $"{v:0} %"));
                break;

            case LightingEffectKind.Pomodoro:
                s.Children.Add(Ui.SliderRow(Loc.T("Arbeitszeit", "Focus time", "专注时长"), 5, 90, Kb.PomodoroWorkMinutes, v => { Kb.PomodoroWorkMinutes = (int)v; Cc.ApplyKeyboard(); }, v => Loc.T($"{v:0} min", $"{v:0} min", $"{v:0} 分钟")));
                s.Children.Add(Ui.SliderRow(Loc.T("Pause", "Break", "休息时长"), 1, 30, Kb.PomodoroBreakMinutes, v => { Kb.PomodoroBreakMinutes = (int)v; Cc.ApplyKeyboard(); }, v => Loc.T($"{v:0} min", $"{v:0} min", $"{v:0} 分钟")));
                s.Children.Add(Ui.Text(Loc.T("Grün → Rot während der Arbeitszeit, Blinken kurz vor Schluss, blaues Atmen in der Pause. Startet beim Auswählen.",
                    "Green → red while focusing, blinks shortly before the end, blue breathing during the break. Starts when selected.",
                    "专注阶段由绿渐红、结束前闪烁提醒，休息阶段呈蓝色呼吸灯效；选中此灯效即开始计时。"), 12, sub: true));
                break;

            case LightingEffectKind.OnAir:
                s.Children.Add(Ui.Text(Loc.T("Sobald eine App (Teams, Discord, OBS …) das Mikrofon benutzt, pulsiert die Tastatur rot. Sonst leuchtet sie in deiner Farbe.",
                    "As soon as an app (Teams, Discord, OBS …) uses the microphone, the keyboard pulses red. Otherwise it shows your color.",
                    "只要有程序（Teams、Discord、OBS、语音软件等）占用麦克风，键盘即呈红色呼吸提示；空闲时显示主颜色。"), 12.5, sub: true));
                break;

            case LightingEffectKind.ScreenRegion:
            case LightingEffectKind.GameCs2:
                s.Children.Add(Ui.Text(Loc.T("Die Einstellungen dazu findest du unter „Spiele & Integrationen“.", "Settings are under “Games & integrations”.", "相关参数请在「游戏与联动」页面中配置。"), 12.5, sub: true, bottom: 10));
                s.Children.Add(Ui.Button(Loc.T("Zu Spiele & Integrationen", "Open Games & integrations", "前往「游戏与联动」"), () => ((MainWindow)Application.Current.MainWindow!).Navigate("games")));
                break;

            case LightingEffectKind.Hardware:
                s.Children.Add(Ui.Row(Loc.T("Effekt", "Effect", "硬件灯效"), Ui.Combo(Enum.GetValues<HardwareEffect>().Select(h => (h, HardwareEffectName(h))), Kb.HardwareEffect,
                    h => { Kb.HardwareEffect = h; Cc.ApplyKeyboard(); }, 180)));
                s.Children.Add(Ui.Text(Loc.T("Diese Effekte berechnet die Tastatur selbst – keine CPU-Last, sie laufen auch ohne die App. Tempo und Farben legt die Firmware fest.",
                    "The keyboard computes these effects itself – no CPU load, they even run without the app. Speed and colors are set by the firmware.",
                    "此类灯效由键盘固件独立运算，零 CPU 占用且退出程序后依然运行，速度与配色由固件决定。"), 12, sub: true));
                break;

            default:
                return new ContentControl();
        }
        return Ui.Card(s, Loc.T("Effekt-Optionen", "Effect options", "灯效参数"), icon: Icons.Tune);
    }

    public static string HardwareEffectName(HardwareEffect h) => h switch
    {
        HardwareEffect.Breathe => Loc.T("Atmen", "Breathe", "呼吸"),
        HardwareEffect.Cycle => Loc.T("Farbwechsel", "Cycle", "色彩循环"),
        HardwareEffect.Wave => Loc.T("Welle", "Wave", "波浪"),
        HardwareEffect.Dance => Loc.T("Tanz", "Dance", "律动"),
        HardwareEffect.Flash => Loc.T("Blitz", "Flash", "闪烁"),
        HardwareEffect.RandomColor => Loc.T("Zufallsfarben", "Random colors", "随机换色"),
        HardwareEffect.Tempo => Loc.T("Tempo", "Tempo", "节拍"),
        _ => h.ToString(),
    };

    private Border BuildWhiteBalance()
    {
        var s = new StackPanel();
        s.Children.Add(Ui.SliderRow(Loc.T("Rot", "Red", "红 (R)"), 0.3, 1, Kb.GainRed, v => { Kb.GainRed = v; Cc.ApplyKeyboard(); }, v => $"{v * 100:0} %", 0.01, Ui.Gradient(Colors.Black, Colors.Red)));
        s.Children.Add(Ui.SliderRow(Loc.T("Grün", "Green", "绿 (G)"), 0.3, 1, Kb.GainGreen, v => { Kb.GainGreen = v; Cc.ApplyKeyboard(); }, v => $"{v * 100:0} %", 0.01, Ui.Gradient(Colors.Black, Colors.Lime)));
        s.Children.Add(Ui.SliderRow(Loc.T("Blau", "Blue", "蓝 (B)"), 0.3, 1, Kb.GainBlue, v => { Kb.GainBlue = v; Cc.ApplyKeyboard(); }, v => $"{v * 100:0} %", 0.01, Ui.Gradient(Colors.Black, Color.FromRgb(40, 120, 255))));
        s.Children.Add(Ui.Wrap(
            Ui.Button(Loc.T("Weiß testen", "Test white", "测试纯白"), () => Cc.Lighting.Override(RgbColor.White, TimeSpan.FromSeconds(8))),
            Ui.Button(Loc.T("Empfohlen", "Recommended", "推荐校准值"), () => { Kb.GainRed = 0.71; Kb.GainGreen = 1; Kb.GainBlue = 0.78; Cc.ApplyKeyboard(); ((MainWindow)Application.Current.MainWindow!).Navigate("lighting"); }),
            Ui.Button(Loc.T("Ohne Korrektur", "No correction", "恢复无校准"), () => { Kb.GainRed = 1; Kb.GainGreen = 1; Kb.GainBlue = 1; Cc.ApplyKeyboard(); ((MainWindow)Application.Current.MainWindow!).Navigate("lighting"); })));
        var wbExpander = new Expander { Header = Ui.Text(Loc.T("Erweitert: Weißabgleich", "Advanced: white balance", "高级：白平衡校准"), 14, true), Content = s, IsExpanded = false };
        s.Children.Insert(0, Ui.Text(Loc.T("Die LEDs sind ab Werk rot- und blaustichig. Stell die Regler so ein, dass „Weiß testen“ wirklich weiß aussieht – dann stimmen alle Farben.",
            "The LEDs are red/blue-heavy from the factory. Adjust until “Test white” looks truly white – then all colors are accurate.",
            "笔记本键盘 LED 出厂常偏红或偏蓝，调节三通道增益直到「测试纯白」呈现纯净白色即可让所有颜色更准确。"), 12.5, sub: true, bottom: 12));
        return Ui.Card(wbExpander);
    }
}
