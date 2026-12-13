using System.IO.Pipelines;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

public sealed class PatiAsistaniMcp(IEnumerable<McpServerTool> araclar, IServiceProvider servisler)
{
    public async Task<AsiTakvimiSonucu> AsiTakvimiGetir(ClaimsPrincipal uye, int evcilHayvanId,
        string hayvanAdi, CancellationToken iptal)
    {
        var arac = araclar.Single(a => a.ProtocolTool.Name == KlinikMcpAraclari.AsiTakvimiAracAdi);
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
            var yanit = await istemci.CallToolAsync(KlinikMcpAraclari.AsiTakvimiAracAdi,
                new Dictionary<string, object?> { ["hayvanAdi"] = hayvanAdi, ["evcilHayvanId"] = evcilHayvanId },
                cancellationToken: sure.Token);

            if (yanit.IsError is true || yanit.StructuredContent is not { } icerik)
                throw new McpException("Aşı takvimi aracı veri döndürmedi.");

            return icerik.Deserialize<AsiTakvimiSonucu>(McpJsonUtilities.DefaultOptions)
                ?? throw new McpException("Aşı takvimi sonucu okunamadı.");
        }
        finally
        {
            await sure.CancelAsync();
            try { await sunucuGorevi; }
            catch (OperationCanceledException) when (sure.IsCancellationRequested) { }
        }
    }
}
