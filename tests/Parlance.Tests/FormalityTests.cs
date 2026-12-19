using Xunit;

namespace Parlance.Tests;

public class FormalityTests
{
    private static IEnumerable<string> Flagged(ParlanceReport r, string rule) => r.Findings.Where(f => f.RuleId == rule).Select(f => f.Text);

    [Fact]
    public void German_du_inside_Sie_text_is_flagged()
    {
        var r = ParlanceAnalyzer.Analyze(
            "Vielen Dank für Ihre Anfrage. Wir haben Ihnen eine E-Mail geschickt. Wenn du Fragen hast, melden Sie sich bitte.",
            "de-DE");

        Assert.Equal(new[] { "du" }, Flagged(r, RuleIds.MixedFormality));
        Assert.Equal(Formality.Formal, r.DetectedFormality);
    }

    [Fact]
    public void German_lowercase_sie_and_sentence_start_are_not_formal_markers()
    {
        var r = ParlanceAnalyzer.Analyze("Sie ist heute nicht da. Kannst du ihr schreiben, ob sie morgen kommt?", "de-DE");

        Assert.Equal(0, r.FormalMarkers);
        Assert.Empty(Flagged(r, RuleIds.MixedFormality));
    }

    [Fact]
    public void French_tu_inside_vous_text_is_flagged()
    {
        var r = ParlanceAnalyzer.Analyze(
            "Merci pour votre message. Nous vous répondrons sous 24 heures. Si tu as besoin d'aide, je peux t'aider.",
            "fr-FR");

        Assert.Equal(new[] { "tu", "t'aider" }, Flagged(r, RuleIds.MixedFormality));
    }

    [Fact]
    public void French_le_ton_is_not_informal()
    {
        var r = ParlanceAnalyzer.Analyze("Nous adaptons le ton de votre message.", "fr-FR");
        Assert.Equal(0, r.InformalMarkers);
    }

    [Fact]
    public void Spanish_expected_usted_flags_tu()
    {
        var r = ParlanceAnalyzer.Analyze("Usted puede cambiar la contraseña. Si tú prefieres, te enviamos un enlace.", "es-ES", Formality.Formal);

        Assert.Equal(new[] { "tú", "te" }, Flagged(r, RuleIds.UnexpectedFormality));
        Assert.All(r.Findings.Where(f => f.RuleId == RuleIds.UnexpectedFormality), f => Assert.Equal(Severity.Error, f.Severity));
    }

    [Fact]
    public void Italian_Lei_mid_sentence_is_formal()
    {
        var r = ParlanceAnalyzer.Analyze("Grazie, Lei riceverà una conferma. Puoi controllare la tua casella.", "it-IT", Formality.Formal);
        Assert.Equal(new[] { "tua" }, Flagged(r, RuleIds.UnexpectedFormality));
    }

    [Fact]
    public void Dutch_u_and_jij_mix_is_flagged()
    {
        var r = ParlanceAnalyzer.Analyze("Bedankt voor uw bestelling. U ontvangt een e-mail. Heb jij nog vragen?", "nl-NL");
        Assert.Equal(new[] { "jij" }, Flagged(r, RuleIds.MixedFormality));
    }

    [Fact]
    public void Turkish_suffixes_are_understood()
    {
        var r = ParlanceAnalyzer.Analyze(
            "Siparişiniz kargoya verildi. Takip numaranızı e-postanızda bulabilirsiniz. İstersen iade de edebilirsin.",
            "tr-TR");

        Assert.Equal(new[] { "İstersen", "edebilirsin" }, Flagged(r, RuleIds.MixedFormality));
        Assert.Equal(4, r.FormalMarkers); // Siparişiniz, numaranızı, (e-)postanızda, bulabilirsiniz
    }

    [Fact]
    public void Turkish_lookalikes_are_not_markers()
    {
        var r = ParlanceAnalyzer.Analyze("Yalnız Akdeniz ve deniz kenarında oyun oynayan çocuklar dersin konusunu sordu, öğretmen anlatsın versin dedi.", "tr-TR");
        Assert.Equal(0, r.FormalMarkers + r.InformalMarkers);
    }

    [Fact]
    public void Quoted_user_text_is_ignored()
    {
        var r = ParlanceAnalyzer.Analyze("Sie schrieben: \"Kannst du mir helfen?\" Gerne helfen wir Ihnen.", "de-DE");
        Assert.True(r.IsClean, r.ToString());
    }

    [Fact]
    public void Formality_is_decided_across_segments()
    {
        var segments = new (string?, string)[]
        {
            ("login.title", "Melden Sie sich an"),
            ("login.hint", "Geben Sie Ihr Passwort ein"),
            ("login.error", "Dein Passwort ist falsch"),
        };

        var r = ParlanceAnalyzer.Analyze(segments, new ParlanceOptions("de-DE"));
        var finding = Assert.Single(r.Findings, f => f.RuleId == RuleIds.MixedFormality);
        Assert.Equal("login.error", finding.Segment);
    }
}

public class RealWorldRegressionTests
{
    // Found while running Parlance over Mastodon's translation files.
    [Fact]
    public void French_inclusive_writing_is_not_informal() =>
        Assert.Equal(0, ParlanceAnalyzer.Analyze("Personne ne suit cet·te utilisateur·rice pour l’instant.", "fr-FR").InformalMarkers);

    [Fact]
    public void Dutch_hour_unit_after_placeholder_is_not_formal() =>
        Assert.Equal(0, ParlanceAnalyzer.Analyze("{number}u", "nl-NL").FormalMarkers);

    [Fact]
    public void Placeholders_are_not_read_as_words() =>
        Assert.True(ParlanceAnalyzer.Analyze("Hallo {name}, {{count}} neue Nachrichten von %s für <b>Sie</b>.", "de-DE").IsClean);
}

public class NextcloudRegressionTests
{
    // Found while running Parlance over Nextcloud's translation files.
    [Fact]
    public void Modulo_in_plural_rules_is_not_a_percent() =>
        Assert.True(ParlanceAnalyzer.Analyze("plural=n != 0 && n % 1000000 == 0 ? 1 : 2;", "fr-FR").IsClean);

    [Fact]
    public void Hyphenated_identifiers_are_not_words() =>
        Assert.True(ParlanceAnalyzer.Analyze("Modes pris en charge : disable, verify-ca, verify-full.", "fr-FR").IsClean);

    [Fact]
    public void Real_missing_accent_is_still_found() =>
        Assert.Contains(ParlanceAnalyzer.Analyze("Por favor especifique el numero del puerto.", "es-ES").Findings, f => f.Replacement == "número");
}
