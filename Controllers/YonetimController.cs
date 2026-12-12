using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public sealed class YonetimController(KlinikDb db, HizmetKatalogu katalog) : Controller
{
    public IActionResult Index() => View(katalog.Listele());

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Raporlar() => View(katalog.Listele());

    [HttpGet]
    public IActionResult Hizmet(int? id)
    {
        if (id == null) return View(new Hizmet { SureDakika = 30 });
        var hizmet = katalog.Bul(id.Value);
        return hizmet == null ? NotFound() : View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Hizmet(int? id, [FromForm, Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet form)
    {
        form.Id = id ?? 0;
        if (!ModelState.IsValid) return View(form);
        if (id == null) db.Hizmetler.Add(form);
        else
        {
            var hizmet = await db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();
            db.Entry(hizmet).CurrentValues.SetValues(form);
        }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["HizmetMesaji"] = "Randevu kaydı bulunan hizmet silinemez.";
            return RedirectToAction(nameof(Index));
        }
        if (await db.Hizmetler.Where(h => h.Id == id).ExecuteDeleteAsync() == 0) return NotFound();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }
}
