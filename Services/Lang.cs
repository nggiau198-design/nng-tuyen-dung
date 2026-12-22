using System.Globalization;

namespace WebApplication1.Services;

// Helpers for showing bilingual database content in the current UI language.
public static class Lang
{
    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");

    public static bool IsEnglish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";

    /// <summary>The English text when the site is in English and a translation exists, otherwise the Vietnamese text.</summary>
    public static string Pick(string vi, string? en) => IsEnglish && !string.IsNullOrWhiteSpace(en) ? en : vi;

    /// <summary>Short date: "Dec 31, 2027" in English, "31/12/2027" in Vietnamese.</summary>
    public static string Date(DateTime d) => IsEnglish ? d.ToString("MMM d, yyyy", En) : d.ToString("dd/MM/yyyy");
}
