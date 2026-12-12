using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public sealed record HizmetRaporSatiri(int HizmetId, string HizmetAdi, int ToplamRandevu,
    int Bekleyen, int Onaylanan, int Reddedilen, int Tamamlanan, decimal Ciro);

public sealed record RandevuRaporuDto(DateOnly Baslangic, DateOnly Bitis, int ToplamRandevu,
    int TamamlananRandevu, decimal Ciro, IReadOnlyList<HizmetRaporSatiri> Hizmetler);

public sealed class RandevuRaporu(KlinikDb db)
{
    public async Task<RandevuRaporuDto> Olustur(DateOnly baslangic, DateOnly bitis, int? hizmetId,
        CancellationToken iptal)
    {
        var ilkSaat = baslangic.ToDateTime(TimeOnly.MinValue);
        var sonSaat = bitis.ToDateTime(TimeOnly.MaxValue);
        var satirlar = await db.Randevular.AsNoTracking()
            .Where(r => r.Baslangic >= ilkSaat && r.Baslangic <= sonSaat &&
                (hizmetId == null || r.HizmetId == hizmetId))
            .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })
            .OrderBy(grup => grup.Key.Ad).ThenBy(grup => grup.Key.HizmetId)
            .Select(grup => new HizmetRaporSatiri(grup.Key.HizmetId, grup.Key.Ad, grup.Count(),
                grup.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                grup.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                grup.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                grup.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                grup.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)))
            .ToListAsync(iptal);

        return new(baslangic, bitis, satirlar.Sum(s => s.ToplamRandevu),
            satirlar.Sum(s => s.Tamamlanan), satirlar.Sum(s => s.Ciro), satirlar);
    }
}
