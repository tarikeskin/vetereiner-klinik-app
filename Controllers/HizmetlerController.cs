using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

public class HizmetlerController(HizmetKatalogu katalog) : Controller
{
    public IActionResult Detay(int id)
    {
        var hizmet = katalog.Bul(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        return View(hizmet);
    }
}
