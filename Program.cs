using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddDbContext<KlinikDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Klinik") ?? "Data Source=klinik.db"));
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
}).AddEntityFrameworkStores<KlinikDb>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddScoped<HizmetKatalogu>();
builder.Services.AddScoped<CalismaTakvimi>();
builder.Services.AddScoped<HastaTakibi>();
builder.Services.AddScoped<RandevuIslemleri>();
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
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();
app.MapControllers();
app.MapControllerRoute("default", "{controller}/{action=Index}/{id?}").WithStaticAssets();
app.Run();
