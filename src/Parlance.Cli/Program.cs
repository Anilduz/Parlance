using System.Globalization;
using System.Text.Json;
using Parlance;
using Parlance.Cli;

const string Usage = """
    parlance - check text against the conventions of a locale

    usage: parlance <file|dir|-> [...] [options]

      -c, --culture <name>       de-DE, fr-FR, tr-TR ... (default: guessed from file name, e.g. de.json)
      -f, --formality <value>    auto | formal | informal (default: auto)
          --min-severity <value> info | warning | error; exit code 1 at or above it (default: warning)
          --fix                  apply safe fixes in place (.txt and .md only)
          --json                 machine readable output
      -h, --help

    Reads .json (all string values), .resx, .po (msgstr), .md and .txt. Directories are searched for these files.
    Formality is decided per file, so one informal string among formal ones is found.
    """;

var files = new List<string>();
string? cultureName = null;
var formality = Formality.Auto;
var minSeverity = Severity.Warning;
var fix = false;
var json = false;

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "-h" or "--help":
            Console.WriteLine(Usage);
            return 0;
        case "-c" or "--culture":
            cultureName = Next();
            break;
        case "-f" or "--formality":
            formality = Enum.Parse<Formality>(Next(), ignoreCase: true);
            break;
        case "--min-severity":
            minSeverity = Enum.Parse<Severity>(Next(), ignoreCase: true);
            break;
        case "--fix":
            fix = true;
            break;
        case "--json":
            json = true;
            break;
        default:
            files.Add(args[i]);
            break;
    }

    string Next() => ++i < args.Length ? args[i] : throw new ArgumentException($"{args[i - 1]} needs a value");
}

if (files.Count == 0)
{
    Console.Error.WriteLine(Usage);
    return 2;
}

var extensions = new[] { ".json", ".resx", ".po", ".md", ".txt" };
var inputs = files.SelectMany(f => Directory.Exists(f)
        ? Directory.EnumerateFiles(f, "*", SearchOption.AllDirectories).Where(p => extensions.Contains(Path.GetExtension(p).ToLowerInvariant()))
        : new[] { f })
    .ToList();

var failed = false;
var jsonResults = new List<object>();

foreach (var path in inputs)
{
    if (path != "-" && !File.Exists(path))
    {
        Console.Error.WriteLine($"{path}: file not found");
        failed = true;
        continue;
    }

    var content = path == "-" ? Console.In.ReadToEnd() : File.ReadAllText(path);
    var culture = cultureName is not null ? CultureInfo.GetCultureInfo(cultureName) : Inputs.GuessCulture(path);
    if (culture is null)
    {
        Console.Error.WriteLine($"{path}: cannot tell the culture from the file name; pass --culture");
        failed = true;
        continue;
    }

    var options = new ParlanceOptions(culture) { Formality = formality };
    var segments = Inputs.Read(path, content);
    var report = ParlanceAnalyzer.Analyze(segments, options);

    if (fix && path != "-" && Inputs.IsPlainText(path) && report.Findings.Any(f => f.Replacement is not null))
    {
        File.WriteAllText(path, ParlanceFixer.Apply(content, report.Findings));
        report = ParlanceAnalyzer.Analyze(Inputs.Read(path, File.ReadAllText(path)), options);
    }

    failed |= report.HasAtLeast(minSeverity);

    if (json)
    {
        jsonResults.Add(new
        {
            file = path,
            culture = culture.Name,
            formal = report.FormalMarkers,
            informal = report.InformalMarkers,
            findings = report.Findings.Select(f => new { rule = f.RuleId, severity = f.Severity.ToString().ToLowerInvariant(), key = f.Segment, index = f.Index, text = f.Text, message = f.Message, fix = f.Replacement }),
        });
        continue;
    }

    foreach (var f in report.Findings.Where(f => f.Severity >= Severity.Info))
    {
        var where = f.Segment is null ? Position(content, f.Index) : f.Segment;
        Console.WriteLine($"{path}({where}): {f.Severity.ToString().ToLowerInvariant()} {f.RuleId}: {f.Message}");
    }

    if (report.FormalMarkers + report.InformalMarkers > 0)
    {
        Console.WriteLine($"{path}: {culture.Name}, formal markers {report.FormalMarkers}, informal markers {report.InformalMarkers}, findings {report.Findings.Count}");
    }
}

if (json)
{
    Console.WriteLine(JsonSerializer.Serialize(jsonResults, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
}

return failed ? 1 : 0;

static string Position(string text, int index)
{
    var line = 1;
    var col = 1;
    for (var i = 0; i < index && i < text.Length; i++)
    {
        if (text[i] == '\n')
        {
            line++;
            col = 1;
        }
        else
        {
            col++;
        }
    }

    return $"{line},{col}";
}
