using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Üye"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RandevularController(RandevuIslemleri islemler) : Controller
{
    private string UyeId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private IQueryable<Randevu> Randevularim => islemler.UyeyeAit(UyeId);

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken iptal) => View(await Randevularim.AsNoTracking()
        .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
        .OrderByDescending(r => r.Baslangic).ThenByDescending(r => r.Id)
        .Select(r => new RandevuListeSatiri(r, null)).ToListAsync(iptal));

    [HttpGet]
    public async Task<IActionResult> Detay([FromRoute] int id)
    {
        var randevu = await RandevuBilgileri(id);
        return randevu == null ? NotFound() : View(randevu);
    }

    [HttpPost]
    public async Task<IActionResult> HazirlikIsaretle([FromRoute] int id, [FromForm] int maddeId,
        [FromForm] bool? tamamlandi, CancellationToken iptal)
    {
        if (!ModelState.IsValid || maddeId <= 0 || tamamlandi is null) return BadRequest();
        if (await islemler.HazirlikIsaretle(UyeId, id, maddeId, tamamlandi.Value, iptal) == 0) return NotFound();
        return RedirectToAction(nameof(Detay), null, new { id }, "randevu-hazirlik");
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle([FromRoute] int? id, [FromQuery] int? evcilHayvanId,
        [FromQuery] int? hizmetId, [FromQuery] DateOnly? tarih)
    {
        if (!ModelState.IsValid) return BadRequest();
        var randevu = id.HasValue ? await Randevularim.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id) : null;
        if (id.HasValue && randevu == null) return NotFound();
        if (randevu != null && !randevu.UyeDuzenleyebilir(CalismaTakvimi.KlinikZamani))
            return DetayaDon(randevu.Id, "Yalnızca gelecekteki, bekleyen randevu talepleri düzenlenebilir.");

        var seciliSaat = randevu != null && tarih == null
            ? $"{randevu.VeterinerId}|{randevu.Baslangic:HH:mm}"
            : null;
        return View("RandevuDuzenle", await islemler.FormuHazirla(UyeId, id,
            evcilHayvanId ?? randevu?.EvcilHayvanId, hizmetId ?? randevu?.HizmetId,
            tarih ?? (randevu != null ? DateOnly.FromDateTime(randevu.Baslangic) : CalismaTakvimi.Bugun),
            seciliSaat));
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle([FromRoute] int? id, [FromForm] int? evcilHayvanId,
        [FromForm] int? hizmetId, [FromForm] DateOnly? tarih, [FromForm] string? slot)
    {
        if (ModelState.IsValid && RandevuIstegi.Formdan(evcilHayvanId, hizmetId, tarih, slot) is { } istek)
        {
            var sonuc = await islemler.Kaydet(UyeId, id, istek);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Hata == null)
            {
                TempData["RandevuMesaji"] = id.HasValue ? "Randevu talebin güncellendi." : "Randevu talebin onaya gönderildi.";
                return RedirectToAction(nameof(Detay), new { sonuc.Id });
            }
            ModelState.AddModelError("", sonuc.Hata);
        }
        else
        {
            if (id.HasValue && !await Randevularim.AnyAsync(r => r.Id == id)) return NotFound();
            ModelState.AddModelError("", "Evcil hayvanı, hizmeti, tarihi ve uygun bir saati seç.");
        }

        return View("RandevuDuzenle",
            await islemler.FormuHazirla(UyeId, id, evcilHayvanId, hizmetId, tarih ?? CalismaTakvimi.Bugun, slot));
    }

    [HttpGet]
    public async Task<IActionResult> Sil([FromRoute] int id)
    {
        var randevu = await RandevuBilgileri(id);
        if (randevu == null) return NotFound();
        return randevu.UyeDuzenleyebilir(CalismaTakvimi.KlinikZamani)
            ? View(randevu)
            : DetayaDon(id, "Yalnızca gelecekteki, bekleyen randevu talepleri silinebilir.");
    }

    [HttpPost, ActionName(nameof(Sil))]
    public async Task<IActionResult> SilOnayla([FromRoute] int id)
    {
        var sonuc = await islemler.Sil(UyeId, id);
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Hata != null) return DetayaDon(id, sonuc.Hata);

        TempData["RandevuMesaji"] = "Randevu talebin silindi.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Randevu?> RandevuBilgileri(int id) => Randevularim.AsNoTracking()
        .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
        .Include(r => r.Bildirimler).Include(r => r.HazirlikMaddeleri).AsSplitQuery()
        .SingleOrDefaultAsync(r => r.Id == id);

    private IActionResult DetayaDon(int id, string hata)
    {
        TempData["RandevuHatasi"] = hata;
        return RedirectToAction(nameof(Detay), new { id });
    }
}
