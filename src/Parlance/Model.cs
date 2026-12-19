using System.Globalization;

namespace Parlance;

/// <summary>How the text should address the reader.</summary>
public enum Formality
{
    /// <summary>Use whatever the text mostly uses and flag the minority.</summary>
    Auto,
    /// <summary>Formal address: Sie, vous, usted, Lei, u, siz.</summary>
    Formal,
    /// <summary>Informal address: du, tu, tú, tu, jij, sen.</summary>
    Informal,
}

/// <summary>Finding severity.</summary>
public enum Severity
{
    /// <summary>Worth a look; locale conventions vary in practice.</summary>
    Info,
    /// <summary>Probably wrong for the locale.</summary>
    Warning,
    /// <summary>Contradicts an explicit expectation.</summary>
    Error,
}

/// <summary>Stable rule identifiers.</summary>
public static class RuleIds
{
    /// <summary>Formal and informal address are mixed.</summary>
    public const string MixedFormality = "PL001";
    /// <summary>The text uses a different formality than the one expected.</summary>
    public const string UnexpectedFormality = "PL002";
    /// <summary>An English sentence or stock phrase leaked into non-English text.</summary>
    public const string EnglishLeak = "PL010";
    /// <summary>Number written with another locale's separators (1,234.56 in de-DE).</summary>
    public const string ForeignNumberFormat = "PL020";
    /// <summary>Percent sign on the wrong side for the locale (50% in tr-TR, %50 in de-DE).</summary>
    public const string PercentPosition = "PL021";
    /// <summary>Currency symbol on the wrong side for the locale (€12 in de-DE).</summary>
    public const string CurrencyPosition = "PL022";
    /// <summary>Date in another locale's day/month order (12/25/2026 in fr-FR).</summary>
    public const string ForeignDateOrder = "PL023";
    /// <summary>English month or weekday name in non-English text.</summary>
    public const string EnglishDateName = "PL024";
    /// <summary>A word that lost its diacritics (deja, für written as fur, Türkçe as Turkce).</summary>
    public const string MissingDiacritics = "PL030";
}

/// <summary>One problem found in a text.</summary>
/// <param name="RuleId">Rule identifier, see <see cref="RuleIds"/>.</param>
/// <param name="Severity">Severity.</param>
/// <param name="Message">Human readable explanation.</param>
/// <param name="Index">Start index in the analysed text.</param>
/// <param name="Length">Length of the offending span.</param>
/// <param name="Text">The offending span.</param>
/// <param name="Replacement">A safe automatic fix, when one exists.</param>
/// <param name="Segment">Name of the segment (file key, message number) when several texts are analysed together.</param>
public sealed record Finding(
    string RuleId,
    Severity Severity,
    string Message,
    int Index,
    int Length,
    string Text,
    string? Replacement = null,
    string? Segment = null)
{
    /// <inheritdoc />
    public override string ToString()
    {
        var where = Segment is null ? $"@{Index}" : $"{Segment}@{Index}";
        var fix = Replacement is null ? "" : $" -> \"{Replacement}\"";
        return $"{where} {Severity.ToString().ToLowerInvariant()} {RuleId}: {Message} [\"{Text}\"]{fix}";
    }
}

/// <summary>Options for <see cref="ParlanceAnalyzer"/>.</summary>
public sealed class ParlanceOptions
{
    /// <summary>Creates options for a culture.</summary>
    public ParlanceOptions(CultureInfo culture) => Culture = culture ?? throw new ArgumentNullException(nameof(culture));

    /// <summary>Creates options for a culture name such as "de-DE".</summary>
    public ParlanceOptions(string culture) : this(CultureInfo.GetCultureInfo(culture)) { }

    /// <summary>The locale the text is supposed to be written for.</summary>
    public CultureInfo Culture { get; }

    /// <summary>Expected form of address. Default <see cref="Formality.Auto"/>.</summary>
    public Formality Formality { get; set; } = Formality.Auto;

    /// <summary>Rule ids to skip.</summary>
    public ISet<string> DisabledRules { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>English words that are fine in your domain, e.g. product names.</summary>
    public ISet<string> AllowedEnglishWords { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Skip text in quotes ("...", “...”, «...», „...“) so quoted user input is not judged. Default true.</summary>
    public bool IgnoreQuoted { get; set; } = true;

    internal bool IsEnabled(string ruleId) => !DisabledRules.Contains(ruleId);
}

/// <summary>Result of an analysis.</summary>
public sealed class ParlanceReport
{
    internal ParlanceReport(CultureInfo culture, IReadOnlyList<Finding> findings, int formal, int informal)
    {
        Culture = culture;
        Findings = findings;
        FormalMarkers = formal;
        InformalMarkers = informal;
    }

    /// <summary>The culture the text was checked against.</summary>
    public CultureInfo Culture { get; }

    /// <summary>All findings ordered by segment and position.</summary>
    public IReadOnlyList<Finding> Findings { get; }

    /// <summary>Number of formal address markers seen (Sie, vous, usted...).</summary>
    public int FormalMarkers { get; }

    /// <summary>Number of informal address markers seen (du, tu, tú...).</summary>
    public int InformalMarkers { get; }

    /// <summary>The form of address the text mostly uses, or null when none was seen.</summary>
    public Formality? DetectedFormality =>
        FormalMarkers == 0 && InformalMarkers == 0 ? null
        : InformalMarkers > FormalMarkers ? Formality.Informal : Formality.Formal;

    /// <summary>True when there are no findings.</summary>
    public bool IsClean => Findings.Count == 0;

    /// <summary>True when any finding is at or above <paramref name="min"/>.</summary>
    public bool HasAtLeast(Severity min) => Findings.Any(f => f.Severity >= min);

    /// <inheritdoc />
    public override string ToString() =>
        IsClean ? $"Parlance ({Culture.Name}): clean" : string.Join(Environment.NewLine, Findings.Select(f => f.ToString()));
}
