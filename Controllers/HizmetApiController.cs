using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[ApiController, Route("api/hizmetler")]
public sealed class HizmetApiController(HizmetKatalogu katalog) : ControllerBase
{
    [HttpGet]
    public Task<List<HizmetDto>> Listele([Range(1, 1440)] int? enFazlaDakika) =>
        katalog.Filtrele(enFazlaDakika);
}
