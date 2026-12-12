using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[ApiController, Route("api/raporlar/randevular"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RandevuRaporApiController(RandevuRaporu rapor) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<RandevuRaporuDto>> Getir([FromQuery, Required] DateOnly? baslangic,
        [FromQuery, Required] DateOnly? bitis, [FromQuery, Range(1, int.MaxValue)] int? hizmetId,
        CancellationToken iptal)
    {
        if (baslangic > bitis)
        {
            ModelState.AddModelError(nameof(bitis), "Bitiş tarihi başlangıç tarihiyle aynı gün veya daha sonra olmalı.");
            return ValidationProblem();
        }

        return await rapor.Olustur(baslangic!.Value, bitis!.Value, hizmetId, iptal);
    }
}
