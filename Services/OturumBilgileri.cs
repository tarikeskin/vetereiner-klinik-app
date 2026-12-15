using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Services;

public sealed class OturumBilgileri(KlinikDb db)
{
    public async Task<string?> GorunenAd(ClaimsPrincipal kullanici, CancellationToken iptal)
    {
        if (kullanici.IsInRole("Veteriner"))
        {
            var id = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(id)) return null;

            var ad = await db.Veterinerler.Where(v => v.KullaniciId == id)
                .Select(v => v.Ad).SingleOrDefaultAsync(iptal);
            if (string.IsNullOrWhiteSpace(ad)) return "Veteriner";

            var isim = Regex.Replace(ad.Trim(), @"^Dr(?:\.\s*|\s+)", "", RegexOptions.IgnoreCase);
            return $"Dr. {isim}";
        }

        return kullanici.IsInRole("Üye") ? kullanici.Identity?.Name?.Split('@', 2)[0] : null;
    }
}
