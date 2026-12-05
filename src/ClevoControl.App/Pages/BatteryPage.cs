using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ClevoControl.Core;
using ClevoControl.Core.Services;

namespace ClevoControl.App.Pages;

public sealed class BatteryPage(ControlCenter cc) : AppPage(cc)
{
    private DispatcherTimer? _timer;

    private UIElement ChargeLimitCard()
    {
        var info = Cc.Hardware.ReadChargeLimit();
        if (info is null)
        {
            return Ui.SettingsCard(Icons.BatterySaver, Loc.T("Ladelimit (FlexiCharger)", "Charge limit (FlexiCharger)", "充电上限（FlexiCharger）"),
                Loc.T("Dein Modell meldet keine Software-Steuerung dafür. Falls vorhanden, findest du FlexiCharger im BIOS-Setup.",
                      "Your model does not report software control for it. If available, you find FlexiCharger in the BIOS setup.",
                      "当前机型未提供软件级充电阈值接口；若支持该功能，可在 BIOS 设置中查找 FlexiCharger。"), null);
        }

        // The controls are a draft: nothing is written to the EC until "Apply" is clicked.
        var applied = info;
        bool enabled = info.Enabled;
        int stop = info.StopOptions.Contains(info.Stop) ? info.Stop : info.StopOptions[^1];
        int start = info.StartOptions.Contains(info.Start) ? info.Start : info.StartOptions[0];

        var status = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 8, 0, 0) };
        void ShowStatus(FrameworkElement? c)
        {
            status.Children.Clear();
            if (c is not null)
            {
                c.Margin = new Thickness(0);
                status.Children.Add(c);
            }
            status.Visibility = c is null ? Visibility.Collapsed : Visibility.Visible;
        }

        Button apply = null!;
        apply = Ui.Button(Loc.T("Übernehmen", "Apply", "应用"), Apply, accent: true);
        apply.HorizontalAlignment = HorizontalAlignment.Left;
        void UpdateApply()
        {
            var dirty = enabled != applied.Enabled || (enabled && (start != applied.Start || stop != applied.Stop));
            apply.IsEnabled = start < stop && dirty;
        }

        // Start options are filtered to values below the chosen stop.
        var startCombo = new ComboBox { Width = 120, MinHeight = 32 };
        void FillStart()
        {
            var options = info.StartOptions.Where(o => o < stop).ToList();
            if (!options.Contains(start)) start = options.Count > 0 ? options[^1] : start;
            startCombo.Items.Clear();
            foreach (var o in options)
            {
                var item = new ComboBoxItem { Content = $"{o} %", Tag = o };
                startCombo.Items.Add(item);
                if (o == start) startCombo.SelectedItem = item;
            }
        }
        FillStart();
        startCombo.SelectionChanged += (_, _) =>
        {
            if (startCombo.SelectedItem is ComboBoxItem { Tag: int v }) start = v;
            UpdateApply();
        };
        var stopCombo = Ui.Combo(info.StopOptions.Select(o => (o, $"{o} %")), stop, v => { stop = v; FillStart(); UpdateApply(); }, 120);

        var startRow = Ui.Row(Loc.T("Laden starten unter", "Start charging below", "低于此电量开始充电"), startCombo);
        var stopRow = Ui.Row(Loc.T("Laden stoppen bei", "Stop charging at", "达到此电量停止充电"), stopCombo);
        void UpdateRows() => startRow.IsEnabled = stopRow.IsEnabled = enabled;
        UpdateRows();
        UpdateApply();

        void Apply()
        {
            if (start >= stop) return;
            if (enabled && !applied.Enabled &&
                MessageBox.Show(Loc.T("Ladelimit ist auf deinem Modell ungetestet. Bei Problemen schaltest du es hier oder im BIOS (FlexiCharger) wieder aus. Fortfahren?",
                    "The charge limit is untested on your model. If there are problems, turn it off here or in the BIOS (FlexiCharger). Continue?",
                    "充电上限功能尚未在当前机型验证，如遇异常可在此处或 BIOS（FlexiCharger）中关闭。是否继续？"),
                    "ClevoControl", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            try
            {
                Cc.Hardware.SetChargeLimit(enabled, start, stop);
                var back = Cc.Hardware.ReadChargeLimit();
                var ok = back is not null && back.Enabled == enabled && (!enabled || (back.Start == start && back.Stop == stop));
                if (back is not null) applied = back;
                if (ok)
                {
                    ShowStatus(Ui.Text(enabled
                        ? Loc.T($"Gespeichert – Laden stoppt bei {stop} %", $"Saved – charging stops at {stop} %", $"已保存 — 电量达到 {stop}% 时停止充电")
                        : Loc.T("Gespeichert – Ladelimit aus", "Saved – charge limit off", "已保存 — 充电上限已关闭"), 12.5, sub: true));
                }
                else
                {
                    var got = back is null ? "–" : back.Enabled ? $"{back.Start} % – {back.Stop} %" : Loc.T("aus", "off", "关");
                    ShowStatus(Ui.InfoBar(Loc.T($"Dein Modell meldet nach dem Schreiben andere Werte ({got}). Das Ladelimit wirkt hier vermutlich nicht – schalte es im Zweifel im BIOS (FlexiCharger) ein.",
                        $"Your model reports different values after writing ({got}). The charge limit probably does not work here – if in doubt, enable it in the BIOS (FlexiCharger).",
                        $"写入后硬件返回的数值不一致（{got}），当前机型可能不支持软件设置充电上限，建议改在 BIOS（FlexiCharger）中开启。"), true));
                }
            }
            catch (Exception ex)
            {
                Log.Error("Charge limit", ex);
                ShowStatus(Ui.InfoBar(Loc.T("Das Ladelimit konnte nicht geschrieben werden. Details stehen im Log.",
                    "The charge limit could not be written. Details are in the log.",
                    "写入充电上限失败，详情请查看日志文件。"), true));
            }
            UpdateApply();
        }

        var s = Ui.Stack(
            Ui.Switch(Loc.T("Ladelimit aktiv", "Charge limit active", "启用充电上限"), enabled, v => { enabled = v; UpdateRows(); UpdateApply(); },
                Loc.T("Schont den Akku, wenn der Laptop meist am Netzteil hängt.", "Protects the battery if the laptop is mostly plugged in.", "长期插电使用时可有效延缓电池老化。")),
            startRow,
            stopRow,
            Ui.InfoBar(Loc.T("Experimentell: nutzt dieselben Befehle wie Clevos Control Center, auf diesem Modell aber noch nicht von uns getestet.",
                "Experimental: uses the same commands as Clevo's Control Center, but not yet tested by us on this model.",
                "实验性功能：调用原厂同款 EC 指令，但尚未在所有机型上验证。"), true),
            apply,
            status);
        return Ui.Card(s, Loc.T("Ladelimit (FlexiCharger)", "Charge limit (FlexiCharger)", "充电上限（FlexiCharger）"), icon: Icons.BatterySaver);
    }

    public override UIElement Build()
    {
        var root = new StackPanel();
        root.Children.Add(Ui.PageTitle(Loc.T("Akku", "Battery", "电池管理")));
        root.Children.Add(Ui.PageSubtitle(Loc.T("Zustand, Verschleiß und Ladelimit", "Health, wear and charge limit", "电池健康度、损耗状态与充电上限")));

        var b = BatteryService.Read();
        if (!b.Present)
        {
            root.Children.Add(Ui.Card(Ui.Text(Loc.T("Kein Akku gefunden.", "No battery found.", "未检测到电池。"))));
            return root;
        }

        var big = Ui.Text("", 40, true);
        var state = Ui.Text("", 14, sub: true);
        var bar = new ProgressBar { Height = 10, Maximum = 100, Margin = new Thickness(0, 12, 0, 0), BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Color.FromRgb(50, 56, 71)) };
        root.Children.Add(Ui.Card(Ui.Stack(big, state, bar)));

        string Mwh(int? v) => v is { } x ? $"{x / 1000.0:0.0} Wh" : "–";
        var rows = new StackPanel();
        void Add(string label, string value) => rows.Children.Add(Ui.Row(label, Ui.Text(value, 13.5, true), bottom: 10));
        Add(Loc.T("Akkugesundheit", "Battery health", "电池健康度"), b.HealthPercent is { } h ? $"{h:0} %" : "–");
        Add(Loc.T("Kapazität bei Auslieferung", "Design capacity", "设计容量"), Mwh(b.DesignCapacityMWh));
        Add(Loc.T("Aktuelle volle Kapazität", "Full charge capacity", "当前满充容量"), Mwh(b.FullChargeCapacityMWh));
        Add(Loc.T("Verbleibend", "Remaining", "当前剩余容量"), Mwh(b.RemainingCapacityMWh));
        Add(Loc.T("Ladezyklen", "Cycle count", "充电循环次数"), b.CycleCount?.ToString() ?? "–");
        Add(Loc.T("Spannung", "Voltage", "当前电压"), b.Voltage is { } v ? $"{v:0.00} V" : "–");
        // Power draw: label and value are refreshed by the timer.
        var rateValue = Ui.Text("", 13.5, true);
        var rateRow = Ui.Row("", rateValue, bottom: 10);
        var rateLabel = (TextBlock)((StackPanel)rateRow.Children[0]).Children[0];
        rows.Children.Add(rateRow);
        if (b.Remaining is { } rem) Add(Loc.T("Restlaufzeit (Windows)", "Time left (Windows)", "预计剩余续航（Windows）"), $"{(int)rem.TotalHours} h {rem.Minutes:00} min");
        if (b.Manufacturer is { Length: > 0 } m) Add(Loc.T("Hersteller", "Manufacturer", "电池厂商"), m);
        if (b.Chemistry is { } c) Add(Loc.T("Zelltyp", "Chemistry", "电芯类型"), c);
        root.Children.Add(Ui.Card(rows, Loc.T("Details", "Details", "电池详情"), icon: Icons.Info));
        root.Children.Add(ChargeLimitCard());

        void Show(BatteryInfo x)
        {
            big.Text = $"{x.Percent} %";
            state.Text = x.Charging ? Loc.T("Wird geladen", "Charging", "正在充电") : x.OnAc ? Loc.T("Am Netzteil", "On AC power", "已接通外接电源") : Loc.T("Akkubetrieb", "On battery", "电池供电中");
            bar.Value = x.Percent;
            bar.Foreground = RgbColor.FromHsv(120 * x.Percent / 100.0, 0.75, 0.9).ToBrush();
            rateLabel.Text = x.RateMw is > 0 ? Loc.T("Ladeleistung", "Charge rate", "充电功率") : Loc.T("Verbrauch", "Power draw", "放电功耗");
            rateValue.Text = x.RateMw is { } r && r != 0 ? $"{Math.Abs(r) / 1000.0:0.0} W" : "–";
        }
        Show(b);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _timer.Tick += (_, _) =>
        {
            try
            {
                var now = BatteryService.Read();
                if (now.Present) Show(now);
            }
            catch (Exception ex) { Log.Error("Battery refresh", ex); _timer?.Stop(); }
        };
        _timer.Start();
        return root;
    }

    public override void OnLeave() => _timer?.Stop();
}
