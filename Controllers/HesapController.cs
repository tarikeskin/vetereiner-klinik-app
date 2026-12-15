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
    public async Task<IActionResult> Kayit(HesapFormu form, [FromForm] KullaniciAdiFormu ad)
    {
        if (OturumAcik) return PaneleGit();
        if (!ModelState.IsValid) return View("Form", form);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var email = form.Email.Trim();
        var user = new IdentityUser { Email = email, UserName = ad.KullaniciAdi?.Trim() ?? email };
        var result = await users.CreateAsync(user, form.Parola);
        if (result.Succeeded) result = await users.AddToRoleAsync(user, "Üye");
        if (!result.Succeeded)
        {
            HesapHatalariniEkle(result);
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
            var user = await users.FindByEmailAsync(form.Email.Trim());
            if (user != null)
            {
                var result = await signIn.PasswordSignInAsync(user, form.Parola, false, true);
                if (result.Succeeded) return PaneleGit();
            }
            ModelState.AddModelError("", "Giriş yapılamadı. Bilgilerinizi kontrol edin veya daha sonra tekrar deneyin.");
        }
        return View("Form", form);
    }

    [Authorize(Roles = "Üye"), HttpGet]
    public IActionResult KullaniciAdi()
    {
        var ad = User.Identity?.Name;
        return View(new KullaniciAdiFormu { KullaniciAdi = ad?.Contains('@') == true ? null : ad });
    }

    [Authorize(Roles = "Üye"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KullaniciAdi([FromForm] KullaniciAdiFormu form)
    {
        if (!ModelState.IsValid) return View(form);

        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = await users.GetUserAsync(User);
        if (user == null) return NotFound();

        var ad = form.KullaniciAdi?.Trim() ?? user.Email;
        if (ad == user.UserName) return PaneleGit();

        var result = await users.SetUserNameAsync(user, ad);
        if (!result.Succeeded)
        {
            HesapHatalariniEkle(result);
            return View(form);
        }
        await transaction.CommitAsync();
        await signIn.RefreshSignInAsync(user);
        TempData["HastaMesaji"] = "Kullanıcı adın güncellendi.";
        return PaneleGit();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Giris));
    }

    private void HesapHatalariniEkle(IdentityResult result)
    {
        if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateEmail)))
        {
            ModelState.AddModelError(nameof(HesapFormu.Email), "Bu e-posta mevcut bir hesaba ait.");
            return;
        }

        foreach (var error in result.Errors)
        {
            if (error.Code == nameof(IdentityErrorDescriber.DuplicateUserName))
                ModelState.AddModelError(nameof(KullaniciAdiFormu.KullaniciAdi), "Bu kullanıcı adı alınmış. Başka bir ad seç.");
            else
                ModelState.AddModelError("", error.Description);
        }
    }

    private IActionResult PaneleGit()
    {
        if (User.IsInRole("Admin")) return RedirectToAction("Index", "Yonetim");
        if (User.IsInRole("Veteriner")) return RedirectToAction("Index", "RandevuYonetimi");
        if (User.IsInRole("Üye")) return RedirectToAction("Index", "EvcilHayvanlar");
        return RedirectToAction("Index", "Home");
    }
}
