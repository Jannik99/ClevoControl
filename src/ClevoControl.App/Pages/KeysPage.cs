using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClevoControl.App.Controls;
using ClevoControl.Core;
using ClevoControl.Core.Services;
using ClevoControl.Core.Settings;

namespace ClevoControl.App.Pages;

/// <summary>
/// Key mapping (FlexiKey replacement) with a clickable virtual keyboard: pick a key, choose what it
/// should do, done. Mapped keys light up in the accent color.
/// </summary>
public sealed class KeysPage(ControlCenter cc) : AppPage(cc)
{
    private KeyRemapSettings R => Cc.Settings.KeyRemap;
    private VirtualKeyboard? _keyboard;
    private ContentControl? _editor;
    private StackPanel? _list;
    private static (string Message, Action Undo)? _pendingUndo; // shown after the page has been rebuilt

    public static string ActionName(KeyActionType a) => a switch
    {
        KeyActionType.Shortcut => Loc.T("Tastenkombination senden", "Send key combination", "发送组合快捷键"),
        KeyActionType.Text => Loc.T("Text schreiben", "Type text", "输入预设文本"),
        KeyActionType.Launch => Loc.T("Programm oder Link öffnen", "Open program or link", "启动程序或打开链接"),
        _ => Loc.T("Taste sperren", "Disable key", "禁用此按键"),
    };

    private static string ActionIcon(KeyActionType a) => a switch
    {
        KeyActionType.Shortcut => Icons.Keyboard,
        KeyActionType.Text => Icons.Edit,
        KeyActionType.Launch => Icons.OpenExternal,
        _ => Icons.Power,
    };

    /// <summary>"Strg+Umschalt+F5" style name of a mapping's trigger, using the legends of the real keyboard layout.</summary>
    public static string TriggerName(KeyMapping m)
    {
        var parts = new List<string>();
        if (m.Ctrl) parts.Add(Loc.T("Strg", "Ctrl", "Ctrl"));
        if (m.Alt) parts.Add("Alt");
        if (m.Shift) parts.Add(Loc.T("Umschalt", "Shift", "Shift"));
        if (m.Win) parts.Add("Win");
        parts.Add(VirtualKeyboard.LabelFor(m.Key));
        return string.Join(" + ", parts);
    }

    public override UIElement Build()
    {
        var root = new StackPanel();
        root.Children.Add(Ui.PageTitle(Loc.T("Tastenbelegung", "Key mapping", "按键映射")));
        root.Children.Add(Ui.PageSubtitle(Loc.T("Klicke auf eine Taste und lege fest, was sie tun soll – eine Tastenkombination, ein Text, ein Programm oder gar nichts.",
            "Click a key and choose what it should do – a key combination, a text, a program or nothing at all.",
            "点击任意按键，为其指定组合键、文本输入、启动程序或禁用该键。")));

        root.Children.Add(Ui.SettingsCard(Icons.Keyboard, Loc.T("Tastenbelegung aktiv", "Key mapping active", "启用按键映射"),
            Loc.T("Gilt, solange ClevoControl läuft. Schaltet alle Belegungen auf einmal an oder aus.", "Works while ClevoControl is running. Turns all mappings on or off at once.", "仅在 ClevoControl 运行时生效，用于一键总控全部按键映射。"),
            Ui.Toggle(R.Enabled, v => { R.Enabled = v; Cc.ApplyKeyRemap(); })));
        root.Children.Add(new Border { Height = 8 });

        _keyboard = new VirtualKeyboard(R.ShowNumpad) { Margin = new Thickness(0, 0, 0, 12) };
        _keyboard.KeySelected += (vk, _) => ShowEditor(vk);
        var legend = new WrapPanel();
        var dot = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        dot.SetResourceReference(Border.BackgroundProperty, Ui.Accent);
        legend.Children.Add(dot);
        var mappedText = Ui.Text(Loc.T("belegt", "mapped", "已映射"), 14, sub: true);
        mappedText.VerticalAlignment = VerticalAlignment.Center;
        mappedText.Margin = new Thickness(0);
        legend.Children.Add(mappedText);
        var numpad = new CheckBox { Content = Loc.T("Ziffernblock anzeigen", "Show number pad", "显示小键盘区"), IsChecked = R.ShowNumpad, Margin = new Thickness(24, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        numpad.Checked += (_, _) => { R.ShowNumpad = true; Cc.Store.SaveSoon(); Reload(); };
        numpad.Unchecked += (_, _) => { R.ShowNumpad = false; Cc.Store.SaveSoon(); Reload(); };
        legend.Children.Add(numpad);
        legend.Children.Add(LayoutChooser());
        root.Children.Add(Ui.Card(Ui.Stack(_keyboard, legend), Loc.T("Taste wählen", "Choose a key", "选择按键"), icon: Icons.Keyboard));

        _editor = new ContentControl { Content = Ui.Card(Ui.Text(Loc.T("Wähle oben eine Taste aus.", "Choose a key above.", "请先在上方键盘图中点击一个按键。"), sub: true)) };
        root.Children.Add(_editor);

        root.Children.Add(Ui.Section(Loc.T("Alle Belegungen", "All mappings", "全部映射规则")));
        _list = new StackPanel();
        root.Children.Add(_list);
        Fill();
        if (_pendingUndo is { } undo)
        {
            _pendingUndo = null;
            Ui.ShowUndo(_list, undo.Message, undo.Undo, 0);
        }
        return root;
    }

    /// <summary>Deletes a mapping right away and offers to undo it for a few seconds.</summary>
    private void Remove(KeyMapping map)
    {
        var index = R.Mappings.IndexOf(map);
        if (index < 0) return;
        R.Mappings.RemoveAt(index);
        Cc.ApplyKeyRemap();
        var name = TriggerName(map);
        _pendingUndo = (Loc.T($"„{name}“ entfernt", $"“{name}” removed", $"已移除映射「{name}」"), () =>
        {
            R.Mappings.Insert(Math.Min(index, R.Mappings.Count), map);
            Cc.ApplyKeyRemap();
            Reload();
        });
        Reload();
    }

    private static void Reload() => ((MainWindow)Application.Current.MainWindow!).Navigate("keys");

    /// <summary>
    /// Keyboard layout of the picture: follows the system (QWERTZ, QWERTY, AZERTY …) unless chosen by hand,
    /// for when Windows is set to a different layout than the printed keys.
    /// </summary>
    private FrameworkElement LayoutChooser()
    {
        var layout = Core.Platform.KeyboardLayout.Current;
        var system = Core.Platform.KeyboardLayout.NameOf(layout.SystemId) ?? Loc.T("Windows-Einstellung", "Windows setting", "Windows 系统布局");
        var combo = new ComboBox { MinWidth = 240, VerticalAlignment = VerticalAlignment.Center };
        combo.Items.Add(new ComboBoxItem { Content = Loc.T($"Automatisch ({system})", $"Automatic ({system})", $"自动（{system}）"), Tag = "auto" });
        foreach (var (id, name) in Core.Platform.KeyboardLayout.Choices) combo.Items.Add(new ComboBoxItem { Content = name, Tag = id });
        combo.SelectedItem = combo.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == (layout.IsManual ? layout.Id : "auto")) ?? combo.Items[0];
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is not ComboBoxItem { Tag: string id } || id == R.KeyboardLayout) return;
            R.KeyboardLayout = id;
            Cc.ApplyKeyRemap();
            Reload();
        };
        System.Windows.Automation.AutomationProperties.SetName(combo, Loc.T("Tastaturlayout", "Keyboard layout", "键盘布局"));
        combo.ToolTip = Loc.T("Beschriftung und Form der Tastatur. „Automatisch“ folgt dem in Windows eingestellten Layout.",
            "Legends and shape of the keyboard. “Automatic” follows the layout set in Windows.",
            "键盘键帽字符与配列外观；选「自动」将跟随 Windows 当前键盘布局。");
        var label = Ui.Text(Loc.T("Layout", "Layout", "布局"), 14, sub: true);
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Margin = new Thickness(24, 0, 8, 0);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(label);
        row.Children.Add(combo);
        return row;
    }

    /// <summary>Keys you normally cannot do without – disabling them gets a warning.</summary>
    private static bool IsEssential(int vk) => vk is 0x1B or 0x0D or 0x08 or 0x20 or 0x09 or 0x5B or 0x5C;

    private void ShowEditor(int vk, KeyMapping? existing = null)
    {
        // Edit the given mapping, else the first existing mapping of this key (any modifiers), else start a new one.
        existing ??= R.Mappings.FirstOrDefault(m => m.Key == vk);
        var m = existing?.Clone() ?? new KeyMapping { Key = vk };
        var original = existing;

        var s = new StackPanel();

        // Modifiers ("only together with")
        var mods = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        CheckBox Mod(string label, bool value, Action<bool> set)
        {
            var c = new CheckBox { Content = label, IsChecked = value, Margin = new Thickness(0, 0, 18, 0) };
            c.Checked += (_, _) => set(true);
            c.Unchecked += (_, _) => set(false);
            return c;
        }
        mods.Children.Add(Mod(Loc.T("Strg", "Ctrl", "Ctrl"), m.Ctrl, v => m.Ctrl = v));
        mods.Children.Add(Mod("Alt", m.Alt, v => m.Alt = v));
        mods.Children.Add(Mod(Loc.T("Umschalt", "Shift", "Shift"), m.Shift, v => m.Shift = v));
        mods.Children.Add(Mod("Win", m.Win, v => m.Win = v));
        s.Children.Add(Ui.Text(Loc.T("Nur zusammen mit (optional)", "Only together with (optional)", "仅与以下修饰键同时按下时触发（可选）"), 13, true, bottom: 4));
        s.Children.Add(mods);

        // Action tiles
        s.Children.Add(Ui.Text(Loc.T("Was soll passieren?", "What should happen?", "触发动作"), 13, true, bottom: 6));
        var valueHost = new StackPanel();
        var actions = Ui.TileGrid(200);
        foreach (var a in Enum.GetValues<KeyActionType>())
        {
            var act = a;
            actions.Children.Add(Ui.Tile(ActionIcon(a), ActionName(a), null, m.Action == a, "keyaction", () =>
            {
                m.Action = act;
                valueHost.Children.Clear();
                valueHost.Children.Add(ValueEditor(m));
            }, 210));
        }
        s.Children.Add(actions);
        valueHost.Children.Add(ValueEditor(m));
        s.Children.Add(valueHost);

        var status = Ui.Text("", 12.5);
        status.SetResourceReference(TextBlock.ForegroundProperty, "SystemFillColorCriticalBrush");
        var save = Ui.Button(Loc.T("Übernehmen", "Apply", "保存应用"), () =>
        {
            if (m.Action == KeyActionType.Shortcut && KeyRemapService.ParseShortcut(m.Value) is null)
            {
                status.Text = Loc.T("Bitte eine Tastenkombination aufnehmen oder eintippen, z. B. Ctrl+Shift+Esc.", "Please record or type a key combination, e.g. Ctrl+Shift+Esc.", "请录制或输入一个有效的组合键，例如 Ctrl+Shift+Esc。");
                return;
            }
            if (m.Action is KeyActionType.Text or KeyActionType.Launch && string.IsNullOrWhiteSpace(m.Value))
            {
                status.Text = m.Action == KeyActionType.Text ? Loc.T("Bitte einen Text eingeben.", "Please enter a text.", "请输入要自动键入的文本。") : Loc.T("Bitte ein Programm oder einen Link wählen.", "Please choose a program or link.", "请选择一个程序路径或网址链接。");
                return;
            }
            if (original is not null) R.Mappings.Remove(original);
            R.Mappings.RemoveAll(x => x.Key == m.Key && x.Ctrl == m.Ctrl && x.Alt == m.Alt && x.Shift == m.Shift && x.Win == m.Win);
            m.Enabled = true;
            R.Mappings.Add(m.Clone());
            Cc.ApplyKeyRemap();
            Reload();
        }, accent: true, icon: "");
        var buttons = Ui.Wrap(save);
        if (original is not null)
            buttons.Children.Add(Ui.Button(Loc.T("Belegung entfernen", "Remove mapping", "删除此映射"), () =>
            {
                Remove(original);
            }, icon: Icons.Delete));
        s.Children.Add(new Border { Height = 8 });
        s.Children.Add(buttons);
        s.Children.Add(status);

        _editor!.Content = Ui.Card(s, Loc.T($"Taste „{VirtualKeyboard.LabelFor(vk)}“", $"Key “{VirtualKeyboard.LabelFor(vk)}”", $"按键「{VirtualKeyboard.LabelFor(vk)}」"),
            original is null ? Loc.T("Noch nicht belegt.", "Not mapped yet.", "尚未配置映射。") : Loc.T("Ist belegt – hier ändern.", "Is mapped – change it here.", "已配置映射，可在此修改。"), Icons.Edit);
    }

    private static UIElement ValueEditor(KeyMapping m)
    {
        switch (m.Action)
        {
            case KeyActionType.Shortcut:
            {
                var box = new TextBox { Text = m.Value, MinWidth = 260 };
                box.TextChanged += (_, _) => m.Value = box.Text.Trim();
                var record = new Button { Content = Loc.T("Aufnehmen …", "Record …", "录制快捷键 …"), Margin = new Thickness(8, 0, 0, 0) };
                var recording = false;
                record.Click += (_, _) => { recording = true; record.Content = Loc.T("Jetzt Kombination drücken", "Press the combination now", "请按下组合键 …"); record.Focus(); };
                record.PreviewKeyDown += (_, e) =>
                {
                    if (!recording) return;
                    var key = e.Key == Key.System ? e.SystemKey : e.Key;
                    if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
                    var parts = new List<string>();
                    if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
                    if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
                    if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
                    if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
                    parts.Add(KeyRemapService.KeyName(KeyInterop.VirtualKeyFromKey(key)));
                    box.Text = string.Join("+", parts);
                    recording = false;
                    record.Content = Loc.T("Aufnehmen …", "Record …", "录制快捷键 …");
                    e.Handled = true;
                };
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
                row.Children.Add(box);
                row.Children.Add(record);
                return Ui.Stack(row, Ui.Text(Loc.T("Beispiele: Ctrl+Shift+Esc (Task-Manager) · Win+D (Desktop) · MediaPlayPause · VolumeMute",
                    "Examples: Ctrl+Shift+Esc (Task Manager) · Win+D (desktop) · MediaPlayPause · VolumeMute",
                    "示例：Ctrl+Shift+Esc（任务管理器）· Win+D（显示桌面）· MediaPlayPause · VolumeMute"), 12, sub: true));
            }
            case KeyActionType.Text:
            {
                var box = new TextBox { Text = m.Value, MinWidth = 420, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 60, Margin = new Thickness(0, 4, 0, 4) };
                box.TextChanged += (_, _) => m.Value = box.Text;
                return Ui.Stack(box, Ui.Text(Loc.T("Wird beim Tastendruck eingetippt, z. B. deine E-Mail-Signatur. Umlaute und Emojis funktionieren.",
                    "Typed when the key is pressed, e.g. your e-mail signature. Unicode and emojis work.",
                    "按下该键时自动输入上述文本（例如常用短语/邮箱），支持中文与 Emoji。"), 12, sub: true));
            }
            case KeyActionType.Launch:
            {
                var box = new TextBox { Text = m.Value, MinWidth = 360 };
                box.TextChanged += (_, _) => m.Value = box.Text.Trim();
                var browse = new Button { Content = Loc.T("Durchsuchen …", "Browse …", "浏览 …"), Margin = new Thickness(8, 0, 0, 0) };
                browse.Click += (_, _) =>
                {
                    var dlg = new Microsoft.Win32.OpenFileDialog { Filter = Loc.T("Programme|*.exe;*.lnk;*.bat;*.cmd|Alle Dateien|*.*", "Programs|*.exe;*.lnk;*.bat;*.cmd|All files|*.*", "可执行程序|*.exe;*.lnk;*.bat;*.cmd|所有文件|*.*") };
                    if (dlg.ShowDialog() == true) box.Text = dlg.FileName;
                };
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
                row.Children.Add(box);
                row.Children.Add(browse);
                return Ui.Stack(row, Ui.Text(Loc.T("Programm, Datei oder Link, z. B. calc.exe oder https://…", "Program, file or link, e.g. calc.exe or https://…", "程序、文件或网址，例如 calc.exe 或 https://…"), 12, sub: true));
            }
            default:
            {
                var hint = Ui.Text(Loc.T("Die Taste macht dann nichts mehr – praktisch für Feststelltaste oder Einfg.", "The key then does nothing – handy for Caps Lock or Insert.", "按下后不触发任何操作，适合禁用 Caps Lock 或 Insert 等误触键。"), 12, sub: true);
                if (!IsEssential(m.Key)) return hint;
                var warn = Ui.Text(Loc.T("Achtung: Diese Taste wird gebraucht. Notfalls die Belegung über das Infobereich-Symbol → Beenden aufheben.",
                    "Careful: this key is needed. If necessary, end ClevoControl from the tray icon to undo it.",
                    "注意：这是常用核心按键；若误禁无法操作，可右键系统托盘图标 → 退出 ClevoControl 以恢复。"), 12.5);
                warn.SetResourceReference(TextBlock.ForegroundProperty, "SystemFillColorCautionBrush");
                return Ui.Stack(hint, warn);
            }
        }
    }

    private void Fill()
    {
        _keyboard!.SetMapped(R.Mappings.Where(m => m.Enabled).Select(m => m.Key));
        _list!.Children.Clear();
        if (R.Mappings.Count == 0)
        {
            _list.Children.Add(Ui.Text(Loc.T("Noch keine Belegungen. Klicke oben auf eine Taste, um anzufangen.", "No mappings yet. Click a key above to start.", "暂无映射规则，请点击上方键盘图中的任意按键开始添加。"), sub: true, bottom: 12));
            return;
        }
        foreach (var m in R.Mappings.ToList())
        {
            var map = m;
            var desc = map.Action == KeyActionType.Disable ? ActionName(map.Action) : $"{ActionName(map.Action)}: {map.Value}";
            var controls = new StackPanel { Orientation = Orientation.Horizontal };
            controls.Children.Add(Ui.Toggle(map.Enabled, v => { map.Enabled = v; Cc.ApplyKeyRemap(); _keyboard.SetMapped(R.Mappings.Where(x => x.Enabled).Select(x => x.Key)); }));
            var edit = Ui.Button("", () =>
            {
                _keyboard.Select(map.Key);
                ShowEditor(map.Key, map); // the exact mapping (e.g. Ctrl+F5, not F5)
                _editor!.BringIntoView();
            }, icon: Icons.Edit);
            edit.Margin = new Thickness(12, 0, 0, 0);
            edit.ToolTip = Loc.T("Bearbeiten", "Edit", "编辑");
            controls.Children.Add(edit);
            var del = Ui.Button("", () => Remove(map), icon: Icons.Delete);
            del.Margin = new Thickness(8, 0, 0, 0);
            del.ToolTip = Loc.T("Löschen", "Delete", "删除");
            controls.Children.Add(del);
            _list.Children.Add(Ui.SettingsCard(ActionIcon(map.Action), TriggerName(map), desc, controls));
        }
    }
}
