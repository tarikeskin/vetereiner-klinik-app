using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Üye"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PatiAsistaniController(HastaTakibi hastalar, HizmetKatalogu hizmetler,
    CalismaTakvimi takvim, RandevuIslemleri randevular) : ControllerBase
{
    private string? UyeId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet("PatiAsistani/Asilar")]
    public async Task<IActionResult> Asilar([FromQuery] int evcilHayvanId, CancellationToken iptal)
    {
        if (!ModelState.IsValid || evcilHayvanId <= 0) return BadRequest();
        if (UyeId is not { } uyeId) return Forbid();
        var sonuc = await hastalar.AsiTakvimiGetir(uyeId, evcilHayvanId, iptal);
        return sonuc == null ? NotFound() : Ok(sonuc);
    }

    [HttpGet("PatiAsistani/Saatler")]
    public async Task<IActionResult> Saatler([FromQuery] int evcilHayvanId, [FromQuery] int hizmetId,
        [FromQuery] DateOnly? tarih, CancellationToken iptal)
    {
        if (!ModelState.IsValid || tarih == null || tarih < CalismaTakvimi.Bugun || evcilHayvanId <= 0 || hizmetId <= 0)
            return BadRequest(new { hata = "Evcil hayvanı, hizmeti ve bugün veya sonrası için bir tarih seç." });
        if (UyeId is not { } uyeId) return Forbid();
        var hizmet = hizmetler.Bul(hizmetId);
        if (hizmet == null || !await hastalar.SahibeAit(uyeId).AnyAsync(h => h.Id == evcilHayvanId, iptal))
            return NotFound();

        return Ok(await takvim.UygunSaatler(hizmet, tarih.Value, evcilHayvanId));
    }

    [HttpPost("PatiAsistani/Talep")]
    public async Task<IActionResult> Talep([FromForm] int? evcilHayvanId, [FromForm] int? hizmetId,
        [FromForm] DateOnly? tarih, [FromForm] string? slot)
    {
        if (UyeId is not { } uyeId) return Forbid();
        if (!ModelState.IsValid || RandevuIstegi.Formdan(evcilHayvanId, hizmetId, tarih, slot) is not { } istek)
            return BadRequest(new { hata = "Evcil hayvanı, hizmeti, tarihi ve uygun bir saati seç." });

        var sonuc = await randevular.Kaydet(uyeId, id: null, istek);
        if (sonuc.Hata != null) return Conflict(new { hata = sonuc.Hata });
        if (sonuc.Id is not int id) return NotFound();
        return CreatedAtAction(nameof(RandevularController.Detay), "Randevular", new { id }, new { id });
    }
}
