namespace MaxaPCOff.Core;

public enum Phase { Off, Idle, Warning, Waiting, Final }

/// <summary>
/// Decides when to act. Has no timers and never touches Windows: Tick is called about once a second.
/// Rule: nothing happens without a warning first. A time that passed while the computer was off or asleep is skipped.
/// </summary>
public sealed class Engine
{
    public static readonly TimeSpan FinalCountdown = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan MinObserve = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan SleepGap = TimeSpan.FromMinutes(2);

    private readonly State _state;
    private DateTime? _manual, _manualSnooze, _lastTick, _waitStart, _finalAt;
    private bool _limitReached;

    public Engine(Settings settings, State state) { Settings = settings; _state = state; }

    public Settings Settings { get; }
    public Phase Phase { get; private set; } = Phase.Idle;
    /// <summary>The planned time, with any postponement.</summary>
    public DateTime? Due { get; private set; }
    public DateTime? Skipped => _state.Skipped;
    public bool IsManual => _manual is not null;
    public bool IsSnoozed => _manual is not null ? _manualSnooze is not null : _state.SnoozedTo is not null && _state.SnoozedTo == Due;
    public DateTime? FinalAt => _finalAt;
    /// <summary>"When the work is done" was chosen by hand, so it waits to the end, without a limit.</summary>
    public DateTime? WaitLimit => _manual is null && _waitStart is { } w && Settings.MaxWaitMinutes > 0 ? w.AddMinutes(Settings.MaxWaitMinutes) : null;
    public DateTime? WaitStart => _waitStart;

    public event Action<string, string>? Logged;
    public event Action? StateChanged;
    /// <summary>Time to turn the computer off.</summary>
    public event Action<PowerAction>? Act;

    public static DateTime? Next(Settings s, DateTime after)
    {
        for (var i = 0; i <= 8; i++)
        {
            var d = after.Date.AddDays(i);
            var plan = s.Days[(int)d.DayOfWeek];
            if (plan.On && d + plan.At > after) return d + plan.At;
        }
        return null;
    }

    public void Tick(DateTime now, IReadOnlyList<string> active)
    {
        if (_state.Handled is null || _state.Handled > now.AddDays(1)) { _state.Handled = now; StateChanged?.Invoke(); }
        var slept = _lastTick is { } l && now - l > SleepGap;
        _lastTick = now;
        if (slept && Phase is Phase.Warning or Phase.Waiting or Phase.Final && slept) { Finish(now, "missed"); }

        if (_state.Skipped is { } sk && now >= sk) { _state.Handled = sk; _state.Skipped = null; StateChanged?.Invoke(); }

        var due = FindDue();
        if (due != Due && Phase is Phase.Waiting or Phase.Final && due != Due) ResetPhase(); // the schedule was changed meanwhile
        Due = due;
        if (Due is null) { ResetPhase(); Phase = Settings.Enabled ? Phase.Idle : Phase.Off; return; }

        switch (Phase)
        {
            case Phase.Off:
            case Phase.Idle:
                if (_manual is null && now >= Due) { Finish(now, "missed"); Due = FindDue(); }
                else if (now >= Due.Value.AddMinutes(-Settings.WarnMinutes)) { Phase = Phase.Warning; Log("warned", Due.Value.ToString("HH:mm")); }
                else Phase = Phase.Idle;
                break;
            case Phase.Warning:
                if (now < Due.Value.AddMinutes(-Settings.WarnMinutes)) { Phase = Phase.Idle; break; }
                if (now < Due) break;
                if (active.Count == 0) { Fire(now); break; }
                _waitStart = Due; Phase = Phase.Waiting; Log("waiting", string.Join(", ", active));
                break;
            case Phase.Waiting:
                if (WaitLimit is { } limit && now >= limit)
                {
                    Log("limit", string.Join(", ", active));
                    if (Settings.AfterLimit == AfterLimit.SkipTonight) { Finish(now, "gaveup"); Due = FindDue(); break; }
                    _limitReached = true; StartFinal(now); break;
                }
                if (active.Count == 0 && now - _waitStart >= MinObserve) StartFinal(now);
                break;
            case Phase.Final:
                if (active.Count > 0 && !_limitReached) { Phase = Phase.Waiting; _finalAt = null; break; }
                if (now >= _finalAt) Fire(now);
                break;
        }
    }

    /// <summary>One time only: the schedule itself stays as it is.</summary>
    public void Snooze(DateTime now)
    {
        if (Due is null) return;
        var to = (now > Due ? now : Due.Value).AddMinutes(Settings.SnoozeMinutes);
        if (_manual is not null) _manualSnooze = to;
        else { _state.SnoozedFrom = Occurrence(); _state.SnoozedTo = to; }
        Due = to; ResetPhase();
        Log("snoozed", to.ToString("HH:mm"));
        StateChanged?.Invoke();
    }

    /// <summary>Skips only the next time. The one after it works again by itself.</summary>
    public void SkipNext()
    {
        if (_manual is not null) { ClearManual(); ResetPhase(); Due = FindDue(); Log("cancelled"); return; }
        if (Occurrence() is not { } o) return;
        // Already skipped once: a second press must not skip another night.
        if (_state.Skipped is not null) return;
        _state.Skipped = o; ClearSnooze(); ResetPhase(); Due = FindDue();
        Log("skipped", o.ToString("dd.MM HH:mm"));
        StateChanged?.Invoke();
    }

    public void UndoSkip()
    {
        if (_state.Skipped is null) return;
        _state.Skipped = null; ResetPhase(); Due = FindDue();
        Log("unskipped");
        StateChanged?.Invoke();
    }

    /// <summary>Acts now, or as soon as the watched work has finished.</summary>
    public void StartNow(DateTime now, bool waitForWork)
    {
        if (!waitForWork) { Fire(now); return; }
        ResetPhase(); _manual = now; _manualSnooze = null; Due = now; _waitStart = now; Phase = Phase.Waiting;
        Log("whenDone");
    }

    private DateTime? Occurrence()
    {
        if (!Settings.Enabled) return null;
        var o = Next(Settings, _state.Handled ?? DateTime.Now);
        return o is not null && o == _state.Skipped ? Next(Settings, o.Value) : o;
    }

    private DateTime? FindDue()
    {
        if (_manual is not null) return _manualSnooze ?? _manual;
        var o = Occurrence();
        return o is not null && o == _state.SnoozedFrom && _state.SnoozedTo is not null ? _state.SnoozedTo : o;
    }

    private void StartFinal(DateTime now) { Phase = Phase.Final; _finalAt = now + FinalCountdown; }

    private void Fire(DateTime now) { Finish(now, null); Due = FindDue(); Act?.Invoke(Settings.Action); }

    private void Finish(DateTime now, string? kind)
    {
        if (kind is not null) Log(kind, Due?.ToString("dd.MM HH:mm") ?? "");
        // A manual run far from the planned time leaves tonight's plan in place.
        if (_manual is null) { _state.Handled = Due is { } d && d > now ? d : now; ClearSnooze(); }
        ClearManual(); ResetPhase();
        StateChanged?.Invoke();
    }

    private void ClearManual() { _manual = null; _manualSnooze = null; }
    private void ClearSnooze() { _state.SnoozedFrom = null; _state.SnoozedTo = null; }
    private void ResetPhase() { Phase = Phase.Idle; _waitStart = null; _finalAt = null; _limitReached = false; }
    private void Log(string kind, string detail = "") => Logged?.Invoke(kind, detail);
}

/// <summary>Remembers when each kind of work was last seen, so that a short pause between two steps does not count as the end.</summary>
public sealed class QuietTracker
{
    private readonly Dictionary<string, DateTime> _seen = new();
    public void Update(DateTime now, IEnumerable<string> busy) { foreach (var b in busy) _seen[b] = now; }
    public List<string> Active(DateTime now, TimeSpan quiet) =>
        _seen.Where(p => now - p.Value < quiet && p.Value <= now.AddMinutes(1)).Select(p => p.Key).OrderBy(x => x).ToList();
}
