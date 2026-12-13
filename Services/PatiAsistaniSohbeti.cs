using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Mcp;

namespace VeterinerKlinigi.Services;

public sealed partial class PatiAsistaniSohbeti(HastaTakibi hastalar, PatiAsistaniMcp mcp)
{
    public const int SoruUzunlukSiniri = 400;
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string[] AdEkleri = ["in", "un", "nin", "nun", "i", "u", "si", "su", "a", "e", "yi", "yu"];

    public async Task<PatiAsistaniCevabi> Cevapla(ClaimsPrincipal uye, string uyeId, string soru,
        int? secilenHayvanId, CancellationToken iptal)
    {
        var metin = NormalMetin(soru);
        var kelimeler = metin.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (kelimeler.Contains("randevu") || kelimeler.Contains("musait"))
            return new("Uygun veteriner ve saatleri paneldeki Randevu al bölümünden görebilirsin.");
        if (!kelimeler.Any(AsiSozcugu))
            return new("Evcil hayvanının aşı takvimini sorabilirsin. Örneğin “Pamuk’un sonraki aşısı ne zaman?”");

        var hayvanlar = await hastalar.SahibeAit(uyeId).AsNoTracking().OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .Select(h => new PatiAsistaniHayvani(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi)).ToListAsync(iptal);
        if (hayvanlar.Count == 0)
            return new("Aşı takvimine bakabilmem için önce Üye panelinden evcil hayvanını ekle.");

        var eslesenler = hayvanlar.Where(h => AdGeciyor(metin, h.Ad)).ToArray();
        var adaylar = eslesenler.Length == 0 ? hayvanlar.ToArray() : eslesenler;
        var hayvan = secilenHayvanId is int id
            ? Array.Find(adaylar, h => h.Id == id)
            : eslesenler.Length == 1 ? eslesenler[0] : null;
        if (hayvan == null)
            return new("Hangi evcil hayvanın aşı takvimine bakmak istersin?", adaylar);

        var takvim = await mcp.AsiTakvimiGetir(uye, hayvan.Id, hayvan.Ad, iptal);
        var asiAdlari = takvim.Gecmis.Select(a => a.Ad).Concat(takvim.SonrakiDozlar.Select(a => a.Ad))
            .Where(ad => NormalMetin(ad) != " asi " && AdGeciyor(metin, ad)).ToHashSet(StringComparer.Ordinal);
        if (asiAdlari.Count > 0)
            takvim = takvim with
            {
                Gecmis = takvim.Gecmis.Where(a => asiAdlari.Contains(a.Ad)).ToArray(),
                SonrakiDozlar = takvim.SonrakiDozlar.Where(a => asiAdlari.Contains(a.Ad)).ToArray()
            };

        var gecmisSorusu = kelimeler.Any(k => k.StartsWith("gecmis", StringComparison.Ordinal) ||
            k.StartsWith("yapildi", StringComparison.Ordinal) || k is "oldu" or "yapilan");
        var sonAsiSorusu = kelimeler.Contains("son") && !kelimeler.Contains("sonraki");
        var metinYaniti = gecmisSorusu || sonAsiSorusu
            ? GecmisYaniti(takvim, sonAsiSorusu)
            : SonrakiDozYaniti(takvim);
        return new(metinYaniti, EvcilHayvanId: hayvan.Id);
    }

    private static string SonrakiDozYaniti(AsiTakvimiSonucu takvim)
    {
        var dozlar = takvim.SonrakiDozlar;
        if (dozlar.Count == 0) return $"{takvim.HayvanAdi} için kayıtlı bir sonraki doz tarihi bulunmuyor.";

        var bugun = CalismaTakvimi.Bugun;
        var siradaki = dozlar.FirstOrDefault(a => a.Tarih >= bugun);
        if (siradaki == null)
        {
            var sonPlan = dozlar[^1];
            return $"{takvim.HayvanAdi} için {sonPlan.Ad} aşısının sonraki dozu {TarihiYaz(sonPlan.Tarih)} olarak kayıtlı. Bu tarih geçmiş.";
        }

        var ayniGununAsilari = string.Join(", ", dozlar.Where(a => a.Tarih == siradaki.Tarih).Select(a => a.Ad));
        var cevap = $"{takvim.HayvanAdi} için en yakın planlanan doz {TarihiYaz(siradaki.Tarih)} tarihinde ({ayniGununAsilari}).";
        var geciken = dozlar.Count(a => a.Tarih < bugun);
        return geciken == 0 ? cevap : $"{cevap} Ayrıca {geciken} dozun planlanan tarihi geçmiş.";
    }

    private static string GecmisYaniti(AsiTakvimiSonucu takvim, bool yalnizcaSonAsi)
    {
        if (takvim.Gecmis.Count == 0) return $"{takvim.HayvanAdi} için henüz aşı kaydı bulunmuyor.";

        var son = takvim.Gecmis[0];
        if (yalnizcaSonAsi)
            return $"{takvim.HayvanAdi} için en son kayıt {TarihiYaz(son.UygulamaTarihi)} tarihindeki {son.Ad} aşısı.";

        var satirlar = takvim.Gecmis.Take(5).Select(a => $"• {a.Ad} — {TarihiYaz(a.UygulamaTarihi)}");
        var baslik = takvim.Gecmis.Count > 5 ? "son beş aşı kaydı" : "aşı geçmişi";
        return $"{takvim.HayvanAdi} için {baslik}\n{string.Join("\n", satirlar)}";
    }

    private static bool AsiSozcugu(string kelime) => kelime is "asi" or "asiyi" or "asinin" or "asiya" or "asida" or "asidan"
        or "doz" or "dozu" or "dozun" or "dozunun" || kelime.StartsWith("asisi", StringComparison.Ordinal)
        || kelime.StartsWith("asila", StringComparison.Ordinal) || kelime.StartsWith("dozlar", StringComparison.Ordinal);

    private static bool AdGeciyor(string metin, string ad)
    {
        var normalAd = NormalMetin(ad).Trim();
        if (normalAd.Length == 0) return false;
        if (metin.Contains($" {normalAd} ", StringComparison.Ordinal)) return true;

        var yumusamis = normalAd[^1] switch { 'p' => 'b', 't' => 'd', 'k' => 'g', _ => normalAd[^1] };
        var alternatif = normalAd[..^1] + yumusamis;
        return AdEkleri.Any(ek => metin.Contains($" {normalAd}{ek} ", StringComparison.Ordinal) ||
            metin.Contains($" {alternatif}{ek} ", StringComparison.Ordinal));
    }

    private static string TarihiYaz(DateOnly tarih) => tarih.ToString("d MMMM yyyy", Turkce);

    private static string NormalMetin(string metin)
    {
        var duzMetin = metin.Normalize(NormalizationForm.FormC).ToLower(Turkce)
            .Replace('ı', 'i').Replace('ç', 'c').Replace('ğ', 'g')
            .Replace('ö', 'o').Replace('ş', 's').Replace('ü', 'u');
        return $" {string.Join(' ', Sozcukler().Matches(duzMetin).Select(m => m.Value))} ";
    }

    [GeneratedRegex(@"[\p{L}\p{Nd}]+")]
    private static partial Regex Sozcukler();
}

public sealed record PatiAsistaniHayvani(int Id, string Ad, string Tur, string Irk, DateOnly DogumTarihi);
public sealed record PatiAsistaniCevabi(string Metin, IReadOnlyList<PatiAsistaniHayvani>? Secenekler = null,
    int? EvcilHayvanId = null);
