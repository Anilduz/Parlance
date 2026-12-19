using Xunit;

namespace Parlance.Tests;

public class FormatTests
{
    private static Finding One(string text, string culture, string rule) =>
        Assert.Single(ParlanceAnalyzer.Analyze(text, culture).Findings, f => f.RuleId == rule);

    [Theory]
    [InlineData("Der Preis beträgt 1,234.56 Euro.", "de-DE", "1.234,56")]
    [InlineData("Toplam 12,500,000 kişi.", "tr-TR", "12.500.000")]
    [InlineData("Total: 1.234,56 dollars.", "en-US", "1,234.56")]
    public void Foreign_number_separators_are_fixed(string text, string culture, string expected) =>
        Assert.Equal(expected, One(text, culture, RuleIds.ForeignNumberFormat).Replacement);

    [Theory]
    [InlineData("Der Preis beträgt 1.234,56 Euro und 3,5 Prozent.", "de-DE")]
    [InlineData("Version 1,234 ist da.", "de-DE")]
    [InlineData("Paid 1,234.56 today.", "en-US")]
    public void Native_or_ambiguous_numbers_are_left_alone(string text, string culture) =>
        Assert.DoesNotContain(ParlanceAnalyzer.Analyze(text, culture).Findings, f => f.RuleId == RuleIds.ForeignNumberFormat);

    [Fact]
    public void Turkish_percent_goes_first() =>
        Assert.Equal("%20", One("İndirim oranı 20% oldu.", "tr-TR", RuleIds.PercentPosition).Replacement);

    [Fact]
    public void German_percent_goes_last() =>
        Assert.Equal("20 %", One("Rabatt von %20 auf alles.", "de-DE", RuleIds.PercentPosition).Replacement);

    [Fact]
    public void Euro_before_amount_in_German_is_info() =>
        Assert.Equal(Severity.Info, One("Das kostet €12,50 im Monat.", "de-DE", RuleIds.CurrencyPosition).Severity);

    [Theory]
    [InlineData("Lieferung am 12/25/2026.", "de-DE", "25.12.2026")]
    [InlineData("Livraison le 12/25/2026.", "fr-FR", "25/12/2026")]
    [InlineData("Delivery on 25/12/2026.", "en-US", "12/25/2026")]
    public void Foreign_date_order_is_fixed(string text, string culture, string expected) =>
        Assert.Equal(expected, One(text, culture, RuleIds.ForeignDateOrder).Replacement);

    [Fact]
    public void Ambiguous_dates_are_left_alone() =>
        Assert.DoesNotContain(ParlanceAnalyzer.Analyze("Am 03/04/2026 geht es los.", "de-DE").Findings, f => f.RuleId == RuleIds.ForeignDateOrder);

    [Fact]
    public void English_month_names_are_translated()
    {
        var r = ParlanceAnalyzer.Analyze("Teslimat December ayında, Monday günü.", "tr-TR");
        Assert.Equal(new[] { "Aralık", "Pazartesi" }, r.Findings.Where(f => f.RuleId == RuleIds.EnglishDateName).Select(f => f.Replacement));
    }

    [Fact]
    public void Month_names_that_are_the_same_word_are_fine() =>
        Assert.True(ParlanceAnalyzer.Analyze("Wir sehen uns im August oder im November.", "de-DE").IsClean);

    [Fact]
    public void Code_and_urls_are_ignored() =>
        Assert.True(ParlanceAnalyzer.Analyze("Nutzen Sie `price = 1,234.56` oder https://example.com/12/25/2026 bitte.", "de-DE").IsClean);
}
