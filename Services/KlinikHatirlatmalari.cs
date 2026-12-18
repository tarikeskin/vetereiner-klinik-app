using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public sealed class KlinikHatirlatmalari(KlinikDb db, RandevuIslemleri randevular)
{
    public async Task<List<KlinikHatirlatmasi>> Listele(string uyeId, CancellationToken iptal)
    {
        var simdi = CalismaTakvimi.KlinikZamani;
        var hatirlatmalar = await YaklasanOnayliRandevular(uyeId, simdi).AsNoTracking()
            .Select(r => new KlinikHatirlatmasi(HatirlatmaTuru.Randevu, r.Id, r.EvcilHayvanId, r.EvcilHayvan.Ad,
                r.Hizmet.Ad, r.Baslangic, r.OkunanHatirlatmaBaslangici == r.Baslangic)).ToListAsync(iptal);

        var bugun = DateOnly.FromDateTime(simdi);
        var dozlar = await YaklasanDozlar(uyeId, bugun, iptal);
        hatirlatmalar.AddRange(dozlar.Select(a => new KlinikHatirlatmasi(HatirlatmaTuru.Asi, a.Id, a.EvcilHayvanId,
            a.EvcilHayvan.Ad, a.Ad, a.SonrakiDozTarihi!.Value.ToDateTime(TimeOnly.MinValue),
            a.OkunanHatirlatmaTarihi == a.SonrakiDozTarihi)));

        return hatirlatmalar.OrderBy(h => h.Tarih).ThenBy(h => h.Tur).ThenBy(h => h.KayitId).ToList();
    }

    public async Task<bool> RandevuyuOku(string uyeId, int id, DateTime tarih, CancellationToken iptal) =>
        await YaklasanOnayliRandevular(uyeId, CalismaTakvimi.KlinikZamani)
            .Where(r => r.Id == id && r.Baslangic == tarih)
            .ExecuteUpdateAsync(ayar => ayar.SetProperty(r => r.OkunanHatirlatmaBaslangici, tarih), iptal) > 0;

    public async Task<int?> AsiyiOku(string uyeId, int id, DateOnly tarih, CancellationToken iptal)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(iptal);
        var dozlar = await YaklasanDozlar(uyeId, CalismaTakvimi.Bugun, iptal);
        var doz = dozlar.Find(a => a.Id == id && a.SonrakiDozTarihi == tarih);
        if (doz == null) return null;

        await db.AsiKayitlari.Where(a => a.Id == doz.Id)
            .ExecuteUpdateAsync(ayar => ayar.SetProperty(a => a.OkunanHatirlatmaTarihi, tarih), iptal);
        await transaction.CommitAsync(iptal);
        return doz.EvcilHayvanId;
    }

    private IQueryable<Randevu> YaklasanOnayliRandevular(string uyeId, DateTime simdi)
    {
        var sinir = simdi.AddHours(24);
        return randevular.UyeyeAit(uyeId)
            .Where(r => r.Durum == RandevuDurumu.Onaylandi && r.Baslangic >= simdi && r.Baslangic <= sinir);
    }

    private async Task<List<AsiKaydi>> YaklasanDozlar(string uyeId, DateOnly bugun, CancellationToken iptal)
    {
        var sinir = bugun.AddDays(7);
        var uyeKayitlari = db.AsiKayitlari.AsNoTracking().Where(a => a.EvcilHayvan.SahipId == uyeId);
        var hayvanlar = uyeKayitlari.Where(a => a.SonrakiDozTarihi >= bugun && a.SonrakiDozTarihi <= sinir)
            .Select(a => a.EvcilHayvanId);
        var kayitlar = await uyeKayitlari.Where(a => hayvanlar.Contains(a.EvcilHayvanId))
            .Include(a => a.EvcilHayvan).ToListAsync(iptal);

        return kayitlar.GroupBy(a => a.EvcilHayvanId)
            .SelectMany(grup => HastaTakibi.TakvimHazirla(grup).SonrakiDozlar)
            .Where(a => a.SonrakiDozTarihi >= bugun && a.SonrakiDozTarihi <= sinir).ToList();
    }
}
