using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Üye"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PatiAsistaniController(HastaTakibi hastalar, HizmetKatalogu hizmetler,
    CalismaTakvimi takvim, PatiAsistaniMcp mcp, PatiAsistaniSohbeti sohbet,
    ILogger<PatiAsistaniController> logger) : ControllerBase
{
    private string? UyeId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpPost("PatiAsistani/Sor")]
    public async Task<IActionResult> Sor([FromForm, StringLength(PatiAsistaniSohbeti.SoruUzunlukSiniri)] string? soru,
        [FromForm, Range(1, int.MaxValue)] int? evcilHayvanId, CancellationToken iptal)
    {
        if (UyeId is not { } uyeId) return Forbid();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(soru))
            return BadRequest(new { hata = $"Sorunu 1–{PatiAsistaniSohbeti.SoruUzunlukSiniri} karakter arasında yaz." });

        try
        {
            var cevap = await sohbet.Cevapla(User, uyeId, soru, evcilHayvanId, iptal);
            return Ok(new
            {
                cevap.Metin,
                cevap.Secenekler,
                cevap.Randevu,
                cevap.Kaynak,
                randevuDetayi = cevap.RandevuDetayId is int randevuId
                    ? Url.Action(nameof(RandevularController.Detay), "Randevular", new { id = randevuId }, null, null, "randevu-hazirlik")
                    : null,
                saglikKayitlari = cevap.EvcilHayvanId is int id
                    ? Url.Action(nameof(EvcilHayvanlarController.Detay), "EvcilHayvanlar", new { id })
                    : null
            });
        }
        catch (Exception hata) when (McpBaglantiHatasi(hata, iptal))
        {
            return McpHatasiniBildir(hata, "Bilgiler şu anda alınamadı. Biraz sonra tekrar dene.");
        }
    }

    [HttpGet("PatiAsistani/Asilar")]
    public async Task<IActionResult> Asilar([FromQuery] int evcilHayvanId, CancellationToken iptal)
    {
        if (!ModelState.IsValid || evcilHayvanId <= 0) return BadRequest();
        if (UyeId is not { } uyeId) return Forbid();
        var sonuc = await hastalar.AsiTakvimiGetir(uyeId, evcilHayvanId, iptal);
        return sonuc == null ? NotFound() : Ok(sonuc);
    }

    [HttpGet("PatiAsistani/Saatler")]
    public async Task<IActionResult> Saatler([FromQuery] int evcilHayvanId, [FromQuery] int hizmetId,
        [FromQuery] DateOnly? tarih, CancellationToken iptal)
    {
        if (!ModelState.IsValid || tarih == null || tarih < CalismaTakvimi.Bugun || evcilHayvanId <= 0 || hizmetId <= 0)
            return BadRequest(new { hata = "Evcil hayvanı, hizmeti ve bugün veya sonrası için bir tarih seç." });
        if (UyeId is not { } uyeId) return Forbid();
        var hizmet = hizmetler.Bul(hizmetId);
        if (hizmet == null || !await hastalar.SahibeAit(uyeId).AnyAsync(h => h.Id == evcilHayvanId, iptal))
            return NotFound();

        return Ok(await takvim.UygunSaatler(hizmet, tarih.Value, evcilHayvanId));
    }

    [HttpPost("PatiAsistani/Talep")]
    public async Task<IActionResult> Talep([FromForm] int? evcilHayvanId, [FromForm] int? hizmetId,
        [FromForm] DateOnly? tarih, [FromForm] string? slot, CancellationToken iptal)
    {
        if (UyeId == null) return Forbid();
        if (!ModelState.IsValid || RandevuIstegi.Formdan(evcilHayvanId, hizmetId, tarih, slot) is not { } istek)
            return BadRequest(new { hata = "Evcil hayvanı, hizmeti, tarihi ve uygun bir saati seç." });

        try
        {
            var sonuc = await mcp.RandevuOlustur(User, istek, iptal);
            var id = sonuc.RandevuId;
            return CreatedAtAction(nameof(RandevularController.Detay), "Randevular", new { id }, new { id });
        }
        catch (PatiAsistaniAracHatasi hata)
        {
            return Conflict(new { hata = hata.Message });
        }
        catch (Exception hata) when (McpBaglantiHatasi(hata, iptal))
        {
            return McpHatasiniBildir(hata, "Talebin sonucu doğrulanamadı. Randevularım listesini kontrol et.");
        }
    }

    private IActionResult McpHatasiniBildir(Exception hata, string mesaj)
    {
        logger.LogWarning(hata, "Pati Asistanı MCP çağrısını tamamlayamadı.");
        return StatusCode(StatusCodes.Status503ServiceUnavailable, new { hata = mesaj });
    }

    private static bool McpBaglantiHatasi(Exception hata, CancellationToken iptal) =>
        hata is McpException or JsonException || hata is OperationCanceledException && !iptal.IsCancellationRequested;
}
