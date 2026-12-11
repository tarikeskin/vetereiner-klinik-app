using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin,Veteriner"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RandevuYonetimiController(RandevuIslemleri islemler) : Controller
{
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private bool Admin => User.IsInRole("Admin");
    private IQueryable<Randevu> Randevular => islemler.Yonetilebilen(KullaniciId, Admin).AsNoTracking()
        .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner);

    [HttpGet]
    public async Task<IActionResult> Index() => View(await Randevular
        .OrderBy(r => r.Durum).ThenBy(r => r.Baslangic).ThenBy(r => r.Id).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Detay([FromRoute] int id)
    {
        var sonuc = await Randevular.Where(r => r.Id == id)
            .Select(r => new { Randevu = r, SahipEposta = r.EvcilHayvan.Sahip.Email }).SingleOrDefaultAsync();
        if (sonuc == null) return NotFound();

        ViewData["SahipEposta"] = sonuc.SahipEposta;
        ViewData["Tamamlayabilir"] = User.IsInRole("Veteriner")
            && sonuc.Randevu.Veteriner.KullaniciId == KullaniciId
            && sonuc.Randevu.Durum == RandevuDurumu.Onaylandi;
        return View(sonuc.Randevu);
    }

    [HttpPost]
    public async Task<IActionResult> Karar([FromRoute] int id, [FromForm] bool? onayla)
    {
        if (!ModelState.IsValid || !onayla.HasValue) return BadRequest();

        var sonuc = await islemler.KararVer(KullaniciId, Admin, id, onayla.Value);
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Hata != null) TempData["RandevuHatasi"] = sonuc.Hata;
        else TempData["RandevuMesaji"] = onayla.Value ? "Randevu onaylandı." : "Randevu reddedildi.";

        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost, Authorize(Roles = "Veteriner")]
    public async Task<IActionResult> Tamamla([FromRoute] int id, [FromForm] string? muayeneNotu)
    {
        var sonuc = await islemler.Tamamla(KullaniciId, id, muayeneNotu);
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Hata != null) TempData["RandevuHatasi"] = sonuc.Hata;
        else TempData["RandevuMesaji"] = "Muayene notu kaydedildi ve randevu tamamlandı.";

        return RedirectToAction(nameof(Detay), new { id });
    }
}
