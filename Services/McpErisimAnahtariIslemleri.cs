using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public sealed class McpErisimAnahtariIslemleri(KlinikDb db)
{
    private const int AnahtarBaytSayisi = 32;
    private const int GecerlilikGunu = 7;

    public Task<DateTime?> Durum(string uyeId, CancellationToken iptal)
    {
        var simdi = DateTime.UtcNow;
        return db.McpErisimAnahtarlari.AsNoTracking()
            .Where(a => a.UyeId == uyeId && a.SonKullanmaZamaniUtc > simdi)
            .Select(a => (DateTime?)a.SonKullanmaZamaniUtc)
            .SingleOrDefaultAsync(iptal);
    }

    public async Task<(string Anahtar, DateTime SonKullanmaZamaniUtc)> Olustur(
        string uyeId, CancellationToken iptal)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(iptal);
        var kayit = await db.McpErisimAnahtarlari.SingleOrDefaultAsync(a => a.UyeId == uyeId, iptal);
        if (kayit == null)
        {
            kayit = new McpErisimAnahtari { UyeId = uyeId };
            db.McpErisimAnahtarlari.Add(kayit);
        }

        var anahtarBaytlari = RandomNumberGenerator.GetBytes(AnahtarBaytSayisi);
        var anahtar = Convert.ToHexStringLower(anahtarBaytlari);
        kayit.AnahtarOzeti = Ozetle(anahtarBaytlari);
        kayit.SonKullanmaZamaniUtc = DateTime.UtcNow.AddDays(GecerlilikGunu);

        await db.SaveChangesAsync(iptal);
        await transaction.CommitAsync(iptal);
        return (anahtar, kayit.SonKullanmaZamaniUtc);
    }

    public Task IptalEt(string uyeId, CancellationToken iptal) =>
        db.McpErisimAnahtarlari.Where(a => a.UyeId == uyeId).ExecuteDeleteAsync(iptal);

    public async Task<string?> UyeIdDogrula(string? anahtar, CancellationToken iptal)
    {
        if (anahtar == null || anahtar.Length != AnahtarBaytSayisi * 2 ||
            !anahtar.All(char.IsAsciiHexDigitLower)) return null;

        var ozet = Ozetle(Convert.FromHexString(anahtar));
        var simdi = DateTime.UtcNow;
        return await db.McpErisimAnahtarlari.AsNoTracking()
            .Where(a => a.AnahtarOzeti == ozet && a.SonKullanmaZamaniUtc > simdi)
            .Select(a => a.UyeId)
            .SingleOrDefaultAsync(iptal);
    }

    private static string Ozetle(byte[] anahtarBaytlari) =>
        Convert.ToHexString(SHA256.HashData(anahtarBaytlari));
}
