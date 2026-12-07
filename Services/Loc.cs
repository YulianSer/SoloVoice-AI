using System.Globalization;

namespace SoloVoice.Services;

public sealed record LanguageItem(string Code, string NativeTitle)
{
    public override string ToString() => NativeTitle;
}

/// <summary>
/// Full 26-language localization engine covering all 24 official European Union languages + Ukrainian + Russian.
/// </summary>
public static partial class Loc
{
    public static readonly IReadOnlyList<LanguageItem> SupportedLanguages =
    [
        new("en", "English"),
        new("uk", "Українська (Ukrainian)"),
        new("cs", "Čeština (Czech)"),
        new("sk", "Slovenčina (Slovak)"),
        new("pl", "Polski (Polish)"),
        new("de", "Deutsch (German)"),
        new("fr", "Français (French)"),
        new("es", "Español (Spanish)"),
        new("it", "Italiano (Italian)"),
        new("pt", "Português (Portuguese)"),
        new("nl", "Nederlands (Dutch)"),
        new("ro", "Română (Romanian)"),
        new("hu", "Magyar (Hungarian)"),
        new("el", "Ελληνικά (Greek)"),
        new("bg", "Български (Bulgarian)"),
        new("hr", "Hrvatski (Croatian)"),
        new("sl", "Slovenščina (Slovenian)"),
        new("lt", "Lietuvių (Lithuanian)"),
        new("lv", "Latviešu (Latvian)"),
        new("et", "Eesti (Estonian)"),
        new("fi", "Suomi (Finnish)"),
        new("sv", "Svenska (Swedish)"),
        new("da", "Dansk (Danish)"),
        new("mt", "Malti (Maltese)"),
        new("ga", "Gaeilge (Irish)"),
        new("ru", "Русский (Russian)")
    ];

    private static Dictionary<string, Dictionary<string, string>>? _catalog;
    private static Dictionary<string, Dictionary<string, string>> Catalog => _catalog ??= BuildCatalog();

    public static string CurrentCode { get; private set; } = "en";
    public static bool IsEn => CurrentCode == "en";

    public static void SetLanguage(string? code)
    {
        string raw = string.IsNullOrWhiteSpace(code)
            ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant()
            : code.Trim().ToLowerInvariant();

        if (raw.Length > 2)
            raw = raw[..2];

        CurrentCode = raw switch
        {
            "uk" or "ua" => "uk",
            "cs" or "cz" => "cs",
            "sk" => "sk",
            "pl" => "pl",
            "de" => "de",
            "fr" => "fr",
            "es" => "es",
            "it" => "it",
            "pt" => "pt",
            "nl" => "nl",
            "ro" => "ro",
            "hu" => "hu",
            "el" or "gr" => "el",
            "bg" => "bg",
            "hr" or "bs" => "hr",
            "sl" => "sl",
            "lt" => "lt",
            "lv" => "lv",
            "et" => "et",
            "fi" => "fi",
            "sv" => "sv",
            "da" => "da",
            "mt" => "mt",
            "ga" => "ga",
            "ru" or "be" or "kk" => "ru",
            _ => "en"
        };
    }

    public static string Get(string key)
    {
        if (Catalog.TryGetValue(CurrentCode, out var dict) && dict.TryGetValue(key, out var val))
            return val;
        if (Catalog.TryGetValue("en", out var enDict) && enDict.TryGetValue(key, out var enVal))
            return enVal;
        return key;
    }

    public static string Fmt(string key, params object[] args) =>
        string.Format(CultureInfo.InvariantCulture, Get(key), args);

    public static string Pick(string ru, string en) => CurrentCode == "ru" ? ru : en;

    public static bool VerifyCatalogCompleteness(out string details)
    {
        if (!Catalog.TryGetValue("en", out var enDict) || enDict.Count == 0)
        {
            details = "Missing 'en' dictionary";
            return false;
        }

        foreach (var lang in SupportedLanguages)
        {
            if (!Catalog.TryGetValue(lang.Code, out var dict))
            {
                details = $"Missing language dictionary: {lang.Code}";
                return false;
            }
            foreach (var kv in enDict)
            {
                if (!dict.TryGetValue(kv.Key, out var val) || string.IsNullOrWhiteSpace(val))
                {
                    details = $"Missing key '{kv.Key}' in language '{lang.Code}'";
                    return false;
                }
            }
        }

        details = $"OK ({SupportedLanguages.Count} languages, {enDict.Count} keys each)";
        return true;
    }

    private static Dictionary<string, Dictionary<string, string>> BuildCatalog()
    {
        var map = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        RegisterGroupA(map);
        RegisterGroupB(map);
        return map;
    }
}
