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
        return View(sonuc.Randevu);
    }

    [HttpGet, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Duzenle([FromRoute] int id, [FromQuery] int? evcilHayvanId,
        [FromQuery] int? hizmetId, [FromQuery] DateOnly? tarih)
    {
        if (!ModelState.IsValid) return BadRequest();
        return await DuzenlemeFormu(id, evcilHayvanId, hizmetId, tarih);
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Duzenle([FromRoute] int id, [FromForm] int? evcilHayvanId,
        [FromForm] int? hizmetId, [FromForm] DateOnly? tarih, [FromForm] string? slot)
    {
        if (ModelState.IsValid && RandevuIstegi.Formdan(evcilHayvanId, hizmetId, tarih, slot) is { } istek)
        {
            var sonuc = await islemler.YonetimDuzenle(id, istek);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Hata == null)
            {
                TempData["RandevuMesaji"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError("", sonuc.Hata);
        }
        else ModelState.AddModelError("", "Evcil hayvanı, hizmeti, tarihi ve uygun bir saati seçin.");

        return await DuzenlemeFormu(id, evcilHayvanId, hizmetId, tarih, slot);
    }

    [HttpGet, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Sil([FromRoute] int id)
    {
        var randevu = await Randevular.SingleOrDefaultAsync(r => r.Id == id);
        return randevu == null ? NotFound() : View(randevu);
    }

    [HttpPost, ActionName(nameof(Sil)), Authorize(Roles = "Admin")]
    public async Task<IActionResult> SilOnayla([FromRoute] int id)
    {
        if (!await islemler.YonetimSil(id)) return NotFound();
        TempData["RandevuMesaji"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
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

    [HttpPost]
    public async Task<IActionResult> HazirlikNotu([FromRoute] int id, [FromForm] string? hazirlikNotu)
    {
        if (!ModelState.IsValid) return BadRequest();

        var sonuc = await islemler.HazirlikNotunuKaydet(KullaniciId, Admin, id, hazirlikNotu);
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Hata != null) TempData["RandevuHatasi"] = sonuc.Hata;
        else TempData["RandevuMesaji"] = string.IsNullOrWhiteSpace(hazirlikNotu)
            ? "Randevu öncesi hazırlık notu kaldırıldı."
            : "Randevu öncesi hazırlık notu kaydedildi.";

        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Tamamla([FromRoute] int id, [FromForm] string? muayeneNotu)
    {
        var sonuc = await islemler.Tamamla(KullaniciId, Admin, id, muayeneNotu);
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Hata != null) TempData["RandevuHatasi"] = sonuc.Hata;
        else TempData["RandevuMesaji"] = "Muayene kaydı güncellendi.";

        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task<IActionResult> DuzenlemeFormu(int id, int? evcilHayvanId, int? hizmetId, DateOnly? tarih,
        string? slot = null)
    {
        var randevu = await Randevular.SingleOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();
        if (!randevu.YonetimDuzenleyebilir)
        {
            TempData["RandevuHatasi"] = RandevuIslemleri.TamamlananRandevuDuzenlemeHatasi;
            return RedirectToAction(nameof(Detay), new { id });
        }

        var seciliSaat = slot ?? (tarih == null ? $"{randevu.VeterinerId}|{randevu.Baslangic:HH:mm}" : null);
        return View("RandevuDuzenle", await islemler.FormuHazirla(randevu.EvcilHayvan.SahipId, id,
            evcilHayvanId ?? randevu.EvcilHayvanId, hizmetId ?? randevu.HizmetId,
            tarih ?? DateOnly.FromDateTime(randevu.Baslangic), seciliSaat, yonetilenRandevu: randevu));
    }
}
