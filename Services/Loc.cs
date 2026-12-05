using System.Globalization;

namespace SoloVoice.Services;

/// <summary>
/// Clean, professional bilingual (Russian / English) localization strings for SoloVoice AI.
/// </summary>
public static class Loc
{
    public static bool IsEn { get; private set; }

    public static void SetLanguage(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            string ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            IsEn = ui != "ru" && ui != "be" && ui != "uk" && ui != "kk";
        }
        else
        {
            IsEn = code.StartsWith("en", StringComparison.OrdinalIgnoreCase);
        }
    }

    public static string CurrentCode => IsEn ? "en" : "ru";

    public static string Pick(string ru, string en) => IsEn ? en : ru;
}
