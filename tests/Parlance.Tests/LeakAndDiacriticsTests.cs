using Xunit;

namespace Parlance.Tests;

public class LeakAndDiacriticsTests
{
    [Fact]
    public void English_sentence_in_German_answer_is_flagged()
    {
        var r = ParlanceAnalyzer.Analyze(
            "Ihre Bestellung wurde versandt. Please let me know if you have any other questions about the order.",
            "de-DE");

        Assert.Contains(r.Findings, f => f.RuleId == RuleIds.EnglishLeak);
    }

    [Fact]
    public void English_stock_phrase_is_flagged() =>
        Assert.Contains(ParlanceAnalyzer.Analyze("Sure! Hier ist die Liste.", "de-DE").Findings, f => f.RuleId == RuleIds.EnglishLeak && f.Text == "Sure!");

    [Theory]
    [InlineData("Was willst du also machen? Ich will es so, die Hand ist an.", "de-DE")]
    [InlineData("Il est sur la table, ou il a fini son travail.", "fr-FR")]
    [InlineData("Dit is wat we doen, of we het in de kamer hebben.", "nl-NL")]
    [InlineData("Bu kitap her gün okunan bir eser, ve çok sevilir.", "tr-TR")]
    public void Native_words_that_look_English_are_not_leaks(string text, string culture) =>
        Assert.DoesNotContain(ParlanceAnalyzer.Analyze(text, culture).Findings, f => f.RuleId == RuleIds.EnglishLeak);

    [Fact]
    public void English_text_is_never_a_leak() =>
        Assert.True(ParlanceAnalyzer.Analyze("Please let me know if you have any questions.", "en-US").IsClean);

    [Theory]
    [InlineData("C'est deja fait, merci.", "fr-FR", "déjà")]
    [InlineData("Die Datei ist fur Sie bereit.", "de-DE", "für")]
    [InlineData("Lutfen sifrenizi girin.", "tr-TR", "Lütfen")]
    [InlineData("Tambien puede llamar.", "es-ES", "También")]
    public void Missing_diacritics_are_fixed(string text, string culture, string expected) =>
        Assert.Contains(ParlanceAnalyzer.Analyze(text, culture).Findings, f => f.RuleId == RuleIds.MissingDiacritics && f.Replacement == expected);
}
