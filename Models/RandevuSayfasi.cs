using System.Globalization;

namespace VeterinerKlinigi.Models;

public sealed record RandevuListeSatiri(Randevu Randevu, string? SahipEposta);
public sealed record HekimGunlukTakvimi(DateOnly Tarih, IReadOnlyList<Randevu> Randevular);
public sealed record RandevuYonetimDetayi(Randevu Randevu, string? SahipEposta, HayvanSaglikKarti SaglikKarti);

public sealed record RandevuFormSayfasi(int? Id, int? EvcilHayvanId, int? HizmetId, DateOnly Tarih,
    IReadOnlyList<EvcilHayvan> Hayvanlar, IReadOnlyList<Hizmet> Hizmetler, IReadOnlyList<HekimSaatleri> Hekimler,
    string? SeciliSaat = null, bool Yonetim = false);

public sealed record RandevuIstegi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateOnly Tarih, TimeOnly Saat)
{
    public static RandevuIstegi? Formdan(int? evcilHayvanId, int? hizmetId, DateOnly? tarih, string? slot)
    {
        var parcalar = slot?.Split('|', 2);
        if (evcilHayvanId is not > 0 || hizmetId is not > 0 || !tarih.HasValue || parcalar is not { Length: 2 } ||
            !int.TryParse(parcalar[0], NumberStyles.None, CultureInfo.InvariantCulture, out var veterinerId) ||
            veterinerId <= 0 || !TimeOnly.TryParseExact(parcalar[1], "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var saat))
            return null;

        return new(evcilHayvanId.Value, hizmetId.Value, veterinerId, tarih.Value, saat);
    }
}
