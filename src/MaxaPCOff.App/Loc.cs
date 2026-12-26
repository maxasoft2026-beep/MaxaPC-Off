using System.Globalization;
using System.Text.Json;

namespace MaxaPCOff.App;

/// <summary>Texts from i18n\*.json, which are inside the program. A missing text is shown in English.</summary>
public static class Loc
{
    private static readonly Dictionary<string, string> English = Read("en");
    private static Dictionary<string, string> _texts = English;
    private static string _language = "en";

    public static string Language
    {
        get => _language;
        set { _language = value; _texts = value == "en" ? English : Read(value); Culture = CultureInfo.GetCultureInfo(value); }
    }

    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("en");
    public static string T(string key) => _texts.TryGetValue(key, out var t) ? t : English.TryGetValue(key, out t) ? t : key;
    public static string F(string key, params object[] a) => string.Format(T(key), a);

    public static string Day(DayOfWeek d)
    {
        var n = Culture.DateTimeFormat.GetDayName(d);
        return char.ToUpper(n[0], Culture) + n[1..];
    }

    private static Dictionary<string, string> Read(string code)
    {
        using var s = typeof(Loc).Assembly.GetManifestResourceStream($"i18n.{code}.json");
        return s is null ? new() : JsonSerializer.Deserialize<Dictionary<string, string>>(s)!;
    }
}
