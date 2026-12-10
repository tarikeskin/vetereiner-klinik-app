using System.Globalization;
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
public sealed class RandevularController(KlinikDb db, HastaTakibi hastaTakibi, CalismaTakvimi takvim,
    RandevuIslemleri islemler) : Controller
{
    private string UyeId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private IQueryable<Randevu> Randevularim => islemler.UyeyeAit(UyeId);

    [HttpGet]
    public async Task<IActionResult> Index() => View(await Randevularim.AsNoTracking()
        .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
        .OrderByDescending(r => r.Baslangic).ThenByDescending(r => r.Id).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Detay([FromRoute] int id)
    {
        var randevu = await RandevuBilgileri(id);
        return randevu == null ? NotFound() : View(randevu);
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
        return View(await FormuHazirla(id, evcilHayvanId ?? randevu?.EvcilHayvanId, hizmetId ?? randevu?.HizmetId,
            tarih ?? (randevu != null ? DateOnly.FromDateTime(randevu.Baslangic) : CalismaTakvimi.Bugun),
            seciliSaat));
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle([FromRoute] int? id, [FromForm] int? evcilHayvanId,
        [FromForm] int? hizmetId, [FromForm] DateOnly? tarih, [FromForm] string? slot)
    {
        if (ModelState.IsValid && evcilHayvanId is > 0 && hizmetId is > 0 && tarih.HasValue &&
            SaatiCoz(slot, out var veterinerId, out var saat))
        {
            var istek = new RandevuIstegi(evcilHayvanId.Value, hizmetId.Value, veterinerId, tarih.Value, saat);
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

        return View(await FormuHazirla(id, evcilHayvanId, hizmetId, tarih ?? CalismaTakvimi.Bugun, slot));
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
        .SingleOrDefaultAsync(r => r.Id == id);

    private async Task<RandevuFormSayfasi> FormuHazirla(int? id, int? evcilHayvanId, int? hizmetId, DateOnly tarih,
        string? seciliSaat)
    {
        var hayvanlar = await hastaTakibi.SahibeAit(UyeId).AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        var hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Id).ToListAsync();
        var hayvan = hayvanlar.Find(h => h.Id == evcilHayvanId) ?? hayvanlar.FirstOrDefault();
        var hizmet = hizmetler.Find(h => h.Id == hizmetId) ?? hizmetler.FirstOrDefault();
        var hekimler = hayvan == null || hizmet == null ? [] : await takvim.UygunSaatler(hizmet, tarih, hayvan.Id, id);
        return new(id, hayvan?.Id, hizmet?.Id, tarih, hayvanlar, hizmetler, hekimler, seciliSaat);
    }

    private IActionResult DetayaDon(int id, string hata)
    {
        TempData["RandevuHatasi"] = hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    private static bool SaatiCoz(string? slot, out int veterinerId, out TimeOnly saat)
    {
        veterinerId = 0;
        saat = default;
        var parcalar = slot?.Split('|', 2);
        return parcalar is { Length: 2 } &&
            int.TryParse(parcalar[0], NumberStyles.None, CultureInfo.InvariantCulture, out veterinerId) &&
            veterinerId > 0 && TimeOnly.TryParseExact(parcalar[1], "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out saat);
    }
}
