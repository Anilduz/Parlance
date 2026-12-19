using System.Globalization;
using System.Text.RegularExpressions;
using Parlance.Languages;

namespace Parlance;

/// <summary>Checks text against the conventions of a locale.</summary>
public static class ParlanceAnalyzer
{
    private static readonly Regex WordRegex = new(@"\p{L}[\p{L}\p{M}]*(?:['’·‧]\p{L}[\p{L}\p{M}]*)*", RegexOptions.CultureInvariant);
    private static readonly Regex SentenceRegex = new(@"[^.!?\n]+[.!?]*", RegexOptions.CultureInvariant);

    private static readonly HashSet<string> EnglishFunctionWords = new(StringComparer.Ordinal)
    {
        "the", "and", "you", "your", "with", "this", "that", "these", "those", "please", "have", "has", "are", "is",
        "of", "to", "for", "it", "be", "can", "would", "should", "here", "there", "which", "what", "from", "by", "not",
        "but", "or", "if", "my", "we", "our", "they", "their", "sure", "let", "me", "will", "was", "were", "been", "an",
        "in", "on", "at", "as", "so", "do", "does", "i",
    };

    private static readonly Regex EnglishStockPhrase = new(
        @"\b(?:Sure|Certainly|Of course|Absolutely|Great question)!|\b(?:Here is|Here's|Here are) (?:the|a|an|your)\b|\bI hope this helps\b|\bLet me know if\b|\bAs an AI(?: language model)?\b|\bFeel free to\b",
        RegexOptions.CultureInvariant);

    private static readonly string[] EnglishMonths =
        { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

    private static readonly string[] EnglishDays =
        { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };

    /// <summary>Checks one text.</summary>
    public static ParlanceReport Analyze(string text, ParlanceOptions options) =>
        Analyze(new[] { (Segment: (string?)null, Text: text) }, options);

    /// <summary>Checks one text for a culture name such as "de-DE".</summary>
    public static ParlanceReport Analyze(string text, string culture, Formality formality = Formality.Auto) =>
        Analyze(text, new ParlanceOptions(culture) { Formality = formality });

    /// <summary>
    /// Checks several texts as one body, for example every string in a localization file or every assistant turn
    /// in a conversation. Formality is decided across all of them, so one "du" among fifty "Sie" strings is found.
    /// </summary>
    public static ParlanceReport Analyze(IEnumerable<(string? Segment, string Text)> segments, ParlanceOptions options)
    {
        ArgumentNullException.ThrowIfNull(segments);
        ArgumentNullException.ThrowIfNull(options);

        var culture = options.Culture;
        var language = culture.TwoLetterISOLanguageName;
        var profile = LanguageProfile.For(language);
        var findings = new List<Finding>();
        var markers = new List<(Formality Kind, Token Token, string? Segment)>();

        foreach (var (segment, text) in segments)
        {
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            var masked = TextMask.Apply(text, options.IgnoreQuoted);
            var tokens = Tokenize(masked, culture);

            foreach (var token in tokens)
            {
                if (!token.Glued && profile.Classify(token) is { } kind)
                {
                    markers.Add((kind, token, segment));
                }

                if (options.IsEnabled(RuleIds.MissingDiacritics) && !token.Glued && !IsHyphenated(masked, token) &&
                    profile.Diacritics.TryGetValue(token.Lower, out var fixedWord))
                {
                    findings.Add(new Finding(
                        RuleIds.MissingDiacritics, Severity.Warning,
                        $"'{token.Text}' is missing its diacritics; write '{MatchCase(token.Text, fixedWord)}'",
                        token.Index, token.Text.Length, token.Text, MatchCase(token.Text, fixedWord), segment));
                }
            }

            if (language != "en")
            {
                if (options.IsEnabled(RuleIds.EnglishLeak))
                {
                    FindEnglish(masked, culture, profile, options, segment, findings);
                }

                if (options.IsEnabled(RuleIds.EnglishDateName))
                {
                    FindEnglishDateNames(tokens, culture, segment, findings);
                }
            }

            if (options.IsEnabled(RuleIds.ForeignNumberFormat))
            {
                FindForeignNumbers(masked, culture, segment, findings);
            }

            if (options.IsEnabled(RuleIds.PercentPosition))
            {
                FindPercent(masked, culture, segment, findings);
            }

            if (options.IsEnabled(RuleIds.CurrencyPosition))
            {
                FindCurrency(masked, culture, segment, findings);
            }

            if (options.IsEnabled(RuleIds.ForeignDateOrder))
            {
                FindDates(masked, culture, segment, findings);
            }
        }

        var formal = markers.Count(m => m.Kind == Formality.Formal);
        var informal = markers.Count - formal;
        AddFormalityFindings(markers, formal, informal, profile, options, findings);

        var ordered = findings
            .OrderBy(f => f.Segment, StringComparer.Ordinal)
            .ThenBy(f => f.Index)
            .ToList();
        return new ParlanceReport(culture, ordered, formal, informal);
    }

    private static List<Token> Tokenize(string masked, CultureInfo culture)
    {
        var tokens = new List<Token>();
        string? previous = null;
        foreach (Match m in WordRegex.Matches(masked))
        {
            var lower = m.Value.ToLower(culture);
            var glued = m.Index > 0 && (char.IsLetterOrDigit(masked[m.Index - 1]) || masked[m.Index - 1] == TextMask.Marker);
            tokens.Add(new Token(m.Value, lower, m.Index, IsSentenceStart(masked, m.Index), previous, glued));
            previous = lower;
        }

        return tokens;
    }

    private static bool IsModulo(string text, Match m)
    {
        var percent = text.IndexOf('%', m.Index, m.Length);
        return percent >= 2 && percent + 1 < text.Length &&
               text[percent - 1] == ' ' && text[percent + 1] == ' ' &&
               (char.IsLetterOrDigit(text[percent - 2]) || text[percent - 2] is ')' or ']');
    }

    private static bool IsHyphenated(string text, in Token token)
    {
        var end = token.Index + token.Text.Length;
        return (token.Index > 0 && text[token.Index - 1] is '-' or '_' or '/' or '.') ||
               (end < text.Length && text[end] is '-' or '_' or '/');
    }

    private static bool IsSentenceStart(string text, int index)
    {
        for (var i = index - 1; i >= 0; i--)
        {
            var c = text[i];
            if (c == '\n')
            {
                return true;
            }

            if (char.IsWhiteSpace(c) || c is '*' or '_' or '#' or '>' or '-' or '•' or '(' or '"' or '“' or '„' or '«' or '\'')
            {
                continue;
            }

            return c is '.' or '!' or '?' or ':' or ';' || char.IsDigit(c);
        }

        return true;
    }

    private static void AddFormalityFindings(
        List<(Formality Kind, Token Token, string? Segment)> markers,
        int formal,
        int informal,
        LanguageProfile profile,
        ParlanceOptions options,
        List<Finding> findings)
    {
        if (markers.Count == 0)
        {
            return;
        }

        string Label(Formality f) => f == Formality.Formal ? profile.FormalLabel : profile.InformalLabel;
        var counts = $"{profile.FormalLabel}: {formal}, {profile.InformalLabel}: {informal}";

        if (options.Formality != Formality.Auto)
        {
            if (!options.IsEnabled(RuleIds.UnexpectedFormality))
            {
                return;
            }

            foreach (var (kind, token, segment) in markers.Where(m => m.Kind != options.Formality))
            {
                findings.Add(new Finding(
                    RuleIds.UnexpectedFormality, Severity.Error,
                    $"'{token.Text}' addresses the reader with {Label(kind)}, but {Label(options.Formality)} was expected ({counts})",
                    token.Index, token.Text.Length, token.Text, Segment: segment));
            }

            return;
        }

        if (formal == 0 || informal == 0 || !options.IsEnabled(RuleIds.MixedFormality))
        {
            return;
        }

        // Majority wins; on a tie the formal form is kept, the safer default for product text.
        var minority = informal >= formal && informal != formal ? Formality.Formal : Formality.Informal;
        foreach (var (kind, token, segment) in markers.Where(m => m.Kind == minority))
        {
            findings.Add(new Finding(
                RuleIds.MixedFormality, Severity.Warning,
                $"'{token.Text}' switches to {Label(kind)} in text that mostly uses {Label(minority == Formality.Formal ? Formality.Informal : Formality.Formal)} ({counts})",
                token.Index, token.Text.Length, token.Text, Segment: segment));
        }
    }

    private static void FindEnglish(string masked, CultureInfo culture, LanguageProfile profile, ParlanceOptions options, string? segment, List<Finding> findings)
    {
        foreach (Match phrase in EnglishStockPhrase.Matches(masked))
        {
            findings.Add(new Finding(
                RuleIds.EnglishLeak, Severity.Warning,
                $"English stock phrase in {culture.EnglishName} text",
                phrase.Index, phrase.Length, phrase.Value, Segment: segment));
        }

        foreach (Match sentence in SentenceRegex.Matches(masked))
        {
            var words = WordRegex.Matches(sentence.Value).Select(w => w.Value).ToList();
            if (words.Count < 4)
            {
                continue;
            }

            var english = words.Count(w =>
            {
                var lower = w.ToLowerInvariant();
                return EnglishFunctionWords.Contains(lower) && !profile.EnglishLookAlikes.Contains(lower) && !options.AllowedEnglishWords.Contains(lower);
            });

            if (english >= 3 && english * 4 >= words.Count)
            {
                var trimmed = sentence.Value.Trim();
                var start = sentence.Index + sentence.Value.IndexOf(trimmed, StringComparison.Ordinal);
                if (findings.Any(f => f.RuleId == RuleIds.EnglishLeak && f.Segment == segment && f.Index >= start && f.Index < start + trimmed.Length))
                {
                    continue; // already reported as a stock phrase
                }

                findings.Add(new Finding(
                    RuleIds.EnglishLeak, Severity.Warning,
                    $"Sentence looks English ({english} of {words.Count} words are English function words) in {culture.EnglishName} text",
                    start, trimmed.Length, trimmed, Segment: segment));
            }
        }
    }

    private static void FindEnglishDateNames(List<Token> tokens, CultureInfo culture, string? segment, List<Finding> findings)
    {
        var format = culture.DateTimeFormat;
        foreach (var token in tokens)
        {
            var month = Array.IndexOf(EnglishMonths, token.Text);
            if (month >= 0 && !string.Equals(format.MonthNames[month], token.Text, StringComparison.OrdinalIgnoreCase))
            {
                Add(format.MonthNames[month]);
                continue;
            }

            var day = Array.IndexOf(EnglishDays, token.Text);
            if (day >= 0 && !string.Equals(format.DayNames[day], token.Text, StringComparison.OrdinalIgnoreCase))
            {
                Add(format.DayNames[day]);
            }

            void Add(string local) => findings.Add(new Finding(
                RuleIds.EnglishDateName, Severity.Warning,
                $"English date name '{token.Text}' in {culture.EnglishName} text; write '{local}'",
                token.Index, token.Text.Length, token.Text, local, segment));
        }
    }

    private static void FindForeignNumbers(string masked, CultureInfo culture, string? segment, List<Finding> findings)
    {
        var nf = culture.NumberFormat;
        var commaDecimal = nf.NumberDecimalSeparator == ",";
        var dotDecimal = nf.NumberDecimalSeparator == ".";
        if (!commaDecimal && !dotDecimal)
        {
            return;
        }

        var (group, dec) = commaDecimal ? (",", @"\.") : (@"\.", ",");
        var withDecimal = new Regex($@"(?<![\d.,])\d{{1,3}}(?:{group}\d{{3}})+{dec}\d+(?![\d]|[.,]\d)", RegexOptions.CultureInvariant);
        var groupsOnly = new Regex($@"(?<![\d.,])\d{{1,3}}(?:{group}\d{{3}}){{2,}}(?![\d]|[.,]\d)", RegexOptions.CultureInvariant);

        var seen = new HashSet<int>();
        foreach (var regex in new[] { withDecimal, groupsOnly })
        {
            foreach (Match m in regex.Matches(masked))
            {
                if (!seen.Add(m.Index))
                {
                    continue;
                }

                var invariant = commaDecimal ? m.Value.Replace(",", "") : m.Value.Replace(".", "").Replace(',', '.');
                var decimals = invariant.Contains('.') ? invariant.Length - invariant.IndexOf('.') - 1 : 0;
                string? replacement = decimal.TryParse(invariant, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
                    ? value.ToString("N" + decimals, culture)
                    : null;

                findings.Add(new Finding(
                    RuleIds.ForeignNumberFormat, Severity.Warning,
                    $"'{m.Value}' uses {(commaDecimal ? "English" : "continental")} separators; {culture.Name} writes '{replacement ?? "?"}'",
                    m.Index, m.Length, m.Value, replacement, segment));
            }
        }
    }

    private static void FindPercent(string masked, CultureInfo culture, string? segment, List<Finding> findings)
    {
        var pattern = culture.NumberFormat.PercentPositivePattern;
        var nativePrefix = pattern is 2 or 3;
        var symbol = culture.NumberFormat.PercentSymbol;
        var regex = nativePrefix
            ? new Regex(@"(?<![\d.,%])(\d+(?:[.,]\d+)?)[ \u00A0\u202F]?%(?!\s?\d)", RegexOptions.CultureInvariant)
            : new Regex(@"(?<![\d%])%[ \u00A0\u202F]?(\d+(?:[.,]\d+)?)(?![\d%])", RegexOptions.CultureInvariant);

        foreach (Match m in regex.Matches(masked))
        {
            if (IsModulo(masked, m))
            {
                continue; // "n % 1000000" in plural rules or code
            }

            var number = m.Groups[1].Value;
            var replacement = pattern switch
            {
                0 => number + " " + symbol,
                1 => number + symbol,
                2 => symbol + number,
                _ => symbol + " " + number,
            };

            findings.Add(new Finding(
                RuleIds.PercentPosition, Severity.Warning,
                $"{culture.Name} puts the percent sign {(nativePrefix ? "before" : "after")} the number: '{replacement}'",
                m.Index, m.Length, m.Value, replacement, segment));
        }
    }

    private static void FindCurrency(string masked, CultureInfo culture, string? segment, List<Finding> findings)
    {
        var nf = culture.NumberFormat;
        var symbol = Regex.Escape(nf.CurrencySymbol);
        if (symbol.Length == 0)
        {
            return;
        }

        var nativePrefix = nf.CurrencyPositivePattern is 0 or 2;
        const string amount = @"\d[\d.,\u00A0\u202F ]*\d|\d";
        var regex = nativePrefix
            ? new Regex($@"(?<![\d.,])({amount})[ \u00A0\u202F]?{symbol}", RegexOptions.CultureInvariant)
            : new Regex($@"{symbol}[ \u00A0\u202F]?({amount})(?![\d])", RegexOptions.CultureInvariant);

        foreach (Match m in regex.Matches(masked))
        {
            var number = m.Groups[1].Value.Trim();
            var replacement = nf.CurrencyPositivePattern switch
            {
                0 => nf.CurrencySymbol + number,
                1 => number + nf.CurrencySymbol,
                2 => nf.CurrencySymbol + " " + number,
                _ => number + " " + nf.CurrencySymbol,
            };

            // Info: usage varies in practice (many Turkish writers put ₺ after the amount).
            findings.Add(new Finding(
                RuleIds.CurrencyPosition, Severity.Info,
                $"{culture.Name} usually writes the currency symbol {(nativePrefix ? "before" : "after")} the amount: '{replacement}'",
                m.Index, m.Length, m.Value, replacement, segment));
        }
    }

    private static void FindDates(string masked, CultureInfo culture, string? segment, List<Finding> findings)
    {
        var pattern = culture.DateTimeFormat.ShortDatePattern;
        int d = pattern.IndexOf('d'), mo = pattern.IndexOf('M'), y = pattern.IndexOf('y');
        if (d < 0 || mo < 0 || y < 0 || y < d || y < mo)
        {
            return; // year-first locales: ISO-like dates are native
        }

        var dayFirst = d < mo;
        var regex = new Regex(@"(?<![\d/.\-])(\d{1,2})([./\-])(\d{1,2})\2(\d{4}|\d{2})(?![\d]|[/.\-]\d)", RegexOptions.CultureInvariant);
        foreach (Match m in regex.Matches(masked))
        {
            var a = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var b = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            var year = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
            if (year < 100)
            {
                year += 2000;
            }

            int month, day;
            if (dayFirst && a <= 12 && b > 12 && b <= 31)
            {
                (month, day) = (a, b); // written month-first
            }
            else if (!dayFirst && a > 12 && a <= 31 && b <= 12)
            {
                (month, day) = (b, a); // written day-first
            }
            else
            {
                continue;
            }

            if (day > DateTime.DaysInMonth(year, month))
            {
                continue;
            }

            var replacement = new DateTime(year, month, day).ToString("d", culture);
            findings.Add(new Finding(
                RuleIds.ForeignDateOrder, Severity.Warning,
                $"'{m.Value}' is written {(dayFirst ? "month-first" : "day-first")}; {culture.Name} writes '{replacement}'",
                m.Index, m.Length, m.Value, replacement, segment));
        }
    }

    private static string MatchCase(string original, string replacement)
    {
        if (original.Length > 1 && original.All(c => !char.IsLetter(c) || char.IsUpper(c)))
        {
            return replacement.ToUpperInvariant();
        }

        if (char.IsUpper(original[0]) && !char.IsUpper(replacement[0]))
        {
            return char.ToUpperInvariant(replacement[0]) + replacement[1..];
        }

        if (char.IsLower(original[0]) && char.IsUpper(replacement[0]))
        {
            return replacement; // nouns that are always capitalised (German), or Türkçe
        }

        return replacement;
    }
}
