namespace MaxaPCOff.Core;

public static class Languages
{
    /// <summary>Code and name in the language itself, in the order of the menu. English is first and the default.</summary>
    public static readonly (string Code, string Name)[] All =
    [
        ("en", "English"), ("bg", "Български"), ("de", "Deutsch"), ("fr", "Français"), ("es", "Español"), ("it", "Italiano"), ("pt", "Português"),
        ("pt-BR", "Português (Brasil)"), ("nl", "Nederlands"), ("pl", "Polski"), ("cs", "Čeština"), ("hu", "Magyar"), ("ro", "Română"), ("ru", "Русский"),
        ("el", "Ελληνικά"), ("tr", "Türkçe"), ("sv", "Svenska"), ("ja", "日本語"), ("ko", "한국어"), ("zh-CN", "简体中文"), ("id", "Bahasa Indonesia"),
    ];
    /// <summary>The language of Windows, if the program has it; otherwise English.</summary>
    public static string For(System.Globalization.CultureInfo c)
    {
        for (; c.Name.Length > 0; c = c.Parent)
            foreach (var l in All)
                if (l.Code.Equals(c.Name, StringComparison.OrdinalIgnoreCase)) return l.Code;
        return "en";
    }

    public static bool Known(string? code) => All.Any(l => l.Code == code);
}
