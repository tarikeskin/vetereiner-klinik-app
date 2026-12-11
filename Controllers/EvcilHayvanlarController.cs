using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Üye"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EvcilHayvanlarController(KlinikDb db, HastaTakibi takip, RandevuIslemleri randevular) : Controller
{
    private string? UyeId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private IQueryable<EvcilHayvan> Hayvanlarim => takip.SahibeAit(UyeId);

    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await Hayvanlarim.AsNoTracking().OrderBy(h => h.Ad).ThenBy(h => h.Id).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Detay([FromRoute] int id)
    {
        var uyeId = UyeId;
        if (uyeId == null) return Forbid();

        var hayvan = await takip.SahibeAit(uyeId).AsNoTracking().Include(h => h.AsiKayitlari)
            .SingleOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        var muayeneler = await randevular.UyeyeAit(uyeId).AsNoTracking()
            .Where(r => r.EvcilHayvanId == id && r.Durum == RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.TamamlanmaZamani ?? r.Baslangic)
            .ThenByDescending(r => r.Id)
            .Select(r => new MuayeneGecmisiSatiri(r.Hizmet.Ad, r.Veteriner.Ad,
                r.TamamlanmaZamani ?? r.Baslangic, r.MuayeneNotu))
            .ToListAsync();

        return View(new UyeHastaDetayi(hayvan, HastaTakibi.TakvimHazirla(hayvan.AsiKayitlari), muayeneler));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle([FromRoute] int? id)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (id == null) return View(new EvcilHayvanDuzenleme(null, new EvcilHayvanFormu()));

        var hayvan = await Hayvanlarim.AsNoTracking().SingleOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        var form = new EvcilHayvanFormu
        {
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo
        };
        return View(new EvcilHayvanDuzenleme(id, form));
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle([FromRoute] int? id, [Bind(Prefix = "Form")] EvcilHayvanFormu form)
    {
        var uyeId = UyeId;
        if (uyeId == null) return Forbid();

        await using var transaction = await db.Database.BeginTransactionAsync();
        var hayvan = id.HasValue
            ? await Hayvanlarim.SingleOrDefaultAsync(h => h.Id == id)
            : new EvcilHayvan { SahipId = uyeId };
        if (hayvan == null) return NotFound();

        if (form.Kilo is < 0.001m)
            ModelState.AddModelError("Form.Kilo", "Ağırlık en az 0,001 kg olmalı.");

        if (form.DogumTarihi is DateOnly dogum)
        {
            if (dogum > CalismaTakvimi.Bugun)
                ModelState.AddModelError("Form.DogumTarihi", "Doğum tarihi ileride olamaz.");
            else if (id.HasValue && dogum != hayvan.DogumTarihi &&
                await db.AsiKayitlari.AnyAsync(a => a.EvcilHayvanId == id && a.UygulamaTarihi < dogum))
                ModelState.AddModelError("Form.DogumTarihi", "Doğum tarihi mevcut aşı kayıtlarından sonra olamaz.");
        }

        if (!ModelState.IsValid) return View(new EvcilHayvanDuzenleme(id, form));

        hayvan.Ad = form.Ad.Trim();
        hayvan.Tur = form.Tur.Trim();
        hayvan.Irk = form.Irk.Trim();
        hayvan.DogumTarihi = form.DogumTarihi!.Value;
        hayvan.Kilo = form.Kilo!.Value;
        if (!id.HasValue) db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["HastaMesaji"] = "Evcil hayvan bilgileri kaydedildi.";
        return RedirectToAction(nameof(Detay), new { hayvan.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Sil([FromRoute] int id)
    {
        var hayvan = await Hayvanlarim.AsNoTracking().SingleOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();
        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id)) return RandevuluHayvan(id);
        return View(hayvan);
    }

    [HttpPost, ActionName(nameof(Sil))]
    public async Task<IActionResult> SilOnayla([FromRoute] int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id && r.EvcilHayvan.SahipId == UyeId))
            return RandevuluHayvan(id);
        if (await Hayvanlarim.Where(h => h.Id == id).ExecuteDeleteAsync() == 0) return NotFound();
        await transaction.CommitAsync();

        TempData["HastaMesaji"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult RandevuluHayvan(int id)
    {
        TempData["HastaMesaji"] = "Randevu kaydı bulunan evcil hayvan silinemez.";
        return RedirectToAction(nameof(Detay), new { id });
    }
}
