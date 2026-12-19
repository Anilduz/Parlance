using System.Text;
using System.Text.RegularExpressions;

namespace Parlance;

/// <summary>Blanks out code, URLs, e-mail addresses and (optionally) quotes while keeping every index stable.</summary>
internal static class TextMask
{
    private static readonly Regex Fenced = new(@"```[\s\S]*?(```|$)|~~~[\s\S]*?(~~~|$)", RegexOptions.CultureInvariant);
    private static readonly Regex Inline = new(@"`[^`\n]*`", RegexOptions.CultureInvariant);
    private static readonly Regex Url = new(@"\b(?:https?://|www\.)\S+", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    private static readonly Regex Email = new(@"\b[\w.+-]+@[\w-]+\.[\w.-]+\b", RegexOptions.CultureInvariant);
    // ICU / i18next / printf / .NET placeholders: {name}, {{count}}, %s, %1$s, %(name)s
    private static readonly Regex Placeholder = new(@"\{\{[^{}\n]*\}\}|\{[^{}\n]*\}|%(?:\d+\$)?[sdif@]|%\([\w]+\)[sd]|<[^<>\n]{1,80}>", RegexOptions.CultureInvariant);
    private static readonly Regex Quoted = new("\"[^\"\\n]{1,300}\"|“[^”\\n]{1,300}”|„[^“”\\n]{1,300}[“”]|«[^»\\n]{1,300}»|‘[^’\\n]{1,300}’", RegexOptions.CultureInvariant);

    public static string Apply(string text, bool maskQuotes)
    {
        var buffer = new StringBuilder(text);
        Blank(buffer, text, Fenced);
        Blank(buffer, buffer.ToString(), Inline);
        Blank(buffer, buffer.ToString(), Url);
        Blank(buffer, buffer.ToString(), Email);
        Blank(buffer, buffer.ToString(), Placeholder, keepMarker: true);
        if (maskQuotes)
        {
            Blank(buffer, buffer.ToString(), Quoted);
        }

        return buffer.ToString();
    }

    /// <summary>Replaced placeholders keep a non-space marker so "{n}u" does not turn into a free-standing "u".</summary>
    internal const char Marker = '\u2060';

    private static void Blank(StringBuilder buffer, string current, Regex regex, bool keepMarker = false)
    {
        foreach (Match m in regex.Matches(current))
        {
            for (var i = m.Index; i < m.Index + m.Length; i++)
            {
                if (buffer[i] != '\n')
                {
                    buffer[i] = keepMarker ? Marker : ' ';
                }
            }
        }
    }
}
