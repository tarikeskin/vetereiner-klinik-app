namespace VeterinerKlinigi.Models;

public sealed record AnaSayfaModeli(IReadOnlyList<Hizmet> Hizmetler, ZiyaretPlani? Plan, int? SeciliHizmetId,
    DateOnly? PlanTarihi);
