using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Data;

public static class HesapKurulumu
{
    public static async Task Baslat(IServiceProvider services, string? adminEmail, string? parola)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "Veteriner", "Üye" })
        {
            if (!await roles.RoleExistsAsync(role))
                Kontrol(await roles.CreateAsync(new IdentityRole(role)));
        }

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(parola)) return;
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var admin = await users.FindByEmailAsync(adminEmail);
        if (admin != null)
        {
            if (!await users.IsInRoleAsync(admin, "Admin"))
                throw new InvalidOperationException("Yönetici e-postası başka bir hesaba ait.");
            return;
        }

        admin = new IdentityUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
        // Yerel ders hesabının kısa parolası üyelik parola politikasını değiştirmez.
        admin.PasswordHash = users.PasswordHasher.HashPassword(admin, parola);
        Kontrol(await users.CreateAsync(admin));
        Kontrol(await users.AddToRoleAsync(admin, "Admin"));
    }

    private static void Kontrol(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
