using System.Text;

namespace Parlance;

/// <summary>Applies the automatic fixes Parlance is sure about. Formality and English leaks are never auto-fixed.</summary>
public static class ParlanceFixer
{
    /// <summary>Returns the text with every fixable finding applied.</summary>
    public static string Fix(string text, ParlanceOptions options) =>
        Apply(text, ParlanceAnalyzer.Analyze(text, options).Findings);

    /// <summary>Applies the replacements of <paramref name="findings"/> that belong to this text (Segment null or equal).</summary>
    public static string Apply(string text, IEnumerable<Finding> findings, string? segment = null)
    {
        var builder = new StringBuilder(text);
        var lastStart = int.MaxValue;
        foreach (var finding in findings
                     .Where(f => f.Replacement is not null && f.Segment == segment)
                     .OrderByDescending(f => f.Index))
        {
            if (finding.Index + finding.Length > lastStart)
            {
                continue; // overlaps a fix already applied
            }

            builder.Remove(finding.Index, finding.Length).Insert(finding.Index, finding.Replacement);
            lastStart = finding.Index;
        }

        return builder.ToString();
    }
}
