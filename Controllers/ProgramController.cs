using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public class ProgramController(KlinikDb db, CalismaTakvimi takvim, UserManager<IdentityUser> users) : Controller
{
    public async Task<IActionResult> Index() => View(new ProgramSayfasi(
        await db.KlinikGunleri.ToListAsync(), await db.Veterinerler.OrderBy(v => v.Ad).ToListAsync(),
        await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync(), await db.HizmetSaatleri.OrderBy(s => s.Baslangic).ToListAsync()));

    [HttpPost]
    public async Task<IActionResult> Klinik([BindRequired] DayOfWeek gun, bool kapali, TimeOnly? acilis, TimeOnly? kapanis)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(gun) || (!kapali && (acilis == null || kapanis == null)))
            return Geri("Gün ve çalışma saatlerini kontrol edin.");
        return Geri(await takvim.KlinikKaydet(gun, kapali, acilis.GetValueOrDefault(), kapanis.GetValueOrDefault()));
    }

    [HttpPost]
    public async Task<IActionResult> Hekim([Bind(nameof(Veteriner.Id), nameof(Veteriner.Ad), nameof(Veteriner.Uzmanlik))] Veteriner form)
    {
        if (!ModelState.IsValid) return Geri("Hekim adı (en çok 100 karakter) ve uzmanlık (en çok 120 karakter) gerekli.");
        if (form.Id == 0) db.Add(form);
        else
        {
            var kayit = await db.Veterinerler.FindAsync(form.Id);
            if (kayit == null) return NotFound();
            kayit.Ad = form.Ad;
            kayit.Uzmanlik = form.Uzmanlik;
        }
        await db.SaveChangesAsync();
        return Geri();
    }

    [HttpGet]
    public async Task<IActionResult> HekimHesabi([FromRoute] int id)
    {
        var hekim = await db.Veterinerler.AsNoTracking().SingleOrDefaultAsync(v => v.Id == id);
        if (hekim == null) return NotFound();
        if (hekim.KullaniciId != null) return Geri("Bu hekimin bağlı bir hesabı var.");
        return HesapEkrani(hekim, new HesapFormu());
    }

    [HttpPost]
    public async Task<IActionResult> HekimHesabi([FromRoute] int id, HesapFormu form)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var hekim = await db.Veterinerler.FindAsync(id);
        if (hekim == null) return NotFound();
        if (hekim.KullaniciId != null) return Geri("Bu hekimin bağlı bir hesabı var.");
        if (!ModelState.IsValid) return HesapEkrani(hekim, form);

        var email = form.Email.Trim();
        if (await users.FindByEmailAsync(email) != null)
        {
            ModelState.AddModelError(nameof(form.Email), "Bu e-posta mevcut bir hesaba ait.");
            return HesapEkrani(hekim, form);
        }

        var kullanici = new IdentityUser { UserName = email, Email = email };
        var sonuc = await users.CreateAsync(kullanici, form.Parola);
        if (sonuc.Succeeded) sonuc = await users.AddToRoleAsync(kullanici, "Veteriner");
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError("", hata.Description);
            return HesapEkrani(hekim, form);
        }

        hekim.KullaniciId = kullanici.Id;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Geri("Veteriner hesabı oluşturuldu. Hekim bu e-posta ve parola ile giriş yapabilir.");
    }

    [HttpPost]
    public async Task<IActionResult> Saat(HizmetSaati form)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(form.Gun)) return Geri("Program bilgilerini kontrol edin.");
        return Geri(await takvim.SaatKaydet(form));
    }

    [HttpPost]
    public async Task<IActionResult> SaatSil(int id)
    {
        var sonuc = await takvim.SaatSil(id);
        return sonuc.Bulundu ? Geri(sonuc.Hata) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> HekimSil(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var hekim = await db.Veterinerler.FindAsync(id);
        if (hekim == null) return NotFound();
        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return Geri("Randevu kaydı bulunan hekim silinemez.");

        var kullaniciId = hekim.KullaniciId;
        db.Veterinerler.Remove(hekim);
        await db.SaveChangesAsync();
        if (kullaniciId != null && await users.FindByIdAsync(kullaniciId) is { } kullanici)
        {
            var sonuc = await users.DeleteAsync(kullanici);
            if (!sonuc.Succeeded) return Geri("Veteriner hesabı silinemedi. Hekim kaydı korundu.");
        }
        await transaction.CommitAsync();
        return Geri();
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Saatler(int? hizmetId, DateOnly? tarih)
    {
        if (!ModelState.IsValid) return BadRequest("Hizmet veya tarih geçersiz.");
        var hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Id).ToListAsync();
        var hizmet = hizmetId.HasValue ? hizmetler.Find(h => h.Id == hizmetId) : hizmetler.FirstOrDefault();
        if (hizmetId.HasValue && hizmet == null) return NotFound();
        var gun = tarih ?? CalismaTakvimi.Bugun;
        return View(new SaatSorgusu(await db.KlinikGunleri.ToListAsync(), hizmetler, hizmet?.Id,
            gun, hizmet == null ? [] : await takvim.UygunSaatler(hizmet, gun)));
    }

    private IActionResult Geri(string? hata = null)
    {
        TempData["ProgramMesaji"] = hata ?? "Değişiklik kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult HesapEkrani(Veteriner hekim, HesapFormu form)
    {
        ViewData["HekimId"] = hekim.Id;
        ViewData["HekimAdi"] = hekim.Ad;
        return View(nameof(HekimHesabi), form);
    }
}
