using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class CalismaTakvimi(KlinikDb db)
{
    public static DateTime KlinikZamani => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Europe/Istanbul");
    public static DateOnly Bugun => DateOnly.FromDateTime(KlinikZamani);

    public async Task<string?> KlinikKaydet(DayOfWeek gun, bool kapali, TimeOnly acilis, TimeOnly kapanis)
    {
        if (!kapali && acilis >= kapanis) return "Açılış, kapanıştan önce olmalı.";
        await using var tx = await db.Database.BeginTransactionAsync();
        if (await db.HizmetSaatleri.AnyAsync(s => s.Gun == gun &&
            (kapali || s.Baslangic < acilis || s.Bitis > kapanis)))
            return "Önce bu günün yeni çalışma saatleri dışında kalan hekim programlarını düzenleyin.";

        var kayit = await db.KlinikGunleri.FindAsync(gun);
        if (kapali)
        {
            if (kayit != null) db.Remove(kayit);
        }
        else
        {
            if (kayit == null) db.Add(kayit = new KlinikGunu { Gun = gun });
            kayit.Acilis = acilis;
            kayit.Kapanis = kapanis;
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }

    public async Task<string?> SaatKaydet(HizmetSaati saat)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var klinik = await db.KlinikGunleri.FindAsync(saat.Gun);
        var hizmet = await db.Hizmetler.FindAsync(saat.HizmetId);
        if (hizmet == null || await db.Veterinerler.FindAsync(saat.VeterinerId) == null)
            return "Geçerli bir hizmet ve hekim seçin.";
        if (klinik == null || saat.Baslangic < klinik.Acilis || saat.Bitis > klinik.Kapanis)
            return "Hekim programı kliniğin açık olduğu saatler içinde olmalı.";
        if ((saat.Bitis.ToTimeSpan() - saat.Baslangic.ToTimeSpan()).TotalMinutes < hizmet.SureDakika)
            return "Saat aralığı en az hizmet süresi kadar olmalı.";
        if (await db.HizmetSaatleri.AnyAsync(s => s.Id != saat.Id && s.VeterinerId == saat.VeterinerId &&
            s.HizmetId == saat.HizmetId && s.Gun == saat.Gun && s.Baslangic < saat.Bitis && s.Bitis > saat.Baslangic))
            return "Bu hekimin aynı hizmet için çakışan bir saat aralığı var.";

        if (saat.Id == 0) db.Add(saat);
        else
        {
            var onceki = await db.HizmetSaatleri.FindAsync(saat.Id);
            if (onceki == null) return "Düzenlenen saat aralığı bulunamadı.";
            if (await RandevuProgramiBozulur(onceki, saat))
                return "Bu değişiklik mevcut bir randevunun saatini program dışında bırakır.";
            db.Entry(onceki).CurrentValues.SetValues(saat);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }

    public async Task<(bool Bulundu, string? Hata)> SaatSil(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var saat = await db.HizmetSaatleri.FindAsync(id);
        if (saat == null) return (false, null);
        if (await RandevuProgramiBozulur(saat, null))
            return (true, "Bu saat aralığında henüz geçerli bir randevu var.");

        db.HizmetSaatleri.Remove(saat);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, null);
    }

    public async Task<List<HekimSaatleri>> UygunSaatler(Hizmet hizmet, DateOnly tarih,
        int? hayvanId = null, int? haricRandevuId = null)
    {
        var simdi = KlinikZamani;
        if (tarih < DateOnly.FromDateTime(simdi) || hizmet.SureDakika is < 1 or > 1440) return [];
        var klinik = await db.KlinikGunleri.AsNoTracking().SingleOrDefaultAsync(gun => gun.Gun == tarih.DayOfWeek);
        if (klinik == null) return [];
        var program = await (from s in db.HizmetSaatleri
            join v in db.Veterinerler on s.VeterinerId equals v.Id
            where s.Gun == tarih.DayOfWeek && s.HizmetId == hizmet.Id
            orderby v.Ad, v.Id, s.Baslangic
            select new { v.Id, v.Ad, v.Uzmanlik, Saat = s }).AsNoTracking().ToListAsync();
        if (program.Count == 0) return [];

        var gunBaslangici = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitisi = tarih.ToDateTime(TimeOnly.MaxValue);
        var hekimler = program.Select(p => p.Id).Distinct().ToArray();
        var randevular = await CakisanRandevular(gunBaslangici, gunBitisi, hekimler, hayvanId, haricRandevuId)
            .Select(r => new { r.VeterinerId, r.EvcilHayvanId, r.Baslangic, r.Bitis })
            .ToListAsync();

        var sonuc = new List<HekimSaatleri>();
        foreach (var grup in program.GroupBy(p => new { p.Id, p.Ad, p.Uzmanlik }))
        {
            var hekim = grup.Key;
            var dolu = randevular.Where(r => r.VeterinerId == hekim.Id || r.EvcilHayvanId == hayvanId).ToList();
            var saatler = new List<string>();
            foreach (var kayit in grup)
            {
                var (ilk, son) = RandevuPenceresi(klinik, kayit.Saat);
                for (var dakika = ilk; dakika + hizmet.SureDakika <= son; dakika += hizmet.SureDakika)
                {
                    var baslangic = gunBaslangici.AddMinutes(dakika);
                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);
                    if (baslangic > simdi && !dolu.Any(r => r.Baslangic < bitis && r.Bitis > baslangic))
                        saatler.Add(baslangic.ToString("HH:mm", CultureInfo.InvariantCulture));
                }
            }
            if (saatler.Count > 0) sonuc.Add(new(hekim.Id, hekim.Ad, hekim.Uzmanlik, saatler));
        }
        return sonuc;
    }

    public async Task<string?> RandevuSaatiHatasi(int hizmetId, int sureDakika, int veterinerId, DateTime baslangic,
        int hayvanId, int? haricRandevuId = null)
    {
        if (baslangic <= KlinikZamani) return "Geçmiş bir saat için randevu alınamaz.";
        if (sureDakika is < 1 or > 1440 || baslangic.Ticks % TimeSpan.TicksPerMinute != 0)
            return "Geçerli bir randevu saati ve hizmet süresi seçin.";

        var klinik = await db.KlinikGunleri.AsNoTracking().SingleOrDefaultAsync(gun => gun.Gun == baslangic.DayOfWeek);
        if (klinik == null) return "Klinik seçilen gün kapalı.";
        var (acilis, kapanis) = DakikaAraligi(klinik.Acilis, klinik.Kapanis);
        var dakika = (int)baslangic.TimeOfDay.TotalMinutes;
        if (dakika < acilis || dakika + sureDakika > kapanis)
            return "Hizmetin tamamı kliniğin çalışma saatlerine sığmalı.";

        var program = await db.HizmetSaatleri.AsNoTracking().Where(s =>
            s.VeterinerId == veterinerId && s.HizmetId == hizmetId && s.Gun == baslangic.DayOfWeek).ToListAsync();
        if (!program.Any(saat => PencereyeSigiyor(RandevuPenceresi(klinik, saat), dakika, sureDakika)))
            return "Seçilen veteriner bu hizmet için o saatte uygun değil.";

        var bitis = baslangic.AddMinutes(sureDakika);
        var cakismalar = await CakisanRandevular(baslangic, bitis, [veterinerId], hayvanId, haricRandevuId)
            .Select(r => r.VeterinerId).ToListAsync();
        if (cakismalar.Contains(veterinerId)) return "Veterinerin bu saat aralığında başka bir randevusu var.";
        return cakismalar.Count > 0 ? "Evcil hayvanınızın bu saat aralığında başka bir randevusu var." : null;
    }

    private IQueryable<Randevu> AktifRandevular() => db.Randevular.AsNoTracking()
        .Where(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi
            || r.Durum == RandevuDurumu.Tamamlandi);

    private IQueryable<Randevu> CakisanRandevular(DateTime baslangic, DateTime bitis, int[] hekimler,
        int? hayvanId, int? haricRandevuId) =>
        AktifRandevular().Where(r => (haricRandevuId == null || r.Id != haricRandevuId)
            && r.Baslangic < bitis && r.Bitis > baslangic
            && (hekimler.Contains(r.VeterinerId) || (hayvanId.HasValue && r.EvcilHayvanId == hayvanId)));

    private async Task<bool> RandevuProgramiBozulur(HizmetSaati onceki, HizmetSaati? yeni)
    {
        var simdi = KlinikZamani;
        var randevular = await AktifRandevular()
            .Where(r => r.VeterinerId == onceki.VeterinerId && r.HizmetId == onceki.HizmetId && r.Bitis > simdi)
            .Select(r => new { r.Baslangic, r.SureDakika }).ToListAsync();

        var eskiAralik = DakikaAraligi(onceki.Baslangic, onceki.Bitis);
        var ayniProgram = yeni != null && yeni.Gun == onceki.Gun && yeni.HizmetId == onceki.HizmetId
            && yeni.VeterinerId == onceki.VeterinerId;
        var yeniAralik = ayniProgram ? DakikaAraligi(yeni!.Baslangic, yeni.Bitis) : default;
        return randevular.Where(r => r.Baslangic.DayOfWeek == onceki.Gun).Any(r =>
        {
            var dakika = (int)r.Baslangic.TimeOfDay.TotalMinutes;
            return PencereyeSigiyor(eskiAralik, dakika, r.SureDakika)
                && (!ayniProgram || !PencereyeSigiyor(yeniAralik, dakika, r.SureDakika));
        });
    }

    private static (int Ilk, int Son) RandevuPenceresi(KlinikGunu klinik, HizmetSaati saat) =>
        DakikaAraligi(saat.Baslangic > klinik.Acilis ? saat.Baslangic : klinik.Acilis,
            saat.Bitis < klinik.Kapanis ? saat.Bitis : klinik.Kapanis);

    private static (int Ilk, int Son) DakikaAraligi(TimeOnly baslangic, TimeOnly bitis) =>
        ((int)Math.Ceiling(baslangic.ToTimeSpan().TotalMinutes), (int)Math.Floor(bitis.ToTimeSpan().TotalMinutes));

    private static bool PencereyeSigiyor((int Ilk, int Son) aralik, int dakika, int sureDakika) =>
        sureDakika > 0 && dakika >= aralik.Ilk && dakika + sureDakika <= aralik.Son
            && (dakika - aralik.Ilk) % sureDakika == 0;
}
