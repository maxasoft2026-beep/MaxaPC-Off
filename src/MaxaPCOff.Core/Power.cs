using System.ComponentModel;
using System.Runtime.InteropServices;

namespace MaxaPCOff.Core;

public static class Power
{
    /// <summary>Set for tests and pictures: nothing is ever really turned off, whatever the settings say.</summary>
    public static bool Blocked => Environment.GetEnvironmentVariable("MAXAPCOFF_DRYRUN") == "1";

    public static void Run(PowerAction action, bool force)
    {
        if (Blocked) throw new InvalidOperationException("Blocked by MAXAPCOFF_DRYRUN");
        switch (action)
        {
            case PowerAction.Lock: Check(LockWorkStation()); break;
            case PowerAction.Sleep: Privilege(); Check(SetSuspendState(false, false, false)); break;
            default:
                Privilege();
                // Without "force" Windows waits for a program with an unsaved file.
                var flags = (action == PowerAction.Restart ? 0x2u : 0x8u | 0x400000u) | (force ? 0x4u : 0u);
                Check(ExitWindowsEx(flags, 0x80000000));
                break;
        }
    }

    /// <summary>Does Windows let this user turn the computer off? Only asks for the right, turns nothing off.</summary>
    public static bool Allowed() { try { Privilege(); return true; } catch (Win32Exception) { return false; } }

    private static void Check(bool ok) { if (!ok) throw new Win32Exception(); }

    private static void Privilege()
    {
        Check(OpenProcessToken(-1, 0x28, out var token));
        try
        {
            var tp = new TokenPrivileges { Count = 1, Attributes = 2 };
            Check(LookupPrivilegeValue(null, "SeShutdownPrivilege", out tp.Luid));
            Check(AdjustTokenPrivileges(token, false, ref tp, 0, 0, 0));
            if (Marshal.GetLastPInvokeError() != 0) throw new Win32Exception();
        }
        finally { CloseHandle(token); }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)] private struct TokenPrivileges { public int Count; public long Luid; public int Attributes; }
    [DllImport("user32.dll", SetLastError = true)] private static extern bool ExitWindowsEx(uint flags, uint reason);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool LockWorkStation();
    [DllImport("powrprof.dll", SetLastError = true)] private static extern bool SetSuspendState(bool hibernate, bool force, bool noWake);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool OpenProcessToken(nint process, int access, out nint token);
    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "LookupPrivilegeValueW")] private static extern bool LookupPrivilegeValue(string? system, string name, out long luid);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool AdjustTokenPrivileges(nint token, bool off, ref TokenPrivileges tp, int len, nint prev, nint ret);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(nint h);
}
