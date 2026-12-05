using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ClevoControl.App.Controls;
using ClevoControl.Core;
using ClevoControl.Core.Games;
using ClevoControl.Core.Lighting;
using ClevoControl.Core.Settings;

namespace ClevoControl.App.Pages;

public sealed class GamesPage(ControlCenter cc) : AppPage(cc)
{
    private DispatcherTimer? _timer;
    private readonly List<Action> _updaters = [];
    private KeyboardSettings Kb => Cc.Settings.Keyboard;
    private GameSettings G => Cc.Settings.Games;

    public override UIElement Build()
    {
        var root = new StackPanel();
        root.Children.Add(Ui.PageTitle(Loc.T("Spiele & Integrationen", "Games & integrations", "游戏与联动")));
        root.Children.Add(Ui.PageSubtitle(Loc.T("Die Tastatur zeigt Leben, Mana & Co. – oder andere Programme steuern sie.", "The keyboard shows health, mana & co. – or other programs control it.", "用键盘背光实时显示游戏血量/蓝量，或接入 OpenRGB 与本地接口。")));

        root.Children.Add(RegionCard());
        root.Children.Add(Cs2Card());
        root.Children.Add(HealthDisplayCard());
        root.Children.Add(OpenRgbCard());
        root.Children.Add(ApiCard());

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => { foreach (var u in _updaters) u(); };
        _timer.Start();
        return root;
    }

    public override void OnLeave() => _timer?.Stop();

    /// <summary>Effect that was active before a game effect was switched on ("Stop effect" returns to it). Survives page rebuilds.</summary>
    private static LightingEffectKind? _previousEffect;

    private void Activate(LightingEffectKind effect)
    {
        if (Kb.Effect != effect) _previousEffect = Kb.Effect;
        Kb.Effect = effect;
        Kb.Enabled = true;
        Cc.ApplyKeyboard();
    }

    /// <summary>
    /// True once the user picked an area. The settings start with a placeholder rectangle (bottom left) that is
    /// almost never the real bar, so it counts as "not selected" too.
    /// </summary>
    private static bool AreaChosen(ScreenRegionSettings r)
    {
        var d = new ScreenRegionSettings();
        return r.Width > 0 && r.Height > 0 && !(r.X == d.X && r.Y == d.Y && r.Width == d.Width && r.Height == d.Height);
    }

    /// <summary>
    /// "Activate effect" / "Stop effect" toggle (accent while active). Stopping returns to the previous effect.
    /// <paramref name="ready"/> = false disables activating and shows <paramref name="notReadyTip"/>.
    /// </summary>
    private Button EffectToggle(LightingEffectKind effect, Func<bool>? ready = null, string? notReadyTip = null)
    {
        bool? shownActive = null;
        Button? b = null;
        bool IsActive() => Kb.Enabled && Kb.Effect == effect;
        void Update()
        {
            var active = IsActive();
            var canActivate = ready?.Invoke() ?? true;
            b!.IsEnabled = active || canActivate;
            b.ToolTip = active ? Loc.T("Zurück zu: ", "Back to: ", "恢复为：") + LightingPage.EffectName(Previous())
                : canActivate ? null : notReadyTip;
            if (shownActive == active) return;
            shownActive = active;
            var text = active ? Loc.T("Effekt beenden", "Stop effect", "停止灯效") : Loc.T("Effekt aktivieren", "Activate effect", "启用灯效");
            b.Content = text;
            System.Windows.Automation.AutomationProperties.SetName(b, text);
            if (active) b.Style = (Style)Application.Current.FindResource("AccentButtonStyle");
            else b.ClearValue(FrameworkElement.StyleProperty);
        }
        LightingEffectKind Previous() => _previousEffect is { } p && p != effect ? p : LightingEffectKind.Static;
        b = Ui.Button(Loc.T("Effekt aktivieren", "Activate effect", "启用灯效"), () =>
        {
            if (IsActive())
            {
                Kb.Effect = Previous();
                Cc.ApplyKeyboard();
            }
            else Activate(effect);
            Update();
        });
        ToolTipService.SetShowOnDisabled(b, true);
        Update();
        _updaters.Add(Update);
        return b;
    }

    private Border HealthDisplayCard()
    {
        var combo = Ui.Combo(new[]
        {
            (HealthDisplay.Hue, Loc.T("Farbton (grün → gelb → rot)", "Hue (green → yellow → red)", "色相变化（绿 → 黄 → 红）")),
            (HealthDisplay.Brightness, Loc.T("Helligkeit (deine Farbe, dunkler bei wenig Leben)", "Brightness (your color, darker at low health)", "亮度变化（主颜色随低血量变暗）")),
            (HealthDisplay.Both, Loc.T("Farbton + Helligkeit", "Hue + brightness", "色相 + 亮度同时变化")),
        }, Kb.HealthDisplay, h => { Kb.HealthDisplay = h; Cc.ApplyKeyboard(); }, 330);
        return Ui.Card(Ui.Stack(Ui.Row(Loc.T("Darstellung", "Display", "显示方式"), combo, Loc.T("Gilt für Lebensleiste und CS2. Bei wenig Leben pulsiert die Tastatur zusätzlich.", "Applies to health bar and CS2. At low health the keyboard pulses as well.", "适用于屏幕血条和 CS2 联动，低血量时键盘还会额外闪烁警告。"), 0)),
            Loc.T("Darstellung der Lebensanzeige", "Health display style", "血量灯效样式"), icon: Icons.Heart);
    }

    private Border RegionCard()
    {
        var r = Kb.Region;
        var s = new StackPanel();
        var status = Ui.Text("", 12.5, sub: true, bottom: 10);
        var fillBar = new ProgressBar { Height = 8, Maximum = 1, Margin = new Thickness(0, 0, 0, 14), Background = new SolidColorBrush(Color.FromRgb(50, 56, 71)), BorderThickness = new Thickness(0) };
        var barColor = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(6), Background = r.BarColor.ToBrush(), Margin = new Thickness(8, 0, 0, 0) };
        var notLearned = Ui.Text(Loc.T("Noch nicht gelernt", "Not learned yet", "尚未采集"), 12.5, true, sub: true);
        notLearned.Margin = new Thickness(8, 0, 0, 0);
        notLearned.VerticalAlignment = VerticalAlignment.Center;
        void UpdateBarColor()
        {
            var learned = AreaChosen(r);
            barColor.Visibility = learned ? Visibility.Visible : Visibility.Collapsed;
            notLearned.Visibility = learned ? Visibility.Collapsed : Visibility.Visible;
            barColor.Background = r.BarColor.ToBrush();
        }
        UpdateBarColor();
        _updaters.Add(() =>
        {
            var active = Kb.Effect == LightingEffectKind.ScreenRegion;
            var fill = Cc.Lighting.LastRegionFill;
            status.Text = !active
                ? Loc.T("Nicht aktiv.", "Not active.", "未启用。")
                : r.Mode == RegionMode.AreaColor ? Loc.T("Aktiv – Tastatur übernimmt die Farbe des Bereichs.", "Active – keyboard takes the color of the area.", "已启用 — 键盘实时同步所选区域颜色。")
                : fill is { } f ? Loc.T($"Aktiv – erkannter Füllstand: {f * 100:0} %", $"Active – detected fill: {f * 100:0} %", $"已启用 — 当前识别进度：{f * 100:0}%") : Loc.T("Aktiv – warte auf Bild …", "Active – waiting for image …", "已启用 — 等待画面采集 …");
            fillBar.Value = active ? fill ?? 0 : 0;
            fillBar.Foreground = Cc.Lighting.CurrentColor.ToBrush();
        });

        s.Children.Add(Ui.Text(Loc.T("1. Spiel starten (Fenster- oder randloser Vollbildmodus funktioniert am zuverlässigsten).\n2. „Bereich auswählen“ und einen Rahmen eng um die volle Lebens- oder Manaleiste ziehen.\n3. Fertig – die Farbe der vollen Leiste wird automatisch gelernt.",
            "1. Start the game (windowed or borderless fullscreen works best).\n2. Click “Select area” and drag a tight box around the full health or mana bar.\n3. Done – the color of the full bar is learned automatically.",
            "1. 启动游戏（窗口化或无边框全屏最稳定）。\n2. 点击「选择区域」并紧贴满血/满蓝条拖选一个矩形框。\n3. 完成 — 程序将自动采样满格状态的颜色。"), 12.5, sub: true, bottom: 12));

        var monitors = ScreenSampler.GetMonitors();
        s.Children.Add(Ui.Row(Loc.T("Bildschirm", "Monitor", "显示器"), Ui.Combo(monitors.Select(m => (m.Index, $"{m.Index + 1}: {m.Width}×{m.Height}{(m.Primary ? " ★" : "")}")), r.Monitor,
            i => { r.Monitor = i; Cc.ApplyKeyboard(); }, 180)));

        var select = Ui.Button(Loc.T("Bereich auswählen …", "Select area …", "选择区域 …"), () =>
        {
            var mons = ScreenSampler.GetMonitors();
            var mon = mons.ElementAtOrDefault(r.Monitor) ?? mons.FirstOrDefault(m => m.Primary) ?? mons.First();
            var main = Application.Current.MainWindow!;
            main.Hide();
            Thread.Sleep(250);
            var w = new RegionSelectWindow(mon);
            w.ShowDialog();
            if (w.Result is { } rect)
            {
                r.X = rect.X; r.Y = rect.Y; r.Width = rect.Width; r.Height = rect.Height;
                using var sampler = new RegionSampler();
                if (sampler.DominantColor(mon, r) is { } c) r.BarColor = c;
                UpdateBarColor();
                Activate(LightingEffectKind.ScreenRegion);
            }
            main.Show();
            main.Activate();
        }, accent: true);
        var learn = Ui.Button(Loc.T("Leistenfarbe neu lernen", "Re-learn bar color", "重新采样血条颜色"), () =>
        {
            var mons = ScreenSampler.GetMonitors();
            var mon = mons.ElementAtOrDefault(r.Monitor) ?? mons.First();
            using var sampler = new RegionSampler();
            if (sampler.DominantColor(mon, r) is { } c) { r.BarColor = c; UpdateBarColor(); Cc.ApplyKeyboard(); }
        });
        var needArea = Loc.T("Erst einen Bereich auswählen", "Select an area first", "请先选择屏幕区域");
        ToolTipService.SetShowOnDisabled(learn, true);
        void UpdateLearn()
        {
            learn.IsEnabled = AreaChosen(r);
            learn.ToolTip = learn.IsEnabled ? null : needArea;
        }
        UpdateLearn();
        _updaters.Add(UpdateLearn);
        _updaters.Add(UpdateBarColor);
        var activate = EffectToggle(LightingEffectKind.ScreenRegion, () => AreaChosen(r), needArea);
        var buttons = Ui.Wrap(select, learn, activate);
        s.Children.Add(buttons);

        var colorRow = new StackPanel { Orientation = Orientation.Horizontal };
        var colorLabel = Ui.Text(Loc.T("Gelernte Leistenfarbe", "Learned bar color", "已采集的血条颜色"), 12.5, sub: true);
        colorLabel.VerticalAlignment = VerticalAlignment.Center;
        colorRow.Children.Add(colorLabel);
        colorRow.Children.Add(barColor);
        colorRow.Children.Add(notLearned);
        colorRow.Margin = new Thickness(0, 4, 0, 14);
        s.Children.Add(colorRow);

        s.Children.Add(Ui.Row(Loc.T("Erkennen", "Detect", "识别模式"), Ui.Combo(new[]
        {
            (RegionMode.BarFill, Loc.T("Füllstand einer Leiste", "Fill level of a bar", "识别血条/进度条比例")),
            (RegionMode.AreaColor, Loc.T("Farbe des Bereichs übernehmen", "Copy the area's color", "直接同步区域主色")),
        }, r.Mode, m => { r.Mode = m; Cc.ApplyKeyboard(); }, 240)));
        s.Children.Add(Ui.Switch(Loc.T("Senkrechte Leiste", "Vertical bar", "垂直进度条"), r.VerticalBar, v => { r.VerticalBar = v; Cc.ApplyKeyboard(); }, Loc.T("Füllt sich von unten nach oben", "Fills from bottom to top", "由下向上填充")));
        s.Children.Add(Ui.SliderRow(Loc.T("Farbtoleranz", "Color tolerance", "颜色容差"), 0.05, 0.8, r.Tolerance, v => { r.Tolerance = v; Cc.ApplyKeyboard(); }, v => $"{v * 100:0} %", 0.01));
        s.Children.Add(Ui.SliderRow(Loc.T("Pulsieren unter", "Pulse below", "低血量闪烁阈值"), 0, 60, r.WarnBelowPercent, v => { r.WarnBelowPercent = (int)v; Cc.ApplyKeyboard(); }, v => $"{v:0} %"));

        var fullPick = new ColorPicker(r.FullColor);
        fullPick.ColorChanged += c => { r.FullColor = c; Cc.ApplyKeyboard(); };
        var emptyPick = new ColorPicker(r.EmptyColor);
        emptyPick.ColorChanged += c => { r.EmptyColor = c; Cc.ApplyKeyboard(); };
        s.Children.Add(new Expander
        {
            Header = Ui.Text(Loc.T("Farben für voll/leer anpassen (z. B. Mana: blau → lila)", "Customize full/empty colors (e.g. mana: blue → purple)", "自定义满/空颜色（例如蓝条：蓝 → 紫）"), 13, sub: true),
            Content = Ui.Stack(Ui.Text(Loc.T("Voll", "Full", "满格颜色"), 12.5, true, bottom: 6), fullPick, Ui.Text(Loc.T("Leer", "Empty", "空格颜色"), 12.5, true, bottom: 6), emptyPick),
            Margin = new Thickness(0, 0, 0, 14),
        });
        s.Children.Add(fillBar);
        s.Children.Add(status);
        return Ui.Card(s, Loc.T("Lebensleiste vom Bildschirm (jedes Spiel)", "Health bar from screen (any game)", "屏幕血条识别（通用任意游戏）"), icon: Icons.Heart, subtitle:
            Loc.T("Liest nur Pixel vom Bildschirm – kein Eingriff ins Spiel, kein Anti-Cheat-Risiko.", "Only reads screen pixels – no game modification, no anti-cheat risk.", "仅读取屏幕像素，不注入游戏内存，无反作弊风险。"));
    }

    private Border Cs2Card()
    {
        var s = new StackPanel();
        var status = Ui.Text("", 12.5, sub: true, bottom: 10);
        _updaters.Add(() =>
        {
            var st = Cc.Cs2.Latest;
            status.Text = Kb.Effect != LightingEffectKind.GameCs2
                ? Loc.T("Nicht aktiv.", "Not active.", "未启用。")
                : Cc.Cs2.Error is { } err ? Loc.T("Fehler: ", "Error: ", "错误：") + err
                : st is null || DateTime.UtcNow - st.Received > TimeSpan.FromSeconds(20)
                    ? Loc.T($"Warte auf CS2 (Port {G.Cs2Port}) …", $"Waiting for CS2 (port {G.Cs2Port}) …", $"等待 CS2 连接（端口 {G.Cs2Port}）…")
                    : Loc.T($"Verbunden – Leben {st.Health}, Rüstung {st.Armor}", $"Connected – health {st.Health}, armor {st.Armor}", $"已连接 — 生命 {st.Health}，护甲 {st.Armor}") + (st.Bomb is { } b ? Loc.T($", Bombe: {b}", $", Bomb: {b}", $"，C4：{b}") : "");
        });
        s.Children.Add(Ui.Text(Loc.T("Nutzt Valves offizielle „Game State Integration“: CS2 meldet Leben, Blendung, Feuer und Bombe selbst an die App. Kein Eingriff ins Spiel, VAC-sicher.",
            "Uses Valve's official “Game State Integration”: CS2 reports health, flash, fire and bomb to the app itself. No game modification, VAC-safe.",
            "基于 Valve 官方 Game State Integration 接口：由 CS2 主动上报血量、致盲、燃烧弹与 C4 状态，不修改游戏，VAC 安全。"), 12.5, sub: true, bottom: 12));
        var install = Ui.Button(Loc.T("CS2-Konfiguration installieren", "Install CS2 config", "一键写入 CS2 联动配置"), () =>
        {
            try
            {
                var path = Cs2Integration.InstallConfig(G.Cs2Port);
                MessageBox.Show(path is null
                        ? Loc.T("CS2 wurde in keiner Steam-Bibliothek gefunden.", "CS2 was not found in any Steam library.", "未在任何 Steam 游戏库中找到 CS2。")
                        : Loc.T("Konfiguration geschrieben:\n", "Config written:\n", "已写入配置文件：\n") + path + Loc.T("\n\nStarte CS2 neu, damit sie geladen wird.", "\n\nRestart CS2 so it gets loaded.", "\n\n请重启 CS2 使其生效。"),
                    "ClevoControl");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "ClevoControl"); }
        }, accent: true);
        s.Children.Add(Ui.Wrap(install, EffectToggle(LightingEffectKind.GameCs2)));
        s.Children.Add(Ui.Text(Loc.T("Grün→Rot = Leben · Weiß = geblendet · Orange = brennt · Rotes Blinken = Bombe gelegt",
            "Green→red = health · white = flashed · orange = burning · red blinking = bomb planted",
            "绿→红 = 血量 · 白色 = 被闪白 · 橙色 = 着火 · 红灯闪烁 = C4 已安放"), 12, sub: true, bottom: 8));
        s.Children.Add(status);
        return Ui.Card(s, "Counter-Strike 2", icon: Icons.Target);
    }

    private Border OpenRgbCard()
    {
        var s = new StackPanel();
        var status = Ui.Text("", 12.5, sub: true);
        _updaters.Add(() => status.Text = !G.OpenRgbServerEnabled ? "" :
            Cc.IntegrationError is { } e && e.StartsWith("OpenRGB") ? e :
            Loc.T($"Läuft auf 127.0.0.1:{G.OpenRgbPort} · {Cc.OpenRgbClients} Client(s) verbunden", $"Running on 127.0.0.1:{G.OpenRgbPort} · {Cc.OpenRgbClients} client(s) connected", $"运行中 127.0.0.1:{G.OpenRgbPort} · 已连接 {Cc.OpenRgbClients} 个客户端"));
        s.Children.Add(Ui.Switch(Loc.T("OpenRGB-Server aktivieren", "Enable OpenRGB server", "启用 OpenRGB 服务端"), G.OpenRgbServerEnabled, on => { G.OpenRgbServerEnabled = on; Cc.ApplyKeyboard(); },
            Loc.T("Deine Tastatur erscheint als Gerät in Artemis, Aurora & Co.","Your keyboard shows up as a device in Artemis, Aurora & co.", "允许 Artemis、Aurora 等第三方灯效软件把本机键盘识别为设备。")));
        s.Children.Add(Ui.Row(Loc.T("Port", "Port", "端口"), PortBox(G.OpenRgbPort, p => { G.OpenRgbPort = p; Cc.ApplyKeyboard(); }), Loc.T("Standard 6742. Läuft das echte OpenRGB parallel, einen anderen Port nehmen.", "Default 6742. If the real OpenRGB is running too, pick another port.", "默认 6742；若同时运行官方 OpenRGB 请更换其他端口。")));
        s.Children.Add(Ui.SliderRow(Loc.T("Zurück zu deinem Effekt nach", "Return to your effect after", "无外部信号后恢复自身灯效"), 1, 30, G.ExternalHoldSeconds, v => { G.ExternalHoldSeconds = (int)v; Cc.ApplyKeyboard(); }, v => Loc.T($"{v:0} s", $"{v:0} s", $"{v:0} 秒")));
        s.Children.Add(Ui.Text(Loc.T("So geht's: In Artemis/Aurora ein „OpenRGB“-Gerät hinzufügen (Host 127.0.0.1, obiger Port). Deren Spiel-Plugins (Dota 2, GTA V, Minecraft, LoL, Euro Truck Simulator …) steuern dann deine Tastatur. Sendet niemand mehr, läuft wieder dein eigener Effekt.",
            "How to: add an “OpenRGB” device in Artemis/Aurora (host 127.0.0.1, port above). Their game plugins (Dota 2, GTA V, Minecraft, LoL, Euro Truck Simulator …) then control your keyboard. When nobody sends anymore, your own effect resumes.",
            "用法：在 Artemis/Aurora 中添加 OpenRGB 设备（主机 127.0.0.1，端口同上），即可通过其游戏插件（Dota 2、GTA V、Minecraft、LoL 等）联动键盘，断开后自动恢复原灯效。"), 12, sub: true, bottom: 8));
        s.Children.Add(status);
        return Ui.Card(s, Loc.T("Andere RGB-Programme (OpenRGB-Protokoll)", "Other RGB software (OpenRGB protocol)", "第三方 RGB 软件联动（OpenRGB 协议）"), icon: Icons.Plug);
    }

    private Border ApiCard()
    {
        var s = new StackPanel();
        s.Children.Add(Ui.Switch(Loc.T("Lokale HTTP-Schnittstelle", "Local HTTP API", "本地 HTTP 接口"), G.LocalApiEnabled, on => { G.LocalApiEnabled = on; Cc.ApplyKeyboard(); },
            Loc.T("Nur von diesem PC erreichbar (127.0.0.1). Für eigene Skripte, Stream Deck, Home Assistant, Mods …", "Only reachable from this PC (127.0.0.1). For your own scripts, Stream Deck, Home Assistant, mods …", "仅监听本机回环地址（127.0.0.1），可供脚本、Stream Deck、Home Assistant 等调用。")));
        static string Example(int port) =>
            $"curl -X POST http://127.0.0.1:{port}/color -d \"{{\\\"color\\\":\\\"#ff0000\\\",\\\"seconds\\\":3}}\"\n" +
            $"curl -X POST http://127.0.0.1:{port}/scene -d \"{{\\\"name\\\":\\\"Film\\\"}}\"\n" +
            $"curl -X POST http://127.0.0.1:{port}/effect -d \"{{\\\"effect\\\":\\\"Spectrum\\\"}}\"\n" +
            $"curl http://127.0.0.1:{port}/status";
        var example = new TextBox
        {
            IsReadOnly = true,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Text = Example(G.LocalApiPort),
            Margin = new Thickness(0, 0, 0, 8),
        };
        s.Children.Add(Ui.Row(Loc.T("Port", "Port", "端口"), PortBox(G.LocalApiPort, p => { G.LocalApiPort = p; Cc.ApplyKeyboard(); example.Text = Example(p); })));
        s.Children.Add(example);
        var status = Ui.Text("", 12.5, sub: true);
        _updaters.Add(() => status.Text = !G.LocalApiEnabled ? "" :
            Cc.IntegrationError is { } e && e.StartsWith("API", StringComparison.Ordinal) ? e :
            Loc.T($"Läuft auf 127.0.0.1:{G.LocalApiPort}", $"Running on 127.0.0.1:{G.LocalApiPort}", $"运行中 127.0.0.1:{G.LocalApiPort}"));
        _updaters.Add(() => status.Visibility = status.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible);
        s.Children.Add(status);
        return Ui.Card(s, Loc.T("Eigene Skripte & Mods", "Your own scripts & mods", "自定义脚本与 API"), icon: Icons.Code);
    }

    private static StackPanel PortBox(int value, Action<int> changed)
    {
        var t = new TextBox { Text = value.ToString(), Width = 90, HorizontalAlignment = HorizontalAlignment.Right };
        var err = Ui.Text(Loc.T("Port muss zwischen 1025 und 65535 liegen.", "Port must be between 1025 and 65535.", "端口必须在 1025 到 65535 之间。"), 12);
        err.Foreground = new SolidColorBrush(Color.FromRgb(232, 90, 80));
        err.Visibility = Visibility.Collapsed;
        err.MaxWidth = 220;
        err.HorizontalAlignment = HorizontalAlignment.Right;
        err.Margin = new Thickness(0, 4, 0, 0);
        void Apply()
        {
            if (int.TryParse(t.Text, out var p) && p is > 1024 and < 65536)
            {
                err.Visibility = Visibility.Collapsed;
                t.ToolTip = null;
                if (p == value) return;
                value = p;
                changed(p);
            }
            else
            {
                err.Visibility = Visibility.Visible;
                t.ToolTip = err.Text;
                t.Text = value.ToString();
            }
        }
        t.LostFocus += (_, _) => Apply();
        t.KeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.Enter) return;
            e.Handled = true;
            Apply();
        };
        return Ui.Stack(t, err);
    }
}
