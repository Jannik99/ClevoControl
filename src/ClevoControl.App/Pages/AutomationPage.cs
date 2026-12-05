using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ClevoControl.Core;
using ClevoControl.Core.Automation;
using ClevoControl.Core.Settings;

namespace ClevoControl.App.Pages;

/// <summary>Automatic scenes per app: games, videos/streaming, music and meetings.</summary>
public sealed class AutomationPage(ControlCenter cc) : AppPage(cc)
{
    private AutoProfileSettings A => Cc.Settings.AutoProfiles;
    private DispatcherTimer? _timer;

    public static string CategoryName(AppCategory c) => c switch
    {
        AppCategory.Game => Loc.T("Spiele", "Games", "游戏"),
        AppCategory.Video => Loc.T("Filme, Serien & Videos", "Movies, series & videos", "影音与视频"),
        AppCategory.Music => Loc.T("Musik", "Music", "音乐"),
        AppCategory.Meeting => Loc.T("Anrufe & Meetings", "Calls & meetings", "通话与会议"),
        _ => Loc.T("Nichts erkannt", "Nothing detected", "未检测到匹配应用"),
    };

    private static string CategoryIcon(AppCategory c) => c switch
    {
        AppCategory.Game => Icons.Game,
        AppCategory.Video => Icons.Video,
        AppCategory.Music => Icons.Music,
        AppCategory.Meeting => Icons.Microphone,
        _ => Icons.Circle,
    };

    public override UIElement Build()
    {
        var root = new StackPanel();
        root.Children.Add(Ui.PageTitle(Loc.T("Automatik", "Automation", "自动切换")));
        root.Children.Add(Ui.PageSubtitle(Loc.T(
            "ClevoControl erkennt, was du gerade machst, und wechselt die Szene von selbst – zum Beispiel „Gaming“ beim Zocken oder „Film“ bei Netflix. Verlässt du die App, kommt alles wieder zurück.",
            "ClevoControl recognises what you are doing and switches the scene by itself – e.g. “Gaming” while playing or “Film” on Netflix. When you leave the app, everything goes back.",
            "根据前台运行的应用自动切换场景（例如玩游戏切「游戏」、看视频切「影音」），退出应用后自动恢复先前状态。")));

        var status = Ui.Text("", 13);
        var statusIcon = Ui.Icon(Icons.Circle, 20);
        var combos = new List<ComboBox>();
        root.Children.Add(Ui.SettingsCard(Icons.Sparkle, Loc.T("Szenen automatisch wechseln", "Switch scenes automatically", "自动切换场景"),
            Loc.T("Prüft alle 1,5 Sekunden das Fenster im Vordergrund. Es werden keine Daten gespeichert oder gesendet.", "Checks the foreground window every 1.5 seconds. Nothing is stored or sent.", "每 1.5 秒检测一次前台窗口，所有检测均在本地完成，不记录也不上传任何数据。"),
            Ui.Toggle(A.Enabled, v =>
            {
                A.Enabled = v;
                Cc.Store.SaveSoon();
                foreach (var c in combos) c.IsEnabled = v;
                Refresh();
            })));

        // Live status
        var statusRow = new DockPanel();
        statusIcon.Margin = new Thickness(2, 0, 18, 0);
        DockPanel.SetDock(statusIcon, Dock.Left);
        statusRow.Children.Add(statusIcon);
        statusRow.Children.Add(status);
        void Refresh()
        {
            var d = Cc.AutoProfiles.Current;
            if (!A.Enabled)
            {
                statusIcon.Text = Icons.Info;
                status.Text = Loc.T("Automatik ist aus – schalte sie oben ein.", "Automation is off – switch it on above.", "自动切换已关闭 — 请先开启上方开关。");
                return;
            }
            statusIcon.Text = CategoryIcon(d.Category);
            status.Text = d.Category == AppCategory.None
                ? Loc.T("Im Moment wird nichts Bekanntes verwendet.", "Nothing known is in use right now.", "当前前台未检测到已收录应用。")
                : Loc.T($"Erkannt: {d.AppName} ({CategoryName(d.Category)})", $"Detected: {d.AppName} ({CategoryName(d.Category)})", $"已检测到：{d.AppName}（{CategoryName(d.Category)}）")
                  + (Cc.AutoProfiles.ActiveScene is { } s ? Loc.T($" · Szene „{s}“ aktiv", $" · scene “{s}” active", $" · 已启用场景「{s}」") : "");
        }
        Refresh();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
        root.Children.Add(Ui.CardBorder(statusRow, new Thickness(0, 0, 0, 8), new Thickness(16, 14, 16, 14)));

        // Category → scene
        var map = new StackPanel();
        var sceneItems = new List<(string, string)> { ("", Loc.T("Nichts ändern", "Do nothing", "不切换")) };
        sceneItems.AddRange(Cc.Settings.Scenes.Select(s => (s.Name, s.Name)));
        foreach (var c in new[] { AppCategory.Game, AppCategory.Video, AppCategory.Music, AppCategory.Meeting })
        {
            var cat = c;
            A.CategoryScenes.TryGetValue(c, out var current);
            var combo = Ui.Combo(sceneItems, current ?? "", v =>
            {
                if (string.IsNullOrEmpty(v)) A.CategoryScenes.Remove(cat);
                else A.CategoryScenes[cat] = v;
                Cc.Store.SaveSoon();
            }, 220);
            combo.IsEnabled = A.Enabled;
            combos.Add(combo);
            var count = AppCatalog.Apps.Count(a => a.Category == c);
            var desc = c switch
            {
                AppCategory.Game => Loc.T($"{count} bekannte Spiele plus automatisch alle aus Steam, Epic, GOG, EA, Ubisoft, Battle.net, Riot und Xbox sowie Unreal-Engine- und Vollbild-Spiele",
                    $"{count} known games plus automatically everything from Steam, Epic, GOG, EA, Ubisoft, Battle.net, Riot and Xbox, Unreal Engine and fullscreen games",
                    $"内置 {count} 款常见游戏，并自动识别 Steam、Epic、GOG、EA、育碧、战网、Riot、Xbox 平台及虚幻引擎与全屏游戏"),
                AppCategory.Video => Loc.T($"{count} Player und Streamingdienste – auch im Browser (Netflix, YouTube, Disney+, Prime Video, Twitch …)",
                    $"{count} players and streaming services – also in the browser (Netflix, YouTube, Disney+, Prime Video, Twitch …)",
                    $"内置 {count} 款播放器及网页视频网站（Netflix、YouTube、Disney+、Prime Video、Twitch 等）"),
                AppCategory.Music => Loc.T($"{count} Musik-Apps und -Dienste (Spotify, Apple Music, TIDAL, YouTube Music …)", $"{count} music apps and services (Spotify, Apple Music, TIDAL, YouTube Music …)", $"内置 {count} 款音乐应用与流媒体（Spotify、Apple Music、TIDAL、YouTube Music 等）"),
                _ => Loc.T($"{count} Apps (Teams, Zoom, Discord, Meet …)", $"{count} apps (Teams, Zoom, Discord, Meet …)", $"内置 {count} 款会议与语音应用（Teams、Zoom、Discord、Meet 等）"),
            };
            map.Children.Add(Ui.SettingsCard(CategoryIcon(c), CategoryName(c), desc, combo));
        }
        root.Children.Add(Ui.Section(Loc.T("Welche Szene wann?", "Which scene when?", "应用分类与场景映射")));
        root.Children.Add(map);

        // Options
        root.Children.Add(new Border { Height = 12 });
        root.Children.Add(Ui.SettingsCard(Icons.History, Loc.T("Danach zurückwechseln", "Switch back afterwards", "离开应用后自动恢复"),
            Loc.T("Stellt den vorherigen Zustand wieder her, sobald du die App verlässt.", "Restores the previous state as soon as you leave the app.", "切出或关闭目标应用后，自动还原切换前的灯效、风扇与性能设置。"),
            Ui.Toggle(A.RestoreOnLeave, v => { A.RestoreOnLeave = v; Cc.Store.SaveSoon(); })));
        root.Children.Add(Ui.SettingsCard(Icons.Max, Loc.T("Vollbild-Programme als Spiel behandeln", "Treat fullscreen programs as games", "将独占全屏程序识别为游戏"),
            Loc.T("Erkennt auch Spiele, die nicht im Katalog stehen.", "Also detects games that are not in the catalog.", "用于识别未收录在内置名单中的游戏。"),
            Ui.Toggle(A.DetectFullscreenGames, v => { A.DetectFullscreenGames = v; Cc.Store.SaveSoon(); })));

        root.Children.Add(OwnRules());
        root.Children.Add(Catalog());
        return root;
    }

    public override void OnLeave() => _timer?.Stop();

    private readonly StackPanel _rules = new();
    private readonly StackPanel _rulesUndo = new();

    private void FillRules()
    {
        _rules.Children.Clear();
        foreach (var rule in A.CustomRules.ToList())
        {
            var r = rule;
            var del = Ui.IconButton(Icons.Delete, Loc.T("Löschen", "Delete", "删除"), () =>
            {
                var index = A.CustomRules.IndexOf(r);
                A.CustomRules.Remove(r);
                Cc.Store.SaveSoon();
                FillRules();
                _rulesUndo.Children.Clear();
                Ui.ShowUndo(_rulesUndo, Loc.T($"„{r.DisplayName ?? r.ProcessName}“ entfernt", $"“{r.DisplayName ?? r.ProcessName}” removed", $"已移除「{r.DisplayName ?? r.ProcessName}」"), () =>
                {
                    A.CustomRules.Insert(Math.Clamp(index, 0, A.CustomRules.Count), r);
                    Cc.Store.SaveSoon();
                    FillRules();
                });
            });
            del.Margin = new Thickness(0);
            var what = r.SceneName is { Length: > 0 } scene ? Loc.T($"Szene „{scene}“", $"scene “{scene}”", $"场景「{scene}」") : CategoryName(r.Category);
            _rules.Children.Add(Ui.Row($"{r.DisplayName ?? r.ProcessName}  →  {what}", del, r.ProcessName + ".exe", 8));
        }
    }

    /// <summary>Adds (or replaces) a rule for a process; returns the clean process name or null.</summary>
    private string? AddRule(string? text, AppCategory cat)
    {
        var n = (text ?? "").Trim().Replace(".exe", "", StringComparison.OrdinalIgnoreCase);
        if (n.Length == 0) return null;
        A.CustomRules.RemoveAll(x => string.Equals(x.ProcessName, n, StringComparison.OrdinalIgnoreCase));
        A.CustomRules.Add(new AppRule { ProcessName = n, Category = cat });
        Cc.Store.SaveSoon();
        FillRules();
        return n;
    }

    private Border OwnRules()
    {
        var s = new StackPanel();
        FillRules();
        s.Children.Add(_rules);
        s.Children.Add(_rulesUndo);

        // Add the current foreground app (or type a process name).
        var name = new TextBox { MinWidth = 200, ToolTip = Loc.T("Prozessname ohne .exe", "Process name without .exe", "进程名（不含 .exe）") };
        System.Windows.Automation.AutomationProperties.SetName(name, Loc.T("Prozessname", "Process name", "进程名"));
        var cat = AppCategory.Game;
        var catCombo = Ui.Combo(new[] { AppCategory.Game, AppCategory.Video, AppCategory.Music, AppCategory.Meeting }.Select(c => (c, CategoryName(c))), cat, c => cat = c, 200);
        var pick = Ui.Button(Loc.T("Zuletzt benutzte App übernehmen", "Use last app", "填入刚切出的应用"), () =>
        {
            if (Cc.AutoProfiles.LastForeign is not { } p)
            {
                _rulesUndo.Children.Clear();
                _rulesUndo.Children.Add(Ui.InfoBar(Loc.T("Noch keine andere App erkannt. Starte sie, wechsle hierher und versuche es noch einmal.",
                    "No other app seen yet. Start it, switch back here and try again.",
                    "尚未记录到其他应用。请先切到目标程序，再切回本窗口重试。")));
                return;
            }
            _rulesUndo.Children.Clear();
            if (AddRule(p, cat) is { } added)
                Ui.ShowUndo(_rulesUndo, Loc.T($"„{added}“ → {CategoryName(cat)} hinzugefügt", $"“{added}” → {CategoryName(cat)} added", $"已添加规则：「{added}」→ {CategoryName(cat)}"), () =>
                {
                    A.CustomRules.RemoveAll(x => string.Equals(x.ProcessName, added, StringComparison.OrdinalIgnoreCase));
                    Cc.Store.SaveSoon();
                    FillRules();
                });
        }, icon: Icons.Refresh);
        var add = Ui.Button(Loc.T("Hinzufügen", "Add", "添加"), () =>
        {
            if (AddRule(name.Text, cat) is not null) name.Text = "";
        }, accent: true, icon: Icons.Add);
        var row = new WrapPanel();
        name.Margin = new Thickness(0, 0, 8, 8);
        catCombo.Margin = new Thickness(0, 0, 8, 8);
        row.Children.Add(ScenesPage.WithPlaceholder(name, Loc.T("Prozessname, z. B. obs64", "Process name, e.g. obs64", "进程名，例如 obs64")));
        row.Children.Add(catCombo);
        row.Children.Add(add);
        row.Children.Add(pick);
        s.Children.Add(row);
        s.Children.Add(Ui.Text(Loc.T("Tipp: Starte die App, wechsle hierher, wähle die Kategorie und klicke auf „Zuletzt benutzte App übernehmen“.",
            "Tip: start the app, switch here, choose the category and click “Use last app”.",
            "小技巧：先打开目标应用，再切回本页选择分类并点击「填入刚切出的应用」即可。"), 12, sub: true));
        return Ui.Card(s, Loc.T("Eigene Apps", "Your own apps", "自定义应用规则"), Loc.T("Für Programme, die nicht erkannt werden.", "For programs that are not recognised.", "为未被自动识别的程序手动指定分类。"), Icons.Add);
    }

    private Border Catalog()
    {
        var search = new TextBox { MinWidth = 260, Margin = new Thickness(0, 0, 0, 10) };
        var list = new WrapPanel();
        void Fill()
        {
            list.Children.Clear();
            var q = search.Text.Trim();
            foreach (var app in AppCatalog.Apps.Where(a => q.Length == 0 || a.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).OrderBy(a => a.Category).ThenBy(a => a.Name))
            {
                var chip = new Border { CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 4, 10, 4), Margin = new Thickness(0, 0, 6, 6), BorderThickness = new Thickness(1) };
                chip.SetResourceReference(Border.BackgroundProperty, "ControlFillColorDefaultBrush");
                chip.SetResourceReference(Border.BorderBrushProperty, "ControlStrokeColorDefaultBrush");
                var sp = new StackPanel { Orientation = Orientation.Horizontal };
                var ic = Ui.Icon(CategoryIcon(app.Category), 12, Ui.TextSecondary);
                ic.Margin = new Thickness(0, 0, 6, 0);
                sp.Children.Add(ic);
                sp.Children.Add(Ui.Text(app.Name, 12.5));
                chip.Child = sp;
                list.Children.Add(chip);
            }
        }
        search.TextChanged += (_, _) => Fill();
        Fill();
        var label = Ui.Text(Loc.T("Suchen", "Search", "搜索应用"), 12, sub: true, bottom: 4);
        return Ui.Card(Ui.Stack(label, search, list), Loc.T($"Unterstützte Apps ({AppCatalog.Count})", $"Supported apps ({AppCatalog.Count})", $"内置支持的应用目录（{AppCatalog.Count}）"),
            Loc.T("Dazu kommen automatisch alle Spiele aus den bekannten Spiele-Bibliotheken.", "Plus all games from the known game libraries, automatically.", "此外还会自动识别各大游戏平台库中的所有游戏。"), Icons.Star);
    }
}
