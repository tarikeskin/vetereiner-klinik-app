using System.Globalization;
using System.IO.Pipelines;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

public sealed class PatiAsistaniMcp(IEnumerable<McpServerTool> araclar, IServiceProvider servisler)
{
    public Task<AsiTakvimiSonucu> AsiTakvimiGetir(ClaimsPrincipal uye, int evcilHayvanId,
        string hayvanAdi, CancellationToken iptal) =>
        AracCagir<AsiTakvimiSonucu>(uye, KlinikMcpAraclari.AsiTakvimiAracAdi,
            new() { ["hayvanAdi"] = hayvanAdi, ["evcilHayvanId"] = evcilHayvanId }, iptal);

    public Task<UygunSaatSonucu> UygunSaatleriGetir(ClaimsPrincipal uye, int hizmetId, DateOnly tarih,
        int? evcilHayvanId, CancellationToken iptal) =>
        AracCagir<UygunSaatSonucu>(uye, KlinikMcpAraclari.UygunSaatlerAracAdi,
            new()
            {
                ["hizmetId"] = hizmetId,
                ["tarih"] = tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["evcilHayvanId"] = evcilHayvanId
            }, iptal);

    public Task<RandevuOlusturmaSonucu> RandevuOlustur(ClaimsPrincipal uye, RandevuIstegi istek, CancellationToken iptal) =>
        AracCagir<RandevuOlusturmaSonucu>(uye, KlinikMcpAraclari.RandevuOlusturAracAdi,
            new()
            {
                ["evcilHayvanId"] = istek.EvcilHayvanId,
                ["hizmetId"] = istek.HizmetId,
                ["veterinerId"] = istek.VeterinerId,
                ["tarih"] = istek.Tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["saat"] = istek.Saat.ToString("HH:mm", CultureInfo.InvariantCulture)
            }, iptal);

    private async Task<T> AracCagir<T>(ClaimsPrincipal uye, string aracAdi,
        Dictionary<string, object?> parametreler, CancellationToken iptal) where T : class
    {
        var arac = araclar.Single(a => a.ProtocolTool.Name == aracAdi);
        using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sure.CancelAfter(TimeSpan.FromSeconds(8));

        var istemcidenSunucuya = new Pipe();
        var sunucudanIstemciye = new Pipe();
        var ayarlar = new McpServerOptions { ToolCollection = [arac] };
        ayarlar.Filters.Message.IncomingFilters.Add(sonraki => (baglam, iptalBelirteci) =>
        {
            baglam.User = uye;
            return sonraki(baglam, iptalBelirteci);
        });

        await using var sunucu = McpServer.Create(new StreamServerTransport(
            istemcidenSunucuya.Reader.AsStream(), sunucudanIstemciye.Writer.AsStream()), ayarlar,
            serviceProvider: servisler);
        var sunucuGorevi = sunucu.RunAsync(sure.Token);
        try
        {
            await using var istemci = await McpClient.CreateAsync(new StreamClientTransport(
                istemcidenSunucuya.Writer.AsStream(), sunucudanIstemciye.Reader.AsStream()),
                cancellationToken: sure.Token);
            var yanit = await istemci.CallToolAsync(aracAdi, parametreler,
                cancellationToken: sure.Token);

            if (yanit.IsError is true)
                throw new PatiAsistaniAracHatasi(yanit.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text
                    ?? "MCP aracı işlemi tamamlayamadı.");
            if (yanit.StructuredContent is not { } icerik)
                throw new McpException("MCP aracı veri döndürmedi.");

            return icerik.Deserialize<T>(McpJsonUtilities.DefaultOptions)
                ?? throw new McpException("MCP aracının sonucu okunamadı.");
        }
        finally
        {
            await sure.CancelAsync();
            try { await sunucuGorevi; }
            catch (OperationCanceledException) when (sure.IsCancellationRequested) { }
        }
    }
}

public sealed class PatiAsistaniAracHatasi(string mesaj) : McpException(mesaj) { }
