using System.Windows;
using System.Windows.Controls;
using ClevoControl.Core;
using ClevoControl.Core.Services;
using ClevoControl.Core.Settings;

namespace ClevoControl.App.Pages;

public sealed class PowerPage(ControlCenter cc) : AppPage(cc)
{
    private PowerSettings P => Cc.Settings.Power;

    /// <summary>Profiles ordered from least to most power (used for tiles, combos and the quick tile).</summary>
    public static readonly PerformanceProfile[] ProfileOrder =
        [PerformanceProfile.PowerSaving, PerformanceProfile.Quiet, PerformanceProfile.Entertainment, PerformanceProfile.Performance];

    public static string ProfileName(PerformanceProfile p) => p switch
    {
        PerformanceProfile.Quiet => Loc.T("Leise", "Quiet", "静音"),
        PerformanceProfile.PowerSaving => Loc.T("Stromsparen", "Power saving", "省电"),
        PerformanceProfile.Performance => Loc.T("Maximale Leistung", "Max performance", "性能"),
        PerformanceProfile.Entertainment => Loc.T("Ausgewogen", "Balanced", "均衡"),
        _ => p.ToString(),
    };

    public static IEnumerable<(PerformanceProfile, string)> ProfileItems() => ProfileOrder.Select(p => (p, ProfileName(p)));

    // Tiles are updated in place after a change (ApplyPower may switch the profile and the Windows power mode).
    private readonly List<(PerformanceProfile Profile, RadioButton Tile)> _profileTiles = [];
    private readonly List<(WindowsPowerMode Mode, RadioButton Tile)> _modeTiles = [];
    private bool _syncing;
    private Border? _autoInfo;

    public override UIElement Build()
    {
        _profileTiles.Clear();
        _modeTiles.Clear();
        var root = new StackPanel();
        root.Children.Add(Ui.PageTitle(Loc.T("Leistung", "Performance", "性能模式")));
        root.Children.Add(Ui.PageSubtitle(Loc.T("Leistungsprofil, Windows-Energiemodus und CPU-Drosselung.", "Performance profile, Windows power mode and CPU throttling.", "硬件性能档位、Windows 电源模式与处理器降频降温。")));
        root.Children.Add(ProfileCard());
        root.Children.Add(ThrottleCard());
        root.Children.Add(AutoSwitchCard());
        // The AC/battery switch changes the profile in the background: keep the tiles in step.
        Cc.StatusChanged += OnStatusChanged;
        return root;
    }

    public override void OnLeave() => Cc.StatusChanged -= OnStatusChanged;

    private void OnStatusChanged() => System.Windows.Application.Current?.Dispatcher.BeginInvoke(SyncTiles);

    /// <summary>Selects the tiles that match the current profile and Windows power mode, without running their actions.</summary>
    private void SyncTiles()
    {
        _syncing = true;
        try
        {
            foreach (var (p, t) in _profileTiles) t.IsChecked = P.Profile == p;
            if (_modeTiles.Count > 0 && PowerService.GetWindowsPowerMode() is { } mode)
                foreach (var (m, t) in _modeTiles) t.IsChecked = m == mode;
        }
        finally { _syncing = false; }
    }

    private void UpdateAutoInfo()
    {
        if (_autoInfo is null) return;
        _autoInfo.Visibility = P.AutoSwitch ? Visibility.Visible : Visibility.Collapsed;
        _autoInfo.Child = Ui.InfoBar(Loc.T(
            $"Wird beim Ein-/Ausstecken automatisch umgestellt (Netzteil: {ProfileName(P.ProfileOnAc)}, Akku: {ProfileName(P.ProfileOnBattery)})",
            $"Switches automatically when you plug in or unplug (charger: {ProfileName(P.ProfileOnAc)}, battery: {ProfileName(P.ProfileOnBattery)})",
            $"插拔电源时自动切换（插电：{ProfileName(P.ProfileOnAc)}，电池：{ProfileName(P.ProfileOnBattery)}）"));
    }

    private Border ProfileCard()
    {
        _autoInfo = new Border();
        UpdateAutoInfo();

        var profiles = Ui.TileGrid(160, 8);
        foreach (var p in ProfileOrder)
        {
            var prof = p;
            var (icon, desc) = p switch
            {
                PerformanceProfile.PowerSaving => (Icons.BatterySaver, Loc.T("Längste Akkulaufzeit", "Longest battery life", "最长续航时间")),
                PerformanceProfile.Quiet => (Icons.Moon, Loc.T("Leise Lüfter, weniger Leistung", "Quiet fans, less power", "低噪风扇，适度限制功耗")),
                PerformanceProfile.Performance => (Icons.Lightning, Loc.T("Volle Leistung, lautere Lüfter", "Full power, louder fans", "满血性能释放，风扇转速更高")),
                _ => (Icons.Tune, Loc.T("Standard für Alltag und Filme", "Default for everyday use and video", "日常办公与影音默认档位")),
            };
            var tile = Ui.Tile(icon, ProfileName(p), desc, P.Profile == p, "profile", () =>
            {
                if (_syncing) return;
                P.Profile = prof;
                Cc.ApplyPower();
                SyncTiles();
            }, 205);
            _profileTiles.Add((p, tile));
            profiles.Children.Add(tile);
        }

        // Windows power mode lives in the same card: it is either derived from the profile or chosen by hand.
        var current = PowerService.GetWindowsPowerMode();
        var win = Ui.TileGrid(200, 8);
        win.Margin = new Thickness(0, 6, 0, 8);
        foreach (var (mode, title, icon) in new[]
                 {
                     (WindowsPowerMode.BestEfficiency, Loc.T("Beste Energieeffizienz", "Best power efficiency", "最佳能效"), Icons.BatterySaver),
                     // "Balanced" is also a profile name in English: name the Windows mode explicitly.
                     (WindowsPowerMode.Balanced, Loc.T("Ausbalanciert", "Windows: Balanced", "Windows：平衡"), Icons.Tune),
                     (WindowsPowerMode.BestPerformance, Loc.T("Beste Leistung", "Best performance", "最佳性能"), Icons.Lightning),
                 })
        {
            var m = mode;
            var tile = Ui.Tile(icon, title, null, current == mode, "winmode", () => { if (!_syncing) PowerService.SetWindowsPowerMode(m); }, 205);
            _modeTiles.Add((mode, tile));
            win.Children.Add(tile);
        }
        win.IsEnabled = !P.SyncWindowsPowerMode;
        var hint = Ui.Text(Loc.T("Wird vom Leistungsprofil gesteuert. Schalte „Mitschalten“ aus, um selbst zu wählen.",
            "Controlled by the performance profile. Turn off “Switch too” to choose yourself.",
            "当前随硬件性能档位联动；关闭「同步切换」后可手动单独选择。"), 12, sub: true, bottom: 4);
        hint.Visibility = P.SyncWindowsPowerMode ? Visibility.Visible : Visibility.Collapsed;

        var sync = Ui.Switch(Loc.T("Windows-Energiemodus mitschalten", "Switch Windows power mode too", "同步切换 Windows 电源模式"), P.SyncWindowsPowerMode, v =>
        {
            P.SyncWindowsPowerMode = v;
            win.IsEnabled = !v;
            hint.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
            Cc.ApplyPower();
            SyncTiles();
        }, Loc.T("Stromsparen und Leise → Beste Energieeffizienz · Maximale Leistung → Beste Leistung",
                 "Power saving and Quiet → best power efficiency · Max performance → best performance",
                 "省电与静音 → 最佳能效 · 性能 → 最佳性能"));

        var s = Ui.Stack(_autoInfo, profiles, new Border { Height = 8 }, sync, Ui.Text(Loc.T("Windows-Energiemodus", "Windows power mode", "Windows 电源模式"), 13, true, bottom: 2), hint, win);
        return Ui.Card(s, Loc.T("Leistungsprofil", "Performance profile", "硬件性能模式"), Loc.T("Wie viel Strom CPU und GPU bekommen.", "How much power CPU and GPU get.", "控制 EC 分配给 CPU 与 GPU 的功耗上限。"), Icons.Lightning, indent: false);
    }

    private Border ThrottleCard()
    {
        var c = Cc.Settings.Cooling;
        var current = CoolingService.Detect();
        var tiles = Ui.TileGrid(200, 8);
        foreach (var (mode, icon, title, desc) in new[]
                 {
                     (CoolingMode.Normal, Icons.Auto, Loc.T("Normal", "Normal", "正常"), Loc.T("Turbo an, volle Leistung", "Turbo on, full power", "开启睿频，全速释放")),
                     (CoolingMode.Cool, Icons.Thermometer, Loc.T("Kühl", "Cool", "清凉"), Loc.T("Kein Turbo · meist 10–20 °C kühler, etwas weniger FPS", "No turbo · usually 10–20 °C cooler, slightly lower FPS", "关闭睿频 · 通常降温 10–20 °C，帧率略降")),
                     (CoolingMode.VeryCool, Icons.Moon, Loc.T("Sehr kühl", "Very cool", "极寒"), Loc.T("Max. 80 % Takt · deutlich weniger Leistung", "Max. 80 % clock · noticeably less performance", "最高 80% 频率 · 性能显著降低")),
                 })
        {
            var m = mode;
            tiles.Children.Add(Ui.Tile(icon, title, desc, current == mode, "throttle", () =>
            {
                c.Mode = m;
                if (!Cc.ApplyCooling())
                    MessageBox.Show(Loc.T("Windows hat die Änderung abgelehnt (vielleicht verwaltet eine Richtlinie den Energiesparplan).",
                        "Windows refused the change (a policy may manage the power plan).",
                        "Windows 拒绝了此次修改（可能是组策略或其他软件锁定了电源计划）。"), "ClevoControl");
            }, 280));
        }
        return Ui.Card(tiles, Loc.T("Prozessor-Drosselung", "CPU throttling", "处理器降频降温"),
            Loc.T("Senkt Temperatur und Lüfterlärm, indem Windows den Prozessor-Turbo begrenzt. Kein Treiber nötig, jederzeit umkehrbar – „Normal“ stellt deine ursprünglichen Werte wieder her.",
                  "Lowers temperature and fan noise by limiting the CPU turbo in Windows. No driver needed, reversible any time – “Normal” restores your original values.",
                  "通过 Windows 电源计划限制处理器睿频来降低温度与风扇噪音。无需驱动、随时可撤回，选回「正常」即恢复原值。"),
            Icons.Thermometer, indent: false);
    }

    private Border AutoSwitchCard()
    {
        var auto = new StackPanel();
        var rates = DisplayService.GetRefreshRates();
        var showRates = rates.Count > 1;
        Grid? acRow = null, batteryRow = null;
        auto.Children.Add(Ui.Switch(Loc.T("Automatisch umschalten", "Switch automatically", "插拔电源自动切换"), P.AutoSwitch, v =>
            {
                P.AutoSwitch = v;
                acRow!.IsEnabled = batteryRow!.IsEnabled = v;
                Cc.ApplyPower();
                UpdateAutoInfo();
                SyncTiles();
            },
            Loc.T("Wechselt das Profil, sobald du das Netzteil ein- oder aussteckst.", "Changes the profile when you plug in or unplug the charger.", "插入或拔掉电源适配器时自动切换性能档位。")));
        acRow = Ui.Row(Loc.T("Am Netzteil", "Plugged in", "接通电源时"), Ui.Combo(ProfileItems(), P.ProfileOnAc, p => { P.ProfileOnAc = p; Cc.ApplyPower(); UpdateAutoInfo(); SyncTiles(); }));
        batteryRow = Ui.Row(Loc.T("Im Akkubetrieb", "On battery", "使用电池时"), Ui.Combo(ProfileItems(), P.ProfileOnBattery, p => { P.ProfileOnBattery = p; Cc.ApplyPower(); UpdateAutoInfo(); SyncTiles(); }),
            bottom: showRates ? 14 : 0);
        acRow.IsEnabled = batteryRow.IsEnabled = P.AutoSwitch;
        auto.Children.Add(acRow);
        auto.Children.Add(batteryRow);

        // Refresh rate: the biggest battery saver on high-Hz laptop panels. Hidden when there is nothing to choose.
        if (showRates)
        {
            auto.Children.Add(Ui.Row(Loc.T("Bildwiederholrate jetzt", "Refresh rate now", "当前屏幕刷新率"), Ui.Combo(rates.Select(r => (r, $"{r} Hz")), DisplayService.GetRefreshRate(),
                r => DisplayService.SetRefreshRate(r), 120)));
            auto.Children.Add(Ui.Switch(Loc.T("Im Akkubetrieb automatisch senken", "Lower automatically on battery", "电池供电时自动降低刷新率"), P.LowRefreshOnBattery,
                v => { P.LowRefreshOnBattery = v; Cc.ApplyPower(); }, Loc.T("Spart spürbar Strom. Am Netzteil wieder die höchste Rate.", "Saves noticeable power. Highest rate again when plugged in.", "可显著延长续航，插电后自动恢复最高刷新率。")));
            auto.Children.Add(Ui.Row(Loc.T("Rate im Akkubetrieb", "Rate on battery", "电池模式刷新率"), Ui.Combo(rates.Select(r => (r, $"{r} Hz")), rates.OrderBy(r => Math.Abs(r - P.BatteryRefreshRate)).First(),
                r => { P.BatteryRefreshRate = r; Cc.ApplyPower(); }, 120), bottom: 0));
        }
        return Ui.Card(auto, Loc.T("Akku und Netzteil", "Battery and charger", "电池与外接电源"), icon: Icons.Plug);
    }
}
