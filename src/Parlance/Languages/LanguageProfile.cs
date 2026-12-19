namespace Parlance.Languages;

/// <summary>A word in the analysed text.</summary>
/// <param name="Text">The word as written.</param>
/// <param name="Lower">Lower-cased with the target culture's rules.</param>
/// <param name="Index">Start index.</param>
/// <param name="SentenceStart">True when the word opens a sentence, line or list item.</param>
/// <param name="PreviousLower">The previous word, lower-cased, or null.</param>
/// <param name="Glued">True when the word is stuck to a number or placeholder, like the "u" in "{n}u" (Dutch hours).</param>
internal readonly record struct Token(string Text, string Lower, int Index, bool SentenceStart, string? PreviousLower, bool Glued = false);

/// <summary>Language specific knowledge: forms of address, words that commonly lose diacritics, English look-alikes.</summary>
internal abstract class LanguageProfile
{
    private static readonly Dictionary<string, LanguageProfile> Profiles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["de"] = new GermanProfile(),
        ["fr"] = new FrenchProfile(),
        ["es"] = new SpanishProfile(),
        ["it"] = new ItalianProfile(),
        ["nl"] = new DutchProfile(),
        ["tr"] = new TurkishProfile(),
    };

    public static LanguageProfile For(string twoLetterLanguage) =>
        Profiles.TryGetValue(twoLetterLanguage, out var profile) ? profile : GenericProfile.Instance;

    public static IEnumerable<string> SupportedLanguages => Profiles.Keys;

    /// <summary>Label for formal address, e.g. "Sie".</summary>
    public abstract string FormalLabel { get; }

    /// <summary>Label for informal address, e.g. "du".</summary>
    public abstract string InformalLabel { get; }

    /// <summary>Whether this word marks formal or informal address.</summary>
    public abstract Formality? Classify(in Token token);

    /// <summary>Words that commonly lose their diacritics, keyed by the stripped lower-case form.</summary>
    public virtual IReadOnlyDictionary<string, string> Diacritics { get; } = new Dictionary<string, string>();

    /// <summary>Words that look like English function words but are normal in this language.</summary>
    public virtual IReadOnlySet<string> EnglishLookAlikes { get; } = new HashSet<string>();

    protected static HashSet<string> Set(params string[] words) => new(words, StringComparer.Ordinal);
}

internal sealed class GenericProfile : LanguageProfile
{
    public static readonly GenericProfile Instance = new();
    public override string FormalLabel => "formal";
    public override string InformalLabel => "informal";
    public override Formality? Classify(in Token token) => null;
}
