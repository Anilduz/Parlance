using System.Text.RegularExpressions;

namespace Parlance.Languages;

internal sealed class GermanProfile : LanguageProfile
{
    private static readonly HashSet<string> Informal = Set(
        "du", "dich", "dir", "dein", "deine", "deinem", "deinen", "deiner", "deines",
        "euch", "euer", "eure", "eurem", "euren", "eurer", "eures");

    // Capitalised mid-sentence only: lower-case "sie"/"ihr" means she/they/her.
    private static readonly HashSet<string> Formal = Set("Sie", "Ihnen", "Ihr", "Ihre", "Ihrem", "Ihren", "Ihrer", "Ihres");

    public override string FormalLabel => "Sie";
    public override string InformalLabel => "du";

    public override Formality? Classify(in Token t)
    {
        if (Informal.Contains(t.Lower))
        {
            return Formality.Informal;
        }

        return !t.SentenceStart && Formal.Contains(t.Text) ? Formality.Formal : null;
    }

    public override IReadOnlyDictionary<string, string> Diacritics { get; } = new Dictionary<string, string>
    {
        ["fur"] = "für", ["konnen"] = "können", ["mochten"] = "möchten", ["mussen"] = "müssen",
        ["naturlich"] = "natürlich", ["zuruck"] = "zurück", ["moglich"] = "möglich", ["uberprufen"] = "überprüfen",
        ["grusse"] = "Grüße", ["schlussel"] = "Schlüssel", ["gultig"] = "gültig", ["ungultig"] = "ungültig",
        ["wahlen"] = "wählen", ["andern"] = "ändern", ["losung"] = "Lösung",
    };

    public override IReadOnlySet<string> EnglishLookAlikes { get; } = Set("was", "will", "also", "so", "in", "an", "man", "hat", "bin", "die", "um", "war", "fast", "hand", "rose");
}

internal sealed class FrenchProfile : LanguageProfile
{
    private static readonly HashSet<string> Informal = Set("tu", "te", "toi", "ton", "ta", "tes");
    private static readonly HashSet<string> Formal = Set("vous", "votre", "vos");
    private static readonly HashSet<string> ToneDeterminers = Set("le", "un", "du", "ce", "au", "mon", "son", "de", "quel", "même");

    public override string FormalLabel => "vous";
    public override string InformalLabel => "tu";

    public override Formality? Classify(in Token t)
    {
        if (t.Lower.StartsWith("t'", StringComparison.Ordinal) || t.Lower.StartsWith("t’", StringComparison.Ordinal))
        {
            return Formality.Informal; // t'aider, t'envoyer
        }

        if (t.Lower == "ton" && t.PreviousLower is not null && ToneDeterminers.Contains(t.PreviousLower))
        {
            return null; // "le ton" = the tone
        }

        if (Informal.Contains(t.Lower))
        {
            return Formality.Informal;
        }

        return Formal.Contains(t.Lower) ? Formality.Formal : null;
    }

    public override IReadOnlyDictionary<string, string> Diacritics { get; } = new Dictionary<string, string>
    {
        ["deja"] = "déjà", ["apres"] = "après", ["voila"] = "voilà", ["etre"] = "être", ["probleme"] = "problème",
        ["reponse"] = "réponse", ["numero"] = "numéro", ["telephone"] = "téléphone", ["desole"] = "désolé",
        ["desolee"] = "désolée", ["reessayer"] = "réessayer", ["systeme"] = "système", ["tres"] = "très",
        ["ca"] = "ça", ["etes"] = "êtes", ["deconnecter"] = "déconnecter", ["parametres"] = "paramètres",
        ["securite"] = "sécurité", ["donnees"] = "données", ["regle"] = "règle", ["frere"] = "frère",
    };

    public override IReadOnlySet<string> EnglishLookAlikes { get; } = Set("me", "or", "on", "son", "a", "plus", "fin", "sole", "rose", "est");
}

internal sealed class SpanishProfile : LanguageProfile
{
    private static readonly HashSet<string> Informal = Set(
        "tú", "ti", "contigo", "tu", "tus", "te", "vosotros", "vosotras", "os", "vuestro", "vuestra", "vuestros", "vuestras");
    private static readonly HashSet<string> Formal = Set("usted", "ustedes");

    public override string FormalLabel => "usted";
    public override string InformalLabel => "tú";

    public override Formality? Classify(in Token t) =>
        Informal.Contains(t.Lower) ? Formality.Informal : Formal.Contains(t.Lower) ? Formality.Formal : null;

    public override IReadOnlyDictionary<string, string> Diacritics { get; } = new Dictionary<string, string>
    {
        ["tambien"] = "también", ["aqui"] = "aquí", ["despues"] = "después", ["numero"] = "número",
        ["telefono"] = "teléfono", ["informacion"] = "información", ["opcion"] = "opción", ["direccion"] = "dirección",
        ["contrasena"] = "contraseña", ["manana"] = "mañana", ["senor"] = "señor", ["pagina"] = "página",
        ["facil"] = "fácil", ["rapido"] = "rápido", ["electronico"] = "electrónico", ["sesion"] = "sesión",
    };

    public override IReadOnlySet<string> EnglishLookAlikes { get; } = Set("me", "he", "a", "son", "no", "fin", "sin", "real", "final");
}

internal sealed class ItalianProfile : LanguageProfile
{
    private static readonly HashSet<string> Informal = Set("tu", "ti", "te", "tuo", "tua", "tuoi", "tue");

    // Capitalised mid-sentence only: lower-case "lei" means she.
    private static readonly HashSet<string> Formal = Set("Lei", "Suo", "Sua", "Suoi", "Sue");

    public override string FormalLabel => "Lei";
    public override string InformalLabel => "tu";

    public override Formality? Classify(in Token t)
    {
        if (Informal.Contains(t.Lower))
        {
            return Formality.Informal;
        }

        return !t.SentenceStart && Formal.Contains(t.Text) ? Formality.Formal : null;
    }

    public override IReadOnlyDictionary<string, string> Diacritics { get; } = new Dictionary<string, string>
    {
        ["perche"] = "perché", ["piu"] = "più", ["puo"] = "può", ["citta"] = "città", ["gia"] = "già",
        ["cosi"] = "così", ["finche"] = "finché", ["poiche"] = "poiché", ["liberta"] = "libertà", ["qualita"] = "qualità",
        ["sara"] = "sarà", ["verra"] = "verrà", ["funzionalita"] = "funzionalità",
    };

    public override IReadOnlySet<string> EnglishLookAlikes { get; } = Set("me", "a", "in", "no", "come", "dove", "fine", "son");
}

internal sealed class DutchProfile : LanguageProfile
{
    private static readonly HashSet<string> Informal = Set("jij", "je", "jou", "jouw");
    private static readonly HashSet<string> Formal = Set("u", "uw");

    public override string FormalLabel => "u";
    public override string InformalLabel => "jij";

    public override Formality? Classify(in Token t) =>
        Informal.Contains(t.Lower) ? Formality.Informal : Formal.Contains(t.Lower) ? Formality.Formal : null;

    public override IReadOnlyDictionary<string, string> Diacritics { get; } = new Dictionary<string, string>
    {
        ["ideeen"] = "ideeën", ["geinstalleerd"] = "geïnstalleerd", ["financiele"] = "financiële", ["coordinatie"] = "coördinatie",
        ["geinteresseerd"] = "geïnteresseerd", ["reeel"] = "reëel", ["categorieen"] = "categorieën",
    };

    public override IReadOnlySet<string> EnglishLookAlikes { get; } = Set("is", "we", "of", "in", "en", "op", "die", "had", "was", "door", "over", "me", "hem", "her", "kind");
}

internal sealed class TurkishProfile : LanguageProfile
{
    private static readonly HashSet<string> FormalPronouns = Set("siz", "size", "sizi", "sizin", "sizinle", "sizden", "sizde", "sizce", "sizler", "sizlere", "sizleri");
    private static readonly HashSet<string> InformalPronouns = Set("sen", "sana", "seni", "senin", "seninle", "senle", "senden", "sende", "sence");
    private static readonly HashSet<string> InformalQuestion = Set("misin", "mısın", "musun", "müsün");

    // Polite imperatives that are unambiguous on their own (not "alın" = forehead, "gelin" = bride, "sorun" = problem).
    private static readonly HashSet<string> PoliteImperatives = Set(
        "edin", "girin", "seçin", "yazın", "bakın", "tıklayın", "deneyin", "bekleyin", "okuyun", "ekleyin", "silin",
        "gönderin", "yükleyin", "indirin", "açın", "kapatın", "değiştirin", "güncelleyin", "kaydedin", "iletin",
        "onaylayın", "belirtin", "kullanın", "ulaşın", "arayın", "başlatın", "durdurun", "doldurun", "izleyin",
        "inceleyin", "unutmayın", "olun", "yapın", "verin", "gidin", "paylaşın", "kopyalayın", "yapıştırın", "çalıştırın");

    // 2nd person plural/formal person and possessive suffixes: -(I)nIz plus optional case or copula endings.
    private static readonly Regex FormalSuffix = new(
        "[aeıioöuü]n[ıiuü]z(?:[ıiuüae]|[dt][ae]n?|[ıiuü]n|l[ae]|d[ıiuü]r|d[ıiuü]|c[ae])?$",
        RegexOptions.CultureInvariant);

    // 2nd person singular after aorist, negative aorist, future, necessity, progressive, evidential; and conditional -sAn.
    private static readonly Regex InformalSuffix = new(
        "(?:[aeıioöuü]r|m[ae]z|[ae]c[ae]k|m[ae]l[ıi]|yor|m[ıiuü]ş)s(?:[ıiuü]n|[ae]n)$",
        RegexOptions.CultureInvariant);

    // 3rd person imperatives and genitives that look like the informal suffix.
    private static readonly HashSet<string> InformalFalsePositives = Set(
        "versin", "dersin", "görsün", "dursun", "girsin", "sürsün", "kursun", "otursun", "vursun", "sorsun", "kırsın",
        "ersin", "yorsun", "korsan", "kursan", "persan", "ersan", "harsın");

    public override string FormalLabel => "siz";
    public override string InformalLabel => "sen";

    public override Formality? Classify(in Token t)
    {
        var w = t.Lower;
        if (w.Contains('\'') || w.Contains('’'))
        {
            return null; // proper noun + suffix: Ankara'ya
        }

        if (FormalPronouns.Contains(w) || PoliteImperatives.Contains(w) ||
            (FormalSuffix.IsMatch(w) && !w.Contains("deniz", StringComparison.Ordinal)))
        {
            return Formality.Formal;
        }

        if (InformalPronouns.Contains(w) || InformalQuestion.Contains(w) ||
            (InformalSuffix.IsMatch(w) && !InformalFalsePositives.Contains(w)))
        {
            return Formality.Informal;
        }

        return null;
    }

    public override IReadOnlyDictionary<string, string> Diacritics { get; } = new Dictionary<string, string>
    {
        ["turkce"] = "Türkçe", ["icin"] = "için", ["degil"] = "değil", ["cok"] = "çok", ["sifre"] = "şifre",
        ["sifreniz"] = "şifreniz", ["musteri"] = "müşteri", ["odeme"] = "ödeme", ["lutfen"] = "lütfen",
        ["tesekkurler"] = "teşekkürler", ["tesekkur"] = "teşekkür", ["guncelle"] = "güncelle", ["guncelleme"] = "güncelleme",
        ["gonder"] = "gönder", ["gonderildi"] = "gönderildi", ["basarili"] = "başarılı", ["basarisiz"] = "başarısız",
        ["islem"] = "işlem", ["kullanici"] = "kullanıcı", ["giris"] = "giriş", ["cikis"] = "çıkış", ["simdi"] = "şimdi",
        ["gore"] = "göre", ["boyle"] = "böyle", ["guzel"] = "güzel", ["buyuk"] = "büyük", ["kucuk"] = "küçük",
        ["dogru"] = "doğru", ["yanlis"] = "yanlış", ["ucret"] = "ücret", ["ucretsiz"] = "ücretsiz", ["uye"] = "üye",
        ["uyelik"] = "üyelik", ["urun"] = "ürün", ["siparis"] = "sipariş", ["yardimci"] = "yardımcı", ["baglanti"] = "bağlantı",
        ["olustur"] = "oluştur", ["degistir"] = "değiştir", ["duzenle"] = "düzenle", ["goster"] = "göster",
        ["ozellik"] = "özellik", ["kisi"] = "kişi", ["kisisel"] = "kişisel", ["tamamlandi"] = "tamamlandı",
        ["guvenlik"] = "güvenlik", ["sirket"] = "şirket", ["cunku"] = "çünkü", ["hicbir"] = "hiçbir", ["ornek"] = "örnek",
        ["hesabiniz"] = "hesabınız", ["adiniz"] = "adınız",
    };

    public override IReadOnlySet<string> EnglishLookAlikes { get; } = Set("can", "it", "sure", "her", "on", "bu", "an", "ne", "da", "de", "ve");
}
