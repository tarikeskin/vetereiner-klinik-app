using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public sealed record RandevuIslemSonucu(int? Id, string? Hata = null)
{
    public bool Bulunamadi => Id is null && Hata is null;
}

public sealed class RandevuIslemleri(KlinikDb db, CalismaTakvimi takvim)
{
    public IQueryable<Randevu> UyeyeAit(string uyeId) =>
        db.Randevular.Where(randevu => randevu.EvcilHayvan.SahipId == uyeId);

    public IQueryable<Randevu> Yonetilebilen(string kullaniciId, bool admin) =>
        admin ? db.Randevular : db.Randevular.Where(randevu => randevu.Veteriner.KullaniciId == kullaniciId);

    public async Task<RandevuIslemSonucu> Kaydet(string uyeId, int? id, RandevuIstegi istek)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var randevu = id.HasValue
            ? await UyeyeAit(uyeId).SingleOrDefaultAsync(r => r.Id == id)
            : new Randevu();
        if (randevu == null) return new(null);
        if (id.HasValue && !randevu.UyeDuzenleyebilir(CalismaTakvimi.KlinikZamani))
            return new(id, "Yalnızca gelecekteki, bekleyen randevu talepleri düzenlenebilir.");

        if (!await db.EvcilHayvanlar.AnyAsync(h => h.Id == istek.EvcilHayvanId && h.SahipId == uyeId))
            return new(id, "Kayıtlı evcil hayvanlarından birini seç.");
        var hizmet = await db.Hizmetler.AsNoTracking().SingleOrDefaultAsync(h => h.Id == istek.HizmetId);
        if (hizmet == null) return new(id, "Geçerli bir hizmet seç.");

        var baslangic = istek.Tarih.ToDateTime(istek.Saat);
        var hata = await takvim.RandevuSaatiHatasi(hizmet.Id, hizmet.SureDakika, istek.VeterinerId,
            baslangic, istek.EvcilHayvanId, id);
        if (hata != null) return new(id, hata);

        randevu.EvcilHayvanId = istek.EvcilHayvanId;
        randevu.HizmetId = hizmet.Id;
        randevu.VeterinerId = istek.VeterinerId;
        randevu.Baslangic = baslangic;
        randevu.Bitis = baslangic.AddMinutes(hizmet.SureDakika);
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;
        randevu.Durum = RandevuDurumu.Bekliyor;
        if (!id.HasValue) db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(randevu.Id);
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
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(id);
    }

    public async Task<RandevuIslemSonucu> Tamamla(string veterinerKullaniciId, int id, string? muayeneNotu)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var randevu = await Yonetilebilen(veterinerKullaniciId, admin: false).SingleOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return new(null);
        if (randevu.Durum != RandevuDurumu.Onaylandi)
            return new(id, "Muayene için onaylanmış bir randevu seçin.");

        var not = muayeneNotu?.Trim();
        if (string.IsNullOrEmpty(not))
            return new(id, "Randevuyu tamamlamak için muayene notu girin.");
        if (not.Length > Randevu.MuayeneNotuAzamiUzunluk)
            return new(id, $"Muayene notunu {Randevu.MuayeneNotuAzamiUzunluk} karakterle sınırlandırın.");

        randevu.MuayeneNotu = not;
        randevu.TamamlanmaZamani = CalismaTakvimi.KlinikZamani;
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(id);
    }
}
