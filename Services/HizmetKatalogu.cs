using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public sealed record HizmetDto(int Id, string Ad, string Aciklama, int SureDakika, decimal Ucret);

public sealed class HizmetKatalogu(KlinikDb db)
{
    public IReadOnlyList<Hizmet> Listele() => db.Hizmetler.AsNoTracking().OrderBy(h => h.Id).ToList();

    public Hizmet? Bul(int id) => db.Hizmetler.AsNoTracking().SingleOrDefault(h => h.Id == id);

    public Task<List<HizmetDto>> Filtrele(int? enFazlaDakika) => db.Hizmetler.AsNoTracking()
        .Where(h => enFazlaDakika == null || h.SureDakika <= enFazlaDakika)
        .OrderBy(h => h.Id)
        .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret)).ToListAsync();
}
