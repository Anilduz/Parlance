<p align="center"><img src="https://raw.githubusercontent.com/Anilduz/Parlance/main/assets/parlance.png" width="120" alt="Parlance logo"></p>

# Parlance

**Checks that LLM output actually fits the locale you asked for.**

**Documentation:** [anilduz.com/docs/parlance](https://anilduz.com/docs/parlance/)

Ask a model for a German answer in the formal "Sie" and you will regularly get a "du" halfway through, a closing line in English, `1,234.56 €` instead of `1.234,56 €`, or `12/25/2026` instead of `25.12.2026`. None of this throws an error. Users simply see a product that feels machine-translated.

Parlance catches these problems deterministically, without a second LLM call. It runs in microseconds per response.

| Rule | Catches | Auto-fix |
|------|---------|----------|
| PL001 | Formal and informal address mixed in one text | no |
| PL002 | Formal/informal address different from the one you expect | no |
| PL010 | English sentences and stock phrases ("Sure!", "I hope this helps") in non-English text | no |
| PL020 | Numbers with another locale's separators (`1,234.56` in de-DE) | yes |
| PL021 | Percent sign on the wrong side (`50%` in tr-TR, `%50` in de-DE) | yes |
| PL022 | Currency symbol on the wrong side (`€12,50` in de-DE), info only | yes |
| PL023 | Dates in another locale's day/month order (`12/25/2026` in fr-FR) | yes |
| PL024 | English month or weekday names (`December` in tr-TR) | yes |
| PL030 | Words that lost their diacritics (`deja`, `fur`, `Turkce`, `tambien`) | yes |

Formal/informal address is understood for **German** (Sie/du), **French** (vous/tu), **Spanish** (usted/tú), **Italian** (Lei/tu), **Dutch** (u/jij) and **Turkish** (siz/sen, including verb suffixes). Number, percent, currency and date rules come from .NET's `CultureInfo` data, so they work for any culture.

## Install

```bash
dotnet add package Parlance          # library, IChatClient middleware, assertions
dotnet tool install -g Parlance.Cli  # `parlance` command for translation files
```

## As IChatClient middleware (Microsoft.Extensions.AI)

```csharp
IChatClient client = new ChatClientBuilder(innerClient)
    .UseParlance("de-DE", Formality.Formal, o =>
    {
        o.AutoFix = true;                        // fixes number, date, percent, diacritics
        o.ThrowAt = Severity.Error;              // "du" when "Sie" was required -> ParlanceViolationException
        o.OnReport = r => logger.LogInformation("{Report}", r);
    })
    .Build();

var response = await client.GetResponseAsync("Wann ist meine Rechnung fällig?");
var report = (ParlanceReport)response.AdditionalProperties![ParlanceChatClient.ReportKey];
```

Streaming responses pass through untouched and are checked when the stream ends. Text that was already sent cannot be fixed.

## Tell the model first

`ParlancePrompt` produces the rules Parlance will check, written for the target culture's real formats:

```csharp
var system = ParlancePrompt.For("de-DE", Formality.Formal);
// - Write the whole answer in German (Germany). Do not switch to English, not even for greetings or closing lines.
// - Address the reader as "Sie" (formal) everywhere and never switch.
// - Numbers: 1.234.567,89. Percent: 50 %. Money: 1.234,50 €. Dates: 25.12.2026 or Freitag, 25. Dezember 2026.
// - Keep all letters with their diacritics.
```

## In evals and tests

```csharp
ParlanceAssert.Fits(answer, "fr-FR", Formality.Formal);   // throws ParlanceAssertionException with every finding
```

Or call `ParlanceAnalyzer.Analyze(text, options)` directly and inspect `report.Findings`, `report.DetectedFormality`, `report.FormalMarkers` and `report.InformalMarkers`.

## On translation files

LLM-translated UI strings have the same problems, spread across hundreds of keys. The CLI reads `.json` (all string values), `.resx`, `.po`, `.md` and `.txt`. It decides formality across the whole file, so one "du" among fifty "Sie" strings stands out.

```bash
parlance locales/de.json                     # culture guessed from the file name
parlance Resources/Strings.fr.resx -f formal
parlance docs/ --culture es-ES --fix         # fixes .md/.txt in place
cat answer.txt | parlance - -c tr-TR --json
```

The exit code is 1 when a finding at or above `--min-severity` (default `warning`) remains, so it can gate CI.

### What it found in real projects

Parlance was run against the web UI translations of [Mastodon](https://github.com/mastodon/mastodon/tree/main/app/javascript/mastodon/locales) and the core translations of [Nextcloud](https://github.com/nextcloud/server/tree/master/core/l10n) in six languages. The first run had five false positives: French inclusive writing (`cet·te`), the Dutch hour unit in `{number}u`, a modulo sign in a plural rule, and `verify-ca`. Those cases are now handled and covered by regression tests. What remains are real issues:

- **Mastodon, German:** the file uses "du" 321 times. One string switches to "Sie" ("Wenn Sie neue Mitteilungen erhalten, werden diese entsprechend Ihren Einstellungen ...").
- **Mastodon, Turkish:** the file mostly uses "siz" (427 markers). Nine strings use "sen", for example "Ne söylemek istersin?" and "... emin misin?".
- **Nextcloud, Spanish:** "el numero del puerto" should be "número".
- **Nextcloud:** `de.json` (informal) and `de_DE.json` (formal) were each classified correctly, with zero findings.

## Limits

- Formality detection relies on pronouns and, for Turkish, on suffixes. Spanish and Italian formal forms that appear only in the verb ("especifique") are not counted. They add no false positives, but they can hide a mix.
- French "vous" is also the informal plural, and Spanish "ustedes" is the only plural in Latin America. Use `Formality.Auto` when you address groups.
- English-leak detection is a heuristic based on function words. Add product terms to `AllowedEnglishWords`.
- Text in code blocks, inline code, URLs, e-mail addresses, placeholders (`{name}`, `%s`) and, by default, quotes is ignored.

## Build

```bash
dotnet test Parlance.slnx
```

Globalization data comes from ICU. In `InvariantGlobalization` mode the format rules have no locale data to work with.

## Türkçe

Türkçe özet ve kurulum: [anilduz.com/docs/parlance/turkce.html](https://anilduz.com/docs/parlance/turkce.html)

**Parlance**, LLM çıktısının istenen dile ve locale'e gerçekten uyup uymadığını denetleyen bir .NET kütüphanesidir. Aynı yanıtta resmi ve samimi hitabın karışmasını yakalar: Almanca Sie/du, Fransızca vous/tu, İspanyolca usted/tú, İtalyanca Lei/tu, Felemenkçe u/jij ve Türkçede ekler dahil siz/sen. Ayrıca İngilizceye kayan cümleleri ("Sure!", "I hope this helps"), başka locale'e ait sayı, yüzde, para ve tarih formatlarını (`1,234.56`, `50%`, `12/25/2026`) ve aksanı düşmüş kelimeleri (`Turkce`, `deja`) bulur.

`IChatClient` middleware'i, test assertion'ı, sistem prompt'u üreten bir yardımcı ve çeviri dosyaları (.json, .resx, .po) için CLI olarak kullanılabilir. Mastodon ve Nextcloud çevirilerinde gerçek hatalar buldu. Örneğin Mastodon'un Türkçe çevirisinde "siz" ile yazılmış 427 ifadenin arasında 9 "sen" ifadesi var.

## License

MIT
