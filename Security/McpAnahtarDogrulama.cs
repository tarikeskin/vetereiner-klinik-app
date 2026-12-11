using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Security;

public sealed class McpAnahtarDogrulama(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    McpErisimAnahtariIslemleri anahtarlar,
    UserManager<IdentityUser> uyeler) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Sema = "KlinikMcp";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var yetki = Request.Headers.Authorization;
        if (yetki.Count == 0) return AuthenticateResult.NoResult();
        if (yetki.Count != 1 || !AuthenticationHeaderValue.TryParse(yetki[0], out var baslik) ||
            !baslik.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.Fail("Bir MCP erişim anahtarı gerekli.");

        var uyeId = await anahtarlar.UyeIdDogrula(baslik.Parameter, Context.RequestAborted);
        var uye = uyeId == null ? null : await uyeler.FindByIdAsync(uyeId);
        if (uye == null || !await uyeler.IsInRoleAsync(uye, "Üye"))
            return AuthenticateResult.Fail("MCP erişim anahtarı geçersiz.");

        var kimlik = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, uye.Id), new Claim(ClaimTypes.Role, "Üye")], Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Bearer";
        return base.HandleChallengeAsync(properties);
    }
}
