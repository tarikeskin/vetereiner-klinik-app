using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Üye"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class McpErisimController(McpErisimAnahtariIslemleri anahtarlar) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Yardim() => View();

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken iptal)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (uyeId == null) return Forbid();

        return View(new McpErisimSayfasi(await anahtarlar.Durum(uyeId, iptal)));
    }

    [HttpPost]
    public async Task<IActionResult> Olustur(CancellationToken iptal)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (uyeId == null) return Forbid();

        var yeniAnahtar = await anahtarlar.Olustur(uyeId, iptal);
        return View(nameof(Index), new McpErisimSayfasi(yeniAnahtar.SonKullanmaZamaniUtc, yeniAnahtar.Anahtar));
    }

    [HttpPost]
    public async Task<IActionResult> IptalEt(CancellationToken iptal)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (uyeId == null) return Forbid();

        await anahtarlar.IptalEt(uyeId, iptal);
        return RedirectToAction(nameof(Index));
    }
}
