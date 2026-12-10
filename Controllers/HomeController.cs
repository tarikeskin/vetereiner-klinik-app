using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

public class HomeController(HizmetKatalogu katalog, KlinikDb db) : Controller
{
    private string? UyeId => User.IsInRole("Üye") ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index([FromQuery] int? hizmet) =>
        View(await AnaSayfayiHazirla(UyeId, hizmet));

    [HttpPost, Authorize(Roles = "Üye"), ValidateAntiForgeryToken]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> PlanKaydet([FromForm] int? hizmetId, [FromForm] DateOnly? tarih)
    {
        var uyeId = UyeId;
        if (uyeId == null) return Forbid();

        if (!ModelState.IsValid || hizmetId is not > 0 || !tarih.HasValue || tarih.Value < CalismaTakvimi.Bugun)
            return await PlanHatasi(uyeId, hizmetId, tarih, "Bir hizmet ve bugün veya sonrası için bir tarih seç.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId.Value))
            return await PlanHatasi(uyeId, hizmetId, tarih, "Klinikte sunulan bir hizmet seç.");

        var plan = await db.ZiyaretPlanlari.FindAsync(uyeId);
        if (plan == null)
        {
            plan = new ZiyaretPlani { UyeId = uyeId };
            db.ZiyaretPlanlari.Add(plan);
        }
        plan.HizmetId = hizmetId.Value;
        plan.Tarih = tarih.Value;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return RedirectToAction(nameof(Index), "Home", null, "plan");
    }

    [HttpPost, Authorize(Roles = "Üye"), ValidateAntiForgeryToken]
    public async Task<IActionResult> PlanSil()
    {
        var uyeId = UyeId;
        if (uyeId == null) return Forbid();

        await db.ZiyaretPlanlari.Where(plan => plan.UyeId == uyeId).ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index), "Home", null, "plan");
    }

    [AllowAnonymous, ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private async Task<AnaSayfaModeli> AnaSayfayiHazirla(string? uyeId, int? hizmetId, DateOnly? tarih = null)
    {
        var plan = uyeId == null ? null : await db.ZiyaretPlanlari.AsNoTracking()
            .SingleOrDefaultAsync(plan => plan.UyeId == uyeId);
        return new AnaSayfaModeli(katalog.Listele(), plan, hizmetId, tarih ?? plan?.Tarih);
    }

    private async Task<IActionResult> PlanHatasi(string uyeId, int? hizmetId, DateOnly? tarih, string mesaj)
    {
        ModelState.AddModelError("", mesaj);
        return View(nameof(Index), await AnaSayfayiHazirla(uyeId, hizmetId, tarih));
    }
}
