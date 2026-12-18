using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Route("Yonetim/AsiKayitlari")]
[Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AsiYonetimiController(KlinikDb db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await db.EvcilHayvanlar.AsNoTracking()
        .OrderBy(h => h.Ad).ThenBy(h => h.Id)
        .Select(h => new AsiYonetimSatiri(h.Id, h.Ad, h.Tur, h.Irk, h.Sahip.Email))
        .ToListAsync());

    [HttpGet("{hayvanId:int}")]
    public async Task<IActionResult> Detay([FromRoute] int hayvanId)
    {
        var dosya = await db.EvcilHayvanlar.AsNoTracking().Where(h => h.Id == hayvanId)
            .Select(h => new { Hayvan = h, h.Sahip.Email, Kayitlar = h.AsiKayitlari.ToList() })
            .SingleOrDefaultAsync();
        if (dosya == null) return NotFound();

        return View(new HastaDetayi(dosya.Hayvan, HastaTakibi.TakvimHazirla(dosya.Kayitlar), dosya.Email));
    }

    [HttpGet("{hayvanId:int}/Duzenle/{id:int?}")]
    public async Task<IActionResult> Duzenle([FromRoute] int hayvanId, [FromRoute] int? id)
    {
        var hayvan = await db.EvcilHayvanlar.AsNoTracking().SingleOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan == null) return NotFound();
        if (id == null) return View(new AsiDuzenleme(hayvan, null, new AsiFormu()));

        var kayit = await HayvaninAsilari(hayvanId).AsNoTracking().SingleOrDefaultAsync(a => a.Id == id);
        if (kayit == null) return NotFound();

        var form = new AsiFormu
        {
            Ad = kayit.Ad,
            UygulamaTarihi = kayit.UygulamaTarihi,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi
        };
        return View(new AsiDuzenleme(hayvan, id, form));
    }

    [HttpPost("{hayvanId:int}/Duzenle/{id:int?}")]
    public async Task<IActionResult> Duzenle([FromRoute] int hayvanId, [FromRoute] int? id,
        [Bind(Prefix = "Form")] AsiFormu form)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var hayvan = await db.EvcilHayvanlar.FindAsync(hayvanId);
        if (hayvan == null) return NotFound();

        var kayit = id.HasValue
            ? await HayvaninAsilari(hayvanId).SingleOrDefaultAsync(a => a.Id == id)
            : new AsiKaydi { EvcilHayvanId = hayvanId };
        if (kayit == null) return NotFound();

        if (form.UygulamaTarihi is DateOnly uygulama)
        {
            if (uygulama < hayvan.DogumTarihi || uygulama > CalismaTakvimi.Bugun)
                ModelState.AddModelError("Form.UygulamaTarihi", "Uygulama tarihi doğum tarihi ile bugün arasında olmalı.");

            if (form.SonrakiDozTarihi is DateOnly sonraki && sonraki <= uygulama)
                ModelState.AddModelError("Form.SonrakiDozTarihi", "Sonraki doz tarihi, uygulama tarihinden sonra olmalı.");
        }

        if (!ModelState.IsValid) return View(new AsiDuzenleme(hayvan, id, form));

        kayit.Ad = form.Ad.Trim();
        kayit.UygulamaTarihi = form.UygulamaTarihi!.Value;
        if (kayit.SonrakiDozTarihi != form.SonrakiDozTarihi) kayit.OkunanHatirlatmaTarihi = null;
        kayit.SonrakiDozTarihi = form.SonrakiDozTarihi;
        if (!id.HasValue) db.AsiKayitlari.Add(kayit);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["HastaMesaji"] = "Aşı kaydı kaydedildi.";
        return RedirectToAction(nameof(Detay), new { hayvanId });
    }

    [HttpPost("{hayvanId:int}/Sil/{id:int}")]
    public async Task<IActionResult> Sil([FromRoute] int hayvanId, [FromRoute] int id)
    {
        if (await HayvaninAsilari(hayvanId).Where(a => a.Id == id).ExecuteDeleteAsync() == 0)
            return NotFound();

        TempData["HastaMesaji"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Detay), new { hayvanId });
    }

    private IQueryable<AsiKaydi> HayvaninAsilari(int hayvanId) =>
        db.AsiKayitlari.Where(a => a.EvcilHayvanId == hayvanId);
}
