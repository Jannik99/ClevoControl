using System.Windows;
using System.Windows.Controls;
using ClevoControl.Core;
using ClevoControl.Core.Services;

namespace ClevoControl.App.Pages;

/// <summary>System information for support requests and an overview of Clevo's background software.</summary>
public sealed class SystemPage(ControlCenter cc) : AppPage(cc)
{
    private StackPanel? _components;

    public override UIElement Build()
    {
        var root = new StackPanel();
        root.Children.Add(Ui.PageTitle(Loc.T("Info & Support", "About & support", "关于与支持")));
        root.Children.Add(Ui.PageSubtitle(Loc.T("Systeminfos für Fehlerberichte, Clevo-Hintergrundprogramme und Infos zur App.",
            "System info for bug reports, Clevo background software and about the app.",
            "查看系统硬件信息、原厂后台组件状态及程序说明。")));

        var items = SystemInfoService.Collect(Cc.Hardware);
        var list = new StackPanel();
        foreach (var i in items.Where(i => !i.Key.StartsWith("EC spec", StringComparison.Ordinal) && !i.Key.StartsWith("EC fan", StringComparison.Ordinal)))
        {
            var val = i.Value;
            if (i.Key == "Keyboard type") val = MainWindow.KeyboardTypeText(Cc.Hardware.KeyboardType);
            else if (i.Key == "Driver" && !Cc.Hardware.IsReal) val = Loc.T("Demo-Modus (kein Clevo-Treiber gefunden)", "Demo mode (no Clevo driver found)", "演示模式（未找到蓝天驱动）");
            else if (i.Key == "Support check") val = SupportText(val);
            var value = Ui.Text(val, 13);
            value.TextAlignment = TextAlignment.Right;
            value.MaxWidth = 560;
            list.Children.Add(Ui.Row(KeyLabel(i.Key), value, bottom: 8));
        }
        var copy = Ui.Button(Loc.T("Für Fehlerbericht kopieren", "Copy for bug report", "复制反馈信息"), () =>
        {
            Clipboard.SetText("```\n" + SystemInfoService.AsText(items) + "```");
            MessageBox.Show(Loc.T("Kopiert. Füge den Text in dein GitHub-Issue oder Forenposting ein.", "Copied. Paste it into your GitHub issue or forum post.", "已复制到剪贴板，可直接粘贴到 GitHub Issue 或反馈帖中。"), "ClevoControl");
        }, accent: true, icon: Icons.Save);
        var issue = Ui.Button(Loc.T("Problem melden (GitHub)", "Report a problem (GitHub)", "反馈问题（GitHub）"), () =>
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(SettingsPage.RepoUrl + "/issues/new") { UseShellExecute = true }), icon: Icons.OpenExternal);
        list.Children.Add(new Border { Height = 6 });
        var log = Ui.Button(Loc.T("Logdatei öffnen", "Open log file", "打开日志文件"), () =>
        {
            if (System.IO.File.Exists(Log.FilePath)) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Log.FilePath) { UseShellExecute = true });
            else MessageBox.Show(Loc.T("Noch keine Einträge.", "No entries yet.", "暂无日志记录。"), "ClevoControl");
        }, icon: Icons.History);
        list.Children.Add(Ui.Wrap(copy, issue, log));
        root.Children.Add(Ui.Card(list, Loc.T("Systeminformationen", "System information", "系统与硬件信息"), icon: Icons.Laptop));

        root.Children.Add(Ui.Card(Ui.Stack(
            Ui.Text(Cc.Store.FilePath, 12, sub: true, bottom: 10),
            Ui.Wrap(Ui.Button(Loc.T("Ordner öffnen", "Open folder", "打开配置目录"), () =>
                System.Diagnostics.Process.Start("explorer.exe", System.IO.Path.GetDirectoryName(Cc.Store.FilePath)!), icon: Icons.OpenExternal))),
            Loc.T("Einstellungsdatei", "Settings file", "配置文件"), icon: Icons.Save));

        root.Children.Add(Ui.Section(Loc.T("Clevo-Software im Hintergrund", "Clevo background software", "原厂后台软件状态")));
        root.Children.Add(Ui.Text(Loc.T("Clevos eigene Programme laufen weiter neben ClevoControl. Hier siehst du, was läuft. Die störenden Popups (Feststelltaste, Lautstärke …) kommen von „Fn hotkeys and OSD“.",
            "Clevo's own programs keep running next to ClevoControl. Here you see what is running. The annoying popups (caps lock, volume …) come from “Fn hotkeys and OSD”.",
            "此处显示本机已安装的蓝天原厂组件运行状态；屏幕上的大小写/音量弹窗来自「Fn hotkeys and OSD」。"), 12.5, sub: true, bottom: 10));
        _components = new StackPanel();
        root.Children.Add(_components);
        FillComponents();

        var about = Ui.Stack(
            Ui.Text($"ClevoControl {typeof(SettingsPage).Assembly.GetName().Version?.ToString(3)}", 14, true, bottom: 6),
            Ui.Text(Loc.T(
                "Diese Software wurde mit KI (Claude von Anthropic) generiert und auf einem Clevo N9x0TD_TF getestet. Sie ist ein inoffizielles Community-Projekt und steht in keiner Verbindung zu Clevo. Nutzung auf eigene Gefahr – siehe Lizenz (MIT).",
                "This software was generated with AI (Claude by Anthropic) and tested on a Clevo N9x0TD_TF. It is an unofficial community project and not affiliated with Clevo. Use at your own risk – see license (MIT).",
                "本软件由 AI（Anthropic Claude）辅助生成并在 Clevo N9x0TD_TF 上测试，属于非官方社区项目，与蓝天（Clevo）官方无关。使用风险自负，详见 MIT 开源协议。"), 12.5, sub: true, bottom: 6),
            Ui.Text(Loc.T("Benötigt den Clevo-Control-Center-Treiber (InsydeDCHU / AcpiBridge). Dieser wird nicht mitgeliefert, sondern vom installierten Treiber geladen.",
                "Requires the Clevo Control Center driver (InsydeDCHU / AcpiBridge). It is not bundled but loaded from the installed driver.",
                "依赖原厂 Clevo Control Center 驱动（InsydeDCHU / AcpiBridge），本软件不打包闭源驱动，仅在运行时加载系统已安装的驱动。"), 12.5, sub: true, bottom: 10),
            Ui.Wrap(Ui.Button("GitHub", () => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(SettingsPage.RepoUrl) { UseShellExecute = true }), icon: Icons.OpenExternal)));
        var aboutCard = Ui.Card(about, Loc.T("Über ClevoControl", "About ClevoControl", "关于 ClevoControl"), icon: Icons.Info);
        aboutCard.Margin = new Thickness(0, 16, 0, 8);
        root.Children.Add(aboutCard);
        return root;
    }

    private static string KeyLabel(string key) => key switch
    {
        "Model" => Loc.T("Modell", "Model", "设备型号"),
        "System manufacturer" => Loc.T("Hersteller", "Manufacturer", "制造商"),
        "Mainboard" => Loc.T("Mainboard", "Mainboard", "主板型号"),
        "BIOS" => Loc.T("BIOS-Version", "BIOS version", "BIOS 版本"),
        "BIOS date" => Loc.T("BIOS-Datum", "BIOS date", "BIOS 日期"),
        "EC firmware" => Loc.T("EC-Firmware", "EC firmware", "EC 固件版本"),
        "CPU" => Loc.T("Prozessor", "Processor", "处理器"),
        "GPU" => Loc.T("Grafik", "Graphics", "显卡"),
        "RAM" => Loc.T("Arbeitsspeicher", "Memory", "物理内存"),
        "Windows" => "Windows",
        "Keyboard type" => Loc.T("Tastaturtyp", "Keyboard type", "键盘背光类型"),
        "Driver" => Loc.T("Clevo-Treiber", "Clevo driver", "蓝天驱动"),
        "Support check" => Loc.T("Unterstützung", "Support check", "兼容性检测"),
        "ClevoControl" => Loc.T("App-Version", "App version", "软件版本"),
        _ => key,
    };

    /// <summary>
    /// German text for Core's support check ("Verdict: summary", English). Translated here by key so Core stays
    /// language-neutral; unknown summaries stay English. Keep in sync with <c>SupportCheck</c>.
    /// </summary>
    private static string SupportText(string value)
    {
        var split = value.IndexOf(": ", StringComparison.Ordinal);
        if (split < 0) return value;
        var verdict = value[..split] switch
        {
            "Supported" => Loc.T("Unterstützt", "Supported", "完全支持"),
            "Partial" => Loc.T("Teilweise", "Partial", "部分支持"),
            "NotSupported" => Loc.T("Nicht unterstützt", "Not supported", "不支持"),
            "Unknown" => Loc.T("Unbekannt", "Unknown", "未知"),
            var v => v,
        };
        var summary = value[(split + 2)..];
        summary = summary switch
        {
            "Clevo driver (InsydeDCHU) found." => Loc.T("Clevo-Treiber (InsydeDCHU) gefunden.", summary, "已检测到蓝天驱动（InsydeDCHU）。"),
            "Clevo driver (InsydeDCHU.dll) not found – install Clevo Control Center / your vendor's driver." =>
                Loc.T("Clevo-Treiber (InsydeDCHU.dll) nicht gefunden – installiere das Clevo Control Center bzw. den Treiber deines Herstellers.", summary, "未找到蓝天驱动（InsydeDCHU.dll）— 请先安装原厂 Control Center 驱动。"),
            "TongFang/Uniwill laptop – not supported by ClevoControl (use TUXEDO Control Center or your vendor's tool)." =>
                Loc.T("TongFang-/Uniwill-Laptop – wird von ClevoControl nicht unterstützt (nutze das TUXEDO Control Center oder das Tool deines Herstellers).", summary, "同方（TongFang/Uniwill）模具笔记本 — ClevoControl 不支持此模具。"),
            "System76 laptop with open firmware – use System76's own tools." =>
                Loc.T("System76-Laptop mit offener Firmware – nutze die Tools von System76.", summary, "System76 开源固件笔记本 — 请使用 System76 官方工具。"),
            "No Clevo interface found – this does not look like a Clevo-based laptop." =>
                Loc.T("Keine Clevo-Schnittstelle gefunden – das scheint kein Clevo-basierter Laptop zu sein.", summary, "未检测到蓝天接口 — 当前设备可能不是蓝天模具笔记本。"),
            "Clevo laptop, but the Linux driver is not active – install tuxedo-drivers (see docs/LINUX.md; newer CPUs on non-TUXEDO laptops need a build without the compatibility check)." =>
                Loc.T("Clevo-Laptop, aber der Linux-Treiber ist nicht aktiv – installiere tuxedo-drivers (siehe docs/LINUX.md; neuere CPUs in Nicht-TUXEDO-Laptops brauchen einen Build ohne Kompatibilitätsprüfung).", summary, "检测到蓝天模具，但 Linux 驱动未启用（请安装 tuxedo-drivers）。"),
            "Clevo laptop – fans and profiles supported; per-key RGB keyboard lighting is not supported yet." =>
                Loc.T("Clevo-Laptop – Lüfter und Profile werden unterstützt, die Per-Key-RGB-Tastaturbeleuchtung noch nicht.", summary, "蓝天模具 — 支持风扇与性能模式，单键 RGB 暂未支持。"),
            "Clevo laptop with active driver – ClevoControl should work." =>
                Loc.T("Clevo-Laptop mit aktivem Treiber – ClevoControl sollte funktionieren.", summary, "已检测到蓝天模具与有效驱动 — ClevoControl 可正常工作。"),
            _ => summary,
        };
        return $"{verdict}: {summary}";
    }

    /// <summary>Component name and description from Core (English), translated by name.</summary>
    private static (string Name, string Description) ComponentText(ClevoComponent c) => c.Name switch
    {
        "Control Center Hotkey Service" => (c.Name, Loc.T("Hintergrunddienst, startet die Fn-Tasten-App und verarbeitet Energieereignisse.", c.Description, "后台热键服务，负责启动 Fn 快捷键程序与处理电源事件。")),
        "Fn hotkeys and OSD" => (c.Name, Loc.T("Fn-Tastenfunktionen und die Bildschirm-Popups (Feststelltaste, Lautstärke …).", c.Description, "Fn 快捷键功能及屏幕 OSD 弹窗（大小写、音量等）。")),
        "Control Center 3.0" => (c.Name, Loc.T("Clevos eigene Steuer-App.", c.Description, "蓝天原厂控制中心主程序。")),
        "LED keyboard settings" => (c.Name, Loc.T("Clevos App für die Tastaturbeleuchtung.", c.Description, "蓝天原厂键盘背光程序。")),
        "Flexikey" => (c.Name, Loc.T("Clevos Makro- und Tastenbelegungs-Tool.", c.Description, "蓝天原厂宏与按键映射工具。")),
        "HotKey Clipboard Service" => (c.Name, Loc.T("Clevos Hilfsdienst für die Zwischenablage.", c.Description, "蓝天剪贴板辅助服务。")),
        "TUXEDO Control Center service" => (Loc.T("TUXEDO-Control-Center-Dienst", c.Name, "TUXEDO 控制中心服务"),
            Loc.T("tccd steuert ebenfalls Lüfter, Profile und Tastatur und kommt ClevoControl in die Quere. Deaktivieren: sudo systemctl disable --now tccd tccd-sleep", c.Description, "tccd 同样控制风扇、性能与键盘，会与 ClevoControl 冲突。")),
        "TUXEDO Control Center" => (c.Name, Loc.T("TUXEDOs eigene App (braucht tccd).", c.Description, "TUXEDO 原厂程序（依赖 tccd）。")),
        "ClevoControl service" => (Loc.T("ClevoControl-Dienst", c.Name, "ClevoControl 后台服务"),
            Loc.T("clevoctl-Daemon (systemd-Benutzerdienst). Die Desktop-App hält ihn an, solange sie läuft.", c.Description, "clevoctl 后台守护进程，桌面客户端运行时会自动接管。")),
        _ => (c.Name, c.Description),
    };

    /// <summary>What a running component can break; null when it does not compete with ClevoControl.</summary>
    private static string? ConflictText(ClevoComponent c) => !c.Running ? null : c.ProcessName switch
    {
        "ControlCenter30" or "tccd" => Loc.T("kann Lüfter/Licht überschreiben", "may override fans/lighting", "可能覆盖风扇/灯效设置"),
        "LedKeyboardSetting" => Loc.T("kann das Licht überschreiben", "may override the lighting", "可能覆盖灯效设置"),
        _ => null,
    };

    private void FillComponents()
    {
        _components!.Children.Clear();
        foreach (var c in SystemInfoService.ClevoComponents())
        {
            var comp = c;
            var conflict = ConflictText(comp);
            var state = Ui.Text(conflict is not null ? Loc.T("läuft – ", "running – ", "运行中 — ") + conflict
                : comp.Running ? Loc.T("läuft", "running", "运行中") : Loc.T("läuft nicht", "not running", "未运行"), 13, conflict is not null, sub: !comp.Running);
            if (conflict is not null) state.SetResourceReference(TextBlock.ForegroundProperty, "SystemFillColorCautionBrush");
            UIElement control = state;
            if (comp.Running && comp.ProcessName is "FnKey")
            {
                var panel = new StackPanel { Orientation = Orientation.Horizontal };
                state.Margin = new Thickness(0, 0, 12, 0);
                state.VerticalAlignment = VerticalAlignment.Center;
                panel.Children.Add(state);
                panel.Children.Add(Ui.Button(Loc.T("Bis zur Abmeldung beenden", "End until sign-out", "暂时结束进程"), () =>
                {
                    var ok = MessageBox.Show(
                        Loc.T("Damit verschwinden die Popups, aber auch Fn-Funktionen wie Helligkeit oder Flugmodus funktionieren bis zur nächsten Anmeldung nicht mehr. Fortfahren?",
                              "This removes the popups, but Fn functions such as brightness or airplane mode also stop working until the next sign-in. Continue?",
                              "结束进程后屏幕弹窗会消失，但 Fn 快捷键（如亮度、飞行模式）在下次重新登录前也将失效。是否继续？"),
                        "ClevoControl", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (ok == MessageBoxResult.Yes)
                    {
                        SystemInfoService.StopProcess("FnKey");
                        FillComponents();
                    }
                }));
                control = panel;
            }
            var (name, description) = ComponentText(comp);
            _components.Children.Add(Ui.SettingsCard(conflict is not null ? Icons.Warning : comp.Running ? Icons.Auto : Icons.Power, name, description, control));
        }
    }
}
