using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaxaPCOff.Core;

namespace MaxaPCOff.App;

public sealed class MainWindow : Window
{
    private static readonly string[] Pages = ["home", "schedule", "exceptions", "history", "settings", "help"];
    private readonly App _a = App.Current;
    private readonly WrapPanel _nav = new() { Margin = new(20, 16, 12, 4) };
    private readonly Border _body = new(), _trial = new() { Background = new SolidColorBrush(Color.FromRgb(0x6B, 0x4A, 0x00)), Padding = new(20, 7, 20, 7) };
    private readonly Dial _dial = new() { MinHeight = 240 };
    private readonly TextBlock _note = Ui.Text("", 14, margin: new(0, 0, 0, 4)), _busy = Ui.Text("", 13, dim: true, margin: new(0, 0, 0, 14));
    private Button _snooze = null!, _skip = null!, _now = null!;
    private string _page = "home", _shown = "";

    public MainWindow()
    {
        Title = "MaxaPC-Off"; Width = 780; Height = Math.Min(740, SystemParameters.WorkArea.Height - 16); MinWidth = 640; MinHeight = 560; Background = Ui.Res("Bg"); WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Icon = BitmapFrame.Create(new Uri("pack://application:,,,/app.ico"));
        var g = new DockPanel { Background = Background }; DockPanel.SetDock(_nav, Dock.Top); DockPanel.SetDock(_trial, Dock.Top);
        g.Children.Add(_nav); g.Children.Add(_trial); g.Children.Add(_body); Content = g;
        Build();
    }

    public void Go(string page) { if (Pages.Contains(page)) { _page = page; Build(); } }
    public void HistoryChanged() { if (_page == "history") Build(); }

    private void Build()
    {
        _nav.Children.Clear();
        foreach (var p in Pages) { var r = new RadioButton { Content = Loc.T(p), GroupName = "nav", IsChecked = p == _page }; r.Click += (_, _) => Go(p); _nav.Children.Add(r); }
        _trial.Child = Ui.Text(Loc.T("trialbar"), 13);
        if (_page == "home") { _body.Child = Home(); _shown = _page; Refresh(); return; }
        var content = _page switch { "schedule" => Schedule(), "exceptions" => Exceptions(), "history" => History(), "help" => Help(), _ => SettingsPage() };
        content.Margin = new(20, 12, 20, 12);
        // The same page is only drawn again: stay at the same place, so that what was just added is seen.
        var at = _shown == _page && _body.Child is ScrollViewer old ? old.VerticalOffset : 0;
        var view = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _body.Child = view; _shown = _page; view.ScrollToVerticalOffset(at);
        Refresh();
    }

    public void Refresh()
    {
        _trial.Visibility = _a.Settings.Trial ? Visibility.Visible : Visibility.Collapsed;
        if (_page != "home") return;
        var e = _a.Engine; var now = DateTime.Now; var red = Color.FromRgb(0xFF, 0x4A, 0x44); var amber = Color.FromRgb(0xFF, 0xB0, 0x20);
        if (e.Phase == Phase.Waiting)
        {
            var part = e.WaitLimit is { } l && e.WaitStart is { } w ? Math.Round(Math.Clamp((l - now) / (l - w), 0, 1), 3) : 1;
            _dial.Set(Loc.T("waiting"), e.WaitLimit is { } x ? Loc.F("waitlimit", x.ToString("HH:mm")) : Loc.T("nolimit"), part, amber, false);
        }
        else if (e.FinalAt is { } f) _dial.Set(Span(f - now), Loc.T("finishing"), Math.Round(Math.Clamp((f - now) / Engine.FinalCountdown, 0, 1), 3), red, false);
        else if (e.Due is { } d) _dial.Set(Span(d - now), _a.StatusLine(), Math.Round(Math.Clamp((d - now) / TimeSpan.FromHours(24), 0, 1), 3), e.Phase == Phase.Warning ? amber : red, false);
        else _dial.Set(Loc.T("off"), _a.StatusLine(), 0, Color.FromRgb(0x80, 0x84, 0x90), true);
        _note.Text = e.Phase == Phase.Waiting ? Loc.F("waitingfor", App.Names(_a.Active)) : e.Skipped is { } s ? Loc.F("skippednote", s.ToString("dd.MM, HH:mm")) : e.IsSnoozed ? Loc.T("snoozednote") : " ";
        _busy.Text = _a.BusyNow.Count > 0 ? Loc.F("busynow", App.Names(_a.BusyNow)) : Loc.T("busynone");
        _snooze.IsEnabled = e.Due is not null; _skip.IsEnabled = e.Due is not null || e.Skipped is not null; _skip.Content = _a.SkipText();
    }

    private static string Span(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 48 ? Loc.F("days", (int)t.TotalDays, t.Hours) : t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t:mm\\:ss}" : t.ToString(@"m\:ss");
    }

    private Grid Home()
    {
        foreach (var x in new FrameworkElement[] { _dial, _note, _busy }) (x.Parent as Panel)?.Children.Remove(x);
        _snooze = Ui.Button(Loc.F("snooze", _a.Settings.SnoozeMinutes), () => _a.Do(() => _a.Engine.Snooze(DateTime.Now)));
        _skip = Ui.Button("", () => _a.Do(_a.ToggleSkip)); _now = Ui.Button(_a.NowText() + "…", AskNow);
        foreach (var b in new[] { _snooze, _skip, _now }) { b.FontSize = 16; b.Padding = new(20, 11, 20, 11); }
        _now.Background = Ui.Res("Red"); _now.BorderBrush = Ui.Res("Red");
        _note.TextAlignment = _busy.TextAlignment = TextAlignment.Center;
        var row = Ui.Row(_snooze, _skip, _now); row.HorizontalAlignment = HorizontalAlignment.Center;
        var g = new Grid { Margin = new(20, 4, 20, 12) };
        g.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) }); g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var low = Ui.Stack(_note, _busy, row); Grid.SetRow(low, 1); g.Children.Add(_dial); g.Children.Add(low);
        return g;
    }

    public void AskNow()
    {
        var w = new Window { Title = "MaxaPC-Off", Owner = this, Background = Ui.Res("Bg"), SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false };
        Button B(string t, Action? a) => Ui.Button(t, () => { w.Close(); if (a is not null) _a.Do(a); });
        var go = B(Loc.T("immediately"), () => _a.Engine.StartNow(DateTime.Now, false)); go.Background = Ui.Res("Red");
        var cancel = B(Loc.T("cancel"), null); cancel.IsCancel = true; cancel.IsDefault = true;
        var p = Ui.Stack(Ui.Text(Loc.T(_a.Settings.Action.ToString()) + "?", 20, bold: true), Ui.Text(_a.Settings.Trial ? Loc.T("trialbar") : Loc.T("asknow2"), 14, true, margin: new(0, 6, 0, 16)),
            Ui.Row(go, B(Loc.T("whendone"), () => _a.Engine.StartNow(DateTime.Now, true)), cancel));
        p.Margin = new(22, 18, 14, 12); w.Content = p; w.ShowDialog();
    }

    private static StackPanel Head(string t, string h) => Ui.Stack(Ui.Text(Loc.T(t), 21, bold: true), Ui.Text(Loc.T(h), 14, true, margin: new(0, 4, 0, 14)));

    private StackPanel Schedule()
    {
        var s = _a.Settings; var p = Head("sched.t", "sched.h");
        p.Children.Add(Ui.Card(Ui.Switch(Loc.T("sched.on"), s.Enabled, v => { s.Enabled = v; _a.Changed(); })));
        var list = new StackPanel(); var error = Ui.Text("", 13); error.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80));
        foreach (var i in new[] { 1, 2, 3, 4, 5, 6, 0 })
        {
            var d = s.Days[i]; var box = new TextBox { Text = d.Time, Width = 80, FontSize = 17, HorizontalContentAlignment = HorizontalAlignment.Center };
            void Take()
            {
                if (!DayPlan.TryParse(box.Text, out var t)) { error.Text = Loc.T("badtime"); box.Text = d.Time; return; }
                error.Text = ""; var n = t.ToString(@"hh\:mm"); box.Text = n; if (n != d.Time) { d.Time = n; _a.Changed(); }
            }
            box.LostKeyboardFocus += (_, _) => Take(); box.KeyDown += (_, k) => { if (k.Key == System.Windows.Input.Key.Enter) Take(); };
            var row = new DockPanel { Margin = new(0, 3, 0, 3) }; DockPanel.SetDock(box, Dock.Right); row.Children.Add(box);
            row.Children.Add(Ui.Switch(Loc.Day((DayOfWeek)i), d.On, v => { d.On = v; _a.Changed(); })); list.Children.Add(row);
        }
        list.Children.Add(error); p.Children.Add(Ui.Card(list));
        p.Children.Add(Ui.Row(Ui.Button(Loc.T("sched.all"), () => { foreach (var d in s.Days) d.Time = s.Days[1].Time; _a.Changed(); Build(); })));
        return p;
    }

    private StackPanel Exceptions()
    {
        var s = _a.Settings; var p = Head("exc.t", "exc.h"); var list = new StackPanel();
        foreach (var id in Watchers.All)
        {
            var c = Ui.Switch("", s.IsWatched(id), v => { s.Watch[id] = v; _a.Changed(); });
            c.Content = Ui.Stack(Ui.Text(App.Name(id)), Ui.Text(Loc.F("d." + id, s.NetworkMbit), 12.5, true)); list.Children.Add(c);
        }
        p.Children.Add(Ui.Card(list));

        var own = Ui.Stack(Ui.Text(Loc.T("prog.t"), 16, bold: true), Ui.Text(Loc.T("prog.h"), 13, true, margin: new(0, 2, 0, 8)));
        foreach (var x in s.Programs)
        {
            var row = new DockPanel { Margin = new(0, 2, 0, 2) };
            var right = Ui.Row(Ui.Choice(Enum.GetValues<WatchMode>().Select(m => (m, Loc.T(m.ToString()))), x.Mode, m => { x.Mode = m; _a.Changed(); }), Ui.Button(Loc.T("remove"), () => { s.Programs.Remove(x); _a.Changed(); Build(); }));
            DockPanel.SetDock(right, Dock.Right); row.Children.Add(right); row.Children.Add(Ui.Switch(x.Process, x.On, v => { x.On = v; _a.Changed(); })); own.Children.Add(row);
        }
        var name = new TextBox { Width = 220, Margin = new(0, 0, 8, 8) };
        void Add(string n) { n = Watchers.CleanName(n); if (n.Length == 0 || s.Programs.Any(q => q.Process.Equals(n, StringComparison.OrdinalIgnoreCase))) return; s.Programs.Add(new() { Process = n }); _a.Changed(); Build(); }
        name.KeyDown += (_, k) => { if (k.Key == System.Windows.Input.Key.Enter) Add(name.Text); };
        Button pick = null!;
        pick = Ui.Button(Loc.T("pick"), () =>
        {
            var m = new ContextMenu { PlacementTarget = pick, Placement = PlacementMode.Bottom, MaxHeight = 420 };
            foreach (var n in Watchers.Choices(Process.GetProcesses().Where(q => q.MainWindowHandle != 0).Select(q => q.ProcessName), s.Programs)) { var i = new MenuItem { Header = Ui.Text(n) }; System.Windows.Automation.AutomationProperties.SetName(i, n); i.Click += (_, _) => Add(n); m.Items.Add(i); }
            m.IsOpen = true;
        });
        own.Children.Add(Ui.Row(name, Ui.Button(Loc.T("add"), () => Add(name.Text)), pick)); p.Children.Add(Ui.Card(own));

        int[] ready = [30, 60, 120, 180, 300, 0];
        string Label(int m) => m == 0 ? Loc.T("unlimited") : m < 60 ? Loc.F("minutes", m) : Loc.F("hours", m / 60);
        var limit = Ui.Choice(ready.Select(m => (m, Label(m))), s.MaxWaitMinutes, m => { s.MaxWaitMinutes = m; _a.Changed(); Build(); });
        var free = Ui.Number(s.MaxWaitMinutes == 0 ? 30 : s.MaxWaitMinutes, 1, 1440, m => { s.MaxWaitMinutes = m; _a.Changed(); Build(); });
        p.Children.Add(Ui.Card(Ui.Stack(Ui.Text(Loc.T("limit.t"), 16, bold: true), Ui.Text(Loc.T("limit.h"), 13, true, margin: new(0, 2, 0, 8)), limit,
            Ui.Row(Ui.Text(Loc.T("other"), 14, true, margin: new(0, 0, 10, 0)), free),
            Ui.Text(Loc.T("after.t"), 16, bold: true, margin: new(0, 14, 0, 8)), Ui.Choice(Enum.GetValues<AfterLimit>().Select(m => (m, Loc.T(m.ToString()))), s.AfterLimit, m => { s.AfterLimit = m; _a.Changed(); }))));
        return p;
    }

    private StackPanel History()
    {
        var p = Ui.Stack(Ui.Text(Loc.T("his.t"), 21, bold: true, margin: new(0, 0, 0, 12))); var list = new StackPanel();
        foreach (var h in _a.Store.History())
        {
            var detail = h.Kind is "waiting" or "limit" ? App.Names(h.Detail.Split(", ", StringSplitOptions.RemoveEmptyEntries)) : h.Kind is "acted" or "trial" ? Loc.T(h.Detail) : h.Detail;
            var row = new DockPanel { Margin = new(0, 5, 0, 5) }; var t = Ui.Text(h.Time.ToString("dd.MM.yyyy  HH:mm"), 13, true); t.Width = 150; row.Children.Add(t); row.Children.Add(Ui.Text(h.Kind == "acted" ? detail : Loc.F("h." + h.Kind, detail))); list.Children.Add(row);
        }
        if (list.Children.Count == 0) list.Children.Add(Ui.Text(Loc.T("his.none"), 14, true));
        p.Children.Add(Ui.Card(list)); return p;
    }

    private Border Updates()
    {
        var result = Ui.Text(_a.Updater.Ready is { } r ? Loc.F("upd.ready", r.Version) : "", 13, true, margin: new(6, 0, 0, 8)); Button b = null!;
        b = Ui.Button(Loc.T("upd.check"), async () =>
        {
            b.IsEnabled = false; result.Text = Loc.T("upd.busy");
            var x = await _a.Updater.CheckAsync(true); b.IsEnabled = true;
            result.Text = x == UpdateResult.Ready ? Loc.F("upd.ready", _a.Updater.Ready?.Version ?? "") : Loc.T(x == UpdateResult.UpToDate ? "upd.none" : x == UpdateResult.Busy ? "upd.busy" : "upd.fail");
        });
        return Ui.Card(Ui.Stack(Ui.Text(Loc.T("upd.t"), 16, bold: true), Ui.Text(Loc.T("upd.h"), 13, true, margin: new(0, 2, 0, 8)), Ui.Row(b, result)));
    }

    private static void Open(string part) =>
        Process.Start(new ProcessStartInfo("https://maxasoft.app/" + (Loc.Language == "bg" ? "" : Loc.Language.ToLowerInvariant() + "/") + "windows/maxapc-off/" + part) { UseShellExecute = true })?.Dispose();

    private static StackPanel Help()
    {
        var p = Ui.Stack(Ui.Text(Loc.T("help"), 21, bold: true, margin: new(0, 0, 0, 12)));
        for (var i = 1; i <= 7; i++) p.Children.Add(Ui.Card(Ui.Stack(Ui.Text(Loc.T($"help.{i}t"), 16, bold: true, margin: new(0, 0, 0, 4)), Ui.Text(Loc.T($"help.{i}")))));
        p.Children.Add(Ui.Row(Ui.Button(Loc.T("site"), () => Open("")), Ui.Button(Loc.T("donate"), () => Open("#donate"))));
        p.Children.Add(About());
        return p;
    }

    private StackPanel SettingsPage()
    {
        var s = _a.Settings; UIElement Line(string t, UIElement x) { var d = new DockPanel { Margin = new(0, 5, 0, 5) }; DockPanel.SetDock(x, Dock.Right); d.Children.Add(x); d.Children.Add(Ui.Text(Loc.T(t))); return d; }
        return Ui.Stack(
            Ui.Card(Ui.Stack(Ui.Text(Loc.T("set.action"), 16, bold: true, margin: new(0, 0, 0, 8)), Ui.Choice(Enum.GetValues<PowerAction>().Select(x => (x, Loc.T(x.ToString()))), s.Action, x => { s.Action = x; _a.Changed(); }),
                Line("set.warn", Ui.Number(s.WarnMinutes, 1, 60, x => { s.WarnMinutes = x; _a.Changed(); })), Line("set.snooze", Ui.Number(s.SnoozeMinutes, 5, 240, x => { s.SnoozeMinutes = x; _a.Changed(); })))),
            Ui.Card(Ui.Stack(Ui.Switch(Loc.T("set.auto"), App.Autostart, v => App.Autostart = v), Ui.Switch(Loc.T("set.trial"), s.Trial, v => { s.Trial = v; _a.Changed(); }), Ui.Switch(Loc.T("set.force"), s.ForceClose, v => { s.ForceClose = v; _a.Changed(); }))),
            Ui.Card(Ui.Stack(Ui.Text(Loc.T("set.lang"), 16, bold: true, margin: new(0, 0, 0, 8)), Ui.Menu(Languages.All, s.Language, l => { s.Language = Loc.Language = l; _a.Changed(); Build(); }))),
            Updates(),
            Ui.Row(Ui.Button(Loc.T("site"), () => Open("")), Ui.Button(Loc.T("donate"), () => Open("#donate"))),
            About());
    }

    private static StackPanel About()
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 4, 0, 0) };
        var logo = new Image { Source = BitmapFrame.Create(new Uri("pack://application:,,,/maxasoft-logo-128.png")), Width = 36, Height = 36, Margin = new(0, 0, 10, 0) };
        RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        p.Children.Add(logo); p.Children.Add(Ui.Text("MaxaPC-Off " + typeof(App).Assembly.GetName().Version!.ToString(3) + " · MaxaSoft", 12.5, true));
        return p;
    }
}
