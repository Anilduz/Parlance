namespace Parlance;

/// <summary>Thrown by <see cref="ParlanceAssert"/>.</summary>
public sealed class ParlanceAssertionException : Exception
{
    /// <summary>Creates the exception.</summary>
    public ParlanceAssertionException(ParlanceReport report)
        : base($"Text does not fit {report.Culture.Name}:{Environment.NewLine}{report}") => Report = report;

    /// <summary>The report behind the failure.</summary>
    public ParlanceReport Report { get; }
}

/// <summary>Framework-neutral assertions for LLM evals and tests.</summary>
public static class ParlanceAssert
{
    /// <summary>Fails when any finding at or above <paramref name="min"/> is present.</summary>
    public static ParlanceReport Fits(string text, string culture, Formality formality = Formality.Auto, Severity min = Severity.Warning) =>
        Fits(text, new ParlanceOptions(culture) { Formality = formality }, min);

    /// <summary>Fails when any finding at or above <paramref name="min"/> is present.</summary>
    public static ParlanceReport Fits(string text, ParlanceOptions options, Severity min = Severity.Warning)
    {
        var report = ParlanceAnalyzer.Analyze(text, options);
        if (report.HasAtLeast(min))
        {
            throw new ParlanceAssertionException(report);
        }

        return report;
    }
}
