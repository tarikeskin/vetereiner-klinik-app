using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Security;
using VeterinerKlinigi.Services;

const string mcpYolu = "/mcp";
const string mcpUyePolitikasi = "McpUye";

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(mcpUyePolitikasi, policy => policy.AddAuthenticationSchemes(McpAnahtarDogrulama.Sema)
        .RequireAuthenticatedUser().RequireRole("Üye"));
builder.Services.AddDbContext<KlinikDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Klinik") ?? "Data Source=klinik.db"));
builder.Services.AddSingleton<ILookupNormalizer, KullaniciAdiNormallestirici>();
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.User.AllowedUserNameCharacters += "çÇğĞıİöÖşŞüÜ ";
    options.Password.RequiredLength = 8;
}).AddEntityFrameworkStores<KlinikDb>();
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulama>(McpAnahtarDogrulama.Sema, _ => { });
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddScoped<OturumBilgileri>();
builder.Services.AddScoped<HizmetKatalogu>();
builder.Services.AddScoped<CalismaTakvimi>();
builder.Services.AddScoped<HastaTakibi>();
builder.Services.AddScoped<RandevuIslemleri>();
builder.Services.AddScoped<KlinikHatirlatmalari>();
builder.Services.AddScoped<RandevuRaporu>();
builder.Services.AddScoped<McpErisimAnahtariIslemleri>();
builder.Services.AddScoped<PatiAsistaniMcp>();
builder.Services.AddScoped<PatiAsistaniSohbeti>();
builder.Services.AddMcpServer(options => options.ServerInfo = new()
    { Name = "pati-randevu", Version = "1.0.0" })
    .WithHttpTransport()
    .WithTools<KlinikMcpAraclari>();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<KlinikDb>();
    await db.Database.MigrateAsync();
    await using var transaction = await db.Database.BeginTransactionAsync();
    await HesapKurulumu.Baslat(scope.ServiceProvider, builder.Configuration["Admin:Email"],
        app.Environment.IsDevelopment() ? builder.Configuration["Admin:Parola"] : null);
    await transaction.CommitAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments(mcpYolu, out var kalanYol))
    {
        context.Response.Headers.CacheControl = "no-store";
        var origin = context.Request.Headers.Origin;
        var uygulamaAdresi = $"{context.Request.Scheme}://{context.Request.Host}";
        if (origin.Count > 0 && (origin.Count != 1 ||
            !string.Equals(origin[0], uygulamaAdresi, StringComparison.OrdinalIgnoreCase)))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if ((!kalanYol.HasValue || kalanYol == "/") && TarayiciMcpAdresiniActi(context.Request))
        {
            context.Response.Redirect(context.Request.PathBase.Add("/McpErisim/Yardim"));
            return;
        }
    }

    await next(context);
});
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();
app.MapControllers();
app.MapMcp(mcpYolu).RequireAuthorization(mcpUyePolitikasi);
app.MapControllerRoute("default", "{controller}/{action=Index}/{id?}").WithStaticAssets();
app.Run();

static bool TarayiciMcpAdresiniActi(HttpRequest istek)
{
    if (!HttpMethods.IsGet(istek.Method) || istek.Headers.ContainsKey("Authorization"))
        return false;

    var kabulEdilenTurler = istek.GetTypedHeaders().Accept;
    return kabulEdilenTurler.Any(tur => tur.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase)
        && tur.Quality.GetValueOrDefault(1) > 0)
        && !kabulEdilenTurler.Any(tur => tur.MediaType.Equals("text/event-stream", StringComparison.OrdinalIgnoreCase));
}
