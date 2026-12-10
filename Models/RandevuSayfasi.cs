namespace VeterinerKlinigi.Models;

public sealed record RandevuFormSayfasi(int? Id, int? EvcilHayvanId, int? HizmetId, DateOnly Tarih,
    IReadOnlyList<EvcilHayvan> Hayvanlar, IReadOnlyList<Hizmet> Hizmetler, IReadOnlyList<HekimSaatleri> Hekimler,
    string? SeciliSaat = null);

public sealed record RandevuIstegi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateOnly Tarih, TimeOnly Saat);
