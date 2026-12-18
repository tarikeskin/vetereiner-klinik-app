using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public sealed partial class PatiAsistaniSohbeti(HastaTakibi hastalar, HizmetKatalogu hizmetler,
    RandevuIslemleri randevular, PatiAsistaniMcp mcp)
{
    public const int SoruUzunlukSiniri = 400;
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string[] AdEkleri = ["in", "un", "nin", "nun", "i", "u", "si", "su", "a", "e", "yi", "yu"];

    public async Task<PatiAsistaniCevabi> Cevapla(ClaimsPrincipal uye, string uyeId, string soru,
        int? secilenHayvanId, CancellationToken iptal)
    {
        var metin = NormalMetin(soru);
        var kelimeler = metin.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (PatiAsistaniSaglik.BelirtiYaniti(metin) is { } belirtiYaniti)
            return belirtiYaniti;
        if (HazirlikSorusu(metin, kelimeler))
            return await RandevuHazirliginiCevapla(uyeId, soru, metin, secilenHayvanId, iptal);
        if (RandevuSorusu(kelimeler))
            return await RandevuSaatleriniCevapla(uye, uyeId, soru, metin, secilenHayvanId, iptal);

        var asiSorusu = kelimeler.Any(AsiSozcugu);
        if (PatiAsistaniSaglik.GenelBakimYaniti(metin, asiSorusu) is { } bakimYaniti)
            return bakimYaniti;

        if (!asiSorusu)
        {
            var muayeneSorusu = PatiAsistaniSaglik.KokVar(metin, "muayene gecmis", "muayene not", "son muayene",
                "en son ne zaman muayene", "muayene kayit", "son kontro", "saglik gecmis");
            if (muayeneSorusu || PatiAsistaniSaglik.KokVar(metin, "profil", "kac kilo", "kilosu", "agirligi",
                    "kac yas", "yasi kac", "yasi nedir", "dogum tarih", "ne zaman dogdu", "irki",
                    "hangi irk", "hangi tur", "turu ne", "cinsi", "hayvan bilgiler", "hakkinda ne biliyorsun", "hakkinda bilgi"))
                return await HayvanKaydiniCevapla(uyeId, metin, secilenHayvanId, muayeneSorusu, iptal);

            return new("Hayvanının yaşı, kilosu, aşı ve muayene kayıtları, uygun randevu saatleri ve yaklaşan randevunun hazırlıkları hakkında soru sorabilirsin. Beslenme, diş bakımı, egzersiz ve parazitlerden korunma hakkında da bilgi verebilirim.");
        }

        var hayvanlar = await HayvanlariGetir(uyeId, iptal);
        if (hayvanlar.Length == 0)
            return new("Aşı takvimine bakabilmem için önce Üye panelinden evcil hayvanını ekle.");

        var eslesenler = hayvanlar.Where(h => AdGeciyor(metin, h.Ad)).ToArray();
        var adaylar = eslesenler.Length == 0 ? hayvanlar : eslesenler;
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

    private async Task<PatiAsistaniCevabi> RandevuHazirliginiCevapla(string uyeId, string soru, string metin,
        int? secilenHayvanId, CancellationToken iptal)
    {
        var hayvanlar = await HayvanlariGetir(uyeId, iptal);
        if (hayvanlar.Length == 0)
            return new("Randevu kaydına bakabilmem için önce Üye panelinden evcil hayvanını ekle.");

        var eslesenler = hayvanlar.Where(h => AdGeciyor(metin, h.Ad)).ToArray();
        var adaylar = eslesenler.Length == 0 ? hayvanlar : eslesenler;
        var hayvan = secilenHayvanId is int id ? Array.Find(adaylar, h => h.Id == id)
            : adaylar.Length == 1 ? adaylar[0] : null;
        if (hayvan == null)
            return new("Hangi evcil hayvanının randevu hazırlığına bakayım?", adaylar);

        var simdi = CalismaTakvimi.KlinikZamani;
        var tarih = PatiAsistaniRandevuTarihi.Coz(soru, metin, DateOnly.FromDateTime(simdi));
        var yaklasanlar = randevular.YaklasanRandevular(uyeId, simdi).AsNoTracking()
            .Where(r => r.EvcilHayvanId == hayvan.Id);
        if (tarih is DateOnly gun)
        {
            var baslangic = gun.ToDateTime(TimeOnly.MinValue);
            var bitis = gun.ToDateTime(TimeOnly.MaxValue);
            yaklasanlar = yaklasanlar.Where(r => r.Baslangic >= baslangic && r.Baslangic <= bitis);
        }

        var randevu = await yaklasanlar.Include(r => r.Hizmet).Include(r => r.HazirlikMaddeleri)
            .OrderBy(r => r.Baslangic).ThenBy(r => r.Id).FirstOrDefaultAsync(iptal);
        if (randevu == null)
            return new(tarih.HasValue ? $"{hayvan.Ad} için {TarihiYaz(tarih.Value)} günü yaklaşan randevu bulunmuyor."
                : $"{hayvan.Ad} için yaklaşan bir randevu bulunmuyor.");

        var yanit = new StringBuilder($"{hayvan.Ad} · {randevu.Hizmet.Ad} · {randevu.Baslangic.ToString("d MMMM yyyy HH:mm", Turkce)} · {randevu.DurumMetni}");
        if (randevu.HazirlikNotu is { Length: > 0 } not) yanit.Append("\nHazırlık notu · ").Append(not);
        foreach (var madde in randevu.HazirlikMaddeleri.OrderBy(m => m.Id))
            yanit.Append(madde.Tamamlandi ? "\n✓ " : "\n• ").Append(madde.Metin);
        if (string.IsNullOrWhiteSpace(randevu.HazirlikNotu) && randevu.HazirlikMaddeleri.Count == 0)
            yanit.Append("\nBu randevu için henüz hazırlık bilgisi eklenmemiş.");

        return new(yanit.ToString(), RandevuDetayId: randevu.Id);
    }

    private static bool HazirlikSorusu(string metin, string[] kelimeler) =>
        PatiAsistaniSaglik.KokVar(metin, "ne getirm", "ne goturm", "yanimda ne", "gelmeden once ne", "hazirlik not") ||
        kelimeler.Any(k => k.StartsWith("randevu", StringComparison.Ordinal)) &&
        PatiAsistaniSaglik.KokVar(metin, "hazir", "getir", "gotur", "ne iste", "yanimda");

    private async Task<PatiAsistaniCevabi> HayvanKaydiniCevapla(string uyeId, string metin,
        int? secilenHayvanId, bool muayeneSorusu, CancellationToken iptal)
    {
        var hayvanlar = await HayvanlariGetir(uyeId, iptal);
        if (hayvanlar.Length == 0)
            return new("Bir kayıt gösterebilmem için Üye panelinden evcil hayvanını ekle.");

        var eslesenler = hayvanlar.Where(h => AdGeciyor(metin, h.Ad)).ToArray();
        var adaylar = eslesenler.Length == 0 ? hayvanlar : eslesenler;
        var hayvan = secilenHayvanId is int id
            ? Array.Find(adaylar, h => h.Id == id)
            : eslesenler.Length == 1 ? eslesenler[0] : null;
        if (hayvan == null)
            return new("Hangi evcil hayvanın kaydına bakmak istersin?", adaylar);

        if (muayeneSorusu)
        {
            var son = await randevular.MuayeneGecmisi(uyeId, hayvan.Id).FirstOrDefaultAsync(iptal);
            if (son == null)
                return new($"{hayvan.Ad} için tamamlanmış bir muayene kaydı bulunmuyor.", EvcilHayvanId: hayvan.Id);

            var ozet = $"{hayvan.Ad} için son muayene {TarihiYaz(DateOnly.FromDateTime(son.Tarih))} tarihinde {son.HekimAdi} ile yapıldı. Hizmet kaydı {son.HizmetAdi}.";
            if (PatiAsistaniSaglik.KokVar(metin, "muayene not", "hekim not"))
                ozet += string.IsNullOrWhiteSpace(son.Not) ? "\nBu kayıtta hekim notu bulunmuyor." : $"\nKayıtlı hekim notu · {son.Not}";
            return new(ozet, EvcilHayvanId: hayvan.Id);
        }

        var bugun = CalismaTakvimi.Bugun;
        var ay = Math.Max(0, (bugun.Year - hayvan.DogumTarihi.Year) * 12 + bugun.Month - hayvan.DogumTarihi.Month);
        if (ay > 0 && hayvan.DogumTarihi.AddMonths(ay) > bugun) ay--;
        var yas = ay >= 12 ? $"{ay / 12} yıl {ay % 12} ay" : ay > 0 ? $"{ay} ay" : "1 aydan küçük";
        return new($"{hayvan.Ad} için kayıtlı bilgiler\nTürü {hayvan.Tur}, ırkı {hayvan.Irk}.\nDoğum tarihi {TarihiYaz(hayvan.DogumTarihi)}. Yaşı {yas}.\nKayıtlı ağırlığı {hayvan.Kilo.ToString("0.##", Turkce)} kg.",
            EvcilHayvanId: hayvan.Id);
    }

    private async Task<PatiAsistaniCevabi> RandevuSaatleriniCevapla(ClaimsPrincipal uye, string uyeId, string soru,
        string metin, int? secilenHayvanId, CancellationToken iptal)
    {
        var katalog = hizmetler.Listele();
        if (katalog.Count == 0) return new("Klinikte henüz randevuya açık bir hizmet yok.");

        var bugun = CalismaTakvimi.Bugun;
        var tarih = PatiAsistaniRandevuTarihi.Coz(soru, metin, bugun);
        var hizmetAdaylari = katalog.Where(h => AdGeciyor(metin, h.Ad)).ToArray();
        if (hizmetAdaylari.Length == 0)
        {
            hizmetAdaylari = katalog.Where(h => NormalMetin(h.Ad).Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Any(k => k.Length >= 4 && k != "genel" && metin.Contains($" {k} ", StringComparison.Ordinal))).ToArray();
        }
        if (hizmetAdaylari.Length != 1 || tarih == null)
        {
            var ornekHizmet = hizmetAdaylari.Length == 1 ? hizmetAdaylari[0].Ad : katalog[0].Ad;
            return new($"Tek bir hizmet ve gün belirtebilir misin? Örneğin “Yarın {ornekHizmet} için uygun saat var mı?”");
        }
        if (tarih < bugun) return new("Uygun saatleri bugün veya daha ileri bir tarih için arayabilirim.");

        var hayvanlar = await HayvanlariGetir(uyeId, iptal);
        var eslesenler = hayvanlar.Where(h => AdGeciyor(metin, h.Ad)).ToArray();
        var adaylar = eslesenler.Length == 0 ? hayvanlar : eslesenler;
        var hayvan = secilenHayvanId is int id ? Array.Find(adaylar, h => h.Id == id) :
            eslesenler.Length == 1 ? eslesenler[0] : null;
        if (hayvan == null && (eslesenler.Length > 1 || secilenHayvanId.HasValue))
            return new("Uygun saatleri hangi evcil hayvan için kontrol edeyim?", adaylar);

        var hizmet = hizmetAdaylari[0];
        var saatler = await mcp.UygunSaatleriGetir(uye, hizmet.Id, tarih.Value, hayvan?.Id, iptal);
        var tarihMetni = TarihiYaz(saatler.Tarih);
        if (saatler.Veterinerler.Count == 0)
            return new($"{tarihMetni} günü {hizmet.Ad} için uygun saat bulunamadı. Başka bir gün sorabilirsin.");

        if (adaylar.Length == 0)
        {
            var ornekSaatler = saatler.Veterinerler.SelectMany(h => h.Saatler.Select(s => $"• {s} · {h.Ad}")).Take(6);
            return new($"{tarihMetni} günü {hizmet.Ad} için ilk uygun saatler\n{string.Join("\n", ornekSaatler)}\nTalep göndermek için bir evcil hayvan ekle.");
        }

        var randevu = new PatiAsistaniRandevuSecimi(hizmet.Id, hizmet.Ad, saatler.Tarih, saatler.Veterinerler,
            hayvan == null ? adaylar : [hayvan], hayvan?.Id);
        var saatSayisi = saatler.Veterinerler.Sum(h => h.Saatler.Count);
        return new($"{tarihMetni} günü {hizmet.Ad} için {saatSayisi} uygun saat seçeneği var. Aşağıdan birini seçebilirsin.",
            Randevu: randevu);
    }

    private Task<PatiAsistaniHayvani[]> HayvanlariGetir(string uyeId, CancellationToken iptal) =>
        hastalar.SahibeAit(uyeId).AsNoTracking().OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .Select(h => new PatiAsistaniHayvani(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo)).ToArrayAsync(iptal);

    private static bool RandevuSorusu(string[] kelimeler) =>
        kelimeler.Any(k => k.StartsWith("randevu", StringComparison.Ordinal) || k.StartsWith("musait", StringComparison.Ordinal)) ||
        (kelimeler.Contains("uygun") || kelimeler.Contains("bos")) &&
        kelimeler.Any(k => k.StartsWith("saat", StringComparison.Ordinal) || k.StartsWith("veteriner", StringComparison.Ordinal));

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

public sealed record PatiAsistaniHayvani(int Id, string Ad, string Tur, string Irk, DateOnly DogumTarihi, decimal Kilo);
public sealed record PatiAsistaniRandevuSecimi(int HizmetId, string HizmetAdi, DateOnly Tarih,
    IReadOnlyList<HekimSaatleri> Veterinerler, IReadOnlyList<PatiAsistaniHayvani> Hayvanlar, int? EvcilHayvanId);
public sealed record PatiAsistaniCevabi(string Metin, IReadOnlyList<PatiAsistaniHayvani>? Secenekler = null,
    int? EvcilHayvanId = null, PatiAsistaniRandevuSecimi? Randevu = null, PatiAsistaniKaynak? Kaynak = null,
    int? RandevuDetayId = null);
public sealed record PatiAsistaniKaynak(string Baslik, string Url);
