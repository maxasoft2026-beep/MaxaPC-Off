using System.Text;
using System.Text.Json;

namespace MaxaPCOff.Core;

/// <summary>
/// Is Claude Code working? Its processes use almost no CPU while it works, so the end of the session log is used.
/// Only the kind of the last event is looked at; the conversation is not kept or sent anywhere.
/// </summary>
public static class ClaudeLog
{
    public static readonly TimeSpan Stale = TimeSpan.FromMinutes(60);
    private const int Tail = 512 * 1024;

    public static string DefaultDir => Path.Combine(
        Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") is { Length: > 0 } d ? d
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude"), "projects");

    public static int BusySessions(string dir, DateTime nowUtc)
    {
        if (!Directory.Exists(dir)) return 0;
        var n = 0;
        // Links to other folders are not followed: Windows may forbid them (a program started by an installer), and one such
        // folder would end the whole check. Logs are never behind a link.
        var opt = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var f in new DirectoryInfo(dir).EnumerateFiles("*.jsonl", opt))
            try { if (nowUtc - f.LastWriteTimeUtc < Stale && IsBusy(ReadTail(f.FullName))) n++; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        return n;
    }

    /// <summary>True when the last event is anything but a finished answer. No readable event counts as busy.</summary>
    public static bool IsBusy(string tail)
    {
        var lines = tail.Split('\n');
        for (var i = lines.Length - 1; i >= 0; i--)
        {
            if (lines[i].Length < 2) continue;
            JsonDocument doc;
            try { doc = JsonDocument.Parse(lines[i]); } catch (JsonException) { continue; }
            using (doc)
            {
                var r = doc.RootElement;
                if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("type", out var t)) continue;
                var type = t.ValueKind == JsonValueKind.String ? t.GetString() : null;
                if (type is not ("user" or "assistant") || !r.TryGetProperty("message", out var m) || m.ValueKind != JsonValueKind.Object) continue;
                if (type == "assistant")
                    return !(m.TryGetProperty("stop_reason", out var s) && s.ValueKind == JsonValueKind.String && s.GetString() is "end_turn" or "stop_sequence" or "refusal");
                return !Interrupted(m);
            }
        }
        return true;
    }

    private static bool Interrupted(JsonElement message)
    {
        if (!message.TryGetProperty("content", out var c)) return false;
        const string mark = "[Request interrupted";
        if (c.ValueKind == JsonValueKind.String) return c.GetString()!.StartsWith(mark);
        if (c.ValueKind != JsonValueKind.Array) return false;
        foreach (var x in c.EnumerateArray())
            if (x.ValueKind == JsonValueKind.Object && x.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String && t.GetString()!.StartsWith(mark)) return true;
        return false;
    }

    private static string ReadTail(string file)
    {
        using var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (f.Length > Tail) f.Seek(-Tail, SeekOrigin.End);
        using var r = new StreamReader(f, Encoding.UTF8);
        return r.ReadToEnd();
    }
}
