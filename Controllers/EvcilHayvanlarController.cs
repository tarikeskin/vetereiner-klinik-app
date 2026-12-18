using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Üye"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EvcilHayvanlarController(KlinikDb db, HastaTakibi takip, RandevuIslemleri randevular) : Controller
{
    private string? UyeId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private IQueryable<EvcilHayvan> Hayvanlarim => takip.SahibeAit(UyeId);

    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await Hayvanlarim.AsNoTracking().OrderBy(h => h.Ad).ThenBy(h => h.Id).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Detay([FromRoute] int id, CancellationToken iptal)
    {
        var uyeId = UyeId;
        if (uyeId == null) return Forbid();

        var hayvan = await takip.SahibeAit(uyeId).AsNoTracking().Include(h => h.AsiKayitlari)
            .SingleOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        var muayeneler = await randevular.MuayeneGecmisi(uyeId, id).ToListAsync();

        return View(new UyeHastaDetayi(hayvan, HastaTakibi.TakvimHazirla(hayvan.AsiKayitlari), muayeneler,
            await takip.FotografVar(id, iptal)));
    }

    [HttpGet]
    public async Task<IActionResult> Fotograf([FromRoute] int id, CancellationToken iptal)
    {
        var fotograf = await takip.FotografiGetir(Hayvanlarim.Where(h => h.Id == id).Select(h => h.Id), iptal);
        if (fotograf == null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(fotograf.Veri, fotograf.IcerikTuru);
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle([FromRoute] int? id, CancellationToken iptal)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (id == null) return View(new EvcilHayvanDuzenleme(null, new EvcilHayvanFormu()));

        var hayvan = await Hayvanlarim.AsNoTracking().SingleOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        var form = new EvcilHayvanFormu
        {
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            Alerjiler = hayvan.Alerjiler,
            DuzenliIlaclar = hayvan.DuzenliIlaclar
        };
        return View(new EvcilHayvanDuzenleme(id, form, await takip.FotografVar(hayvan.Id, iptal)));
    }

    [HttpPost, RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Duzenle([FromRoute] int? id, [Bind(Prefix = "Form")] EvcilHayvanFormu form,
        CancellationToken iptal)
    {
        var uyeId = UyeId;
        if (uyeId == null) return Forbid();

        await using var transaction = await db.Database.BeginTransactionAsync();
        var hayvan = id.HasValue
            ? await Hayvanlarim.SingleOrDefaultAsync(h => h.Id == id)
            : new EvcilHayvan { SahipId = uyeId };
        if (hayvan == null) return NotFound();

        if (form.Kilo is < 0.001m)
            ModelState.AddModelError("Form.Kilo", "Ağırlık en az 0,001 kg olmalı.");

        if (form.DogumTarihi is DateOnly dogum)
        {
            if (dogum > CalismaTakvimi.Bugun)
                ModelState.AddModelError("Form.DogumTarihi", "Doğum tarihi ileride olamaz.");
            else if (id.HasValue && dogum != hayvan.DogumTarihi &&
                await db.AsiKayitlari.AnyAsync(a => a.EvcilHayvanId == id && a.UygulamaTarihi < dogum))
                ModelState.AddModelError("Form.DogumTarihi", "Doğum tarihi mevcut aşı kayıtlarından sonra olamaz.");
        }

        EvcilHayvanFotografi? yuklenen = null;
        if (form.Fotograf is { Length: > 0 } dosya)
        {
            if (dosya.Length > EvcilHayvanFotografi.BoyutSiniri)
                ModelState.AddModelError("Form.Fotograf", "Fotoğraf en fazla 2 MB olabilir.");
            else
            {
                using var icerik = new MemoryStream((int)dosya.Length);
                await dosya.CopyToAsync(icerik, iptal);
                var veri = icerik.ToArray();
                if (EvcilHayvanFotografi.IcerikTurunuBul(veri) is { } tur)
                    yuklenen = new EvcilHayvanFotografi { IcerikTuru = tur, Veri = veri };
                else
                    ModelState.AddModelError("Form.Fotograf", "JPEG, PNG veya WebP biçiminde bir fotoğraf seçin.");
            }
        }

        if (!ModelState.IsValid)
            return View(new EvcilHayvanDuzenleme(id, form, id.HasValue && await takip.FotografVar(id.Value, iptal)));

        hayvan.Ad = form.Ad.Trim();
        hayvan.Tur = form.Tur.Trim();
        hayvan.Irk = form.Irk.Trim();
        hayvan.DogumTarihi = form.DogumTarihi!.Value;
        hayvan.Kilo = form.Kilo!.Value;
        hayvan.Alerjiler = form.Alerjiler?.Trim();
        hayvan.DuzenliIlaclar = form.DuzenliIlaclar?.Trim();
        if (!id.HasValue) db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync(iptal);

        if (yuklenen != null || form.FotografiKaldir)
        {
            var mevcut = await db.EvcilHayvanFotograflari.FindAsync([hayvan.Id], iptal);
            if (yuklenen != null)
            {
                if (mevcut == null)
                {
                    yuklenen.EvcilHayvanId = hayvan.Id;
                    db.EvcilHayvanFotograflari.Add(yuklenen);
                }
                else
                {
                    mevcut.Veri = yuklenen.Veri;
                    mevcut.IcerikTuru = yuklenen.IcerikTuru;
                }
            }
            else if (mevcut != null) db.EvcilHayvanFotograflari.Remove(mevcut);
            await db.SaveChangesAsync(iptal);
        }
        await transaction.CommitAsync(iptal);

        TempData["HastaMesaji"] = "Evcil hayvan bilgileri kaydedildi.";
        return RedirectToAction(nameof(Detay), new { hayvan.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Sil([FromRoute] int id)
    {
        var hayvan = await Hayvanlarim.AsNoTracking().SingleOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();
        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id)) return RandevuluHayvan(id);
        return View(hayvan);
    }

    [HttpPost, ActionName(nameof(Sil))]
    public async Task<IActionResult> SilOnayla([FromRoute] int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id && r.EvcilHayvan.SahipId == UyeId))
            return RandevuluHayvan(id);
        if (await Hayvanlarim.Where(h => h.Id == id).ExecuteDeleteAsync() == 0) return NotFound();
        await transaction.CommitAsync();

        TempData["HastaMesaji"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult RandevuluHayvan(int id)
    {
        TempData["HastaMesaji"] = "Randevu kaydı bulunan evcil hayvan silinemez.";
        return RedirectToAction(nameof(Detay), new { id });
    }
}
