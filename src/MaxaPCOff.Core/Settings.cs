using System.Text.Json;
using System.Text.Json.Serialization;

namespace MaxaPCOff.Core;

public enum PowerAction { ShutDown, Restart, Sleep, Lock }
public enum AfterLimit { ActAnyway, SkipTonight }
public enum WatchMode { Open, Working }

public sealed class DayPlan
{
    public bool On { get; set; } = true;
    public string Time { get; set; } = "01:23";
    [JsonIgnore] public TimeSpan At => TryParse(Time, out var t) ? t : new TimeSpan(1, 23, 0);

    public static bool TryParse(string? text, out TimeSpan time)
    {
        time = default;
        var p = (text ?? "").Trim().Replace('.', ':').Split(':');
        if (p.Length != 2 || !int.TryParse(p[0], out var h) || !int.TryParse(p[1], out var m)) return false;
        if (h is < 0 or > 23 || m is < 0 or > 59) return false;
        time = new TimeSpan(h, m, 0);
        return true;
    }
}

public sealed class CustomProgram
{
    public string Process { get; set; } = "";
    public WatchMode Mode { get; set; } = WatchMode.Working;
    public bool On { get; set; } = true;
}

public sealed class Settings
{
    public string Language { get; set; } = "en";
    public bool Enabled { get; set; } = true;
    /// <summary>Everything runs as usual, but the computer is never really turned off.</summary>
    public bool Trial { get; set; }
    public bool ForceClose { get; set; }
    public PowerAction Action { get; set; } = PowerAction.ShutDown;
    /// <summary>Index = DayOfWeek (0 is Sunday).</summary>
    public DayPlan[] Days { get; set; } = NewWeek();
    public int WarnMinutes { get; set; } = 5;
    public int SnoozeMinutes { get; set; } = 30;
    /// <summary>0 = no limit.</summary>
    public int MaxWaitMinutes { get; set; } = 180;
    public AfterLimit AfterLimit { get; set; } = AfterLimit.ActAnyway;
    /// <summary>The work must be quiet for this long before it counts as finished.</summary>
    public int QuietMinutes { get; set; } = 3;
    public double NetworkMbit { get; set; } = 4;
    public Dictionary<string, bool> Watch { get; set; } = new();
    public List<CustomProgram> Programs { get; set; } = new();

    public static DayPlan[] NewWeek() => Enumerable.Range(0, 7).Select(_ => new DayPlan()).ToArray();
    public bool IsWatched(string id) => Watch.TryGetValue(id, out var on) ? on : Watchers.OnByDefault(id);

    /// <summary>Puts values from a damaged or hand-edited file back into a safe range.</summary>
    public Settings Repair()
    {
        if (Days is not { Length: 7 } || Days.Any(d => d is null)) Days = NewWeek();
        WarnMinutes = Math.Clamp(WarnMinutes, 1, 60);
        SnoozeMinutes = Math.Clamp(SnoozeMinutes, 5, 240);
        MaxWaitMinutes = Math.Clamp(MaxWaitMinutes, 0, 24 * 60);
        QuietMinutes = Math.Clamp(QuietMinutes, 1, 30);
        if (!(NetworkMbit >= 0.5 && NetworkMbit <= 1000)) NetworkMbit = 4;
        Watch ??= new(); Programs ??= new();
        Programs.RemoveAll(p => p is null || string.IsNullOrWhiteSpace(p.Process));
        if (Language is not ("bg" or "en")) Language = "en";
        return this;
    }
}

/// <summary>What must survive a restart of the program.</summary>
public sealed class State
{
    public DateTime? Handled { get; set; }
    public DateTime? Skipped { get; set; }
    public DateTime? SnoozedFrom { get; set; }
    public DateTime? SnoozedTo { get; set; }
}

public sealed record HistoryEntry(DateTime Time, string Kind, string Detail = "");

public sealed class Store
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    private readonly string _dir;
    private readonly object _lock = new();
    public string Dir => _dir;

    public Store(string dir) { _dir = dir; Directory.CreateDirectory(dir); }

    public bool HasSettings => File.Exists(Path.Combine(_dir, "settings.json"));
    public Settings LoadSettings() => Load<Settings>("settings.json").Repair();
    public void Save(Settings s) => Write("settings.json", s);
    public State LoadState() => Load<State>("state.json");
    public void Save(State s) => Write("state.json", s);

    public void Add(HistoryEntry e)
    {
        lock (_lock)
        {
            var file = Path.Combine(_dir, "history.jsonl");
            File.AppendAllText(file, JsonSerializer.Serialize(e) + "\n");
            if (new FileInfo(file).Length > 400_000)
            {
                var keep = File.ReadAllLines(file)[^1000..];
                File.WriteAllLines(file + ".new", keep);
                File.Move(file + ".new", file, true);
            }
        }
    }

    public List<HistoryEntry> History(int max = 200)
    {
        var file = Path.Combine(_dir, "history.jsonl");
        lock (_lock)
        {
            if (!File.Exists(file)) return new();
            var list = new List<HistoryEntry>();
            foreach (var line in File.ReadAllLines(file).TakeLast(max))
                try { if (JsonSerializer.Deserialize<HistoryEntry>(line) is { } e) list.Add(e); } catch (JsonException) { }
            list.Reverse();
            return list;
        }
    }

    private T Load<T>(string name) where T : new()
    {
        var file = Path.Combine(_dir, name);
        if (!File.Exists(file)) return new T();
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(file), Json) ?? new T(); }
        catch (Exception e) when (e is JsonException or IOException)
        {
            try { File.Copy(file, file + ".damaged", true); } catch (IOException) { }
            return new T();
        }
    }

    private void Write<T>(string name, T value)
    {
        lock (_lock)
        {
            var file = Path.Combine(_dir, name);
            File.WriteAllText(file + ".new", JsonSerializer.Serialize(value, Json));
            File.Move(file + ".new", file, true);
        }
    }
}
