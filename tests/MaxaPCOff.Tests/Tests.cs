using MaxaPCOff.Core;
using Xunit;

public class EngineTests
{
    static readonly DateTime Start = new(2026, 12, 25, 20, 0, 0); // Friday
    static readonly string[] None = [], Busy = ["claude"];
    readonly Settings s = new();
    readonly State st = new();
    readonly List<string> log = new();
    readonly List<DateTime> acts = new();
    DateTime now = Start;
    Engine e;

    public EngineTests() => e = Make();
    Engine Make()
    {
        var x = new Engine(s, st);
        x.Logged += (k, _) => log.Add(k); x.Act += _ => acts.Add(now);
        return x;
    }
    void Run(DateTime to, string[]? active = null) { while (now < to) { now = now.AddSeconds(10); e.Tick(now, active ?? None); } }
    static DateTime T(int day, int h, int m) => new(2026, 12, day, h, m, 0);

    [Fact] public void Warns_then_acts_on_time()
    {
        Run(T(26, 1, 17)); Assert.Equal(Phase.Idle, e.Phase);
        Run(T(26, 1, 19)); Assert.Equal(Phase.Warning, e.Phase); Assert.Empty(acts);
        Run(T(26, 1, 30)); Assert.Equal([T(26, 1, 23)], acts); Assert.Equal(T(27, 1, 23), e.Due);
    }

    [Fact] public void Skip_is_only_for_one_night()
    {
        Run(Start.AddMinutes(1)); e.SkipNext(); e.SkipNext();
        Assert.Equal(T(27, 1, 23), e.Due);
        Run(T(27, 1, 30)); Assert.Equal([T(27, 1, 23)], acts);
    }

    [Fact] public void Skip_can_be_undone()
    {
        Run(Start.AddMinutes(1)); e.SkipNext(); e.UndoSkip();
        Run(T(26, 1, 30)); Assert.Equal([T(26, 1, 23)], acts);
    }

    [Fact] public void Skip_during_warning_stops_tonight()
    {
        Run(T(26, 1, 20)); e.SkipNext(); Assert.Equal(Phase.Idle, e.Phase);
        Run(T(27, 1, 0)); Assert.Empty(acts);
        Run(T(27, 1, 30)); Assert.Single(acts);
    }

    [Fact] public void Snooze_adds_up_and_next_night_is_normal()
    {
        Run(T(26, 1, 20)); e.Snooze(now); Assert.Equal(T(26, 1, 53), e.Due);
        e.Snooze(now); Assert.Equal(T(26, 2, 23), e.Due); Assert.True(e.IsSnoozed);
        Run(T(27, 1, 30)); Assert.Equal([T(26, 2, 23), T(27, 1, 23)], acts);
    }

    [Fact] public void Skip_and_snooze_survive_a_restart()
    {
        Run(Start.AddMinutes(1)); e.Snooze(now); e = Make(); Run(now.AddMinutes(1)); Assert.Equal(T(26, 1, 53), e.Due);
        e.SkipNext(); e = Make(); Run(now.AddMinutes(1)); Assert.Equal(T(27, 1, 23), e.Due);
    }

    [Fact] public void Waits_for_work_then_acts()
    {
        s.MaxWaitMinutes = 180; Run(T(26, 1, 20)); Run(T(26, 2, 10), Busy); Assert.Equal(Phase.Waiting, e.Phase); Assert.Empty(acts);
        Run(T(26, 2, 20)); Assert.Single(acts); Assert.InRange(acts[0], T(26, 2, 11), T(26, 2, 12));
    }

    [Fact] public void Work_that_starts_again_in_the_last_minute_is_respected()
    {
        s.MaxWaitMinutes = 180; Run(T(26, 1, 20)); Run(T(26, 2, 0), Busy); Run(now.AddSeconds(30)); Assert.Equal(Phase.Final, e.Phase);
        Run(T(26, 2, 30), Busy); Assert.Empty(acts); Assert.Equal(Phase.Waiting, e.Phase);
    }

    [Theory, InlineData(30), InlineData(60), InlineData(180)] public void Limit_chosen_by_user_acts(int minutes)
    {
        s.MaxWaitMinutes = minutes; Run(T(26, 12, 0), Busy);
        Assert.Single(acts); Assert.InRange(acts[0], T(26, 1, 24).AddMinutes(minutes), T(26, 1, 25).AddMinutes(minutes));
    }

    [Fact] public void Default_limit_is_30_minutes() { Run(T(26, 1, 52), Busy); Assert.Empty(acts); Run(T(26, 1, 55), Busy); Assert.Single(acts); }

    [Fact] public void When_done_has_no_limit() { Run(Start.AddMinutes(1)); e.StartNow(now, true); Run(T(26, 0, 30), Busy); Assert.Empty(acts); Assert.Null(e.WaitLimit); }

    [Fact] public void Limit_can_give_up_for_tonight()
    {
        s.AfterLimit = AfterLimit.SkipTonight; Run(T(26, 12, 0), Busy); Assert.Empty(acts); Assert.Contains("gaveup", log);
        Run(T(27, 1, 30)); Assert.Single(acts);
    }

    [Fact] public void No_limit_waits_all_night() { s.MaxWaitMinutes = 0; Run(T(26, 23, 0), Busy); Assert.Empty(acts); }

    [Fact] public void Time_missed_while_off_does_nothing_at_start()
    {
        Run(Start.AddMinutes(1)); now = T(26, 9, 0); e = Make(); Run(T(26, 9, 30));
        Assert.Empty(acts); Assert.Equal(T(27, 1, 23), e.Due);
    }

    [Theory, InlineData(false), InlineData(true)] public void Waking_from_sleep_never_acts_at_once(bool wasWaiting)
    {
        Run(T(26, 1, 20)); if (wasWaiting) Run(T(26, 1, 40), Busy);
        now = T(26, 8, 0); Run(T(26, 8, 30)); Assert.Empty(acts); Assert.Contains("missed", log);
    }

    [Fact] public void Days_have_their_own_times()
    {
        s.Days[6] = new() { Time = "02:30" }; s.Days[0].On = false;
        Run(T(28, 12, 0)); Assert.Equal([T(26, 2, 30), T(28, 1, 23)], acts);
    }

    [Fact] public void Disabled_or_empty_week_never_acts()
    {
        s.Enabled = false; Run(T(27, 12, 0)); Assert.Equal(Phase.Off, e.Phase); Assert.Empty(acts);
        s.Enabled = true; foreach (var d in s.Days) d.On = false; Run(T(29, 12, 0)); Assert.Empty(acts); Assert.Null(e.Due);
    }

    [Fact] public void Shut_down_when_done_keeps_tonights_plan()
    {
        Run(Start.AddMinutes(1)); e.StartNow(now, true); Run(T(25, 21, 0), Busy); Assert.Empty(acts);
        Run(T(25, 21, 10)); Assert.Single(acts); Assert.Equal(T(26, 1, 23), e.Due);
    }

    [Fact] public void Shut_down_when_done_can_be_cancelled()
    {
        Run(Start.AddMinutes(1)); e.StartNow(now, true); Run(T(25, 20, 10), Busy); e.SkipNext();
        Run(T(25, 22, 0)); Assert.Empty(acts); Assert.Equal(T(26, 1, 23), e.Due);
    }

    [Fact] public void Changing_the_time_during_warning_moves_it()
    {
        Run(T(26, 1, 20)); foreach (var d in s.Days) d.Time = "03:00";
        Run(T(26, 2, 0)); Assert.Empty(acts); Assert.Equal(Phase.Idle, e.Phase);
        Run(T(26, 3, 5)); Assert.Equal([T(26, 3, 0)], acts);
    }
}

public class OtherTests
{
    [Theory, InlineData("1:23", true), InlineData("01.23", true), InlineData("24:00", false), InlineData("1", false), InlineData("ab:cd", false), InlineData(null, false)]
    public void Times(string? t, bool ok) => Assert.Equal(ok, DayPlan.TryParse(t, out _));

    [Fact] public void Quiet_time_bridges_short_pauses()
    {
        var q = new QuietTracker(); var t = new DateTime(2026, 1, 1); q.Update(t, ["claude"]);
        Assert.Single(q.Active(t.AddMinutes(2), TimeSpan.FromMinutes(3))); Assert.Empty(q.Active(t.AddMinutes(3), TimeSpan.FromMinutes(3)));
    }

    [Theory]
    [InlineData("""{"type":"assistant","message":{"stop_reason":"end_turn","content":[]}}""", false)]
    [InlineData("""{"type":"assistant","message":{"stop_reason":"tool_use","content":[]}}""", true)]
    [InlineData("""{"type":"assistant","message":{"stop_reason":null,"content":[]}}""", true)]
    [InlineData("""{"type":"user","message":{"content":"hello"}}""", true)]
    [InlineData("""{"type":"user","message":{"content":[{"type":"text","text":"[Request interrupted by user]"}]}}""", false)]
    [InlineData("{\"type\":\"assistant\",\"message\":{\"stop_reason\":\"end_turn\"}}\n{\"type\":\"system\"}\n{broken", false)]
    [InlineData("", true)]
    public void Claude_log(string tail, bool busy) => Assert.Equal(busy, ClaudeLog.IsBusy(tail));

    [Fact] public void Old_claude_sessions_do_not_count()
    {
        var d = Directory.CreateTempSubdirectory(); var f = Path.Combine(d.FullName, "a.jsonl");
        File.WriteAllText(f, """{"type":"user","message":{"content":"x"}}""");
        Assert.Equal(1, ClaudeLog.BusySessions(d.FullName, DateTime.UtcNow)); Assert.Equal(0, ClaudeLog.BusySessions(d.FullName, DateTime.UtcNow.AddHours(2)));
        d.Delete(true);
    }

    [Fact] public void Links_to_other_folders_are_not_followed()
    {
        var d = Directory.CreateTempSubdirectory(); var other = Directory.CreateTempSubdirectory(); var p = d.CreateSubdirectory("project");
        const string busy = """{"type":"user","message":{"content":"x"}}""";
        File.WriteAllText(Path.Combine(p.FullName, "a.jsonl"), busy); File.WriteAllText(Path.Combine(other.FullName, "b.jsonl"), busy);
        var link = Path.Combine(p.FullName, "memory");
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{other.FullName}\"") { CreateNoWindow = true })!.WaitForExit();
        Assert.True(Directory.Exists(link)); Assert.Equal(1, ClaudeLog.BusySessions(d.FullName, DateTime.UtcNow));
        Directory.Delete(link); d.Delete(true); other.Delete(true);
    }

    static readonly string I18n = Path.Combine(AppContext.BaseDirectory, "i18n");
    static Dictionary<string, string> Texts(string c) => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(I18n, c + ".json")))!;

    [Fact] public void All_21_languages_are_complete()
    {
        var en = Texts("en"); Assert.Equal(21, Languages.All.Length); Assert.Equal(21, Directory.GetFiles(I18n, "*.json").Length);
        static string Marks(string s) => string.Concat(System.Text.RegularExpressions.Regex.Matches(s, @"\{\d\}").Select(m => m.Value).Order());
        foreach (var (code, _) in Languages.All)
        {
            var x = Texts(code); Assert.Equal(en.Keys.Order(), x.Keys.Order());
            foreach (var (k, v) in x) { Assert.False(string.IsNullOrWhiteSpace(v), code + " " + k); Assert.True(Marks(en[k]) == Marks(v), code + " " + k); }
        }
    }

    [Theory, InlineData("bg-BG", "bg"), InlineData("de-AT", "de"), InlineData("pt-BR", "pt-BR"), InlineData("pt-PT", "pt"), InlineData("zh-CN", "zh-CN"), InlineData("en-US", "en"), InlineData("uk-UA", "en"), InlineData("", "en")]
    public void Language_of_Windows(string windows, string expected) => Assert.Equal(expected, Languages.For(System.Globalization.CultureInfo.GetCultureInfo(windows)));

    [Fact] public void Update_signature_accepts_only_our_whole_file()
    {
        using var key = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        var pub = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()); byte[] file = [1, 2, 3];
        var sig = UpdatePackage.Sign(file, "1.2.3", key);
        Assert.Null(UpdatePackage.Check(file, sig, [pub])); Assert.NotNull(UpdatePackage.Check(file, sig, UpdatePackage.TrustedKeys));
        Assert.NotNull(UpdatePackage.Check([1, 2, 4], sig, [pub])); Assert.NotNull(UpdatePackage.Check([], sig, [pub])); Assert.NotNull(UpdatePackage.Check(file, null, [pub]));
        Assert.NotNull(UpdatePackage.Check(file, sig with { Version = "1.2.4" }, [pub]));
    }

    [Fact] public void Update_only_to_a_newer_version()
    {
        const string j = """{"apps":{"MaxaPC-Off":{"version":"1.1.0","url":"https://x/a.exe","sha256":"","size":1}}}""";
        Assert.NotNull(Updater.Parse(j, new(1, 0, 9))); Assert.Null(Updater.Parse(j, new(1, 1, 0))); Assert.Null(Updater.Parse(j.Replace("https", "http"), new(1, 0, 0))); Assert.Null(Updater.Parse("""{"apps":{}}""", new(1, 0, 0)));
    }

    [Fact] public void Damaged_settings_fall_back_and_are_kept_aside()
    {
        var d = Directory.CreateTempSubdirectory(); var st = new Store(d.FullName);
        st.Save(new Settings { Language = "bg", MaxWaitMinutes = 60 }); Assert.Equal(60, st.LoadSettings().MaxWaitMinutes);
        File.WriteAllText(Path.Combine(d.FullName, "settings.json"), "{oops"); Assert.Equal(30, st.LoadSettings().MaxWaitMinutes);
        Assert.True(File.Exists(Path.Combine(d.FullName, "settings.json.damaged"))); d.Delete(true);
    }

    [Fact] public void Choices_leave_out_windows_and_what_is_added() =>
        Assert.Equal(["chrome", "Signal"], Watchers.Choices(["Signal", "svchost", "chrome", "Chrome", "notepad", "ApplicationFrameHost", "MaxaPC-Off"], [new CustomProgram { Process = "Notepad.exe" }]));

    [Fact] public void Process_table_sees_this_process_working()
    {
        var w = new Watchers(); string? err = null; w.Error = x => err = x;
        var s = new Settings(); foreach (var id in Watchers.All) s.Watch[id] = false;
        s.Programs.Add(new() { Process = System.Diagnostics.Process.GetCurrentProcess().ProcessName + ".exe" });
        w.Sample(s); var t = System.Diagnostics.Stopwatch.StartNew(); while (t.ElapsedMilliseconds < 1500) { }
        Assert.Single(w.Sample(s)); Assert.Null(err);
    }

    [Fact] public void Windows_allows_turning_off() => Assert.True(Power.Allowed());
    [Fact] public void Real_mode_is_the_default() => Assert.False(new Settings().Trial);

    [Fact] public void Nothing_is_turned_off_in_dry_run()
    {
        Environment.SetEnvironmentVariable("MAXAPCOFF_DRYRUN", "1");
        Assert.Throws<InvalidOperationException>(() => Power.Run(PowerAction.ShutDown, true));
    }
}
