using System.Globalization;
using Parlance.Languages;

namespace Parlance;

/// <summary>Builds a system-prompt line that states the locale rules Parlance checks, so the model gets them right first.</summary>
public static class ParlancePrompt
{
    /// <summary>Returns an English instruction block for the culture, e.g. for de-DE and formal address.</summary>
    public static string For(string culture, Formality formality = Formality.Auto) =>
        For(CultureInfo.GetCultureInfo(culture), formality);

    /// <summary>Returns an English instruction block for the culture.</summary>
    public static string For(CultureInfo culture, Formality formality = Formality.Auto)
    {
        ArgumentNullException.ThrowIfNull(culture);
        var profile = LanguageProfile.For(culture.TwoLetterISOLanguageName);
        var sample = new DateTime(2026, 12, 25);
        var lines = new List<string>
        {
            $"Write the whole answer in {culture.EnglishName}. Do not switch to English, not even for greetings or closing lines.",
        };

        if (formality != Formality.Auto && profile is not GenericProfile)
        {
            var label = formality == Formality.Formal ? profile.FormalLabel : profile.InformalLabel;
            lines.Add($"Address the reader as \"{label}\" ({formality.ToString().ToLowerInvariant()}) everywhere and never switch.");
        }
        else if (profile is not GenericProfile)
        {
            lines.Add($"Pick one form of address ({profile.FormalLabel} or {profile.InformalLabel}) and use it consistently.");
        }

        lines.Add($"Numbers: {1234567.89m.ToString("N2", culture)}. Percent: {0.5.ToString("P0", culture)}. Money: {1234.5m.ToString("C", culture)}. Dates: {sample.ToString("d", culture)} or {sample.ToString("D", culture)}.");
        lines.Add("Keep all letters with their diacritics.");
        return string.Join(Environment.NewLine, lines.Select(l => "- " + l));
    }
}
