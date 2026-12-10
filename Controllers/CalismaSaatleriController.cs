using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

public sealed class CalismaSaatleriController(KlinikDb db, CalismaTakvimi takvim) : Controller
{
    [HttpGet("/Program/Saatler")]
    public async Task<IActionResult> Index(int? hizmetId, DateOnly? tarih)
    {
        if (!ModelState.IsValid) return BadRequest("Hizmet veya tarih geçersiz.");
        var hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Id).ToListAsync();
        var hizmet = hizmetId.HasValue ? hizmetler.Find(h => h.Id == hizmetId) : hizmetler.FirstOrDefault();
        if (hizmetId.HasValue && hizmet == null) return NotFound();
        var gun = tarih ?? CalismaTakvimi.Bugun;
        return View(new SaatSorgusu(await db.KlinikGunleri.AsNoTracking().ToListAsync(), hizmetler, hizmet?.Id,
            gun, hizmet == null ? [] : await takvim.UygunSaatler(hizmet, gun)));
    }
}
