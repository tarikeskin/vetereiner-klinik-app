using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

[McpServerToolType]
public sealed class KlinikMcpAraclari(HizmetKatalogu hizmetler, CalismaTakvimi takvim,
    HastaTakibi hastalar, RandevuIslemleri randevular)
{
    private const string HayvanBulunamadi = "Hesabınızda belirtilen evcil hayvan bulunamadı.";
    private static readonly StringComparer HayvanAdiKarsilastirici =
        StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Bir hizmet için seçilen tarihteki uygun veterinerleri ve saatleri listeler. Evcil hayvan kimliği verilirse hayvanın kendi randevularıyla çakışan saatler de elenir.")]
    public async Task<UygunSaatSonucu> UygunSaatler(ClaimsPrincipal? uye, CancellationToken iptal,
        [Description("Hizmetin sayısal kimliği.")] int hizmetId,
        [Description("Klinik yerel tarihi (Europe/Istanbul), yyyy-MM-dd biçiminde.")] string tarih,
        [Description("Üyenin evcil hayvanının sayısal kimliği, isteğe bağlı.")] int? evcilHayvanId = null)
    {
        var uyeId = UyeKimligi(uye);
        var gun = TarihiCoz(tarih);
        KimlikDogrula(hizmetId, "hizmetId");
        if (evcilHayvanId is int hayvanId)
        {
            KimlikDogrula(hayvanId, "evcilHayvanId");
            if (!await hastalar.SahibeAit(uyeId).AnyAsync(hayvan => hayvan.Id == hayvanId, iptal))
                throw new McpException(HayvanBulunamadi);
        }

        var hizmet = hizmetler.Bul(hizmetId) ?? throw new McpException("Hizmet bulunamadı.");
        var uygunHekimler = await takvim.UygunSaatler(hizmet, gun, evcilHayvanId);
        return new(hizmet.Id, gun, uygunHekimler);
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Üyenin evcil hayvanına ait aşı geçmişini ve sonraki doz tarihlerini listeler. Aynı adlı hayvanlar evcil hayvan kimliği ile ayrılır.")]
    public async Task<AsiTakvimiSonucu> AsiTakvimi(ClaimsPrincipal? uye, CancellationToken iptal,
        [Description("Evcil hayvanın kayıtlardaki adı.")] string hayvanAdi,
        [Description("Üyenin evcil hayvanının sayısal kimliği, aynı adlı hayvanları ayırmak için.")] int? evcilHayvanId = null)
    {
        var uyeId = UyeKimligi(uye);
        var arananAd = hayvanAdi?.Trim();
        if (string.IsNullOrEmpty(arananAd) || arananAd.Length > 80)
            throw new McpException("Evcil hayvanın adını 1–80 karakter arasında girin.");

        var uyeHayvanlari = hastalar.SahibeAit(uyeId).AsNoTracking();
        var adaylar = uyeHayvanlari;
        if (evcilHayvanId is int hayvanId)
        {
            KimlikDogrula(hayvanId, "evcilHayvanId");
            adaylar = adaylar.Where(hayvan => hayvan.Id == hayvanId);
        }

        var hayvanlar = await adaylar.OrderBy(hayvan => hayvan.Id)
            .Select(hayvan => new { hayvan.Id, hayvan.Ad }).ToListAsync(iptal);
        var eslesenler = hayvanlar.Where(hayvan => HayvanAdiKarsilastirici.Equals(hayvan.Ad, arananAd)).ToList();
        if (eslesenler.Count == 0)
            throw new McpException(HayvanBulunamadi);
        if (eslesenler.Count > 1)
        {
            var kimlikler = string.Join(", ", eslesenler.Select(hayvan => hayvan.Id));
            throw new McpException($"Hesabınızda bu adla birden fazla evcil hayvan var. evcilHayvanId alanında bu kimliklerden birini belirtin ({kimlikler}).");
        }

        var eslesenId = eslesenler[0].Id;
        var kayit = await uyeHayvanlari.Include(hayvan => hayvan.AsiKayitlari)
            .SingleOrDefaultAsync(hayvan => hayvan.Id == eslesenId, iptal)
            ?? throw new McpException(HayvanBulunamadi);
        var asiTakvimi = HastaTakibi.TakvimHazirla(kayit.AsiKayitlari);
        return new(kayit.Id, kayit.Ad,
            asiTakvimi.Gecmis.Select(asi => new AsiGecmisSatiri(asi.Ad, asi.UygulamaTarihi, asi.SonrakiDozTarihi)).ToArray(),
            asiTakvimi.SonrakiDozlar.Select(asi => new AsiSonrakiDozSatiri(asi.Ad, asi.SonrakiDozTarihi!.Value)).ToArray());
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Üyenin evcil hayvanı için bekleyen bir randevu talebi oluşturur. Aracı çağırmadan önce kullanıcıdan seçilen hayvan, hizmet, veteriner ve saat için onay alın.")]
    public async Task<RandevuOlusturmaSonucu> RandevuOlustur(ClaimsPrincipal? uye,
        [Description("Üyenin evcil hayvanının sayısal kimliği.")] int evcilHayvanId,
        [Description("Hizmetin sayısal kimliği.")] int hizmetId,
        [Description("Veterinerin sayısal kimliği.")] int veterinerId,
        [Description("Klinik yerel tarihi (Europe/Istanbul), yyyy-MM-dd biçiminde.")] string tarih,
        [Description("Klinik yerel saati (Europe/Istanbul), 24 saatlik HH:mm biçiminde.")] string saat)
    {
        var uyeId = UyeKimligi(uye);
        KimlikDogrula(evcilHayvanId, "evcilHayvanId");
        KimlikDogrula(hizmetId, "hizmetId");
        KimlikDogrula(veterinerId, "veterinerId");
        var gun = TarihiCoz(tarih);
        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            throw new McpException("Saati HH:mm biçiminde girin.");

        var istek = new RandevuIstegi(evcilHayvanId, hizmetId, veterinerId, gun, baslangic);
        var sonuc = await randevular.Kaydet(uyeId, id: null, istek);
        if (sonuc.Hata != null)
            throw new McpException(sonuc.Hata);
        if (sonuc.Id is not int randevuId)
            throw new McpException("Randevu talebi oluşturulamadı.");

        return new(randevuId, RandevuDurumu.Bekliyor.ToString(), evcilHayvanId, hizmetId, veterinerId, gun, saat);
    }

    private static string UyeKimligi(ClaimsPrincipal? uye)
    {
        var uyeId = uye?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (uye?.Identity?.IsAuthenticated != true || !uye.IsInRole("Üye") || string.IsNullOrWhiteSpace(uyeId))
            throw new McpException("Geçerli bir üye erişim anahtarı gerekli.");

        return uyeId;
    }

    private static DateOnly TarihiCoz(string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            throw new McpException("Tarihi yyyy-MM-dd biçiminde girin.");

        return gun;
    }

    private static void KimlikDogrula(int kimlik, string alan)
    {
        if (kimlik <= 0)
            throw new McpException($"{alan} pozitif bir tam sayı olmalı.");
    }
}

public sealed record UygunSaatSonucu(int HizmetId, DateOnly Tarih, IReadOnlyList<HekimSaatleri> Veterinerler);
public sealed record AsiGecmisSatiri(string Ad, DateOnly UygulamaTarihi, DateOnly? SonrakiDozTarihi);
public sealed record AsiSonrakiDozSatiri(string Ad, DateOnly Tarih);
public sealed record AsiTakvimiSonucu(int EvcilHayvanId, string HayvanAdi,
    IReadOnlyList<AsiGecmisSatiri> Gecmis, IReadOnlyList<AsiSonrakiDozSatiri> SonrakiDozlar);
public sealed record RandevuOlusturmaSonucu(int RandevuId, string Durum, int EvcilHayvanId, int HizmetId,
    int VeterinerId, DateOnly Tarih, string Saat);
