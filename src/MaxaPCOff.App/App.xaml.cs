using System.IO;
using System.Windows;
using System.Windows.Threading;
using MaxaPCOff.Core;
using WF = System.Windows.Forms;

namespace MaxaPCOff.App;

public partial class App : Application
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "MaxaPC-Off";
    public static new App Current => (App)Application.Current;
    public Settings Settings { get; private set; } = null!;
    public Engine Engine { get; private set; } = null!;
    public Store Store { get; private set; } = null!;
    public List<string> BusyNow { get; private set; } = new();
    public List<string> Active { get; private set; } = new();

    private readonly Watchers _watchers = new();
    private readonly QuietTracker _quiet = new();
    private Mutex? _single; private WF.NotifyIcon? _tray; private MainWindow? _main; private WarnWindow? _warn;
    public Updater Updater { get; private set; } = null!;
    private DateTime _nextUpdateCheck = DateTime.Now.AddMinutes(Random.Shared.Next(1, 10));
    private bool _sampling, _exiting; private DateTime _lastSample; private Phase _shownPhase; private string? _lastError;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        string? Arg(string n) { var i = Array.IndexOf(e.Args, n); return i >= 0 && i + 1 < e.Args.Length ? e.Args[i + 1] : null; }
        var data = Arg("--data");
        // Used by the installer: asks the running program to close by itself.
        if (e.Args.Contains("--exit")) { try { using var ev = EventWaitHandle.OpenExisting(@"Local\MaxaPC-Off.Exit"); ev.Set(); } catch (WaitHandleCannotBeOpenedException) { } Shutdown(); return; }
        _single = new Mutex(true, @"Local\MaxaPC-Off" + (data is null ? "" : data.GetHashCode()), out var first);
        if (!first && data is null) { try { using var ev = EventWaitHandle.OpenExisting(@"Local\MaxaPC-Off.Show"); ev.Set(); } catch (WaitHandleCannotBeOpenedException) { } Shutdown(); return; }

        Store = new Store(data ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MaxaPC-Off"));
        DispatcherUnhandledException += (_, x) => { Error(x.Exception.ToString()); x.Handled = true; };
        SessionEnding += (_, _) => _exiting = true; // Windows is closing: never hold it back by hiding the window instead
        if (!Power.Allowed()) Error("Windows does not allow this user to turn the computer off.");
        _watchers.Error = Error;
        var firstStart = !Store.HasSettings;
        Settings = Store.LoadSettings();
        if (firstStart) Settings.Language = Languages.For(System.Globalization.CultureInfo.CurrentUICulture);
        if (Arg("--lang") is { } l) Settings.Language = l;
        Settings.Repair(); Loc.Language = Settings.Language; Store.Save(Settings);
        var state = Store.LoadState();
        Engine = new Engine(Settings, state);
        Engine.Logged += (k, d) => { Store.Add(new(DateTime.Now, k, d)); _main?.HistoryChanged(); };
        Engine.StateChanged += () => Store.Save(state);
        Engine.Act += Act;

        var version = typeof(App).Assembly.GetName().Version!;
        // For testing the updates: only an address on this computer, and the file must still be signed by us.
        var testUrl = Uri.TryCreate(Arg("--versions"), UriKind.Absolute, out var u) && u.IsLoopback ? u.ToString() : null;
        Updater = new Updater(Path.Combine(Store.Dir, "update"), AppContext.BaseDirectory.TrimEnd('\\'), new Version(version.Major, version.Minor, version.Build), Error, testUrl);
        if (testUrl is not null) _nextUpdateCheck = DateTime.Now;
        _updates = data is null;
        if (_updates) Updater.FindPending();

        CreateTray();
        _main = new MainWindow();
        _main.Closing += (_, c) => { if (!_exiting) { c.Cancel = true; _main.Hide(); } };
        var timer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => Tick(); timer.Start(); Tick();
        if (!e.Args.Contains("--tray")) ShowMain(Arg("--page"));
        if (data is null)
        {
            var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MaxaPC-Off.Show");
            var exit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MaxaPC-Off.Exit");
            Updater.MarkStarted();
            new Thread(() => { while (WaitHandle.WaitAny([show, exit]) == 0) Dispatcher.BeginInvoke(() => ShowMain()); Dispatcher.BeginInvoke(Exit); }) { IsBackground = true }.Start();
        }
        if (Arg("--shot") is { } shot)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(double.Parse(Arg("--after") ?? "9", System.Globalization.CultureInfo.InvariantCulture)) };
            t.Tick += (_, _) => { t.Stop(); _main.Save(shot); _warn?.Save(shot.Replace(".png", "-warn.png")); Exit(); }; t.Start();
        }
    }

    private void Tick()
    {
        var now = DateTime.Now;
        // Watching starts before the time, so that the speeds are known when it comes. Otherwise only while the window is open.
        var needed = Engine.Phase is Phase.Warning or Phase.Waiting or Phase.Final || _main is { IsVisible: true, WindowState: not WindowState.Minimized };
        if (needed && !_sampling && (now - _lastSample).Duration() > TimeSpan.FromSeconds(5)) _ = SampleAsync();
        Active = _quiet.Active(now, TimeSpan.FromMinutes(Settings.QuietMinutes));
        Active.RemoveAll(a => !StillWatched(a));
        Engine.Tick(now, Active);
        Refresh();
        if (_updates) Update(now);
    }

    private bool _updates;

    /// <summary>Quietly, only while the window is closed and nothing is going to happen soon.</summary>
    private void Update(DateTime now)
    {
        if (now > _nextUpdateCheck) { _nextUpdateCheck = now.AddHours(1); _ = Updater.CheckAsync(false); }
        if (Updater.Ready is null || _main is { IsVisible: true } || Engine.IsManual || Engine.Phase is not (Phase.Idle or Phase.Off)) return;
        if (Engine.Due is { } due && due - now < TimeSpan.FromMinutes(30)) return;
        if (Updater.Apply()) Exit();
    }

    private bool StillWatched(string id) => id.StartsWith(Watchers.ProgramPrefix)
        ? Settings.Programs.Any(p => p.On && Watchers.ProgramPrefix + Watchers.CleanName(p.Process) == id) : Settings.IsWatched(id);

    private async Task SampleAsync()
    {
        _sampling = true;
        try { BusyNow = await Task.Run(() => _watchers.Sample(Settings)); _quiet.Update(DateTime.Now, BusyNow); }
        catch (Exception e) { Error(e.ToString()); }
        finally { _lastSample = DateTime.Now; _sampling = false; }
    }

    public void Refresh()
    {
        if (_main is { IsVisible: true }) _main.Refresh();
        var p = Engine.Phase;
        if (p != _shownPhase)
        {
            _shownPhase = p;
            _warn?.Close(); _warn = null;
            if (p is Phase.Warning or Phase.Final) { _warn = new WarnWindow(); _warn.Show(); }
        }
        _warn?.Refresh();
        if (_tray is not null)
        {
            var t = "MaxaPC-Off – " + StatusLine(); _tray.Text = t.Length > 120 ? t[..120] : t;
        }
    }

    public string StatusLine()
    {
        if (Engine.Phase == Phase.Waiting) return Loc.F("waitingfor", Names(Active));
        if (Engine.Due is not { } d) return Loc.T(Settings.Enabled ? "noplan" : "offhint");
        return $"{Loc.T(Settings.Action.ToString())}: {DayName(d)}, {d:HH:mm}";
    }

    public static string DayName(DateTime d) => (d.Date - DateTime.Today).Days switch { 0 => Loc.T("today"), 1 => Loc.T("tomorrow"), _ => Loc.Day(d.DayOfWeek) };
    public static string Name(string id) => id.StartsWith(Watchers.ProgramPrefix) ? id[Watchers.ProgramPrefix.Length..] : id == Watchers.Claude ? "Claude Code" : Loc.T("w." + id);
    public static string Names(IEnumerable<string> ids) => string.Join(", ", ids.Select(Name));

    private void Act(PowerAction action)
    {
        if (Settings.Trial || Power.Blocked)
        {
            Store.Add(new(DateTime.Now, "trial", action.ToString())); _main?.HistoryChanged();
            _tray?.ShowBalloonTip(8000, "MaxaPC-Off", Loc.T("trialdone"), WF.ToolTipIcon.Info);
            return;
        }
        Store.Add(new(DateTime.Now, "acted", action.ToString()));
        try { Power.Run(action, Settings.ForceClose); }
        catch (Exception e) { Store.Add(new(DateTime.Now, "failed", e.Message)); Error(e.ToString()); return; }
        if (action is PowerAction.ShutDown or PowerAction.Restart)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMinutes(3) };
            t.Tick += (_, _) => { t.Stop(); Store.Add(new(DateTime.Now, "stillon")); _main?.HistoryChanged(); }; t.Start();
        }
    }

    private void CreateTray()
    {
        using var s = GetResourceStream(new Uri("pack://application:,,,/app.ico")).Stream;
        _tray = new WF.NotifyIcon { Icon = new System.Drawing.Icon(s, WF.SystemInformation.SmallIconSize), Text = "MaxaPC-Off", Visible = true, ContextMenuStrip = new WF.ContextMenuStrip() };
        _tray.MouseClick += (_, m) => { if (m.Button == WF.MouseButtons.Left) ShowMain(); };
        _tray.ContextMenuStrip.Opening += (_, c) =>
        {
            var i = _tray.ContextMenuStrip.Items; i.Clear(); c.Cancel = false;
            i.Add(new WF.ToolStripMenuItem(StatusLine()) { Enabled = false }); i.Add(new WF.ToolStripSeparator());
            i.Add(Loc.T("open"), null, (_, _) => ShowMain());
            var due = Engine.Due is not null;
            i.Add(new WF.ToolStripMenuItem(Loc.F("snooze", Settings.SnoozeMinutes), null, (_, _) => Do(() => Engine.Snooze(DateTime.Now))) { Enabled = due });
            i.Add(new WF.ToolStripMenuItem(SkipText(), null, (_, _) => Do(ToggleSkip)) { Enabled = due || Engine.Skipped is not null });
            i.Add(NowText() + "…", null, (_, _) => { ShowMain("home"); _main!.AskNow(); });
            i.Add(new WF.ToolStripSeparator()); i.Add(Loc.T("exit"), null, (_, _) => Exit());
        };
    }

    public string SkipText() => Loc.T(Engine.IsManual ? "cancel" : Engine.Skipped is not null ? "undoskip" : "skip");
    public string NowText() => Loc.T(Settings.Action == PowerAction.ShutDown ? "now" : "now." + Settings.Action);
    public void ToggleSkip() { if (!Engine.IsManual && Engine.Skipped is not null) Engine.UndoSkip(); else Engine.SkipNext(); }
    public void Do(Action a) { a(); Tick(); }
    public void Changed() { Store.Save(Settings); Tick(); }

    public void ShowMain(string? page = null)
    {
        _main!.Show(); if (_main.WindowState == WindowState.Minimized) _main.WindowState = WindowState.Normal;
        if (page is not null) _main.Go(page); _main.Activate(); Tick();
    }

    public new void Exit() { _exiting = true; if (_tray is not null) { _tray.Visible = false; _tray.Dispose(); } Shutdown(); }

    public static bool Autostart
    {
        get { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue(RunName) is string; }
        set
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) k.SetValue(RunName, $"\"{Environment.ProcessPath}\" --tray"); else k.DeleteValue(RunName, false);
        }
    }

    private void Error(string text)
    {
        if (text == _lastError) return; _lastError = text;
        try { File.AppendAllText(Path.Combine(Store.Dir, "errors.log"), $"{DateTime.Now:s} {text}\n"); } catch (IOException) { }
    }
}
