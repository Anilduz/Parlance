using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Parlance.Cli;

/// <summary>Reads the translatable strings of a file as (key, text) segments.</summary>
internal static class Inputs
{
    private static readonly Regex PoEntry = new("^msgstr(?:\\[\\d+\\])?\\s+\"(.*)\"\\s*$", RegexOptions.CultureInvariant);
    private static readonly Regex CultureInName = new(@"(?:^|[._\-/\\])([a-z]{2}(?:[-_][A-Za-z]{2,4})?)(?:\.[a-z]+)$", RegexOptions.CultureInvariant);

    public static bool IsPlainText(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".txt" or ".md" or ".markdown" or "";

    public static List<(string? Key, string Text)> Read(string path, string content)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".json" => ReadJson(content),
            ".resx" => XDocument.Parse(content).Root!.Elements("data")
                .Where(d => d.Attribute("type") is null)
                .Select(d => ((string?)d.Attribute("name")?.Value, d.Element("value")?.Value ?? string.Empty))
                .ToList(),
            ".po" => content.Split('\n')
                .Select((line, i) => (Line: i + 1, Match: PoEntry.Match(line.TrimEnd('\r'))))
                .Where(x => x.Match.Success && x.Match.Groups[1].Value.Length > 0)
                .Select(x => ((string?)$"line {x.Line}", Regex.Unescape(x.Match.Groups[1].Value)))
                .ToList(),
            _ => new List<(string?, string)> { (null, content) },
        };
    }

    /// <summary>Guesses the culture from names like de.json, fr-FR.json, Strings.es.resx, messages.tr.po.</summary>
    public static CultureInfo? GuessCulture(string path)
    {
        var name = Path.GetFileName(path);
        var m = CultureInName.Match(name);
        if (!m.Success)
        {
            return null;
        }

        try
        {
            var culture = CultureInfo.GetCultureInfo(m.Groups[1].Value.Replace('_', '-'));
            return culture.ThreeLetterISOLanguageName == "ivl" ? null : culture;
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    private static List<(string?, string)> ReadJson(string content)
    {
        var result = new List<(string?, string)>();
        using var doc = JsonDocument.Parse(content, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        Walk(doc.RootElement, "$");
        return result;

        void Walk(JsonElement e, string path)
        {
            switch (e.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var p in e.EnumerateObject())
                    {
                        Walk(p.Value, path == "$" ? p.Name : path + "." + p.Name);
                    }

                    break;
                case JsonValueKind.Array:
                    var i = 0;
                    foreach (var item in e.EnumerateArray())
                    {
                        Walk(item, $"{path}[{i++}]");
                    }

                    break;
                case JsonValueKind.String:
                    result.Add((path, e.GetString() ?? string.Empty));
                    break;
            }
        }
    }
}
