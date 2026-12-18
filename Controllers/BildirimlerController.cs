using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Üye"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BildirimlerController(RandevuIslemleri randevular, KlinikHatirlatmalari hatirlatmalar) : Controller
{
    private string UyeId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken iptal)
    {
        var randevuBildirimleri = await randevular.Bildirimler(UyeId, iptal);
        var yaklasanlar = await hatirlatmalar.Listele(UyeId, iptal);
        ViewData["OkunmamisBildirimSayisi"] = randevuBildirimleri.Count(b => !b.Okundu) + yaklasanlar.Count(h => !h.Okundu);
        return View(new UyeBildirimleri(randevuBildirimleri, yaklasanlar));
    }

    [HttpPost]
    public async Task<IActionResult> HatirlatmaOku([FromRoute] int id, [FromForm] HatirlatmaTuru? tur,
        [FromForm] DateTime? tarih, CancellationToken iptal)
    {
        if (!ModelState.IsValid || tarih is not DateTime zaman) return BadRequest();
        switch (tur)
        {
            case HatirlatmaTuru.Randevu:
                return await hatirlatmalar.RandevuyuOku(UyeId, id, zaman, iptal)
                    ? RedirectToAction(nameof(RandevularController.Detay), "Randevular", new { id }) : NotFound();
            case HatirlatmaTuru.Asi:
                var hayvanId = await hatirlatmalar.AsiyiOku(UyeId, id, DateOnly.FromDateTime(zaman), iptal);
                return hayvanId.HasValue ? RedirectToAction(nameof(EvcilHayvanlarController.Detay), "EvcilHayvanlar",
                    new { id = hayvanId.Value }, $"asi-doz-{id}") : NotFound();
            default:
                return BadRequest();
        }
    }

    [HttpPost]
    public async Task<IActionResult> Oku([FromRoute] int id, CancellationToken iptal,
        [FromForm] RandevuDurumu durum = RandevuDurumu.Tamamlandi)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (!await randevular.BildirimiOku(UyeId, id, durum, iptal)) return NotFound();
        return RedirectToAction("Detay", "Randevular", new { id });
    }
}
