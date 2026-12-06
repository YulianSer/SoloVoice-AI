using System.Globalization;

namespace SoloVoice.Services;

public sealed record LanguageItem(string Code, string NativeTitle)
{
    public override string ToString() => NativeTitle;
}

/// <summary>
/// Full 8-language localization engine for SoloVoice AI:
/// English (en), Ukrainian (uk), Czech (cs), Russian (ru), Polish (pl), German (de), Spanish (es), French (fr).
/// </summary>
public static class Loc
{
    public static readonly IReadOnlyList<LanguageItem> SupportedLanguages =
    [
        new("en", "English"),
        new("uk", "Українська (Ukrainian)"),
        new("cs", "Čeština (Czech)"),
        new("ru", "Русский (Russian)"),
        new("pl", "Polski (Polish)"),
        new("de", "Deutsch (German)"),
        new("es", "Español (Spanish)"),
        new("fr", "Français (French)")
    ];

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
            "cs" or "cz" or "sk" => "cs",
            "ru" or "be" or "kk" => "ru",
            "pl" => "pl",
            "de" => "de",
            "es" => "es",
            "fr" => "fr",
            _ => "en"
        };
    }

    public static string T(
        string ru,
        string en,
        string uk,
        string cs,
        string? pl = null,
        string? de = null,
        string? es = null,
        string? fr = null) => CurrentCode switch
    {
        "ru" => ru,
        "uk" => uk,
        "cs" => cs,
        "pl" => pl ?? en,
        "de" => de ?? en,
        "es" => es ?? en,
        "fr" => fr ?? en,
        _ => en
    };

    public static string Pick(string ru, string en) => CurrentCode == "ru" ? ru : en;
}
