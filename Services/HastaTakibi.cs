using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public sealed class HastaTakibi(KlinikDb db)
{
    private static readonly StringComparer AsiAdiKarsilastirici =
        StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    public IQueryable<EvcilHayvan> SahibeAit(string? sahipId) =>
        db.EvcilHayvanlar.Where(hayvan => hayvan.SahipId == sahipId);

    public Task<bool> FotografVar(int hayvanId, CancellationToken iptal) =>
        db.EvcilHayvanFotograflari.AnyAsync(f => f.EvcilHayvanId == hayvanId, iptal);

    public Task<EvcilHayvanFotografi?> FotografiGetir(IQueryable<int> gorulebilenHayvanlar, CancellationToken iptal) =>
        db.EvcilHayvanFotograflari.AsNoTracking()
            .SingleOrDefaultAsync(f => gorulebilenHayvanlar.Contains(f.EvcilHayvanId), iptal);

    public async Task<AsiTakvimiSonucu?> AsiTakvimiGetir(string uyeId, int evcilHayvanId, CancellationToken iptal)
    {
        var hayvan = await SahibeAit(uyeId).AsNoTracking().Include(h => h.AsiKayitlari)
            .SingleOrDefaultAsync(h => h.Id == evcilHayvanId, iptal);
        if (hayvan == null) return null;

        var takvim = TakvimHazirla(hayvan.AsiKayitlari);
        return new(hayvan.Id, hayvan.Ad,
            takvim.Gecmis.Select(a => new AsiGecmisSatiri(a.Ad, a.UygulamaTarihi, a.SonrakiDozTarihi)).ToArray(),
            takvim.SonrakiDozlar.Select(a => new AsiSonrakiDozSatiri(a.Ad, a.SonrakiDozTarihi!.Value)).ToArray());
    }

    public static AsiTakvimi TakvimHazirla(IEnumerable<AsiKaydi> kayitlar)
    {
        var gecmis = kayitlar
            .OrderByDescending(kayit => kayit.UygulamaTarihi)
            .ThenByDescending(kayit => kayit.Id)
            .ToList();

        var sonrakiDozlar = gecmis
            .GroupBy(kayit => kayit.Ad, AsiAdiKarsilastirici)
            .Select(grup => grup.First())
            .Where(kayit => kayit.SonrakiDozTarihi.HasValue)
            .OrderBy(kayit => kayit.SonrakiDozTarihi)
            .ToList();

        return new AsiTakvimi(gecmis, sonrakiDozlar, CalismaTakvimi.Bugun);
    }
}

public sealed record AsiGecmisSatiri(string Ad, DateOnly UygulamaTarihi, DateOnly? SonrakiDozTarihi);
public sealed record AsiSonrakiDozSatiri(string Ad, DateOnly Tarih);
public sealed record AsiTakvimiSonucu(int EvcilHayvanId, string HayvanAdi,
    IReadOnlyList<AsiGecmisSatiri> Gecmis, IReadOnlyList<AsiSonrakiDozSatiri> SonrakiDozlar);
