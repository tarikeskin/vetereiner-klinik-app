using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Üye"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BildirimlerController(RandevuIslemleri randevular) : Controller
{
    private string UyeId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken iptal) => View(await randevular.Bildirimler(UyeId, iptal));

    [HttpPost]
    public async Task<IActionResult> Oku([FromRoute] int id, CancellationToken iptal,
        [FromForm] RandevuDurumu durum = RandevuDurumu.Tamamlandi)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (!await randevular.BildirimiOku(UyeId, id, durum, iptal)) return NotFound();
        return RedirectToAction("Detay", "Randevular", new { id });
    }
}
