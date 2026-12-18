using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public sealed record RandevuIslemSonucu(int? Id, string? Hata = null)
{
    public bool Bulunamadi => Id is null && Hata is null;
}

public sealed class RandevuIslemleri(KlinikDb db, CalismaTakvimi takvim, HastaTakibi hastaTakibi)
{
    public const string TamamlananRandevuDuzenlemeHatasi = "Planı düzenlemek için tamamlanmamış bir randevu seçin.";

    public IQueryable<Randevu> UyeyeAit(string uyeId) =>
        db.Randevular.Where(randevu => randevu.EvcilHayvan.SahipId == uyeId);

    public IQueryable<MuayeneGecmisiSatiri> MuayeneGecmisi(string uyeId, int evcilHayvanId) =>
        UyeyeAit(uyeId).AsNoTracking()
            .Where(r => r.EvcilHayvanId == evcilHayvanId && r.Durum == RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.TamamlanmaZamani ?? r.Baslangic)
            .ThenByDescending(r => r.Id)
            .Select(r => new MuayeneGecmisiSatiri(r.Hizmet.Ad, r.Veteriner.Ad,
                r.TamamlanmaZamani ?? r.Baslangic, r.MuayeneNotu));

    public IQueryable<Randevu> Yonetilebilen(string kullaniciId, bool admin) =>
        admin ? db.Randevular : db.Randevular.Where(randevu => randevu.Veteriner.KullaniciId == kullaniciId);

    public async Task<RandevuFormSayfasi> FormuHazirla(string uyeId, int? id, int? evcilHayvanId, int? hizmetId,
        DateOnly tarih, string? seciliSaat, Randevu? yonetilenRandevu = null)
    {
        var hayvanlar = await hastaTakibi.SahibeAit(uyeId).AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        var hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Id).ToListAsync();
        if (yonetilenRandevu != null && hizmetler.Find(h => h.Id == yonetilenRandevu.HizmetId) is { } kayitliHizmet)
        {
            kayitliHizmet.SureDakika = yonetilenRandevu.SureDakika;
            kayitliHizmet.Ucret = yonetilenRandevu.Ucret;
        }

        var hayvan = hayvanlar.Find(h => h.Id == evcilHayvanId) ?? hayvanlar.FirstOrDefault();
        var hizmet = hizmetler.Find(h => h.Id == hizmetId) ?? hizmetler.FirstOrDefault();
        var hekimler = hayvan == null || hizmet == null ? [] : await takvim.UygunSaatler(hizmet, tarih, hayvan.Id, id);
        return new(id, hayvan?.Id, hizmet?.Id, tarih, hayvanlar, hizmetler, hekimler, seciliSaat, yonetilenRandevu != null);
    }

    public async Task<RandevuIslemSonucu> Kaydet(string uyeId, int? id, RandevuIstegi istek)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var randevu = id.HasValue
            ? await UyeyeAit(uyeId).SingleOrDefaultAsync(r => r.Id == id)
            : new Randevu();
        if (randevu == null) return new(null);
        if (id.HasValue && !randevu.UyeDuzenleyebilir(CalismaTakvimi.KlinikZamani))
            return new(id, "Yalnızca gelecekteki, bekleyen randevu talepleri düzenlenebilir.");

        var hata = await PlaniGuncelle(randevu, uyeId, istek, yonetim: false);
        if (hata != null) return new(id, hata);

        randevu.Durum = RandevuDurumu.Bekliyor;
        if (!id.HasValue)
        {
            randevu.TalepZamani = CalismaTakvimi.KlinikZamani;
            db.Randevular.Add(randevu);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(randevu.Id);
    }

    public async Task<RandevuIslemSonucu> YonetimDuzenle(int id, RandevuIstegi istek)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var randevu = await db.Randevular.Include(r => r.EvcilHayvan).SingleOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return new(null);
        if (!randevu.YonetimDuzenleyebilir) return new(id, TamamlananRandevuDuzenlemeHatasi);

        var hata = await PlaniGuncelle(randevu, randevu.EvcilHayvan.SahipId, istek, yonetim: true);
        if (hata != null) return new(id, hata);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(id);
    }

    public async Task<bool> YonetimSil(int id) => await db.Randevular.Where(r => r.Id == id).ExecuteDeleteAsync() > 0;

    private async Task<string?> PlaniGuncelle(Randevu randevu, string uyeId, RandevuIstegi istek, bool yonetim)
    {
        if (!await hastaTakibi.SahibeAit(uyeId).AnyAsync(h => h.Id == istek.EvcilHayvanId))
            return yonetim ? "Randevu sahibine ait bir evcil hayvan seçin." : "Kayıtlı evcil hayvanlarından birini seç.";
        var hizmet = await db.Hizmetler.AsNoTracking().SingleOrDefaultAsync(h => h.Id == istek.HizmetId);
        if (hizmet == null) return "Geçerli bir hizmet seç.";

        var kayitliHizmet = yonetim && randevu.HizmetId == hizmet.Id;
        var sureDakika = kayitliHizmet ? randevu.SureDakika : hizmet.SureDakika;
        var ucret = kayitliHizmet ? randevu.Ucret : hizmet.Ucret;
        var baslangic = istek.Tarih.ToDateTime(istek.Saat);
        var hata = await takvim.RandevuSaatiHatasi(hizmet.Id, sureDakika, istek.VeterinerId,
            baslangic, istek.EvcilHayvanId, randevu.Id == 0 ? null : randevu.Id);
        if (hata != null) return hata;

        if (randevu.Baslangic != baslangic) randevu.OkunanHatirlatmaBaslangici = null;
        randevu.EvcilHayvanId = istek.EvcilHayvanId;
        randevu.HizmetId = hizmet.Id;
        randevu.VeterinerId = istek.VeterinerId;
        randevu.Baslangic = baslangic;
        randevu.Bitis = baslangic.AddMinutes(sureDakika);
        randevu.SureDakika = sureDakika;
        randevu.Ucret = ucret;
        return null;
    }

    public async Task<RandevuIslemSonucu> Sil(string uyeId, int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var randevu = await UyeyeAit(uyeId).SingleOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return new(null);
        if (!randevu.UyeDuzenleyebilir(CalismaTakvimi.KlinikZamani))
            return new(id, "Yalnızca gelecekteki, bekleyen randevu talepleri silinebilir.");

        db.Randevular.Remove(randevu);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(id);
    }

    public async Task<RandevuIslemSonucu> KararVer(string kullaniciId, bool admin, int id, bool onayla)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var randevu = await Yonetilebilen(kullaniciId, admin).SingleOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return new(null);
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return new(id, "Bu talep için zaten karar verilmiş.");

        if (onayla)
        {
            var hata = await takvim.RandevuSaatiHatasi(randevu.HizmetId, randevu.SureDakika,
                randevu.VeterinerId, randevu.Baslangic, randevu.EvcilHayvanId, randevu.Id);
            if (hata != null) return new(id, hata);
        }

        randevu.Durum = onayla ? RandevuDurumu.Onaylandi : RandevuDurumu.Reddedildi;
        BildirimEkle(randevu, CalismaTakvimi.KlinikZamani);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(id);
    }

    public async Task<RandevuIslemSonucu> HazirlikNotunuKaydet(string kullaniciId, bool admin, int id, string? hazirlikNotu)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var randevu = await Yonetilebilen(kullaniciId, admin).SingleOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return new(null);
        if (!randevu.HazirlikNotuDuzenlenebilir(CalismaTakvimi.KlinikZamani))
            return new(id, "Hazırlık notunu düzenlemek için henüz başlamamış, bekleyen veya onaylı bir randevu seçin.");

        var not = hazirlikNotu?.Trim();
        if (not is { Length: > Randevu.HazirlikNotuAzamiUzunluk })
            return new(id, $"Hazırlık notunu {Randevu.HazirlikNotuAzamiUzunluk} karakterle sınırlandırın.");

        randevu.HazirlikNotu = string.IsNullOrEmpty(not) ? null : not;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(id);
    }

    public IQueryable<Randevu> YaklasanRandevular(string uyeId, DateTime simdi) => UyeyeAit(uyeId)
        .Where(r => (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) && r.Baslangic > simdi);

    public async Task<RandevuIslemSonucu> HazirlikMaddesiEkle(string kullaniciId, bool admin, int id, string? metin,
        CancellationToken iptal)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(iptal);
        var randevu = await Yonetilebilen(kullaniciId, admin).Include(r => r.HazirlikMaddeleri)
            .SingleOrDefaultAsync(r => r.Id == id, iptal);
        if (randevu == null) return new(null);
        if (!randevu.HazirlikNotuDuzenlenebilir(CalismaTakvimi.KlinikZamani))
            return new(id, "Hazırlık listesi randevu başlamadan düzenlenebilir.");

        metin = metin?.Trim();
        if (metin is not { Length: > 0 and <= RandevuHazirlikMaddesi.AzamiUzunluk })
            return new(id, $"Hazırlık maddesini 1–{RandevuHazirlikMaddesi.AzamiUzunluk} karakter arasında yazın.");
        if (randevu.HazirlikMaddeleri.Count >= RandevuHazirlikMaddesi.ListeSiniri)
            return new(id, $"Bir randevuya en fazla {RandevuHazirlikMaddesi.ListeSiniri} hazırlık maddesi eklenebilir.");
        if (randevu.HazirlikMaddeleri.Any(m => string.Equals(m.Metin, metin, StringComparison.OrdinalIgnoreCase)))
            return new(id, "Bu hazırlık maddesi listede var.");

        randevu.HazirlikMaddeleri.Add(new RandevuHazirlikMaddesi { Metin = metin });
        await db.SaveChangesAsync(iptal);
        await transaction.CommitAsync(iptal);
        return new(id);
    }

    public Task<int> HazirlikMaddesiSil(string kullaniciId, bool admin, int id, int maddeId, CancellationToken iptal) =>
        DuzenlenebilirHazirlikMaddeleri(Yonetilebilen(kullaniciId, admin), id, maddeId).ExecuteDeleteAsync(iptal);

    public Task<int> HazirlikIsaretle(string uyeId, int id, int maddeId, bool tamamlandi, CancellationToken iptal) =>
        DuzenlenebilirHazirlikMaddeleri(UyeyeAit(uyeId), id, maddeId)
            .ExecuteUpdateAsync(ayar => ayar.SetProperty(m => m.Tamamlandi, tamamlandi), iptal);

    private IQueryable<RandevuHazirlikMaddesi> DuzenlenebilirHazirlikMaddeleri(IQueryable<Randevu> randevular,
        int id, int maddeId)
    {
        var simdi = CalismaTakvimi.KlinikZamani;
        return db.RandevuHazirlikMaddeleri.Where(m => m.Id == maddeId && m.RandevuId == id &&
            randevular.Any(r => r.Id == m.RandevuId && r.Baslangic > simdi &&
                (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)));
    }

    public async Task<RandevuIslemSonucu> Tamamla(string kullaniciId, bool admin, int id, string? muayeneNotu)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var randevu = await Yonetilebilen(kullaniciId, admin).SingleOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return new(null);
        var notEkliyor = randevu.MuayeneNotuEklenebilir;
        if (randevu.Durum != RandevuDurumu.Onaylandi && !notEkliyor)
            return new(id, "Muayene için onaylanmış bir randevu seçin.");

        var not = muayeneNotu?.Trim();
        if (string.IsNullOrEmpty(not) && (!admin || notEkliyor))
            return new(id, "Muayene notunu girin.");
        if (not is { Length: > Randevu.MuayeneNotuAzamiUzunluk })
            return new(id, $"Muayene notunu {Randevu.MuayeneNotuAzamiUzunluk} karakterle sınırlandırın.");

        randevu.MuayeneNotu = string.IsNullOrEmpty(not) ? null : not;
        if (!notEkliyor)
        {
            var zaman = CalismaTakvimi.KlinikZamani;
            randevu.TamamlanmaZamani = zaman;
            randevu.Durum = RandevuDurumu.Tamamlandi;
            BildirimEkle(randevu, zaman);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(id);
    }

    public Task<List<RandevuBildirimiSatiri>> Bildirimler(string uyeId, CancellationToken iptal) =>
        UyeBildirimleri(uyeId).AsNoTracking()
            .OrderByDescending(b => b.OlusmaZamani).ThenByDescending(b => b.RandevuId).ThenByDescending(b => b.Durum)
            .Select(b => new RandevuBildirimiSatiri(b.RandevuId, b.Randevu.EvcilHayvan.Ad, b.Randevu.Hizmet.Ad,
                b.Durum, b.OlusmaZamani, b.Okundu)).ToListAsync(iptal);

    public Task<int> OkunmamisBildirimSayisi(string uyeId, CancellationToken iptal) =>
        UyeBildirimleri(uyeId).CountAsync(b => !b.Okundu, iptal);

    public async Task<bool> BildirimiOku(string uyeId, int randevuId, RandevuDurumu durum, CancellationToken iptal) =>
        await UyeBildirimleri(uyeId).Where(b => b.RandevuId == randevuId && b.Durum == durum)
            .ExecuteUpdateAsync(ayar => ayar.SetProperty(b => b.Okundu, true), iptal) > 0;

    private IQueryable<RandevuBildirimi> UyeBildirimleri(string uyeId) =>
        db.RandevuBildirimleri.Where(b => b.Randevu.EvcilHayvan.SahipId == uyeId);

    private void BildirimEkle(Randevu randevu, DateTime zaman) => db.RandevuBildirimleri.Add(new RandevuBildirimi
    {
        RandevuId = randevu.Id,
        Durum = randevu.Durum,
        OlusmaZamani = zaman
    });
}
