using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace MaxaPCOff.Core;

public readonly record struct ProcSample(string Name, double CpuSeconds, long IoBytes);

/// <summary>Looks at what the computer is doing. Two samples are needed before speeds are known.</summary>
public sealed class Watchers
{
    public const string Claude = "claude", Network = "network", Backup = "backup", Copy = "copy",
        FullScreen = "fullscreen", Updates = "updates", Remote = "remote", Vm = "vm", ProgramPrefix = "program:";
    public static readonly string[] All = { Claude, Network, Backup, Copy, Updates, Remote, FullScreen, Vm };
    public static bool OnByDefault(string id) => id != Vm;

    private const int MaxaRemotePort = 47812;
    private Dictionary<int, ProcSample>? _procs;
    private Dictionary<string, long>? _net;
    private long _stamp;
    public double Mbit { get; private set; }
    public Action<string>? Error { get; set; }

    public List<string> Sample(Settings s)
    {
        var busy = new List<string>();
        var stamp = Stopwatch.GetTimestamp();
        var sec = _stamp == 0 ? 0 : Stopwatch.GetElapsedTime(_stamp, stamp).TotalSeconds;
        var now = Try("processes", ProcessTable.Read) ?? new();
        var net = Try("network", ReadNet) ?? new();
        // A long gap (sleep, or nobody was watching) says nothing about the present.
        var rates = sec is > 1 and < 60 && _procs is not null && _net is not null;

        if (s.IsWatched(Claude) && Try("claude", () => ClaudeLog.BusySessions(ClaudeLog.DefaultDir, DateTime.UtcNow)) > 0) busy.Add(Claude);
        if (rates)
        {
            // The largest adapter only: a VPN would otherwise count the same traffic twice.
            Mbit = net.Select(p => _net!.TryGetValue(p.Key, out var b) && p.Value >= b ? (p.Value - b) * 8 / sec / 1e6 : 0).DefaultIfEmpty().Max();
            if (s.IsWatched(Network) && Mbit >= s.NetworkMbit) busy.Add(Network);
            if (s.IsWatched(Backup) && Rate(now, sec, n => n.StartsWith("MaxaBackup", StringComparison.OrdinalIgnoreCase)).Io > 1e6) busy.Add(Backup);
            if (s.IsWatched(Copy) && Rate(now, sec, n => Is(n, "explorer", "robocopy", "xcopy", "TeraCopy")).Io > 5e6) busy.Add(Copy);
            if (s.IsWatched(Updates) && Rate(now, sec, n => Is(n, "TiWorker", "msiexec", "TrustedInstaller")) is var u && (u.Cpu > 0.05 || u.Io > 1e6)) busy.Add(Updates);
        }
        if (s.IsWatched(Remote) && Try("remote", RemoteActive)) busy.Add(Remote);
        if (s.IsWatched(FullScreen) && Try("fullscreen", () => SHQueryUserNotificationState(out var q) == 0 && q is 2 or 3 or 4)) busy.Add(FullScreen);
        if (s.IsWatched(Vm) && now.Values.Any(p => Is(p.Name, "VirtualBoxVM", "VBoxHeadless", "vmware-vmx"))) busy.Add(Vm);
        foreach (var p in s.Programs.Where(p => p.On))
        {
            var name = CleanName(p.Process);
            if (p.Mode == WatchMode.Open ? now.Values.Any(x => Is(x.Name, name))
                : rates && Rate(now, sec, n => Is(n, name)) is var r && (r.Cpu > 0.05 || r.Io > 5e5)) busy.Add(ProgramPrefix + name);
        }
        _procs = now; _net = net; _stamp = stamp;
        return busy;
    }

    // Parts of Windows that also have a window. They are always open, so waiting for them would never end.
    private static readonly string[] PartsOfWindows = ["ApplicationFrameHost", "TextInputHost", "SystemSettings", "svchost", "ShellExperienceHost", "StartMenuExperienceHost", "SearchHost", "LockApp", "MaxaPC-Off"];

    /// <summary>The programs offered in "Choose…": what is open now, without parts of Windows and what is already added.</summary>
    public static List<string> Choices(IEnumerable<string> open, IEnumerable<CustomProgram> added)
    {
        var not = added.Select(p => CleanName(p.Process)).Concat(PartsOfWindows).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return open.Where(n => !not.Contains(n)).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static string CleanName(string name)
    {
        name = Path.GetFileName(name.Trim().Trim('"'));
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }

    private static bool Is(string name, params string[] any) => any.Contains(name, StringComparer.OrdinalIgnoreCase);

    private (double Cpu, double Io) Rate(Dictionary<int, ProcSample> now, double sec, Func<string, bool> match)
    {
        double cpu = 0, io = 0;
        foreach (var (id, p) in now)
        {
            if (!match(p.Name)) continue;
            // A process that has just started counts from zero.
            var old = _procs!.TryGetValue(id, out var o) && o.Name == p.Name ? o : new ProcSample(p.Name, 0, 0);
            cpu += Math.Max(0, p.CpuSeconds - old.CpuSeconds); io += Math.Max(0, p.IoBytes - old.IoBytes);
        }
        return (cpu / sec, io / sec);
    }

    private static Dictionary<string, long> ReadNet()
    {
        var d = new Dictionary<string, long>();
        foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            if (n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            { var st = n.GetIPStatistics(); d[n.Id] = st.BytesReceived + st.BytesSent; }
        return d;
    }

    private static bool RemoteActive() => GetSystemMetrics(0x1000) != 0 ||
        IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections().Any(c =>
            c.State == TcpState.Established && c.LocalEndPoint.Port == MaxaRemotePort && !System.Net.IPAddress.IsLoopback(c.RemoteEndPoint.Address));

    private T? Try<T>(string what, Func<T> f)
    {
        try { return f(); }
        catch (Exception e) { Error?.Invoke(what + ": " + e.Message); return default; }
    }

    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);
}

/// <summary>CPU time and disk traffic of all processes in one call, including services, without administrator rights.</summary>
internal static unsafe class ProcessTable
{
    [DllImport("ntdll.dll")] private static extern int NtQuerySystemInformation(int cls, void* buffer, int length, out int needed);

    [StructLayout(LayoutKind.Sequential)]
    private struct Info
    {
        public uint Next, Threads; public long WorkingSetPrivate; public uint HardFaults, ThreadsHigh; public ulong Cycles;
        public long Created, User, Kernel; public ushort NameLength, NameMax; public char* Name; public int Priority;
        public nint Pid, Parent; public uint Handles, Session; public nint Key;
        public nuint PeakVirtual, Virtual; public uint PageFaults; public nuint PeakWorkingSet, WorkingSet, QuotaPeakPaged, QuotaPaged,
            QuotaPeakNonPaged, QuotaNonPaged, PageFile, PeakPageFile, PrivatePages;
        public long ReadOps, WriteOps, OtherOps, ReadBytes, WriteBytes, OtherBytes;
    }

    public static Dictionary<int, ProcSample> Read()
    {
        var size = 1 << 20;
        while (true)
        {
            var mem = NativeMemory.Alloc((nuint)size);
            try
            {
                var rc = NtQuerySystemInformation(5, mem, size, out var needed);
                if (rc == unchecked((int)0xC0000004)) { size = Math.Max(size * 2, needed + 65536); continue; }
                if (rc != 0) throw new InvalidOperationException("NtQuerySystemInformation 0x" + rc.ToString("X8"));
                var d = new Dictionary<int, ProcSample>();
                var p = (byte*)mem;
                while (true)
                {
                    var i = (Info*)p;
                    if (i->Name != null) d[(int)i->Pid] = new ProcSample(Watchers.CleanName(new string(i->Name, 0, i->NameLength / 2)), (i->User + i->Kernel) / 1e7, i->ReadBytes + i->WriteBytes);
                    if (i->Next == 0) return d;
                    p += i->Next;
                }
            }
            finally { NativeMemory.Free(mem); }
        }
    }
}
