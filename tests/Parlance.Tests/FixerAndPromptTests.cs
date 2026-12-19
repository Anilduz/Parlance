using Xunit;

namespace Parlance.Tests;

public class FixerAndPromptTests
{
    [Fact]
    public void Fixer_applies_only_safe_fixes()
    {
        var fixedText = ParlanceFixer.Fix(
            "Ab 12/25/2026 kostet es 1,234.56 Euro, also %20 mehr. Wenn du willst, ist es deja da.",
            new ParlanceOptions("de-DE"));

        Assert.Equal("Ab 25.12.2026 kostet es 1.234,56 Euro, also 20 % mehr. Wenn du willst, ist es deja da.", fixedText);
    }

    [Fact]
    public void Fixer_keeps_case()
    {
        Assert.Equal("Lütfen bekleyin.", ParlanceFixer.Fix("Lutfen bekleyin.", new ParlanceOptions("tr-TR")));
    }

    [Fact]
    public void Disabled_rules_are_skipped()
    {
        var options = new ParlanceOptions("tr-TR");
        options.DisabledRules.Add(RuleIds.PercentPosition);
        Assert.True(ParlanceAnalyzer.Analyze("İndirim 20% oldu.", options).IsClean);
    }

    [Fact]
    public void Prompt_states_the_locale_rules()
    {
        var prompt = ParlancePrompt.For("de-DE", Formality.Formal);

        Assert.Contains("German", prompt);
        Assert.Contains("\"Sie\"", prompt);
        Assert.Contains("1.234.567,89", prompt);
        Assert.Contains("25.12.2026", prompt);
    }

    [Fact]
    public void Assert_throws_with_report()
    {
        var ex = Assert.Throws<ParlanceAssertionException>(() => ParlanceAssert.Fits("Merci, vous pouvez venir. Tu es le bienvenu.", "fr-FR", Formality.Formal));
        Assert.Contains("PL002", ex.Message);
    }
}
