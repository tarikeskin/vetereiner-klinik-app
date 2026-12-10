using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class HesapController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn, KlinikDb db) : Controller
{
    private bool OturumAcik => User.Identity?.IsAuthenticated == true;

    [AllowAnonymous, HttpGet("/")]
    public IActionResult Baslangic() => OturumAcik ? PaneleGit() : RedirectToAction(nameof(Giris));

    [AllowAnonymous, HttpGet]
    public IActionResult Kayit() => OturumAcik ? PaneleGit() : View("Form", new HesapFormu());

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(HesapFormu form)
    {
        if (OturumAcik) return PaneleGit();
        if (!ModelState.IsValid) return View("Form", form);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = new IdentityUser { Email = form.Email, UserName = form.Email };
        var result = await users.CreateAsync(user, form.Parola);
        if (result.Succeeded) result = await users.AddToRoleAsync(user, "Üye");
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View("Form", form);
        }
        await transaction.CommitAsync();
        await signIn.SignInAsync(user, false);
        return PaneleGit();
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Giris() => OturumAcik ? PaneleGit() : View("Form", new HesapFormu());

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(HesapFormu form)
    {
        if (OturumAcik) return PaneleGit();
        if (ModelState.IsValid)
        {
            var result = await signIn.PasswordSignInAsync(form.Email, form.Parola, false, true);
            if (result.Succeeded) return PaneleGit();
            ModelState.AddModelError("", "Giriş yapılamadı. Bilgilerinizi kontrol edin veya daha sonra tekrar deneyin.");
        }
        return View("Form", form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Giris));
    }

    private IActionResult PaneleGit()
    {
        if (User.IsInRole("Admin")) return RedirectToAction("Index", "Yonetim");
        if (User.IsInRole("Veteriner")) return RedirectToAction("Index", "RandevuYonetimi");
        if (User.IsInRole("Üye")) return RedirectToAction("Index", "EvcilHayvanlar");
        return RedirectToAction("Index", "Home");
    }
}
